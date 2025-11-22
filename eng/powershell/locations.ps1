function src {
    $fullPath = Resolve-Path $env:VEUC_SG_SRC_DIR
    Set-Location -Path $fullPath
    Write-Host "→ " -NoNewline -ForegroundColor Cyan
    Write-Host $fullPath -ForegroundColor Gray
}
