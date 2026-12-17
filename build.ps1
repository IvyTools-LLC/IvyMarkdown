param(
    [ValidateSet('Tool', 'Publish')][string]$Mode = 'Tool',
    [ValidateSet('win-x64', 'linux-x64', 'osx-arm64')][string]$Runtime = 'win-x64',
    [string]$DotNet = 'dotnet'
)
$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'src/IvyMarkdown.csproj'
if ($Mode -eq 'Tool') {
    & $DotNet pack $project -c Release -o (Join-Path $PSScriptRoot 'artifacts/packages')
} else {
    & $DotNet publish $project -c Release -r $Runtime --self-contained true `
        -p:PackAsTool=false -p:PublishSingleFile=false -p:DebugType=None -p:DebugSymbols=false `
        -o (Join-Path $PSScriptRoot "artifacts/$Runtime")
}
if ($LASTEXITCODE -ne 0) { throw "Build failed with exit code $LASTEXITCODE." }
