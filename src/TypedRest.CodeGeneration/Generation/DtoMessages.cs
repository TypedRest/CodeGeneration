namespace TypedRest.CodeGeneration.Generation;

/// <summary>
/// The <see cref="GenerationMessage"/>s every target language can report while generating DTOs.
/// </summary>
public static class DtoMessages
{
    /// <summary>
    /// The variants of a <c>oneOf</c>/<c>anyOf</c> declare the same property with different types, so the merged type
    /// cannot give it either one.
    /// </summary>
    /// <param name="type">The name of the generated type.</param>
    /// <param name="property">The key of the property.</param>
    public static GenerationMessage UnionPropertyConflict(string type, string property)
        => new(GenerationSeverity.Warning, "TRCG100",
            $"The oneOf/anyOf variants merged into '{type}' declare property '{property}' with different types. Generating it as an untyped value.");

    /// <summary>
    /// A oneOf/anyOf includes one or more alternatives that cannot contribute properties to the generated object type.
    /// </summary>
    /// <param name="type">The name of the generated type.</param>
    public static GenerationMessage UnsupportedUnionVariants(string type)
        => new(GenerationSeverity.Warning, "TRCG106",
            $"The oneOf/anyOf variants merged into '{type}' include non-object alternatives that cannot be represented by the generated object type.");
}
