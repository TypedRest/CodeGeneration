using Microsoft.CodeAnalysis.CSharp;
using NanoByte.CodeGeneration;
using TypedRest.CodeGeneration.CSharp.Dtos;
using TypedRest.CodeGeneration.CSharp.Endpoints;
using TypedRest.CodeGeneration.Endpoints;
using TypedRest.CodeGeneration.Generation;
using TypedRest.CodeGeneration.Patterns;

namespace TypedRest.CodeGeneration.CSharp;

public static class OpenApiDocumentExtensions
{
    extension(OpenApiDocument doc)
    {
        public IEnumerable<ICSharpType> GenerateTypedRest(GenerationOptions options, PatternRegistry? patterns = null, BuilderRegistry? builders = null, IGenerationLog? log = null)
        {
            var naming = options.NamingStrategy();
            var jsonAttributes = options.JsonAttributes();
            var types = doc.GenerateTypedRestEndpoints(naming, options.GenerateInterfaces, options.GenerateEntryConstructor, patterns, builders, jsonAttributes, nameInlineSchemas: options.GenerateDtos);
            return options.GenerateDtos
                ? types.Concat(doc.GenerateDtos(naming, options.LanguageVersion, jsonAttributes, log))
                : types;
        }

        /// <remarks>Set <c>nameInlineSchemas</c> to give inline request and response schemas names and add them to the document's components (see <see cref="InlineSchemas"/>), so that they refer to the DTOs <see cref="GenerateDtos"/> generates rather than an untyped object.</remarks>
        public IEnumerable<ICSharpType> GenerateTypedRestEndpoints(INamingStrategy naming, bool withInterfaces = true, bool generateEntryConstructor = true, PatternRegistry? patterns = null, BuilderRegistry? builders = null, JsonAttributes? jsonAttributes = null, bool nameInlineSchemas = false)
        {
            var generator = new EndpointGenerator(naming, builders ?? BuilderRegistry.Default)
            {
                WithInterfaces = withInterfaces,
                GenerateEntryConstructor = generateEntryConstructor,
                RuntimeSerializer = jsonAttributes?.RuntimeSerializer
            };
            var entryEndpoint = doc.GetTypedRest() ?? doc.MatchTypedRestPatterns(patterns);
            if (nameInlineSchemas) doc.NameInlineSchemas(entryEndpoint);
            return generator.Generate(entryEndpoint);
        }

        public IEnumerable<ICSharpType> GenerateDtos(INamingStrategy naming, LanguageVersion languageVersion = LanguageVersion.Latest, JsonAttributes? jsonAttributes = null, IGenerationLog? log = null)
        {
            var generator = new DtoGenerator(naming, languageVersion, jsonAttributes) {Log = log ?? NullGenerationLog.Instance};
            return generator.Generate(doc.Components?.Schemas ?? new Dictionary<string, IOpenApiSchema>());
        }
    }
}
