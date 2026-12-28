# Use the installed project's existing Dropbox client configuration, never persist tokens.
function Connect-ReleaseDropbox {
    $lib = if ($product -eq 'NSRetailPOS' -and $Mode -eq 'Installer') { $bin } else { "$posSource\bin\Release" }
    [void][Reflection.Assembly]::LoadFrom("$lib\NSRetailPOS.exe")
    [void][Reflection.Assembly]::LoadFrom("$lib\Dropbox.Api.dll")
    $config = Read-Text "$posSource\DropboxRepository.cs"
    $options = foreach ($field in 'key','appId','appValue') {
        $value = Read-Field $config ($field + ' = Utility.Decrypt\("([^"]+)"\)')
        [NSRetailPOS.Utility]::Decrypt($value)
    }
    [Dropbox.Api.DropboxClient]::new($options[0],$options[1],$options[2])
}
function Get-DropboxHash($file) {
    $stream = [IO.File]::OpenRead($file)
    $sha = [Security.Cryptography.SHA256]::Create()
    try {
        $buffer = New-Object byte[] 4194304
        [byte[]]$blocks = @()
        while (($n = $stream.Read($buffer,0,$buffer.Length)) -gt 0) {
            $blocks += $sha.ComputeHash($buffer,0,$n)
        }
        [BitConverter]::ToString($sha.ComputeHash($blocks)).Replace('-','').ToLowerInvariant()
    } finally { $sha.Dispose(); $stream.Dispose() }
}
function Send-ReleaseFile($path,$file,$rev,$hash) {
    $mode = if ($rev) { [Dropbox.Api.Files.WriteMode+Update]::new($rev) } else { [Dropbox.Api.Files.WriteMode+Add]::Instance }
    $stream = [IO.File]::OpenRead($file)
    try {
        $client.Files.UploadAsync($path,$mode,$false,$null,$false,$null,$true,$hash,$stream).GetAwaiter().GetResult()
    } finally { $stream.Dispose() }
}
function Publish-Release($summary) {
    $client = Connect-ReleaseDropbox
    $remoteChanges = [Collections.Stack]::new()
    $localChanges = [Collections.Stack]::new()
    try {
        foreach ($item in $summary) {
            $path = $item.Destination
            $folder = $path.Substring(0,$path.LastIndexOf('/'))
            $name = $path.Substring($path.LastIndexOf('/')+1)
            $list = $client.Files.ListFolderAsync($folder).GetAwaiter().GetResult()
            if ($list.HasMore) { throw "Incomplete Dropbox listing for $folder" }
            $old = $list.Entries | Where-Object Name -eq $name
            $hash = Get-DropboxHash $item.File
            if ($old -and $old.ContentHash -eq $hash) { Write-Host "Already current: $name"; continue }
            $rev = $null
            $previous = "$stage\backup\Dropbox-$name"
            if ($old) {
                $rev = $old.Rev
                $response = $client.Files.DownloadAsync($path).GetAwaiter().GetResult()
                try { [IO.File]::WriteAllBytes($previous,$response.GetContentAsByteArrayAsync().GetAwaiter().GetResult()) }
                finally { $response.Dispose() }
                if ((Get-DropboxHash $previous) -ne $old.ContentHash) { throw "Dropbox changed: $name" }
            }
            $newFile = Send-ReleaseFile $path $item.File $rev $hash
            $remoteChanges.Push(@{ Path=$path; Rev=$newFile.Rev; Old=$old; Backup=$previous })
            $verified = $client.Files.GetMetadataAsync($path).GetAwaiter().GetResult()
            if ($verified.ContentHash -ne $hash) { throw "Dropbox verification failed: $name" }
            "Verified $path $($verified.Rev)" | Tee-Object -FilePath "$stage\publish.log" -Append
        }
        foreach ($dest in $changes.Keys) {
            if ($hashes.ContainsKey($dest)) {
                if ((Get-FileHash -LiteralPath $dest).Hash -ne $hashes[$dest]) { throw "Changed during build: $dest" }
            } elseif (Test-Path -LiteralPath $dest) { throw "Unexpected file: $dest" }
            [void][IO.Directory]::CreateDirectory((Split-Path $dest))
            $localChanges.Push($dest)
            Copy-Item -LiteralPath $changes[$dest] -Destination $dest -Force
        }
    } catch {
        $problem = $_
        foreach ($dest in $localChanges) {
            try {
                if ($hashes.ContainsKey($dest)) {
                    Copy-Item -LiteralPath "$stage\backup\$(Split-Path $dest -Leaf)" -Destination $dest -Force
                } elseif (Test-Path -LiteralPath $dest) { Remove-Item -LiteralPath $dest }
            } catch { Write-Warning "Check local backup for $dest" }
        }
        foreach ($change in $remoteChanges) {
            try {
                if ($change.Old) {
                    $restored = Send-ReleaseFile $change.Path $change.Backup $change.Rev $change.Old.ContentHash
                    if ($restored.ContentHash -ne $change.Old.ContentHash) { throw 'Restore failed' }
                } else {
                    [void]$client.Files.DeleteV2Async($change.Path,$change.Rev).GetAwaiter().GetResult()
                }
            } catch { Write-Warning "Check Dropbox manually: $($change.Path)" }
        }
        throw $problem
    } finally { $client.Dispose() }
}
