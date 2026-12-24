# ![TypedRest](https://raw.githubusercontent.com/TypedRest/TypedRest-DotNet/master/logo.svg) Code Generation for Rust

Generates Rust source code for [TypedRest for Rust](https://github.com/TypedRest/TypedRest-Rust) clients from [OpenAPI/Swagger](https://swagger.io/resources/open-api/) documents.

    dotnet add package TypedRest.CodeGeneration.Rust

Use this to build your own code generator. If you just want to generate a client for your API, use the [command-line tool](https://www.nuget.org/packages/typedrest-codegen/) instead; it is built on this library.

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

`GenerateTypedRestRust()` uses the endpoints described by the document's `x-typedrest` extension, or infers them from the paths using [TypedRest.CodeGeneration](https://www.nuget.org/packages/TypedRest.CodeGeneration/) if there is no such extension.

The output directory is a module. Add it to a crate with a single line:

```rust
mod my_service;
```

The generated code needs these crates:

```shell
cargo add typedrest
cargo add serde --features derive

# Only if the document has date or date-time properties
cargo add chrono --features serde

# Only if the document has uuid properties
cargo add uuid --features serde

# Only if the document has schemas without usable type information
cargo add serde_json
```

Polling and streaming endpoints need the `reactive` feature of `typedrest`, which is enabled by default. Upload endpoints with a form field need its `multipart` feature.

## Output

One file per generated type, plus a `mod.rs` in each directory that declares and re-exports the types in it. `Namespace` and `DtoNamespace` are modules relative to the output directory, defaulting to the output directory itself and `dtos` respectively.

Endpoints become structs that wrap a TypedRest endpoint type and dereference to it, providing their children as methods:

```rust
pub struct ContactElementEndpoint(ElementEndpoint<Contact>);

impl ContactElementEndpoint {
    pub fn note(&self) -> ElementEndpoint<Note> {
        ElementEndpoint::new(self, "./note")
    }
}
```

If a child has the same name as a method of the wrapped type, e.g. `delete`, it takes precedence. Use `(*endpoint).delete()` to call the original one.

The entry endpoint gets a `new()` function taking the base URI. It also implements `From<EntryEndpoint>`, so you can use `EntryEndpoint::builder()` to configure authentication, the HTTP client, etc.:

```rust
let client: MyServiceClient = EntryEndpoint::builder("https://example.com/").basic_auth("user", "password").build()?.into();
```

DTOs become structs with public fields, and schemas with an `enum` become enums:

- A property the document does not mark as required becomes an `Option`, which is left out when it is `None`.
- Structs derive `Default` unless they (indirectly) have a required enum, so you can use `..Default::default()` for fields you are not interested in.
- `date-time`, `date` and `uuid` strings become `chrono::DateTime<FixedOffset>`, `chrono::NaiveDate` and `uuid::Uuid`.
- Integers are `i64` unless the document says `int32`.
- Schemas without usable type information (e.g. `type: object` with no properties) become `serde_json::Value`.
- Enums only accept the values listed in the document.
- `allOf` entries are flattened into the struct, and the variants of a `oneOf`/`anyOf` are merged into one.

If the entity of a collection has a string, integer or UUID property called `id`, the generated code uses it to determine the ID of new elements when the server does not send a `Location` header.

## Using your own DTOs

Without `GenerateDtos`, `DtoNamespace` is the path of an existing module that provides the DTOs, e.g. `crate::model` or the name of a crate.

The generated code then makes no assumptions about their fields. Call `with_id()` on a collection yourself if needed:

```rust
client.contacts().with_id(|x| x.id.clone()).create(&contact).await?;
```

## Formatting

The generated code mostly follows the default style of `rustfmt`, but does not wrap long lines. If you use `cargo fmt`, exclude the generated module:

```rust
#[rustfmt::skip]
mod my_service;
```

## Extension points

`GenerateTypedRestRust()` takes an optional `PatternRegistry` controlling what is inferred, and an optional `BuilderRegistry` controlling what is emitted:

```csharp
var files = doc.GenerateTypedRestRust(options, log, patterns, builders);
```

Implement `IBuilder<TEndpoint>` to change the code emitted for an endpoint kind. A `BuilderRegistry` holds at most one builder per kind, so replacing a built-in one means composing the registry yourself rather than adding to `BuilderRegistry.Default`.

## Related packages

- [TypedRest.CodeGeneration](https://www.nuget.org/packages/TypedRest.CodeGeneration/) is the basis of this library. It parses OpenAPI/Swagger documents and infers TypedRest Endpoints from patterns.
- [TypedRest.CodeGeneration.CSharp](https://www.nuget.org/packages/TypedRest.CodeGeneration.CSharp/) does the same for C#.
- [typedrest-codegen](https://www.nuget.org/packages/typedrest-codegen/) is a command-line tool that builds on this library and writes the generated code to disk.

## Links

- [Code generation documentation](https://typedrest.net/code-generation/)
- [API documentation](https://code-generation.typedrest.net/)
