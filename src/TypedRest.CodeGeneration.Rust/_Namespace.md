---
uid: TypedRest.CodeGeneration.Rust
summary: Generates Rust source code for [TypedRest for Rust](https://github.com/TypedRest/TypedRest-Rust) clients from [OpenAPI/Swagger](https://swagger.io/resources/open-api/) documents.
---
> [!NOTE]
> NuGet package: [TypedRest.CodeGeneration.Rust](https://www.nuget.org/packages/TypedRest.CodeGeneration.Rust/)

## Usage

```csharp
var reader = new OpenApiStreamReader(new OpenApiReaderSettings().AddTypedRest());
var doc = reader.Read(File.OpenRead("myapi.yml"), out _);

foreach (var file in doc.GenerateTypedRestRust(new RustGenerationOptions("MyService")
{
    GenerateDtos = true
}))
    file.WriteToDirectory("src/my_service/");
```

<xref:TypedRest.CodeGeneration.Rust.OpenApiDocumentExtensions.GenerateTypedRestRust*> uses the endpoints described by the document's `x-typedrest` extension, or infers them from the paths if there is no such extension.

## Differences from the C# generator

TypedRest for Rust has no traits for specific kinds of endpoints, so <xref:TypedRest.CodeGeneration.Generation.ClientGenerationOptions.GenerateInterfaces> has no effect.

Rust has no inheritance. Generated endpoints wrap a TypedRest endpoint and dereference to it instead, and `allOf` schemas are flattened.

## Extension points

<xref:TypedRest.CodeGeneration.Rust.OpenApiDocumentExtensions.GenerateTypedRestRust*> takes an optional <xref:TypedRest.CodeGeneration.Patterns.PatternRegistry> controlling what is inferred, and an optional <xref:TypedRest.CodeGeneration.Rust.Endpoints.BuilderRegistry> controlling what is emitted:

```csharp
var files = doc.GenerateTypedRestRust(options, log, patterns, builders);
```

Implement <xref:TypedRest.CodeGeneration.Rust.Endpoints.IBuilder%601> to change the code emitted for an endpoint kind. A <xref:TypedRest.CodeGeneration.Rust.Endpoints.BuilderRegistry> holds at most one builder per kind, so replacing a built-in one means composing the registry yourself rather than adding to <xref:TypedRest.CodeGeneration.Rust.Endpoints.BuilderRegistry.Default?displayProperty=nameWithType>.

## API
