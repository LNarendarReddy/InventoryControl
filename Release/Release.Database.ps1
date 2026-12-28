# Only the repository template may be backed up. Every migration targets a private LocalDB copy.
function Invoke-LocalSql($catalog, $query) {
    $result = & sqlcmd -S '(localdb)\MSSQLLocalDB' -E -C -b -h -1 -W -d $catalog -Q "SET NOCOUNT ON; $query"
    if ($LASTEXITCODE) { throw "LocalDB failed: $result" }
    ($result -join ' ').Trim()
}
function Install-Patch($file, $catalog) {
    $sql = Read-Text $file
    $use = '(?im)^\s*USE \[C:\\Windows\\NSRetailPOS\\NSRETAILPOS\.MDF\]\s*$'
    if ([regex]::Matches($sql,$use).Count -ne 1 -or $sql -match '(?im)^\s*:(?!ON ERROR EXIT)' -or
        [regex]::Matches($sql,'(?im)^\s*USE\s+').Count -ne 1) { throw "Check database target or SQLCMD directives in $file" }
    $test = "$stage\local.sql"
    Write-Text $test ($sql -replace $use,"USE [$catalog]")
    & sqlcmd -S '(localdb)\MSSQLLocalDB' -E -C -b -d $catalog -i $test
    if ($LASTEXITCODE) { throw "Upgrade failed for $file" }
}
function Copy-PosInstallerTemplate {
    $dataFile = "$posSource\NSRetailPOS.mdf"
    $logFile = "$posSource\NSRetailPOS_log.ldf"
    $escapedPath = $dataFile.Replace("'", "''")
    $attached = Invoke-LocalSql master "SELECT DB_NAME(database_id) FROM sys.master_files WHERE file_id=1 AND physical_name=N'$escapedPath'"
    if (!$attached) {
        Copy-Item -LiteralPath $dataFile,$logFile -Destination $bin
        return
    }

    # Snapshot the attached template so its data and log are packaged together.
    $backup = "$stage\original.bak"
    $catalog = 'Release_' + [guid]::NewGuid().ToString('N')
    $sourceCatalog = $attached.Replace(']', ']]')
    Invoke-LocalSql master "BACKUP DATABASE [$sourceCatalog] TO DISK=N'$backup' WITH COPY_ONLY"
    Invoke-LocalSql master "RESTORE DATABASE [$catalog] FROM DISK=N'$backup' WITH MOVE 'NSRetailPOS' TO N'$bin\NSRetailPOS.mdf', MOVE 'NSRetailPOS_log' TO N'$bin\NSRetailPOS_log.ldf'"
    Invoke-LocalSql master "EXEC sp_detach_db @dbname=N'$catalog'"
}
function New-PosDatabase {
    $catalog = 'Release_' + [guid]::NewGuid().ToString('N')
    $backup = "$stage\original.bak"
    $template = 'C:\WINDOWS\NSRETAILPOS\NSRETAILPOS.MDF'
    # A repeated build may already have a template at the prepared target version.
    $baseline = $DBVersion
    if ($includeDb -and (Read-Text "$stage\POS_update.sql") -match '(?im)^-- POS ([\d.]+) to (\d+\.\d+\.\d+)\b') {
        if ($Matches[2] -ne $DBVersion) { throw 'SQL patch target differs from the installer DB version' }
        $baseline = $Matches[1]
    }
    $cached = "$PSScriptRoot\Artifacts\POS-$baseline.bak"
    if (!(Test-Path $cached)) { $cached = "$PSScriptRoot\Artifacts\POS-$DBVersion.bak" }
    if (Test-Path $cached) {
        $backup = $cached
    } else {
        $physical = Invoke-LocalSql $template 'SELECT physical_name FROM sys.database_files WHERE file_id=1'
        if ($physical -ne "$posSource\NSRetailPOS.mdf") { throw "Expected the repository template, found $physical" }
        Invoke-LocalSql master "BACKUP DATABASE [$template] TO DISK=N'$backup' WITH COPY_ONLY,CHECKSUM"
    }
    $query = "SELECT CONFIGVALUE FROM dbo.TBLCONFIG WHERE CONFIGNAME='DBVersion'"
    Invoke-LocalSql master "RESTORE DATABASE [$catalog] FROM DISK=N'$backup' WITH MOVE 'NSRetailPOS' TO N'$bin\NSRetailPOS.mdf', MOVE 'NSRetailPOS_log' TO N'$bin\NSRetailPOS_log.ldf'"
    try {
        $before = Invoke-LocalSql $catalog $query
        if ($before -ne $DBVersion -and (!$includeDb -or ($before -ne $baseline -and $Patch -ne $releasedSql))) {
            Install-Patch $releasedSql $catalog
        }
        if ($includeDb) {
            Install-Patch "$stage\POS_update.sql" $catalog
            if ((Invoke-LocalSql $catalog $query) -ne $DBVersion) { throw 'Upgrade did not set the requested DB version' }
            Install-Patch "$stage\POS_update.sql" $catalog
        }
        if ((Invoke-LocalSql $catalog $query) -ne $DBVersion) { throw 'Wrong fresh install DB version' }
        Invoke-LocalSql $catalog "IF EXISTS(SELECT 1 FROM sys.tables t JOIN sys.partitions p ON p.object_id=t.object_id WHERE p.index_id<2 AND p.rows>0 AND t.name NOT IN ('TBLCONFIG','PAYMENTGATEWAYINFO')) THROW 51000,'Unexpected data in fresh database',1; DBCC CHECKDB WITH NO_INFOMSGS"
        Invoke-LocalSql master "BACKUP DATABASE [$catalog] TO DISK=N'$stage\POS-$DBVersion.bak' WITH COPY_ONLY,CHECKSUM"
        Register-Change "$PSScriptRoot\Artifacts\POS-$DBVersion.bak" "$stage\POS-$DBVersion.bak"
    } finally {
        Invoke-LocalSql master "EXEC sp_detach_db @dbname=N'$catalog'"
    }
}
