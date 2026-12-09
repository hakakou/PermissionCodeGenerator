param(
    [string]$Configuration = "Release",
    [string]$NuGetSource = "c:\nuget",  # For testing. To publish use "https://api.nuget.org/v3/index.json"
    [string]$ApiKey = ""
)

$ErrorActionPreference = "Stop"

# Clean previous artifacts
$artifactsRoot = Join-Path -Path (Get-Location) -ChildPath "bin/artifacts"
if (Test-Path $artifactsRoot) {
    Write-Host "Removing existing artifacts folder: $artifactsRoot" -ForegroundColor Yellow
    Remove-Item -Recurse -Force $artifactsRoot
}

function Build-Pack-Publish {
    param(
        [string]$ProjectPath,
        [string]$DxVersion,
        [string]$Configuration,
        [string]$NuGetSource,
        [string]$ApiKey
    )

    # Suffix per DevExpress version, e.g. -dx25-1
     $packageSuffix = "-dx$($DxVersion.Split('.')[0..1] -join '-')"

    Write-Host ""
    Write-Host "=== Building/packing '$ProjectPath', DevExpress $DxVersion ===" -ForegroundColor Cyan

    # Build
    dotnet build $ProjectPath `
        -c $Configuration `
        -p:DxVersion=$DxVersion `
        -p:PackageSuffix=$packageSuffix

    if ($LASTEXITCODE -ne 0) {
        throw "Build failed for $ProjectPath / DxVersion=$DxVersion"
    }

    # Pack
    $outputDir = "bin/artifacts/$([IO.Path]::GetFileNameWithoutExtension($ProjectPath))-$DxVersion"
    dotnet pack $ProjectPath `
        -c $Configuration `
        -p:DxVersion=$DxVersion `
        -p:PackageSuffix=$packageSuffix `
        -o $outputDir

    if ($LASTEXITCODE -ne 0) {
        throw "Pack failed for $ProjectPath / DxVersion=$DxVersion"
    }

    $nupkgs = Get-ChildItem -Path $outputDir -Filter "*.nupkg"
    if (-not $nupkgs) {
        throw "No nupkg found in $outputDir"
    }

    foreach ($pkg in $nupkgs) {
        Write-Host "Publishing $($pkg.FullName) to $NuGetSource..."
        dotnet nuget push $pkg.FullName `
            --source $NuGetSource `
            --api-key $ApiKey `

        if ($LASTEXITCODE -ne 0) {
            throw "Push failed for package $($pkg.Name)"
        }
    }

    Write-Host "Done for $ProjectPath / DxVersion=$DxVersion" -ForegroundColor Green
}

$buildMatrix = @(
    # net8.0 build
    #@{ ProjectPath = ".\Hakakou.Xaf.PermissionCodeGenerator.csproj";           DxVersion = "26.1.7" },
    #@{ ProjectPath = ".\Hakakou.Xaf.PermissionCodeGenerator.csproj";           DxVersion = "25.2.8" },
    # net8.0 & netstandard2.0 multi-targeted build
    #@{ ProjectPath = ".\Hakakou.Xaf.PermissionCodeGenerator.NetStandard.csproj"; DxVersion = "25.1.3" },
    #@{ ProjectPath = ".\Hakakou.Xaf.PermissionCodeGenerator.NetStandard.csproj"; DxVersion = "24.2.3" },
    #@{ ProjectPath = ".\Hakakou.Xaf.PermissionCodeGenerator.NetStandard.csproj"; DxVersion = "24.1.3" },
    #@{ ProjectPath = ".\Hakakou.Xaf.PermissionCodeGenerator.NetStandard.csproj"; DxVersion = "23.2.3" },
    #@{ ProjectPath = ".\Hakakou.Xaf.PermissionCodeGenerator.NetStandard.csproj"; DxVersion = "23.1.3" }
)

foreach ($item in $buildMatrix) {
    Build-Pack-Publish `
        -ProjectPath $item.ProjectPath `
        -DxVersion $item.DxVersion `
        -Configuration $Configuration `
        -NuGetSource $NuGetSource `
        -ApiKey $ApiKey
}