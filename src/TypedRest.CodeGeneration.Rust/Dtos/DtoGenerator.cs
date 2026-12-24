using TypedRest.CodeGeneration.Generation;
using TypedRest.CodeGeneration.Rust.Model;

namespace TypedRest.CodeGeneration.Rust.Dtos;

/// <summary>
/// Generates Rust types for the schemas in an OpenAPI/Swagger document.
/// </summary>
/// <param name="naming">Decides what the generated types are called.</param>
/// <param name="typeNames">Keeps the generated names from colliding. Share this with an endpoint generator writing to the same module.</param>
public class DtoGenerator(INamingStrategy naming, TypeNameRegistry? typeNames = null)
{
    /// <summary>
    /// Collects messages about aspects of the schemas that the generated types cannot express.
    /// </summary>
    public IGenerationLog Log { get; set; } = NullGenerationLog.Instance;

    /// <summary>
    /// Generates a type for each of the <paramref name="schemas"/> that needs one.
    /// </summary>
    public IReadOnlyList<IRsType> Generate(IEnumerable<KeyValuePair<string, IOpenApiSchema>> schemas)
    {
        var names = typeNames ?? new TypeNameRegistry();

        // Create all builders first, so that types from the document claim their names before the types
        // generated for inline schemas, which get a number appended if their name is already taken
        var builders = schemas.Select(x => DtoBuilder.For(x.Key, x.Value, naming, names, Log))
                              .OfType<DtoBuilder>()
                              .ToList();

        var types = builders.SelectMany(x => x.BuildTypes()).ToList();

        var structs = new Dictionary<string, RsStruct>();
        foreach (var type in types.OfType<RsStruct>())
            structs[KeyOf(type.Identifier)] = type;

        BoxRecursiveFields(structs);
        DeriveDefaults(structs);

        return types;
    }

    private static string KeyOf(RsIdentifier type)
        => $"{type.Module}::{type.Name}";

    /// <summary>
    /// Boxes fields that would otherwise make a struct contain itself, directly or indirectly, giving it an infinite size.
    /// </summary>
    private static void BoxRecursiveFields(Dictionary<string, RsStruct> structs)
    {
        // Collections already store their items on the heap
        RsStruct? GetContained(RsField field)
            => structs.TryGetValue(KeyOf(field.Type.IsOption ? field.Type.TypeArguments[0] : field.Type), out var contained) ? contained : null;

        // Determine all the fields before modifying any, since that would hide other cycles they are part of
        var recursiveFields = new List<RsField>();
        foreach (var type in structs.Values)
        {
            foreach (var field in type.Fields)
            {
                if (GetContained(field) is {} contained && Reaches(contained, type)) recursiveFields.Add(field);
            }
        }

        foreach (var field in recursiveFields)
            field.Type = field.Type.ToBox();

        bool Reaches(RsStruct from, RsStruct to)
        {
            var visited = new HashSet<RsStruct>();
            var pending = new Stack<RsStruct>([from]);
            while (pending.Count != 0)
            {
                var current = pending.Pop();
                if (current == to) return true;
                if (!visited.Add(current)) continue;
                foreach (var next in current.Fields.Select(GetContained).OfType<RsStruct>())
                    pending.Push(next);
            }
            return false;
        }
    }

    /// <summary>
    /// Derives <c>Default</c> for all structs whose fields support it, so that callers only need to specify the fields they are
    /// interested in. There is no sensible default for a required enum.
    /// </summary>
    private static void DeriveDefaults(Dictionary<string, RsStruct> structs)
    {
        bool HasDefault(RsIdentifier type)
            => type.Module is not {IsGenerated: true} || (structs.TryGetValue(KeyOf(type), out var target) && target.DeriveDefault);

        bool changed;
        do
        {
            changed = false;
            foreach (var type in structs.Values.Where(x => !x.DeriveDefault))
            {
                if (type.Fields.All(x => HasDefault(x.Type)))
                    type.DeriveDefault = changed = true;
            }
        } while (changed);
    }
}
