function pr {
    [CmdletBinding()]
    param (
        [Parameter(Mandatory = $true)]
        [string]$Title,
        [Parameter(Mandatory = $false)]
        [string]$Body = ""
    )

    Write-Host ""
    Write-Host "Creating Pull Request" -ForegroundColor Cyan
    Write-Host "=====================" -ForegroundColor Cyan
    Write-Host ""
    Write-Host "Title: " -NoNewline
    Write-Host $Title -ForegroundColor Yellow
    if ($Body) {
        Write-Host "Body:  " -NoNewline
        Write-Host $Body -ForegroundColor Gray
    }
    Write-Host ""
    
    $result = gh pr create -b "$Body" -a "@me" -t "$Title" 2>&1
    
    if ($LASTEXITCODE -eq 0) {
        Write-Host "✓ " -NoNewline -ForegroundColor Green
        Write-Host "Pull request created successfully!" -ForegroundColor Green
        Write-Host ""
        Write-Host $result
    }
    else {
        Write-Host "✗ " -NoNewline -ForegroundColor Red
        Write-Host "Failed to create pull request:" -ForegroundColor Red
        Write-Host $result -ForegroundColor Red
    }
}