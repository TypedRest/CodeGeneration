using TypedRest.CodeGeneration.Endpoints;
using TypedRest.CodeGeneration.Generation;
using TypedRest.CodeGeneration.Jvm;
using TypedRest.CodeGeneration.Jvm.Dtos;
using TypedRest.CodeGeneration.Jvm.Endpoints;
using TypedRest.CodeGeneration.Jvm.Model;
using TypedRest.CodeGeneration.Patterns;

namespace TypedRest.CodeGeneration.Java;

/// <summary>
/// Generates Java TypedRest clients for OpenAPI/Swagger documents.
/// </summary>
public static class OpenApiDocumentExtensions
{
    /// <param name="doc">The document describing the service.</param>
    extension(OpenApiDocument doc)
    {
        /// <summary>
        /// Generates the source files of a Java TypedRest client for <paramref name="doc"/>.
        /// </summary>
        /// <param name="options">Options controlling the generation.</param>
        /// <param name="log">Collects messages about aspects of the document that Java cannot express.</param>
        /// <param name="patterns">Controls what is inferred when the document has no <c>x-typedrest</c> extension.</param>
        /// <param name="builders">Controls what code is emitted for each kind of endpoint.</param>
        public IEnumerable<IGeneratedFile> GenerateTypedRestJava(JavaGenerationOptions options, IGenerationLog? log = null, PatternRegistry? patterns = null, BuilderRegistry? builders = null)
        {
            var naming = options.NamingStrategy();

            // Endpoints and DTOs may share a package, so they have to agree on the names they hand out
            var typeNames = new TypeNameRegistry();

            var types = doc.GenerateTypedRestJavaEndpoints(naming, options.GenerateInterfaces, log, patterns, builders, typeNames, nameInlineSchemas: options.GenerateDtos).ToList();
            if (options.GenerateDtos)
                types.AddRange(doc.GenerateJavaDtos(naming, typeNames, log));

            var writer = new JavaWriter(options.ResolveSerializer(), options.GenerateEntryConstructor, options.NullableAnnotations);
            return types.Select(type => (IGeneratedFile)new JavaGeneratedFile(type, writer));
        }

        /// <summary>
        /// Generates the endpoint types of a Java TypedRest client for <paramref name="doc"/>, without the DTOs.
        /// </summary>
        /// <remarks>Set <c>nameInlineSchemas</c> to give inline request and response schemas names and add them to the document's components (see <see cref="InlineSchemas"/>), so that they refer to the DTOs <see cref="GenerateJavaDtos"/> generates rather than an untyped object.</remarks>
        public IEnumerable<IJvmType> GenerateTypedRestJavaEndpoints(INamingStrategy naming, bool withInterfaces = false, IGenerationLog? log = null, PatternRegistry? patterns = null, BuilderRegistry? builders = null, TypeNameRegistry? typeNames = null, bool nameInlineSchemas = false)
        {
            var generator = new EndpointGenerator(naming, builders ?? BuilderRegistry.Default, typeNames)
            {
                Log = log ?? NullGenerationLog.Instance,
                WithInterfaces = withInterfaces
            };
            var entryEndpoint = doc.GetTypedRest() ?? doc.MatchTypedRestPatterns(patterns);
            if (nameInlineSchemas) doc.NameInlineSchemas(entryEndpoint);
            return generator.Generate(entryEndpoint);
        }

        /// <summary>
        /// Generates Java types for the schemas in <paramref name="doc"/>.
        /// </summary>
        public IEnumerable<IJvmType> GenerateJavaDtos(INamingStrategy naming, TypeNameRegistry? typeNames = null, IGenerationLog? log = null)
            => new DtoGenerator(naming, typeNames) {Log = log ?? NullGenerationLog.Instance}.Generate(doc.Components?.Schemas ?? new Dictionary<string, IOpenApiSchema>());
    }
}
