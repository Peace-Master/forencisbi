$apiBase = if ($env:API_BASE_URL) { $env:API_BASE_URL } else { "http://localhost:5280" }

Write-Host "Logging in to $apiBase ..."
$login = Invoke-RestMethod -Uri "$apiBase/api/v1/auth/login" -Method POST -ContentType "application/json" -Body '{"email":"admin@forensic.local","password":"Admin@123456"}'
$token = $login.data.accessToken

Write-Host "Importing thesis CSV data ..."
$result = Invoke-RestMethod -Uri "$apiBase/api/v1/data/import/thesis" -Method POST -Headers @{ Authorization = "Bearer $token" }

Write-Host ""
Write-Host "Import complete:" -ForegroundColor Green
$result.data | Format-List

if ($result.data.autoAnalytics) {
    Write-Host ""
    Write-Host "Auto-analysis findings: $($result.data.autoAnalytics.totalFindings) across $($result.data.autoAnalytics.enginesRun) engines" -ForegroundColor Green
    $result.data.autoAnalytics.engines | Format-Table engine, findingsCount, success
} else {
    Write-Host "Auto-analysis did not run (check AutoAnalytics:Enabled in appsettings)." -ForegroundColor Yellow
}

Write-Host ""
Write-Host "Download CSV files: GET $apiBase/api/v1/data/thesis/csv/download-zip" -ForegroundColor Cyan
Write-Host "View findings in Dashboard and Analytics screens." -ForegroundColor Cyan
