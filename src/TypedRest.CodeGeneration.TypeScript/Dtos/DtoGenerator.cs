using TypedRest.CodeGeneration.Generation;
using TypedRest.CodeGeneration.TypeScript.Model;

namespace TypedRest.CodeGeneration.TypeScript.Dtos;

/// <summary>
/// Generates TypeScript types for the schemas in an OpenAPI/Swagger document.
/// </summary>
/// <param name="naming">Decides what the generated types are called.</param>
/// <param name="typeNames">Keeps the generated names from colliding. Share this with an endpoint generator writing to the same output directory.</param>
public class DtoGenerator(INamingStrategy naming, TypeNameRegistry? typeNames = null)
{
    /// <summary>
    /// Collects messages about aspects of the schemas that the generated types cannot express.
    /// </summary>
    public IGenerationLog Log { get; set; } = NullGenerationLog.Instance;

    /// <summary>
    /// Generates a type for each of the <paramref name="schemas"/> that needs one.
    /// </summary>
    public IEnumerable<ITsType> Generate(IEnumerable<KeyValuePair<string, IOpenApiSchema>> schemas)
    {
        var names = typeNames ?? new TypeNameRegistry();

        // Create all builders first, so that types from the document claim their names before the types
        // generated for inline schemas, which get a number appended if their name is already taken
        var builders = schemas.Select(x => DtoBuilder.For(x.Key, x.Value, naming, names))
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
