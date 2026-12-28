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
