Param ($Version = "1.0.0-dev")
$ErrorActionPreference = "Stop"
pushd $PSScriptRoot

function Run-DotNet {
    ..\0install.ps1 run --batch --version 11.0..!11.1 https://apps.0install.net/dotnet/sdk.xml @args
    if ($LASTEXITCODE -ne 0) {throw "Exit Code: $LASTEXITCODE"}
}

# Use local command if available, otherwise get it via 0install
function Run-Tool([string]$Command, [string[]]$ZeroInstallArgs) {
    # Tools may write warnings to stderr; failures are detected via the exit code below
    $ErrorActionPreference = "Continue"
    if (Get-Command $Command -ErrorAction SilentlyContinue) {
        & $Command @args
    } else {
        ..\0install.ps1 run --batch @ZeroInstallArgs @args
    }
    if ($LASTEXITCODE -ne 0) {throw "Exit Code: $LASTEXITCODE"}
}

function Run-Node {
    Run-Tool node @("https://apps.0install.net/javascript/node.xml") @args
}

function Run-Npm {
    Run-Tool npm @("--command=npm", "https://apps.0install.net/javascript/node.xml") @args
}

echo "Build binaries"
if ($env:CI) { $ci = "/p:ContinuousIntegrationBuild=True" }
Run-DotNet msbuild /v:Quiet /Restore /t:Build /p:Configuration=Release /p:Version=$Version $ci

echo "Build single-file executables"
foreach ($rid in "win-x64", "win-arm64", "linux-x64", "linux-arm64", "linux-musl-x64", "linux-musl-arm64", "osx-x64", "osx-arm64") {
    $ext = if ($rid.StartsWith("win-")) { ".exe" } else { "" }
    Run-DotNet publish TypedRest.CodeGeneration.Cli --verbosity quiet --configuration Release --runtime $rid --output ..\artifacts\Release\publish\$rid /p:Version=$Version $ci
    New-Item -ItemType Directory -Force ..\artifacts\Executables | Out-Null
    Copy-Item ..\artifacts\Release\publish\$rid\typedrest-codegen$ext ..\artifacts\Executables\typedrest-codegen-$rid$ext
}

echo "Build npm packages"
Run-Node npm\stage.mjs $Version
Run-Npm pack --pack-destination ..\artifacts\npm (Get-ChildItem ..\artifacts\npm\staging -Directory).FullName | Out-Null

popd
