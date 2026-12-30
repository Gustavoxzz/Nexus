$ErrorActionPreference='Stop'
if ($env:RUNNER_ENVIRONMENT -ne 'github-hosted' -or $env:GITHUB_ACTIONS -ne 'true') { throw 'Hosted Windows only' }
$stage=New-Item -ItemType Directory -Path (Join-Path $env:RUNNER_TEMP ([guid]::NewGuid().ToString()))
$iso=Join-Path $env:RUNNER_TEMP 'laboratorio Nexus.iso'
Copy-Item "$env:RUNNER_TEMP/nexus-lab-answer.xml" "$($stage.FullName)/autounattend.xml"
New-Item -ItemType Directory "$($stage.FullName)/sources" | Out-Null
foreach ($path in 'unattend.xml','sources/unattend.xml','sources/autounattend.xml') {
    Copy-Item "$env:RUNNER_TEMP/nexus-lab-answer.xml" "$($stage.FullName)/$path"
}
$panther=New-Item -ItemType Directory -Force -Path (Join-Path $stage.FullName 'sources/$OEM$/$$/Panther')
Copy-Item "$env:RUNNER_TEMP/nexus-lab-answer.xml" (Join-Path $panther.FullName 'unattend.xml')
Set-Content "$($stage.FullName)/md5sum.txt" '# Detection only' -Encoding ASCII
New-Item -ItemType Directory "$($stage.FullName)/efi/boot","$($stage.FullName)/boot/grub" | Out-Null
Copy-Item upstream/uefi/x64/Release/*.efi "$($stage.FullName)/efi/boot/bootx64.efi"
Set-Content "$($stage.FullName)/boot/grub/grub.cfg" '# Fixture. Not bootable.' -Encoding ASCII
"NEXUS_PAYLOAD=$($stage.FullName)" | Out-File -FilePath $env:GITHUB_ENV -Encoding utf8 -Append
Add-Type -TypeDefinition @'
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
public static class FixtureStream {
    public static void Write(object source, int blocks, int bytesPerBlock, string path) {
        var stream=(IStream)source;
        var size=Marshal.AllocCoTaskMem(4);
        try {
            var bytes=new byte[bytesPerBlock];
            using (var file=new FileStream(path, FileMode.CreateNew)) {
                for (int block=0;block<blocks;block++) {
                    stream.Read(bytes,bytes.Length,size);
                    if (Marshal.ReadInt32(size)!=bytes.Length) throw new EndOfStreamException();
                    file.Write(bytes,0,bytes.Length);
                }
            }
        } finally { Marshal.FreeCoTaskMem(size); }
    }
}
'@
$builder=New-Object -ComObject IMAPI2FS.MsftFileSystemImage
$builder.ChooseImageDefaultsForMediaType(12)
$builder.FileSystemsToCreate=4
$builder.Root.AddTree($stage.FullName,$false)
$data=$builder.CreateResultImage()
[FixtureStream]::Write($data.ImageStream,$data.TotalBlocks,$data.BlockSize,$iso)
"NEXUS_TEST_ISO=$iso" | Out-File -FilePath $env:GITHUB_ENV -Encoding utf8 -Append

# Independent data ISO, this time without an answer file. No Windows setup.
$clean=New-Item -ItemType Directory -Path (Join-Path $env:RUNNER_TEMP ([guid]::NewGuid().ToString()))
Copy-Item "$($stage.FullName)/boot","$($stage.FullName)/efi" $clean.FullName -Recurse
$iso2=Join-Path $env:RUNNER_TEMP 'Joliet Nexus.iso'
$other=New-Object -ComObject IMAPI2FS.MsftFileSystemImage
$other.ChooseImageDefaultsForMediaType(12)
$other.FileSystemsToCreate=3
$other.Root.AddTree($clean.FullName,$false)
$result=$other.CreateResultImage()
[FixtureStream]::Write($result.ImageStream,$result.TotalBlocks,$result.BlockSize,$iso2)
"NEXUS_JOLIET=$iso2" | Out-File -FilePath $env:GITHUB_ENV -Encoding utf8 -Append

# Empty mixed-case answer must not silently look like a clean image.
[IO.File]::WriteAllBytes((Join-Path $clean.FullName 'AutoUnattend.Xml'),[byte[]]@())
$unsafe=New-Object -ComObject IMAPI2FS.MsftFileSystemImage
$unsafe.ChooseImageDefaultsForMediaType(12)
$unsafe.FileSystemsToCreate=4
$unsafe.Root.AddTree($clean.FullName,$false)
$bad=$unsafe.CreateResultImage()
[FixtureStream]::Write($bad.ImageStream,$bad.TotalBlocks,$bad.BlockSize,(Join-Path $env:RUNNER_TEMP 'EmptyAnswer.iso'))
