#!/bin/sh
set -e
cd `dirname $0`

zeroinstall="`cd .. && pwd`/0install.sh"

# Find dotnet
if command -v dotnet > /dev/null 2> /dev/null; then
    dotnet="dotnet"
else
    dotnet="$zeroinstall run --version 11.0..!11.1 https://apps.0install.net/dotnet/sdk.xml"
fi

# Find gradle
if command -v gradle > /dev/null 2> /dev/null; then
    gradle="gradle"
else
    gradle="$zeroinstall run https://apps.0install.net/java/gradle.xml"
fi

# Find npm
if command -v npm > /dev/null 2> /dev/null; then
    npm="npm"
else
    npm="$zeroinstall run --command=npm https://apps.0install.net/javascript/node.xml"
fi

echo "Run unit tests"
$dotnet test --no-build --configuration Release

cli="../artifacts/Release/net10.0/TypedRest.CodeGeneration.Cli.dll"

echo "Run JVM smoke test"
rm -rf SmokeTest.Jvm/generated
$dotnet "$cli" generate -l java -f UnitTests/sample-v3.yml -o SmokeTest.Jvm/generated/java -s Sample -n net.typedrest.smoketest.java --generate-dtos
$dotnet "$cli" generate -l java -f UnitTests/sample-v3.yml -o SmokeTest.Jvm/generated/java -s Sample -n net.typedrest.smoketest.interfaces.java --generate-dtos --generate-interfaces
$dotnet "$cli" generate -l java -f UnitTests/sample-nested.yml -o SmokeTest.Jvm/generated/java -s NestedSample -n net.typedrest.smoketest.nested.java --generate-dtos
$dotnet "$cli" generate -l java -f UnitTests/sample-nested.yml -o SmokeTest.Jvm/generated/java -s NestedSample -n net.typedrest.smoketest.interfaces.nested.java --generate-dtos --generate-interfaces
$dotnet "$cli" generate -l java -f UnitTests/sample-untyped.yml -o SmokeTest.Jvm/generated/java -s UntypedSample -n net.typedrest.smoketest.untyped.java --generate-dtos
$dotnet "$cli" generate -l java -f UnitTests/sample-generic.yml -o SmokeTest.Jvm/generated/java -s GenericSample -n net.typedrest.smoketest.generic.java --generate-dtos
$dotnet "$cli" generate -l java -f UnitTests/sample-generic.yml -o SmokeTest.Jvm/generated/java -s GenericSample -n net.typedrest.smoketest.interfaces.generic.java --generate-dtos --generate-interfaces
$dotnet "$cli" generate -l java -f UnitTests/sample-generic.yml -o SmokeTest.Jvm/generated/java -s GenericSample -n net.typedrest.smoketest.generic.java.moshi --generate-dtos --serializer moshi
$dotnet "$cli" generate -l java -f UnitTests/sample-inline.yml -o SmokeTest.Jvm/generated/java -s InlineSample -n net.typedrest.smoketest.inline.java --generate-dtos
$dotnet "$cli" generate -l kotlin -f UnitTests/sample-v3.yml -o SmokeTest.Jvm/generated/kotlin -s Sample -n net.typedrest.smoketest.kotlin --generate-dtos
$dotnet "$cli" generate -l kotlin -f UnitTests/sample-v3.yml -o SmokeTest.Jvm/generated/kotlin -s Sample -n net.typedrest.smoketest.interfaces.kotlin --generate-dtos --generate-interfaces
$dotnet "$cli" generate -l kotlin -f UnitTests/sample-nested.yml -o SmokeTest.Jvm/generated/kotlin -s NestedSample -n net.typedrest.smoketest.nested.kotlin --generate-dtos
$dotnet "$cli" generate -l kotlin -f UnitTests/sample-nested.yml -o SmokeTest.Jvm/generated/kotlin -s NestedSample -n net.typedrest.smoketest.interfaces.nested.kotlin --generate-dtos --generate-interfaces
$dotnet "$cli" generate -l kotlin -f UnitTests/sample-untyped.yml -o SmokeTest.Jvm/generated/kotlin -s UntypedSample -n net.typedrest.smoketest.untyped.kotlin --generate-dtos
$dotnet "$cli" generate -l kotlin -f UnitTests/sample-untyped.yml -o SmokeTest.Jvm/generated/kotlin -s UntypedSample -n net.typedrest.smoketest.untyped.kotlin.jackson --generate-dtos --serializer jackson
$dotnet "$cli" generate -l kotlin -f UnitTests/sample-generic.yml -o SmokeTest.Jvm/generated/kotlin -s GenericSample -n net.typedrest.smoketest.generic.kotlin --generate-dtos
$dotnet "$cli" generate -l kotlin -f UnitTests/sample-generic.yml -o SmokeTest.Jvm/generated/kotlin -s GenericSample -n net.typedrest.smoketest.interfaces.generic.kotlin --generate-dtos --generate-interfaces
$dotnet "$cli" generate -l kotlin -f UnitTests/sample-inline.yml -o SmokeTest.Jvm/generated/kotlin -s InlineSample -n net.typedrest.smoketest.inline.kotlin --generate-dtos
(
    cd SmokeTest.Jvm
    $gradle --quiet --no-daemon compileKotlin compileJava
)

echo "Run TypeScript smoke test"
rm -rf SmokeTest.TypeScript/generated
$dotnet "$cli" generate -l typescript -f UnitTests/sample-v3.yml -o SmokeTest.TypeScript/generated/sample -s Sample --generate-dtos
$dotnet "$cli" generate -l typescript -f UnitTests/sample-nested.yml -o SmokeTest.TypeScript/generated/nested-sample -s NestedSample --generate-dtos
$dotnet "$cli" generate -l typescript -f UnitTests/sample-untyped.yml -o SmokeTest.TypeScript/generated/untyped-sample -s UntypedSample --generate-dtos
$dotnet "$cli" generate -l typescript -f UnitTests/sample-inline.yml -o SmokeTest.TypeScript/generated/inline-sample -s InlineSample --generate-dtos
$dotnet "$cli" generate -l typescript -f UnitTests/sample-reactive.yml -o SmokeTest.TypeScript/generated/reactive-sample -s ReactiveSample --generate-dtos
(
    cd SmokeTest.TypeScript
    $npm ci
    $npm run check
)
