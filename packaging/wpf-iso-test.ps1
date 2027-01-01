# A synthetic data ISO containing only the runner's one-file WIM. No boot code.
$ErrorActionPreference='Stop'
if ($env:RUNNER_ENVIRONMENT -ne 'github-hosted' -or $env:GITHUB_ACTIONS -ne 'true') { throw 'Hosted Windows only' }
$stage=New-Item -ItemType Directory -Path (Join-Path $env:RUNNER_TEMP ([guid]::NewGuid().ToString()))
$src=New-Item -ItemType Directory -Path (Join-Path $stage.FullName 'sources')
Copy-Item -LiteralPath $env:NEXUS_TEST_WIM -Destination (Join-Path $src.FullName 'install.wim')
$iso=Join-Path $env:RUNNER_TEMP "sample $([guid]::NewGuid()).iso"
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

# Second, immutable Joliet input for the installed fork. Data only. No Windows binaries.
New-Item -ItemType Directory "$stage/efi/boot","$stage/boot/grub" | Out-Null
# Rufus treats files below 256 bytes here as broken links and deletes them (iso.c).
[IO.File]::WriteAllText("$stage/efi/boot/bootx64.efi",("Nexus nonbootable data only " * 40))
[IO.File]::WriteAllText("$stage/boot/grub/grub.cfg","# Nexus test data only")
$media=Join-Path $env:RUNNER_TEMP 'Nexus-approved.iso'
$image=New-Object -ComObject IMAPI2FS.MsftFileSystemImage
$image.ChooseImageDefaultsForMediaType(12)
$image.FileSystemsToCreate=3
$image.Root.AddTree($stage.FullName,$false)
$payload=$image.CreateResultImage()
[FixtureStream]::Write($payload.ImageStream,$payload.TotalBlocks,$payload.BlockSize,$media)
"NEXUS_MEDIA_ISO=$media" | Out-File -FilePath $env:GITHUB_ENV -Encoding utf8 -Append
"NEXUS_MEDIA_SHA=$((Get-FileHash $media).Hash)" | Out-File -FilePath $env:GITHUB_ENV -Encoding utf8 -Append
"NEXUS_MEDIA_WIM=$((Get-FileHash $env:NEXUS_TEST_WIM).Hash)" | Out-File -FilePath $env:GITHUB_ENV -Encoding utf8 -Append
