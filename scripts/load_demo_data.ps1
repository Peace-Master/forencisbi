$apiBase = if ($env:API_BASE_URL) { $env:API_BASE_URL } else { "http://localhost:5280" }
$force = $args -contains "-Force"

Write-Host "Logging in to $apiBase ..."
$login = Invoke-RestMethod -Uri "$apiBase/api/v1/auth/login" -Method POST -ContentType "application/json" -Body '{"email":"admin@forensic.local","password":"Admin@123456"}'
$token = $login.data.accessToken

$url = "$apiBase/api/v1/data/demo/load"
if ($force) { $url += "?force=true" }

Write-Host "Loading Ruwa Local Board demo dataset ..."
$result = Invoke-RestMethod -Uri $url -Method POST -Headers @{ Authorization = "Bearer $token" }

Write-Host ""
Write-Host "Demo data loaded:" -ForegroundColor Green
$result.data | Format-List
