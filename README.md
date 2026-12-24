# ![TypedRest](https://raw.githubusercontent.com/TypedRest/TypedRest-DotNet/master/logo.svg) Code Generation

[![Build](https://github.com/TypedRest/CodeGeneration/actions/workflows/build.yml/badge.svg)](https://github.com/TypedRest/CodeGeneration/actions/workflows/build.yml)
[![API documentation](https://img.shields.io/badge/api-docs-orange.svg)](https://code-generation.typedrest.net/)  
Tool that automatically infers [TypedRest Endpoints](https://typedrest.net/endpoints/) from patterns in [OpenAPI/Swagger](https://swagger.io/resources/open-api/) documents and generates source code for TypedRest clients. It can generate C#, TypeScript, Kotlin, Java and Rust clients. It reads Swagger 2.0 and OpenAPI 3.0, 3.1 and 3.2 documents in JSON or YAML.

Write a client to disk with the [command-line tool](src/TypedRest.CodeGeneration.Cli/README.md), using [Node.js](https://nodejs.org/) (`npx @typedrest/code-generation`) or the [.NET SDK](https://dotnet.microsoft.com/download) (`dnx typedrest-codegen`).

    npx @typedrest/code-generation generate -l typescript -f myapi.yml -o src/myclient/ -s MyService --generate-dtos
    dnx typedrest-codegen generate -l kotlin -f myapi.yml -o src/main/kotlin/ -s MyService -n com.mycompany.myservice --generate-dtos

Or generate a C# client during compilation instead, with nothing written to disk:

    dotnet add package TypedRest.SourceGenerator

```xml
<ItemGroup>
  <TypedRestOpenApi Include="myapi.yml" ServiceName="MyService" Namespace="MyCompany.MyService" />
</ItemGroup>
```

Read the **[Code generation documentation](https://typedrest.net/code-generation/)** for how the inference works, how to configure the tools and what to do when the inferred client is not what you want.

## NuGet packages

[![TypedRest.CodeGeneration](https://img.shields.io/nuget/v/TypedRest.CodeGeneration.svg?label=TypedRest.CodeGeneration)](https://www.nuget.org/packages/TypedRest.CodeGeneration/)  
Parses OpenAPI/Swagger documents and infers TypedRest Endpoints from patterns.

[![TypedRest.CodeGeneration.CSharp](https://img.shields.io/nuget/v/TypedRest.CodeGeneration.CSharp.svg?label=TypedRest.CodeGeneration.CSharp)](https://www.nuget.org/packages/TypedRest.CodeGeneration.CSharp/)  
Generates C# source code for TypedRest .NET clients from OpenAPI/Swagger documents.

[![TypedRest.CodeGeneration.TypeScript](https://img.shields.io/nuget/v/TypedRest.CodeGeneration.TypeScript.svg?label=TypedRest.CodeGeneration.TypeScript)](https://www.nuget.org/packages/TypedRest.CodeGeneration.TypeScript/)  
Generates TypeScript source code for TypedRest clients from OpenAPI/Swagger documents.

[![TypedRest.CodeGeneration.Jvm](https://img.shields.io/nuget/v/TypedRest.CodeGeneration.Jvm.svg?label=TypedRest.CodeGeneration.Jvm)](https://www.nuget.org/packages/TypedRest.CodeGeneration.Jvm/)  
Shared logic for generating source code for JVM-based languages.

[![TypedRest.CodeGeneration.Java](https://img.shields.io/nuget/v/TypedRest.CodeGeneration.Java.svg?label=TypedRest.CodeGeneration.Java)](https://www.nuget.org/packages/TypedRest.CodeGeneration.Java/)  
Generates Java source code for TypedRest clients from OpenAPI/Swagger documents. [TypedRest for the JVM](https://github.com/TypedRest/TypedRest-Java) is written in Kotlin, so prefer the Kotlin generator unless your own source is Java.

[![TypedRest.CodeGeneration.Kotlin](https://img.shields.io/nuget/v/TypedRest.CodeGeneration.Kotlin.svg?label=TypedRest.CodeGeneration.Kotlin)](https://www.nuget.org/packages/TypedRest.CodeGeneration.Kotlin/)  
Generates Kotlin source code for TypedRest clients from OpenAPI/Swagger documents.

[![TypedRest.CodeGeneration.Rust](https://img.shields.io/nuget/v/TypedRest.CodeGeneration.Rust.svg?label=TypedRest.CodeGeneration.Rust)](https://www.nuget.org/packages/TypedRest.CodeGeneration.Rust/)  
Generates Rust source code for TypedRest clients from OpenAPI/Swagger documents.

You can also [build your own generator](https://typedrest.net/code-generation/custom-code/) for more complex APIs. For the relevant types and methods take a look at the **[API documentation](https://code-generation.typedrest.net/)**.

[![TypedRest.SourceGenerator](https://img.shields.io/nuget/v/TypedRest.SourceGenerator.svg?label=TypedRest.SourceGenerator)](https://www.nuget.org/packages/TypedRest.SourceGenerator/)  
Roslyn source generator that builds C# clients during compilation.

[![typedrest-codegen](https://img.shields.io/nuget/v/typedrest-codegen.svg?label=typedrest-codegen)](https://www.nuget.org/packages/typedrest-codegen/)  
Command-line tool that writes the generated code to disk.

## npm package

[![@typedrest/code-generation](https://img.shields.io/npm/v/@typedrest/code-generation.svg?label=@typedrest/code-generation)](https://www.npmjs.com/package/@typedrest/code-generation)  
The same command-line tool as a self-contained executable, for use with `npx` or as a dev dependency. Does not require .NET to be installed.

## Building

The source code is in [`src/`](src/), config for building the API documentation is in [`doc/`](doc/) and generated build artifacts are placed in `artifacts/`. The source code does not contain version numbers. Instead the version is determined during CI using [GitVersion](https://gitversion.net/).

To build run `.\build.ps1` or `./build.sh` (.NET SDK, Node.js and other tools are automatically downloaded if missing using [0install](https://0install.net/)). The generated Rust code is only compiled if you have a [Rust toolchain](https://rustup.rs/) installed.

## Contributing

We welcome contributions to this project such as bug reports, recommendations and pull requests.

This repository contains an [EditorConfig](http://editorconfig.org/) file. Please make sure to use an editor that supports it to ensure consistent code style, file encoding, etc.. For full tooling support for all style and naming conventions consider using JetBrains' [ReSharper](https://www.jetbrains.com/resharper/) or [Rider](https://www.jetbrains.com/rider/) products.
