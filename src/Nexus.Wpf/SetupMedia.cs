using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;

namespace ResetExplode;

internal static class SetupMedia
{
    // The path travels as data, never as PowerShell source. Only detach an ISO mounted by this call.
    const string Inspect="""
    $ErrorActionPreference='Stop'
    $ProgressPreference='SilentlyContinue'
    [Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
    $env:PSModulePath="$PSHOME\Modules"
    $p=$env:NEXUS_MEDIA
    $owned=$false
    try {
      $root=$p
      if ([IO.Path]::GetExtension($p) -eq '.iso' -and [IO.File]::Exists($p)) {
        if ((Get-DiskImage -ImagePath $p).Attached) { throw 'Selecione a pasta da ISO já montada.' }
        $disk=Mount-DiskImage -ImagePath $p -StorageType ISO -Access ReadOnly -NoDriveLetter -PassThru
        $owned=$true
        $vol=@($disk | Get-Volume)
        if ($vol.Count -ne 1 -or !$vol[0].Path) { throw 'Volume ambíguo.' }
        $root=$vol[0].Path
      }
      $pe=''
      $efi=$false
      $setup=''
      if ($owned -or [IO.Directory]::Exists($root)) {
        $efi=[IO.File]::Exists([IO.Path]::Combine($root,'efi','boot','bootx64.efi'))
        $boot=[IO.Path]::Combine($root,'sources','boot.wim')
        if([IO.File]::Exists($boot)){
          try { $pe=[string](Get-WindowsImage -ImagePath $boot -Index 2).Version } catch { $pe='' }
        }
        $setupPath=[IO.Path]::Combine($root,'setup.exe')
        if([IO.File]::Exists($setupPath)){
          try { $setup=[Diagnostics.FileVersionInfo]::GetVersionInfo($setupPath).FileVersion }catch{$setup=''}
        }
        $list=@('install.wim','install.esd','install.swm' | ForEach-Object {
          $file=[IO.Path]::Combine($root,'sources',$_)
          if ([IO.File]::Exists($file)) { $file }
        })
        if ($list.Count -ne 1) { throw 'Imagem ausente ou ambígua.' }
        $root=$list[0]
      }
      $items=@(Get-WindowsImage -ImagePath $root)
      if (!$items.Count -or $items.Count -gt 100) { throw 'Índices inválidos.' }
      $data=foreach ($item in $items) {
        $x=Get-WindowsImage -ImagePath $root -Index $item.ImageIndex
        [pscustomobject]@{PE=$pe;Efi=$efi;SetupVersion=$setup;Container=[IO.Path]::GetExtension($root);Index=[int]$x.ImageIndex; Name=[string]$x.ImageName; Edition=[string]$x.EditionId;
          Version=[string]$x.Version; Architecture=([string]$x.Architecture).ToLowerInvariant(); Languages=($x.Languages -join ',')}
      }
      ConvertTo-Json -InputObject @($data) -Compress
    } finally {
      if ($owned) { Dismount-DiskImage -ImagePath $p | Out-Null }
    }
    """;
    internal static async Task<SetupImage[]> Scan(string path)
    {
        path=Path.GetFullPath(path);
        if(path.StartsWith(@"\\") || !Directory.Exists(path) && (!File.Exists(path) ||
            Path.GetExtension(path).ToLowerInvariant() is not (".iso" or ".wim" or ".esd" or ".swm")))
            throw new IOException("Selecione uma mídia local.");
        var start=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe"))
        {
            UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Environment.SystemDirectory,
            RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8
        };
        start.Environment["NEXUS_MEDIA"]=path;
        foreach(var arg in new[]{"-NoLogo","-NoProfile","-NonInteractive","-Command",Inspect}) start.ArgumentList.Add(arg);
        using var process=Process.Start(start)??throw new IOException("PowerShell indisponível.");
        var output=process.StandardOutput.ReadToEndAsync();
        var errors=process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        await errors;
        if(process.ExitCode!=0) throw new IOException("DISM falhou. Confira elevação, mídia, montagem e suporte do Windows. Para ISO, tente a pasta montada.");
        return JsonSerializer.Deserialize<SetupImage[]>(await output)??throw new IOException("Imagem inválida.");
    }
}
