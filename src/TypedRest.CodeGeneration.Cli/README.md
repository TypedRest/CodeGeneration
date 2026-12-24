# ![TypedRest](https://raw.githubusercontent.com/TypedRest/TypedRest-DotNet/master/logo.svg) Code Generation CLI

Command-line tool that automatically infers [TypedRest Endpoints](https://typedrest.net/endpoints/) from patterns in [OpenAPI/Swagger](https://swagger.io/resources/open-api/) documents and generates source code for TypedRest clients.

There are several ways to get it:

- With the [.NET SDK](https://dotnet.microsoft.com/download) installed, as a .NET tool:

      dnx typedrest-codegen generate -f myapi.yml -o myclient/ -s MyService --generate-interfaces --generate-dtos

  or install it as a global .NET tool:

      dotnet tool install -g typedrest-codegen

  To pin the version in a repository and be able to run it as `dotnet typedrest-codegen` (after `dotnet tool restore` on a fresh checkout):

      dotnet new tool-manifest
      dotnet tool install typedrest-codegen

- With [Node.js](https://nodejs.org/) 18 or later installed, from the [`@typedrest/code-generation`](https://www.npmjs.com/package/@typedrest/code-generation) npm package. It does not need .NET. Run it directly with `npx`:

      npx @typedrest/code-generation generate -l typescript -f myapi.yml -o src/myclient/ -s MyService --generate-dtos

  or add it as a dev dependency, which pins the version and puts `typedrest-codegen` on the path of your npm scripts:

      npm install --save-dev @typedrest/code-generation

- As a self-contained executable for Windows, Linux or macOS from the [GitHub releases](https://github.com/TypedRest/CodeGeneration/releases). It needs no runtime at all.

The examples below call the tool `typedrest-codegen`. Depending on how you got it, that is `dnx typedrest-codegen`, `dotnet typedrest-codegen` or `npx @typedrest/code-generation`.

If you build your client with the .NET SDK, consider the [source generator](https://www.nuget.org/packages/TypedRest.SourceGenerator/) instead. It runs the same generator during compilation, without writing files to your source tree.

For a walkthrough, including which installation method to choose, see the **[usage guide](https://typedrest.net/code-generation/cli/)**.

## `generate`

Generates a TypedRest client.

    typedrest-codegen generate -f myapi.yml -o myclient/ -s MyService --generate-interfaces --generate-dtos

| Option                            | Description                                                                                                                            | Default          |
| --------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------- | ---------------- |
| `-f`, `--file` (required)         | The path to the Swagger or OpenAPI spec file. Use `-` to read from standard input.                                                     |                  |
| `-o`, `--output` (required)       | The directory to write the generated source code to.                                                                                   |                  |
| `-s`, `--service-name` (required) | The service name to use for the entry endpoint.                                                                                        |                  |
| `-l`, `--language`                | The language to generate: `csharp`, `typescript`, `kotlin`, `java` or `rust`.                                                          | `csharp`         |
| `-n`, `--namespace`               | The namespace (C#), package (Kotlin/Java) or directory (TypeScript/Rust) for the endpoints.                                            | the service name |
| `--dto-namespace`                 | The same for the DTOs.                                                                                                                 | see below        |
| `--generate-interfaces`           | Also generate interfaces for the endpoints. **Not for TypeScript and Rust.**                                                           | off              |
| `--generate-dtos`                 | Also generate DTOs for the schemas in the document.                                                                                    | off              |
| `--generate-entry-constructor`    | Give the entry endpoint a constructor taking the base URI. Pass `false` to write your own. **Not for TypeScript.**                     | on               |
| `--lang-version`                  | The minimum C# version the generated code must compile with, using the same values as the MSBuild `LangVersion` property. **C# only.** | `latest`         |
| `--serializer`                    | The JSON serializer the generated DTOs are annotated for. See below.                                                                   | per language     |

### C#

The generated code derives from the [`TypedRest`](https://www.nuget.org/packages/TypedRest/) package, so run `dotnet add package TypedRest` in the consuming project.

Unlike the [source generator](https://www.nuget.org/packages/TypedRest.SourceGenerator/), interfaces and DTOs are opt-in here. Generated endpoints reference the DTO types by name, so without `--generate-dtos` you have to provide those types yourself.

Use `--generate-entry-constructor false` when the entry endpoint needs a custom error handler or default headers. The class and its base type are still generated, but the constructor is left for you to write in a partial class.

`--serializer` picks which attributes carry the wire names on the generated DTOs, and which type represents schemas without usable type information (e.g. `type: object` with no properties):

| Value              | Property attribute   | Enum value attribute         | Untyped object | Runtime package                                                                        |
| ------------------ | -------------------- | ---------------------------- | -------------- | -------------------------------------------------------------------------------------- |
| `newtonsoft`       | `[JsonProperty]`     | `[EnumMember]`               | `JObject`      | [`TypedRest`](https://www.nuget.org/packages/TypedRest/)                               |
| `system-text-json` | `[JsonPropertyName]` | `[JsonStringEnumMemberName]` | `JsonObject`   | [`TypedRest.SystemTextJson`](https://www.nuget.org/packages/TypedRest.SystemTextJson/) |

    typedrest-codegen generate -f myapi.yml -o myclient/ -s MyService --generate-dtos --serializer system-text-json

The generated entry constructor configures the matching serializer at runtime (e.g. `base(uri, serializer: new SystemTextJsonSerializer())`). If you write your own constructor with `--generate-entry-constructor false`, pass the same serializer yourself.

### Java

    typedrest-codegen generate -l java -f myapi.yml -o src/main/java/ -s MyService -n com.mycompany.myservice --generate-dtos

Prefer the Kotlin generator if you can: TypedRest for the JVM is written in Kotlin, so that is the lower-friction direction. Use this one when your own source is Java.

The layout matches the Kotlin generator's. Endpoints expose their children as JavaBean getters over `private final` fields, e.g. `client.getContacts().get("1337")`. DTOs become JavaBeans with private fields, public getters and setters, a no-argument constructor and a full one.

`--generate-interfaces` also gives each generated endpoint an interface: the interface takes the plain name and the class beside it gets the `Impl` suffix. Without it there is no interface and the class keeps the plain name.

Properties the document does not require are annotated with JSpecify's `@Nullable`, so that Kotlin consumers get real null safety instead of platform types. Add `org.jspecify:jspecify` to the consuming project, or drop the annotations by generating Kotlin instead.

`--serializer` picks `jackson` (default) or `moshi`. `kotlinx` is rejected here: kotlinx.serialization generates its serializers with a Kotlin compiler plugin and cannot handle a class written in Java.

### Kotlin

    typedrest-codegen generate -l kotlin -f myapi.yml -o src/main/kotlin/ -s MyService -n com.mycompany.myservice --generate-dtos

The generated code derives from [TypedRest for the JVM](https://github.com/TypedRest/TypedRest-Java), so add `net.typedrest:typedrest` to the consuming project — plus `net.typedrest:typedrest-reactive` if the document describes any polling or streaming endpoints.

One file per type, in a directory matching its package, so `--output` is the source root (`src/main/kotlin/`) rather than the package directory. `--namespace` is the package for the endpoints and `--dto-namespace` the one for the DTOs, defaulting to a `dtos` subpackage of the endpoints.

Endpoints become `open class`es deriving from the TypedRest `Impl` classes and exposing their children as `val`s. DTOs become `data class`es, and schemas with an `enum` become `enum class`es. Optional properties are nullable and default to `null`; required ones get no default, so a missing value is a compile error.

`--generate-interfaces` also gives each generated endpoint an interface: the interface takes the plain name and the class beside it gets the `Impl` suffix. Without it there is no interface and the class keeps the plain name.

`--serializer` picks `kotlinx` (default), `jackson` or `moshi`. kotlinx.serialization is what `EntryEndpoint` itself defaults to, so a client generated for it passes no serializer at all; the others are passed explicitly.

Generating DTOs for `kotlinx` needs both the `kotlin("plugin.serialization")` Gradle plugin **and** an explicit `org.jetbrains.kotlinx:kotlinx-serialization-json` dependency: TypedRest depends on it only as `implementation`, so it does not reach your compile classpath, and the plugin adds the compiler plugin but no dependency.

### Rust

    typedrest-codegen generate -l rust -f myapi.yml -o src/my_service/ -s MyService --generate-dtos

The output directory is a module. Add it to your crate with `mod my_service;`, or `#[rustfmt::skip] mod my_service;` if you use `cargo fmt`.

The generated code uses the [`typedrest`](https://crates.io/crates/typedrest) crate and `serde` with its `derive` feature. Depending on the document it also needs:

- `chrono` with its `serde` feature for `date` and `date-time` properties,
- `uuid` with its `serde` feature for `uuid` properties,
- `serde_json` for schemas without usable type information (e.g. `type: object` with no properties),
- the `multipart` feature of `typedrest` for upload endpoints with a form field.

Each generated type gets its own file, plus a `mod.rs` in each directory that declares and re-exports them. Here `--namespace` and `--dto-namespace` are modules relative to `--output`, defaulting to the output directory itself and to `dtos`. Without `--generate-dtos`, `--dto-namespace` is the path of an existing module that provides the DTOs instead, e.g. `crate::model` or the name of a crate.

Endpoints become structs wrapping the TypedRest endpoint types and providing their children as methods, e.g. `client.contacts().get("1337")?.note()`. DTOs become structs with public fields, and schemas with an `enum` become enums. Optional properties are wrapped in an `Option`.

The entry endpoint also implements `From<EntryEndpoint>`, so you can configure it using `EntryEndpoint::builder()`. `--generate-entry-constructor false` therefore only leaves out its `new()` function, in case you want to write your own.

`--serializer` has no effect here, since the DTOs always use serde.

### TypeScript

    typedrest-codegen generate -l typescript -f myapi.yml -o src/myclient/ -s MyService --generate-dtos

The generated code imports from the [`typedrest`](https://www.npmjs.com/package/typedrest) package, so run `npm install typedrest` in the consuming project. Polling and streaming endpoints need version 0.5.0 or later.

Each generated type gets its own file, plus an `index.ts` re-exporting all of them. Here `--namespace` and `--dto-namespace` are directories relative to `--output` rather than namespaces, defaulting to the output directory itself and to `dtos`. Dotted values such as `MyCompany.MyService` become nested directories.

Endpoints become classes deriving from the TypedRest endpoint types and exposing their children as getters. DTOs become interfaces whose properties keep the exact name used on the wire, because TypedRest for TypeScript deserializes with `JSON.parse()` and a cast and so has no way to map a property to a differently named field. Schemas with an `enum` become literal union type aliases.

`--serializer` has no effect here, for the same reason: there is no serializer to choose and nothing to annotate.

## `pattern`

Runs only the inference step and writes the result back into the document as an `x-typedrest` extension, for inspecting or hand-editing what the tool infers.

    typedrest-codegen pattern -f myapi.yml -o myapi-annotated.yml

| Option                    | Description                                                                        | Default                         |
| ------------------------- | ---------------------------------------------------------------------------------- | ------------------------------- |
| `-f`, `--file` (required) | The path to the Swagger or OpenAPI spec file. Use `-` to read from standard input. |                                 |
| `-o`, `--output`          | The path of the spec file to write. Use `-` to write to standard output.           | overwrites the input file       |
| `--output-version`        | The output version: `OpenApi2_0` (Swagger) or `OpenApi3_0`.                        | the version of the input        |
| `--output-format`         | The output format: `Yaml` or `Json`.                                               | based on the output file ending |

When a document already contains an `x-typedrest` extension, `generate` uses it as-is instead of re-running the inference.

## Links

- [Code generation documentation](https://typedrest.net/code-generation/)
