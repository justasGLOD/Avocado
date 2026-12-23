$ErrorActionPreference = "Stop"

Push-Location $PSScriptRoot

try {
    $csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

    if (-not (Test-Path $csc)) {
        $csc = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
    }

    if (-not (Test-Path $csc)) {
        throw "C# compiler was not found."
    }

    $source = (Get-ChildItem -Filter *.cs | ForEach-Object {
        Get-Content $_.FullName -Raw -Encoding UTF8
    }) -join "`n"

    $resources = [regex]::Matches(
        $source,
        'GetManifestResourceStream\s*\(\s*"([^"]+)"\s*\)'
    )

    if ($resources.Count -ne 1) {
        throw "Embedded resource name could not be determined."
    }

    $resource = $resources[0].Groups[1].Value

    New-Item -ItemType Directory -Path .\bin -Force | Out-Null

    & $csc `
        /nologo `
        /target:winexe `
        /optimize+ `
        /codepage:65001 `
        /out:bin\Avocado.exe `
        /reference:System.dll `
        /reference:System.Core.dll `
        /reference:System.Drawing.dll `
        /reference:System.Windows.Forms.dll `
        /reference:System.Xml.dll `
        "/resource:avocado-logo.png,$resource" `
        Core.cs Dashboard.cs Forecast.cs Visuals.cs

    if ($LASTEXITCODE -ne 0) {
        throw "Compilation failed."
    }

    Write-Host "Build successful: bin\Avocado.exe" -ForegroundColor Green
}
finally {
    Pop-Location
}
