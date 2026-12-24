$ErrorActionPreference = "Stop"
pushd $PSScriptRoot

$zeroInstall = "$PSScriptRoot\..\0install.ps1"

function Run-DotNet {
    & $zeroInstall run --batch --version 11.0..!11.1 https://apps.0install.net/dotnet/sdk.xml @args
    if ($LASTEXITCODE -ne 0) {throw "Exit Code: $LASTEXITCODE"}
}

# Use local command if available, otherwise get it via 0install
function Run-Tool([string]$Command, [string[]]$ZeroInstallArgs) {
    # Tools may write warnings to stderr; failures are detected via the exit code below
    $ErrorActionPreference = "Continue"
    if (Get-Command $Command -ErrorAction SilentlyContinue) {
        & $Command @args
    } else {
        & $zeroInstall run --batch @ZeroInstallArgs @args
    }
    if ($LASTEXITCODE -ne 0) {throw "Exit Code: $LASTEXITCODE"}
}

function Run-Gradle {
    Run-Tool gradle https://apps.0install.net/java/gradle.xml @args
}

function Run-Node {
    Run-Tool node @("https://apps.0install.net/javascript/node.xml") @args
}

function Run-Npm {
    Run-Tool npm @("--command=npm", "https://apps.0install.net/javascript/node.xml") @args
}

function Run-Cargo {
    # Cargo writes progress to stderr; failures are detected via the exit code below
    $ErrorActionPreference = "Continue"
    if (!(Get-Command cargo -ErrorAction SilentlyContinue)) {
        if ($env:CI) {throw "Rust is not installed."}
        Write-Warning "Skipping compilation of the Rust smoke test, because Rust is not installed. Get it from https://rustup.rs/"
        return
    }
    cargo @args
    if ($LASTEXITCODE -ne 0) {throw "Exit Code: $LASTEXITCODE"}
}

function Generate {
    Run-DotNet ..\artifacts\Release\net10.0\TypedRest.CodeGeneration.Cli.dll generate --generate-dtos @args
}

function Jvm([string]$Sample, [string]$Service, [string]$NamespacePrefix) {
    foreach ($lang in "java", "kotlin") {
        Generate -l $lang -f UnitTests\sample-$Sample.yml -o SmokeTest.Jvm\generated\$lang -s $Service -n net.typedrest.smoketest.$NamespacePrefix$lang @args
    }
}

# Uses the npm package (launcher and trimmed executable) instead of the .NET assembly
function TypeScript([string]$Sample, [string]$Service, [string]$OutputDir) {
    Run-Node ..\artifacts\npm-test\node_modules\@typedrest\code-generation\bin\typedrest-codegen.js generate --generate-dtos -l typescript -f UnitTests\sample-$Sample.yml -o SmokeTest.TypeScript\generated\$OutputDir -s $Service
}

function Rust([string]$Sample, [string]$Service, [string]$OutputDir) {
    Generate -l rust -f UnitTests\sample-$Sample.yml -o SmokeTest.Rust\generated\$OutputDir -s $Service
}

echo "Run unit tests"
Run-DotNet test --no-build --configuration Release

echo "Run JVM smoke test"
if (Test-Path SmokeTest.Jvm\generated) {Remove-Item SmokeTest.Jvm\generated -Recurse -Force}
Jvm v3      Sample        ""
Jvm v3      Sample        interfaces.         --generate-interfaces
Jvm nested  NestedSample  nested.
Jvm nested  NestedSample  interfaces.nested.  --generate-interfaces
Jvm untyped UntypedSample untyped.
Jvm generic GenericSample generic.
Jvm generic GenericSample interfaces.generic. --generate-interfaces
Jvm inline  InlineSample  inline.
Generate -l java   -f UnitTests\sample-generic.yml -o SmokeTest.Jvm\generated\java   -s GenericSample -n net.typedrest.smoketest.generic.java.moshi      --serializer moshi
Generate -l kotlin -f UnitTests\sample-untyped.yml -o SmokeTest.Jvm\generated\kotlin -s UntypedSample -n net.typedrest.smoketest.untyped.kotlin.jackson --serializer jackson
pushd SmokeTest.Jvm
Run-Gradle --quiet --no-daemon compileKotlin compileJava
popd

echo "Unpack npm packages"
if (Test-Path ..\artifacts\npm-test) {Remove-Item ..\artifacts\npm-test -Recurse -Force}
foreach ($tarball in Get-ChildItem ..\artifacts\npm\*.tgz) {
    New-Item -ItemType Directory ..\artifacts\npm-test\unpack | Out-Null
    tar -xzf $tarball.FullName -C ..\artifacts\npm-test\unpack
    if ($LASTEXITCODE -ne 0) {throw "Exit Code: $LASTEXITCODE"}
    $name = (Get-Content ..\artifacts\npm-test\unpack\package\package.json -Raw | ConvertFrom-Json).name
    New-Item -ItemType Directory -Force (Split-Path "..\artifacts\npm-test\node_modules\$name") | Out-Null
    Move-Item ..\artifacts\npm-test\unpack\package "..\artifacts\npm-test\node_modules\$name"
    Remove-Item ..\artifacts\npm-test\unpack
}

echo "Run TypeScript smoke test"
if (Test-Path SmokeTest.TypeScript\generated) {Remove-Item SmokeTest.TypeScript\generated -Recurse -Force}
TypeScript v3       Sample         sample
TypeScript nested   NestedSample   nested-sample
TypeScript untyped  UntypedSample  untyped-sample
TypeScript inline   InlineSample   inline-sample
TypeScript reactive ReactiveSample reactive-sample
pushd SmokeTest.TypeScript
Run-Npm ci
Run-Npm run check
popd

echo "Run Rust smoke test"
if (Test-Path SmokeTest.Rust\generated) {Remove-Item SmokeTest.Rust\generated -Recurse -Force}
Rust v3       Sample         sample
Rust nested   NestedSample   nested_sample
Rust untyped  UntypedSample  untyped_sample
Rust generic  GenericSample  generic_sample
Rust inline   InlineSample   inline_sample
Rust reactive ReactiveSample reactive_sample
# Uses the DTOs of the first sample instead of generating them
Run-DotNet ..\artifacts\Release\net10.0\TypedRest.CodeGeneration.Cli.dll generate -l rust -f UnitTests\sample-v3.yml -o SmokeTest.Rust\generated\own_dtos_sample -s OwnDtosSample --dto-namespace crate::sample::dtos
pushd SmokeTest.Rust
Run-Cargo test --quiet
popd

popd
