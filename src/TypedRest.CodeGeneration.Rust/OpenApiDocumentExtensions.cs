using TypedRest.CodeGeneration.Endpoints;
using TypedRest.CodeGeneration.Generation;
using TypedRest.CodeGeneration.Patterns;
using TypedRest.CodeGeneration.Rust.Dtos;
using TypedRest.CodeGeneration.Rust.Endpoints;
using TypedRest.CodeGeneration.Rust.Model;

namespace TypedRest.CodeGeneration.Rust;

/// <summary>
/// Generates Rust TypedRest clients for OpenAPI/Swagger documents.
/// </summary>
public static class OpenApiDocumentExtensions
{
    /// <param name="doc">The document describing the service.</param>
    extension(OpenApiDocument doc)
    {
        /// <summary>
        /// Generates the source files of a Rust TypedRest client for <paramref name="doc"/>.
        /// </summary>
        /// <param name="options">Options controlling the generation.</param>
        /// <param name="log">Collects messages about aspects of the document that Rust cannot express.</param>
        /// <param name="patterns">Controls what is inferred when the document has no <c>x-typedrest</c> extension.</param>
        /// <param name="builders">Controls what code is emitted for each kind of endpoint.</param>
        public IEnumerable<IGeneratedFile> GenerateTypedRestRust(RustGenerationOptions options, IGenerationLog? log = null, PatternRegistry? patterns = null, BuilderRegistry? builders = null)
        {
            var naming = options.NamingStrategy();

            // Endpoints and DTOs may share a module, so they have to agree on the names they hand out
            var typeNames = new TypeNameRegistry();

            var entryEndpoint = doc.GetTypedRest() ?? doc.MatchTypedRestPatterns(patterns);
            if (options.GenerateDtos) doc.NameInlineSchemas(entryEndpoint);

            var generator = new EndpointGenerator(naming, builders ?? BuilderRegistry.Default, typeNames)
            {
                Log = log ?? NullGenerationLog.Instance,
                GenerateEntryConstructor = options.GenerateEntryConstructor,
                InferIds = options.GenerateDtos
            };
            var types = generator.Generate(entryEndpoint).ToList();
            if (options.GenerateDtos)
                types.AddRange(doc.GenerateRustDtos(naming, typeNames, log));

            return ToFiles(types);
        }

        /// <summary>
        /// Generates Rust types for the schemas in <paramref name="doc"/>.
        /// </summary>
        public IEnumerable<IRsType> GenerateRustDtos(INamingStrategy naming, TypeNameRegistry? typeNames = null, IGenerationLog? log = null)
            => new DtoGenerator(naming, typeNames) {Log = log ?? NullGenerationLog.Instance}.Generate(doc.Components?.Schemas ?? new Dictionary<string, IOpenApiSchema>());
    }

    /// <summary>
    /// Places each type in a file of its own, followed by the <c>mod.rs</c> files declaring them.
    /// </summary>
    public static IEnumerable<IGeneratedFile> ToFiles(IEnumerable<IRsType> types)
    {
        var typeList = types.ToList();

        var modules = new Dictionary<RsModule, RsModuleFile>();
        AddModule(RsModule.Generated(""));

        // Add all modules first, so that files do not get the same name as a directory
        foreach (var type in typeList)
            AddModule(ModuleOf(type));
        foreach (var module in typeList.SelectMany(x => x.GetReferences()).SelectMany(x => x.GetReferences()).Select(x => x.Module))
        {
            if (module is {IsGenerated: true}) DeclareMissingModule(module);
        }

        foreach (var type in typeList)
        {
            var moduleFile = modules[ModuleOf(type)];

            string baseName = RsSyntax.ModuleName(type.Identifier.Name), name = baseName;
            for (int i = 2; moduleFile.Modules.Contains(name) || moduleFile.Types.ContainsKey(name); i++)
                name = $"{baseName}_{i}";
            moduleFile.Types.Add(name, type.Identifier.Name);

            string directory = ModuleOf(type).Directory;
            yield return new RsFile((directory.Length == 0 ? "" : directory + "/") + name + ".rs", type);
        }

        foreach (var moduleFile in modules.Values)
            yield return moduleFile;

        static RsModule ModuleOf(IRsType type)
            => type.Identifier.Module ?? throw new InvalidOperationException($"Generated type '{type.Identifier.Name}' has no module.");

        void AddModule(RsModule module)
        {
            if (modules.ContainsKey(module)) return;
            modules.Add(module, new RsModuleFile(module));

            if (module.Segments.Count == 0) return;
            var parent = module.Parent;
            AddModule(parent);
            modules[parent].Modules.Add(module.Segments[module.Segments.Count - 1]);
        }

        // Without generated DTOs, the user has to provide the module holding them. It still needs to be declared.
        void DeclareMissingModule(RsModule module)
        {
            while (module.Segments.Count != 0 && !modules.ContainsKey(module))
            {
                var parent = module.Parent;
                if (modules.TryGetValue(parent, out var parentFile))
                    parentFile.Modules.Add(module.Segments[module.Segments.Count - 1]);
                module = parent;
            }
        }
    }
}
