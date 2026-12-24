#!/bin/sh
set -e
cd `dirname $0`

zeroinstall="`cd .. && pwd`/0install.sh"

# tool <command> <0install args...>: use local command if available, otherwise get it via 0install
tool() {
    if command -v "$1" > /dev/null 2> /dev/null; then
        echo "$1"
    else
        shift
        echo "$zeroinstall run $*"
    fi
}
dotnet=`tool dotnet --version 11.0..!11.1 https://apps.0install.net/dotnet/sdk.xml`
gradle=`tool gradle https://apps.0install.net/java/gradle.xml`
node=`tool node https://apps.0install.net/javascript/node.xml`
npm=`tool npm --command=npm https://apps.0install.net/javascript/node.xml`

generate() {
    $dotnet ../artifacts/Release/net10.0/TypedRest.CodeGeneration.Cli.dll generate --generate-dtos "$@"
}

# jvm <sample> <service> <namespace prefix> [extra args...]
jvm() {
    sample=$1 service=$2 ns=$3
    shift 3
    for lang in java kotlin; do
        generate -l $lang -f UnitTests/sample-$sample.yml -o SmokeTest.Jvm/generated/$lang -s $service -n net.typedrest.smoketest.$ns$lang "$@"
    done
}

# ts <sample> <service> <output dir>
# Uses the npm package (launcher and trimmed executable) instead of the .NET assembly
ts() {
    $node ../artifacts/npm-test/node_modules/@typedrest/code-generation/bin/typedrest-codegen.js generate --generate-dtos -l typescript -f UnitTests/sample-$1.yml -o SmokeTest.TypeScript/generated/$3 -s $2
}

# rust <sample> <service> <output dir>
rust() {
    generate -l rust -f UnitTests/sample-$1.yml -o SmokeTest.Rust/generated/$3 -s $2
}

echo "Run unit tests"
$dotnet test --no-build --configuration Release

echo "Run JVM smoke test"
rm -rf SmokeTest.Jvm/generated
jvm v3      Sample        ""
jvm v3      Sample        interfaces.         --generate-interfaces
jvm nested  NestedSample  nested.
jvm nested  NestedSample  interfaces.nested.  --generate-interfaces
jvm untyped UntypedSample untyped.
jvm generic GenericSample generic.
jvm generic GenericSample interfaces.generic. --generate-interfaces
jvm inline  InlineSample  inline.
generate -l java   -f UnitTests/sample-generic.yml -o SmokeTest.Jvm/generated/java   -s GenericSample -n net.typedrest.smoketest.generic.java.moshi      --serializer moshi
generate -l kotlin -f UnitTests/sample-untyped.yml -o SmokeTest.Jvm/generated/kotlin -s UntypedSample -n net.typedrest.smoketest.untyped.kotlin.jackson --serializer jackson
(
    cd SmokeTest.Jvm
    $gradle --quiet --no-daemon compileKotlin compileJava
)

echo "Unpack npm packages"
rm -rf ../artifacts/npm-test
for tarball in ../artifacts/npm/*.tgz; do
    mkdir -p ../artifacts/npm-test/unpack
    tar -xzf $tarball -C ../artifacts/npm-test/unpack
    name=`$node -p "require('./../artifacts/npm-test/unpack/package/package.json').name"`
    mkdir -p `dirname ../artifacts/npm-test/node_modules/$name`
    mv ../artifacts/npm-test/unpack/package ../artifacts/npm-test/node_modules/$name
    rmdir ../artifacts/npm-test/unpack
done

echo "Run TypeScript smoke test"
rm -rf SmokeTest.TypeScript/generated
ts v3       Sample         sample
ts nested   NestedSample   nested-sample
ts untyped  UntypedSample  untyped-sample
ts inline   InlineSample   inline-sample
ts reactive ReactiveSample reactive-sample
(
    cd SmokeTest.TypeScript
    $npm ci
    $npm run check
)

echo "Run Rust smoke test"
rm -rf SmokeTest.Rust/generated
rust v3       Sample         sample
rust nested   NestedSample   nested_sample
rust untyped  UntypedSample  untyped_sample
rust generic  GenericSample  generic_sample
rust inline   InlineSample   inline_sample
rust reactive ReactiveSample reactive_sample
# Uses the DTOs of the first sample instead of generating them
$dotnet ../artifacts/Release/net10.0/TypedRest.CodeGeneration.Cli.dll generate -l rust -f UnitTests/sample-v3.yml -o SmokeTest.Rust/generated/own_dtos_sample -s OwnDtosSample --dto-namespace crate::sample::dtos
if command -v cargo > /dev/null 2> /dev/null; then
    (
        cd SmokeTest.Rust
        cargo test --quiet
    )
elif [ -n "$CI" ]; then
    echo "Rust is not installed." >&2
    exit 1
else
    echo "WARNING: Skipping compilation of the Rust smoke test, because Rust is not installed. Get it from https://rustup.rs/" >&2
fi
