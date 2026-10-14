# Downloads the public sample datasets into classification/, regression/ and forecasting/.
# Run from anywhere: powershell -ExecutionPolicy Bypass -File data\samples\download.ps1
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$temp = Join-Path $root '_download'

foreach ($dir in 'classification', 'regression', 'forecasting', '_download') {
    New-Item -ItemType Directory -Force (Join-Path $root $dir) | Out-Null
}

function Get-File([string]$url, [string]$target) {
    Write-Host "Downloading $url"
    Invoke-WebRequest -Uri $url -OutFile (Join-Path $root $target) -UseBasicParsing
}

$jb = 'https://raw.githubusercontent.com/jbrownlee/Datasets/master'

# Classification
Get-File 'https://raw.githubusercontent.com/IBM/telco-customer-churn-on-icp4d/master/data/Telco-Customer-Churn.csv' 'classification/telco-customer-churn.csv'
Get-File 'https://archive.ics.uci.edu/static/public/222/bank+marketing.zip' '_download/bank-marketing.zip'
Expand-Archive (Join-Path $temp 'bank-marketing.zip') (Join-Path $temp 'bank') -Force
Expand-Archive (Join-Path $temp 'bank/bank.zip') (Join-Path $temp 'bank/inner') -Force
Copy-Item (Join-Path $temp 'bank/inner/bank-full.csv') (Join-Path $root 'classification/bank-marketing.csv')

# Regression
Get-File 'https://raw.githubusercontent.com/ageron/handson-ml2/master/datasets/housing/housing.csv' 'regression/california-housing.csv'
Get-File 'https://archive.ics.uci.edu/static/public/186/wine+quality.zip' '_download/wine-quality.zip'
Expand-Archive (Join-Path $temp 'wine-quality.zip') (Join-Path $temp 'wine') -Force
Copy-Item (Join-Path $temp 'wine/winequality-red.csv') (Join-Path $root 'regression/wine-quality-red.csv')

# Forecasting
Get-File "$jb/airline-passengers.csv" 'forecasting/airline-passengers.csv'
Get-File "$jb/monthly-car-sales.csv" 'forecasting/monthly-car-sales.csv'
Get-File "$jb/monthly_champagne_sales.csv" 'forecasting/monthly-champagne-sales.csv'
Get-File "$jb/daily-total-female-births.csv" 'forecasting/daily-female-births.csv'

# Kosovo/Albania style export: ';' separator, dd.MM.yyyy dates, '1.234,56' numbers, Albanian headers.
# Synthetic revenue = champagne units * 12.37 EUR, only to test format detection.
$sq = [System.Globalization.CultureInfo]::GetCultureInfo('de-DE')
$lines = @('Data;Shitjet (EUR)')
Import-Csv (Join-Path $root 'forecasting/monthly-champagne-sales.csv') | ForEach-Object {
    $date = [datetime]::ParseExact($_.Month, 'yyyy-MM', $null).ToString('dd.MM.yyyy')
    $value = ([double]$_.Sales * 12.37).ToString('#,##0.00', $sq)
    $lines += "$date;$value"
}
[System.IO.File]::WriteAllLines((Join-Path $root 'forecasting/champagne-sales-kosovo-format.csv'), $lines, [System.Text.UTF8Encoding]::new($false))

# Excel files. Kosovo tables come from the ASKdata PxWeb API, exported as .xlsx.
function Get-AskTable([string]$table, [string]$target) {
    $url = "https://askdata.rks-gov.net/api/v1/sq/ASKdata/$table"
    Write-Host "Downloading $url"
    Invoke-WebRequest -Uri $url -Method Post -ContentType 'application/json' `
        -Body '{"query":[],"response":{"format":"xlsx"}}' -OutFile (Join-Path $root $target) -UseBasicParsing
}

function Get-ZippedFile([string]$url, [string]$name, [string]$pattern, [string]$target) {
    Get-File $url "_download/$name.zip"
    Expand-Archive (Join-Path $temp "$name.zip") (Join-Path $temp $name) -Force
    $file = Get-ChildItem (Join-Path $temp $name) -Recurse -Filter $pattern | Select-Object -First 1
    Copy-Item $file.FullName (Join-Path $root $target)
}

Get-AskTable 'External%20trade/Monthly%20indicators/08_qarkullimi.px' 'forecasting/kosovo-trade-monthly.xlsx'
Get-AskTable 'Energy/Monthly%20indicators/tab01.px' 'forecasting/kosovo-electricity-monthly.xlsx'
Get-ZippedFile 'https://archive.ics.uci.edu/static/public/350/default+of+credit+card+clients.zip' 'credit' '*.xls' 'classification/credit-card-default.xls'
Get-ZippedFile 'https://archive.ics.uci.edu/static/public/242/energy+efficiency.zip' 'energy' '*.xlsx' 'regression/energy-efficiency.xlsx'
Get-ZippedFile 'https://archive.ics.uci.edu/static/public/165/concrete+compressive+strength.zip' 'concrete' '*.xls' 'regression/concrete-strength.xls'

Remove-Item $temp -Recurse -Force
Write-Host 'Done.'
