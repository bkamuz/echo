#Requires -Version 5.1
<#
.SYNOPSIS
  Publish exported GigaAM Multilingual-v2 ORT artifacts as a GitHub Release.
#>
param(
    [string]$ArtifactsDir = "",
    [string]$Tag = "gigaam-multilingual-v2-ort",
    [string]$Repo = "bkamuz/echo"
)

$ErrorActionPreference = "Stop"
$RepoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
if (-not $ArtifactsDir) {
    $ArtifactsDir = Join-Path $RepoRoot "artifacts\gigaam-multilingual-v2-ort"
}

$required = @(
    "multilingual_v2_rnnt_encoder.int8.onnx",
    "multilingual_v2_rnnt_advance.onnx",
    "multilingual_v2_rnnt_e2e_vocab.txt"
)
foreach ($name in $required) {
    $f = Join-Path $ArtifactsDir $name
    if (-not (Test-Path $f)) { throw "Missing artifact: $f" }
}

$optional = Join-Path $ArtifactsDir "multilingual_v2_rnnt_preprocessor.onnx"
$assets = $required | ForEach-Object { Join-Path $ArtifactsDir $_ }
if (Test-Path $optional) {
    $assets += $optional
}

$notes = @"
ONNX Runtime bundle for GigaAM-Multilingual-v2 (RNN-T **e2e** head, 21 languages).

Source: ``ai-sage/GigaAM-Multilingual-v2`` (revision ``rnnt``), MIT — exported via ``scripts/export-gigaam-multilingual-v2-ort.py``.

Files:
- ``multilingual_v2_rnnt_encoder.int8.onnx`` (~781 MB)
- ``multilingual_v2_rnnt_advance.onnx`` (greedy RNN-T loop, e2e + raw heads)
- ``multilingual_v2_rnnt_e2e_vocab.txt``
- ``multilingual_v2_rnnt_preprocessor.onnx`` (optional; Echo falls back to managed log-mel)
"@

$existing = gh release view $Tag --repo $Repo 2>$null
if ($LASTEXITCODE -eq 0) {
    Write-Host "Release $Tag exists — uploading/replacing assets"
    gh release upload $Tag @assets --repo $Repo --clobber
}
else {
    Write-Host "Creating release $Tag"
    gh release create $Tag @assets --repo $Repo --title "GigaAM Multilingual v2 ORT (e2e)" --notes $notes
}

Write-Host "Published: https://github.com/$Repo/releases/tag/$Tag"