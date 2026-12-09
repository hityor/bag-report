$ErrorActionPreference = 'Stop'
$repositoryRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$projectPath = Join-Path $repositoryRoot 'bar-report-backend/bar-report-backend.csproj'
$envPath = Join-Path $repositoryRoot '.env'
if (-not (Test-Path -LiteralPath $envPath)) {
    $password = [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(24))
    [System.IO.File]::WriteAllText($envPath,
        "POSTGRES_DB=bag_report`nPOSTGRES_USER=bag_report`nPOSTGRES_PASSWORD=$password`nPOSTGRES_PORT=5432`n",
        [System.Text.UTF8Encoding]::new($false))
}
$settings = @{}
foreach ($line in [System.IO.File]::ReadAllLines($envPath)) {
    if ($line -match '^([A-Z_]+)=(.*)$') { $settings[$Matches[1]] = $Matches[2] }
}
if (-not $settings['POSTGRES_PASSWORD']) { throw 'Укажите POSTGRES_PASSWORD в .env.' }
$connection = [System.Data.Common.DbConnectionStringBuilder]::new()
$connection['Host'] = 'localhost'
$connection['Port'] = $settings['POSTGRES_PORT']
$connection['Database'] = $settings['POSTGRES_DB']
$connection['Username'] = $settings['POSTGRES_USER']
$connection['Password'] = $settings['POSTGRES_PASSWORD']
dotnet user-secrets set 'ConnectionStrings:BugTracker' $connection.ConnectionString --project $projectPath
if ($LASTEXITCODE -ne 0) { throw 'Не удалось сохранить строку подключения.' }
docker compose -f (Join-Path $repositoryRoot 'compose.yaml') --env-file $envPath up -d --wait
if ($LASTEXITCODE -ne 0) { throw 'Не удалось запустить PostgreSQL. Проверьте Docker Desktop.' }
dotnet ef database update --project $projectPath
if ($LASTEXITCODE -ne 0) { throw 'Не удалось применить миграции.' }
