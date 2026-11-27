<#
=============================================================================
 FILE    : rename-template.ps1
 PURPOSE : Turns this template into a NEW service in one command (Windows).
           Replaces the placeholder names everywhere and renames files:
             template-service  ->  <your-service>          (routes, swagger,
                                                             docker, queues, sln)
             template_service  ->  <your_service>          (database names)
 WHY     : Manual find/replace across ~100 files is error-prone; one missed
           route prefix or queue name causes hard-to-find bugs.
 USAGE   : .\rename-template.ps1 -ServiceName "inventory-service"
 RUN ONCE right after copying the template, then delete this script and
 rename-template.sh.
=============================================================================
#>
param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^[a-z][a-z0-9-]+$')]
    [string]$ServiceName
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$snake = $ServiceName -replace '-', '_'
$skipDirs = @('\.git\\', '\\bin\\', '\\obj\\', '\\artifacts\\')
$extensions = @('.cs', '.csproj', '.props', '.sln', '.json', '.yml', '.yaml', '.md', '.sh', '.http', '.config', 'Makefile', 'Dockerfile')

Get-ChildItem -Path $root -Recurse -File | Where-Object {
    $path = $_.FullName
    -not ($skipDirs | Where-Object { $path -match $_ }) -and
    ($extensions -contains $_.Extension -or $extensions -contains $_.Name) -and
    $_.Name -notlike 'rename-template.*'
} | ForEach-Object {
    $content = Get-Content -LiteralPath $_.FullName -Raw
    $updated = $content -replace 'template-service', $ServiceName -replace 'template_service', $snake
    if ($updated -ne $content) {
        Set-Content -LiteralPath $_.FullName -Value $updated -NoNewline
        Write-Host "Updated  $($_.FullName.Substring($root.Length + 1))"
    }
}

Get-ChildItem -Path $root -Recurse -File -Filter '*template-service*' | ForEach-Object {
    $newName = $_.Name -replace 'template-service', $ServiceName
    Rename-Item -LiteralPath $_.FullName -NewName $newName
    Write-Host "Renamed  $($_.Name) -> $newName"
}

Write-Host "`nDone. Service is now '$ServiceName'. Next: dotnet restore; make build" -ForegroundColor Green
