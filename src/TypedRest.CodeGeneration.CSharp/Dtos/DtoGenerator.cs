using Microsoft.CodeAnalysis.CSharp;
using NanoByte.CodeGeneration;
using TypedRest.CodeGeneration.Generation;

namespace TypedRest.CodeGeneration.CSharp.Dtos;

public class DtoGenerator(INamingStrategy naming, LanguageVersion languageVersion = LanguageVersion.Latest, JsonAttributes? jsonAttributes = null)
{
    /// <summary>
    /// Collects messages about aspects of the schemas that the generated types cannot express.
    /// </summary>
    public IGenerationLog Log { get; set; } = NullGenerationLog.Instance;

    public IEnumerable<ICSharpType> Generate(IEnumerable<KeyValuePair<string, IOpenApiSchema>> schemas)
    {
        var typeNames = new TypeNameRegistry();

        // Create all builders first, so that types from the document claim their names before the types
        // generated for inline schemas, which get a number appended if their name is already taken
        var builders = schemas.Select(x => DtoBuilder.For(x.Key, x.Value, naming, languageVersion, typeNames, jsonAttributes))
                              .OfType<DtoBuilder>()
                              .ToList();

        foreach (var builder in builders)
        {
            builder.Log = Log;
            foreach (var type in builder.BuildTypes())
                yield return type;
        }
    }
}
