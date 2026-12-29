# Inspect CLR manifest resources from PE metadata only. No execution of payload code.
$ErrorActionPreference='Stop'
$root='artifacts/wpf-win-x64'
$expected=Get-Content docs/compliance/pawn.json -Raw|ConvertFrom-Json -AsHashtable
$seen=@{}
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
            if ($name -notmatch '(?i)PawnIo\.([^.]+\.bin)$') {continue}
            $id=$Matches[1]
            $offset=$pe.PEHeaders.CorHeader.ResourcesDirectory.RelativeVirtualAddress+[int]$resource.Offset
            $block=$pe.GetSectionData($offset)
            $reader=$block.GetReader()
            $length=$reader.ReadInt32()
            if ($length -le 0 -or $length -gt 4MB) {throw 'Invalid resource length'}
            $hash=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($reader.ReadBytes($length)))
            if ($file.Name -ne 'LibreHardwareMonitorLib.dll' -or $seen.ContainsKey($id) -or $expected[$id].sha256 -ne $hash) {throw "Unexpected module $id"}
            $seen[$id]=$hash
            Write-Host "Verified embedded module $id $hash"
        }
    } finally {if ($pe) {$pe.Dispose()}; $stream.Dispose()}
}
if($seen.Count -ne 12){throw "Only $($seen.Count) modules found"}
