# Tao database CinemaManagement bang cac script 01..12 trong thu muc nay.
# Chi dung Windows PowerShell + System.Data.SqlClient (khong can sqlcmd).
# Khong dung toi database da co bang: neu CinemaManagement da co du lieu thi dung lai.
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$log = Join-Path $here 'setup-database.log'
Set-Content -Path $log -Value "=== setup-database $(Get-Date -Format s) ===" -Encoding UTF8
function Log([string]$text) { Write-Host $text; Add-Content -Path $log -Value $text -Encoding UTF8 }

Add-Type -AssemblyName System.Data

function Test-Server([string]$server) {
    $cs = "Server=$server;Database=master;Integrated Security=True;Connect Timeout=8;TrustServerCertificate=True"
    $c = New-Object System.Data.SqlClient.SqlConnection $cs
    try { $c.Open(); $v = $c.ServerVersion; $c.Close(); return $v } catch { return $null } finally { $c.Dispose() }
}

$server = $null
foreach ($candidate in @('.\SQLEXPRESS', '(localdb)\MSSQLLocalDB', 'localhost', '.')) {
    Log "Thu ket noi: $candidate"
    $version = Test-Server $candidate
    if ($version) { $server = $candidate; Log "  -> OK (SQL Server $version)"; break }
    Log "  -> khong ket noi duoc"
}
if (-not $server) {
    Log "RESULT=NO_SERVER"
    Log "Khong tim thay SQL Server nao (.\SQLEXPRESS, LocalDB, localhost). Hay cai SQL Server Express hoac bat dich vu SQL Server."
    exit 1
}
Log "SERVER=$server"

function Open-Db([string]$database) {
    $cs = "Server=$server;Database=$database;Integrated Security=True;Connect Timeout=15;TrustServerCertificate=True"
    $c = New-Object System.Data.SqlClient.SqlConnection $cs
    $c.add_InfoMessage({ param($s, $e) foreach ($err in $e.Errors) { Log ("  [SQL] " + $err.Message) } })
    $c.FireInfoMessageEventOnUserErrors = $false
    $c.Open()
    return $c
}

# Database da co bang thi khong chay lai (script 02 chi danh cho database trong).
$master = Open-Db 'master'
$cmd = $master.CreateCommand()
$cmd.CommandText = "SELECT CASE WHEN DB_ID(N'CinemaManagement') IS NULL THEN -1 ELSE 0 END"
$exists = [int]$cmd.ExecuteScalar()
$master.Close()
if ($exists -eq 0) {
    $db = Open-Db 'CinemaManagement'
    $cmd = $db.CreateCommand()
    $cmd.CommandText = "SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped = 0"
    $tables = [int]$cmd.ExecuteScalar()
    $db.Close()
    if ($tables -gt 0) {
        Log "RESULT=ALREADY_EXISTS"
        Log "Database CinemaManagement da co $tables bang. Khong chay lai de tranh mat du lieu."
        exit 0
    }
}

$scripts = Get-ChildItem -Path $here -Filter '*.sql' | Where-Object { $_.Name -match '^\d\d_' } | Sort-Object Name
foreach ($file in $scripts) {
    Log "--- Chay $($file.Name)"
    $sql = [System.IO.File]::ReadAllText($file.FullName, [System.Text.Encoding]::UTF8)
    $batches = [System.Text.RegularExpressions.Regex]::Split($sql, '^\s*GO\s*;?\s*$',
        [System.Text.RegularExpressions.RegexOptions]::Multiline -bor [System.Text.RegularExpressions.RegexOptions]::IgnoreCase)
    $database = if ($file.Name -like '01_*') { 'master' } else { 'CinemaManagement' }
    $conn = Open-Db $database
    try {
        foreach ($batch in $batches) {
            if ([string]::IsNullOrWhiteSpace($batch)) { continue }
            $c = $conn.CreateCommand()
            $c.CommandTimeout = 600
            $c.CommandText = $batch
            [void]$c.ExecuteNonQuery()
        }
        Log "    OK"
    }
    catch {
        Log "RESULT=FAILED $($file.Name)"
        Log ("    LOI: " + $_.Exception.GetBaseException().Message)
        exit 1
    }
    finally { $conn.Close() }
}

$db = Open-Db 'CinemaManagement'
$cmd = $db.CreateCommand()
$cmd.CommandText = "SELECT (SELECT COUNT(*) FROM dbo.UserAccounts), (SELECT COUNT(*) FROM dbo.Movies), (SELECT COUNT(*) FROM dbo.Showtimes)"
$r = $cmd.ExecuteReader(); [void]$r.Read()
Log ("Tai khoan: " + $r.GetValue(0) + " | Phim: " + $r.GetValue(1) + " | Suat chieu: " + $r.GetValue(2))
$r.Close(); $db.Close()
Log "RESULT=DONE"
