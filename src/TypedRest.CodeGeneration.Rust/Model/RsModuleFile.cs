using System.Text;
using TypedRest.CodeGeneration.Generation;

namespace TypedRest.CodeGeneration.Rust.Model;

/// <summary>
/// A generated <c>mod.rs</c> file that declares the modules in its directory and re-exports the types in them.
/// </summary>
/// <param name="module">The module the file is for.</param>
public sealed class RsModuleFile(RsModule module) : IGeneratedFile
{
    /// <summary>
    /// The name of the file.
    /// </summary>
    public const string FileName = "mod.rs";

    /// <inheritdoc/>
    public string Path { get; } = module.Segments.Count == 0 ? FileName : $"{module.Directory}/{FileName}";

    /// <inheritdoc/>
    public Encoding Encoding { get; } = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

    /// <summary>
    /// The names of nested modules that hold more than a single type.
    /// </summary>
    public SortedSet<string> Modules { get; } = new(StringComparer.Ordinal);

    /// <summary>
    /// The names of the types to re-export, by the name of the file declaring them (without the file extension).
    /// </summary>
    public SortedDictionary<string, string> Types { get; } = new(StringComparer.Ordinal);

    /// <inheritdoc/>
    public void WriteTo(TextWriter textWriter)
    {
        var writer = new RsWriter(textWriter, new RsScope(module, []));
        writer.WriteLine(RsFile.Header);
        if (module.Segments.Count == 0)
        {
            // Lint levels also apply to all nested modules
            writer.WriteLine("#![allow(clippy::all, dead_code, deprecated, nonstandard_style, rustdoc::all, unused_imports)]");
        }

        if (Modules.Count != 0)
        {
            writer.WriteLine();
            foreach (string name in Modules)
                writer.WriteLine($"pub mod {RsSyntax.Identifier(name)};");
        }

        if (Types.Count != 0)
        {
            writer.WriteLine();
            foreach (string name in Types.Keys)
                writer.WriteLine($"mod {RsSyntax.Identifier(name)};");

            writer.WriteLine();
            foreach (var pair in Types) // self:: prevents ambiguity with crates of the same name
                writer.WriteLine($"pub use self::{RsSyntax.Identifier(pair.Key)}::{pair.Value};");
        }
    }
}
