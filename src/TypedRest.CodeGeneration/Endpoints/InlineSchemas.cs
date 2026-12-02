using TypedRest.CodeGeneration.Endpoints.Generic;
using TypedRest.CodeGeneration.Endpoints.Reactive;
using TypedRest.CodeGeneration.Endpoints.Rpc;
using TypedRest.CodeGeneration.Generation;

namespace TypedRest.CodeGeneration.Endpoints;

/// <summary>
/// Gives names to schemas that endpoints define inline, such as request and response bodies, so that DTOs get generated for them.
/// </summary>
public static class InlineSchemas
{
    /// <param name="document">The document to add the named schemas to.</param>
    extension(OpenApiDocument document)
    {
        /// <summary>
        /// Moves inline object, enum and <c>oneOf</c>/<c>anyOf</c> schemas used by the endpoints in <paramref name="entryEndpoint"/>
        /// (or by the items of array schemas used by them) into the schema components of the <paramref name="document"/> and
        /// replaces them with references.
        /// </summary>
        public void NameInlineSchemas(EntryEndpoint entryEndpoint)
        {
            var namer = new Namer(document);
            foreach ((string key, var child) in entryEndpoint.Children)
                namer.Walk(child, [key]);
        }
    }

    private sealed class Namer
    {
        private readonly OpenApiDocument _document;
        private readonly NameRegistry<string> _names = new(Words.ToPascalCase, (name, number) => name + number);

        public Namer(OpenApiDocument document)
        {
            _document = document;
            foreach (string key in document.Components?.Schemas?.Keys ?? Enumerable.Empty<string>())
                _names.Register(key);
        }

        /// <param name="endpoint">The endpoint to name the schemas of, along with those of its descendants.</param>
        /// <param name="path">The keys of the endpoint and its ancestors, outermost first.</param>
        public void Walk(IEndpoint endpoint, IReadOnlyList<string> path)
        {
            switch (endpoint)
            {
                case CollectionEndpoint collection: // Also covers StreamingCollectionEndpoint
                    // The element has to share the collection's entity type, so an inline element schema follows the collection's
                    // rather than getting a type of its own (which the endpoint builders would then report as a mismatch)
                    if (collection is {Schema: {} entitySchema, Element: {Schema: {} elementSchema} collectionElement}
                     && elementSchema.GetReferenceId() == null && NeedsType(elementSchema))
                        collectionElement.Schema = entitySchema;
                    collection.Schema = Name(collection.Schema, path, singular: true);
                    break;
                case ElementEndpoint element: // Also covers PollingEndpoint
                    element.Schema = Name(element.Schema, path);
                    break;
                case StreamingEndpoint streaming:
                    streaming.Schema = Name(streaming.Schema, path, singular: true);
                    break;
                case SseStreamingEndpoint sseStreaming:
                    sseStreaming.Schema = Name(sseStreaming.Schema, path, singular: true);
                    break;
                case FunctionEndpoint function:
                    function.RequestSchema = Name(function.RequestSchema, path, "Request");
                    function.ResponseSchema = Name(function.ResponseSchema, path, "Response");
                    break;
                case ConsumerEndpoint consumer:
                    consumer.Schema = Name(consumer.Schema, path, "Request");
                    break;
                case ProducerEndpoint producer:
                    producer.Schema = Name(producer.Schema, path, "Response");
                    break;
            }

            foreach ((string key, var child) in endpoint.Children)
                Walk(child, [..path, key]);

            // Elements are named after a single item of the collection or indexer they belong to
            if (EndpointTree.GetElement(endpoint) is {} elementTemplate)
                Walk(elementTemplate, [..path.Take(path.Count - 1), path[path.Count - 1].Depluralize()]);
        }

        private IOpenApiSchema? Name(IOpenApiSchema? schema, IReadOnlyList<string> path, string suffix = "", bool singular = false)
        {
            if (schema == null) return null;

            if (NeedsType(schema))
                return Hoist(schema, Candidates(path, suffix, singular));

            // A oneOf/anyOf wrapping an inline schema, e.g. a nullable inline enum, keeps wrapping it, by reference once it is named
            if (schema is OpenApiSchema wrapper && schema.GetInlineWrappedSchema() is {} wrapped)
            {
                var named = Name(wrapped, path, suffix, singular);
                if (!ReferenceEquals(named, wrapped))
                {
                    Replace(wrapper.OneOf, wrapped, named!);
                    Replace(wrapper.AnyOf, wrapped, named!);
                }
                return schema;
            }

            // Recurse through collection bodies until an inline type can be hoisted.
            if (schema is OpenApiSchema {Items: {} items} array && array.Is(JsonSchemaType.Array))
                array.Items = Name(items, path, suffix, singular: true);
            if (schema is OpenApiSchema {AdditionalProperties: {} values} map)
                map.AdditionalProperties = Name(values, path, suffix, singular: true);

            return schema;
        }

        private static void Replace(IList<IOpenApiSchema>? list, IOpenApiSchema oldSchema, IOpenApiSchema newSchema)
        {
            if (list == null) return;
            for (int i = 0; i < list.Count; i++)
            {
                if (ReferenceEquals(list[i], oldSchema)) list[i] = newSchema;
            }
        }

        private static bool NeedsType(IOpenApiSchema schema)
            => schema.IsInlineObject() || schema.IsInlineObjectComposition() || schema.IsInlineEnum() || schema.IsInlineUnion();

        /// <summary>
        /// Returns increasingly qualified names: the endpoint's own key, then prefixed with its parent's key, its grandparent's, and so on.
        /// </summary>
        private static IEnumerable<string> Candidates(IReadOnlyList<string> path, string suffix, bool singular)
        {
            string name = "";
            for (int i = path.Count - 1; i >= 0; i--)
            {
                name = Words.ToPascalCase(path[i]) + name;
                string candidate = name + suffix;
                yield return singular ? candidate.Depluralize() : candidate;
            }
        }

        private OpenApiSchemaReference Hoist(IOpenApiSchema schema, IEnumerable<string> candidates)
        {
            // The same schema may be used by multiple endpoints, e.g. via a shared request body component
            string? key = _document.Components?.Schemas?.FirstOrDefault(x => ReferenceEquals(x.Value, schema)).Key;
            if (key == null)
            {
                key = _names.Register(candidates);
                _document.Components ??= new OpenApiComponents();
                _document.Components.Schemas ??= new Dictionary<string, IOpenApiSchema>();
                _document.AddComponent(key, schema);
            }
            return new OpenApiSchemaReference(key, _document);
        }
    }
}
