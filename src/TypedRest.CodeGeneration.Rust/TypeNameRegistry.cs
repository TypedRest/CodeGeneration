using TypedRest.CodeGeneration.Generation;
using TypedRest.CodeGeneration.Rust.Model;

namespace TypedRest.CodeGeneration.Rust;

/// <summary>
/// Keeps track of the type names handed out during a generation run, so that no two types in a module have the same name.
/// </summary>
public class TypeNameRegistry
{
    private readonly NameRegistry<RsIdentifier> _names = new(
        getKey: identifier => $"{identifier.Module}::{identifier.Name}",
        withNumber: (identifier, number) => new RsIdentifier(identifier.Module, identifier.Name + number));

    /// <summary>
    /// Registers a name for a type, appending a number if it is already taken.
    /// </summary>
    public RsIdentifier Register(RsIdentifier candidate)
        => _names.Register(candidate);

    /// <summary>
    /// Registers the first of the <paramref name="candidates"/> that is still free.
    /// Falls back to appending a number to the last candidate if all of them are taken.
    /// </summary>
    public RsIdentifier Register(IEnumerable<RsIdentifier> candidates)
        => _names.Register(candidates);
}
