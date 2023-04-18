Write-Output "=== Build started... ==="; ""

$version = "0.1.0"
$suffix = "beta"
$commitHash = $(git rev-parse --short HEAD)
$buildSuffix = @{ $true = "$($suffix)-$($commitHash)"; $false = "$($branch)-$($commitHash)" }[$suffix -ne ""]

& dotnet build --configuration Release --version-suffix=$buildSuffix

if ($LASTEXITCODE -ne 0) {
    throw '=== Build failed ==='
}

Write-Output ""; "=== Pack started... ==="; ""

& dotnet pack --configuration Release --no-build --no-restore -o artifacts /p:Version=$version --version-suffix=$buildSuffix

if ($LASTEXITCODE -ne 0) {
    throw '=== Pack failed ==='
}

Write-Output ""; "=== Installing tool... ==="; ""

& dotnet tool uninstall --global FilesOrderer | Out-Null

& dotnet tool install --global --add-source ./artifacts/ --version $version FilesOrderer