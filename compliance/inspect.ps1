param([switch]$Rebuilt)
# Inspect CLR manifest resources from PE metadata only. No execution of payload code.
$ErrorActionPreference='Stop'
$root='artifacts/wpf-win-x64'
$expected=Get-Content docs/compliance/pawn.json -Raw|ConvertFrom-Json -AsHashtable
$seen=@{}
$databases=@{}
$bom=Get-Content docs/compliance/sbom.cdx.json -Raw | ConvertFrom-Json
foreach ($item in $bom.components) {
    if ($item.name -in 'pci.ids','usb.ids') {
        $digest=$item.hashes[0].content
        if ($Rebuilt -and $item.name -eq 'usb.ids') {
            $digest=($item.properties | Where-Object name -eq 'nexus:source-sha256').value
        }
        $databases[$item.name]=$digest
    }
}
if ($databases.Count -ne 2) {throw 'Missing hardware databases in SBOM'}
foreach($file in Get-ChildItem $root -File -Recurse) {
    if ($file.Name -match '(?i)\.(sys|inf|cat|msi|cab)$|WinRing|PawnIO_setup|nvml\.dll|dxcompiler\.dll|rufus\.exe') {throw "Prohibited $($file.Name)"}
    if ($file.Extension -notin '.dll','.exe') {continue}
    $stream=$file.OpenRead()
    try {
        $pe=[System.Reflection.PortableExecutable.PEReader]::new($stream)
        if (!$pe.HasMetadata) {continue}
        $md=[System.Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($pe)
        foreach($handle in $md.ManifestResources) {
            $resource=$md.GetManifestResource($handle)
            $name=$md.GetString($resource.Name)
            if ($name -match '(?i)WinRing|\.(sys|inf|cat|msi|exe)(\.gz)?$') {throw "Prohibited resource $name"}
            $database=$name -match '^DiskInfoToolkit\.Resources\.((pci|usb)\.ids)\.gz$'
            if (!$database -and $name -notmatch '(?i)PawnIo\.([^.]+\.bin)$') {continue}
            $id=$Matches[1]
            $offset=$pe.PEHeaders.CorHeader.ResourcesDirectory.RelativeVirtualAddress+[int]$resource.Offset
            $block=$pe.GetSectionData($offset)
            $reader=$block.GetReader()
            $length=$reader.ReadInt32()
            if ($length -le 0 -or $length -gt 4MB) {throw 'Invalid resource length'}
            if ($database) {
                if ($file.Name -ne 'DiskInfoToolkit.dll' -or !$databases.ContainsKey($id)) {throw "Unexpected database $name"}
                $compressed=[IO.MemoryStream]::new($reader.ReadBytes($length))
                $gzip=[IO.Compression.GZipStream]::new($compressed,[IO.Compression.CompressionMode]::Decompress)
                try {
                    $bytes=[byte[]]::new(2MB)
                    $used=0
                    while ($used -lt $bytes.Length) {
                        $n=$gzip.Read($bytes,$used,$bytes.Length-$used)
                        if (!$n) {break}
                        $used+=$n
                    }
                    if (!$used -or $used -ge $bytes.Length) {throw "Database size $name"}
                    $sha=[Security.Cryptography.SHA256]::Create()
                    try {$actual=[Convert]::ToHexString($sha.ComputeHash($bytes,0,$used))} finally {$sha.Dispose()}
                    if ($databases[$id] -ne $actual) {throw "Unexpected database digest $id $actual"}
                    Write-Host "Verified embedded database $id $used bytes $actual"
                    $databases.Remove($id)
                } finally {$gzip.Dispose(); $compressed.Dispose()}
                continue
            }
            $hash=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($reader.ReadBytes($length)))
            if ($file.Name -ne 'LibreHardwareMonitorLib.dll' -or $seen.ContainsKey($id) -or $expected[$id].sha256 -ne $hash) {throw "Unexpected module $id"}
            $seen[$id]=$hash
            Write-Host "Verified embedded module $id $hash"
        }
    } finally {if ($pe) {$pe.Dispose()}; $stream.Dispose()}
}
if($seen.Count -ne 12){throw "Only $($seen.Count) modules found"}
if ($databases.Count) {throw "Missing databases: $($databases.Keys)"}
