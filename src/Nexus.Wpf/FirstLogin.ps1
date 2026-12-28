# Nexus - destination only. No external script input. Run again to recheck the queue.
$ErrorActionPreference='Stop'
$apps=__APPS__
$removals=__REMOVE__
$power='__POWER__'
$vendor='__GPU__'
$nexus=__NEXUS__
$admin=([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
$base=if($admin){"$env:windir\Logs"}else{$env:LOCALAPPDATA}
$report=Join-Path $base ("Nexus-Deployment-"+[guid]::NewGuid().ToString('N')+".log")
# Persist only status. A rerun always uses the reviewed, fixed identifiers above.
$job=(Get-FileHash -LiteralPath $PSCommandPath -Algorithm SHA256).Hash
$summary=Join-Path $base ("Nexus-Queue-"+$job+".json")
$states=[ordered]@{}
foreach($id in $apps){$states[$id]='waiting'}
$until=[DateTime]::UtcNow.AddMinutes(20)
function Record([string]$item,[string]$state) {
    $line="$(Get-Date -Format s) $item $state"
    Add-Content -LiteralPath $report -Value $line -Encoding UTF8
    $states[$item]=$state
    $states | ConvertTo-Json | Set-Content -LiteralPath $summary -Encoding UTF8
    Write-Host $line
}
function Active {
    $text=& "$env:windir\System32\powercfg.exe" /getactivescheme
    if($LASTEXITCODE -ne 0 -or $text -notmatch '[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}') {throw 'active'}
    $Matches[0]
}
if($power){
    try{
        $before=Active
        $schemes=Get-CimInstance -Namespace root/cimv2/power -ClassName Win32_PowerPlan
        $ids=@($schemes | Where-Object {$_.InstanceID.Contains($power) -or ($power -eq 'Nexus Gaming' -and $_.ElementName -eq $power)})
        if($ids.Count -ne 1 -or $ids[0].InstanceID -notmatch '\{([a-f0-9-]{36})\}') {throw 'unsupported'}
        $id=[guid]$Matches[1]
        Record power-before $before
        & "$env:windir\System32\powercfg.exe" /setactive $id
        if($LASTEXITCODE -ne 0 -or (Active) -ne $id.ToString()){throw 'unconfirmed'}
        Record power confirmed
    }catch{Record power pending}
}
if($vendor){
    try{
        $found=@(Get-CimInstance Win32_VideoController | Where-Object {$_.PNPDeviceID -like "PCI\VEN_$vendor*"})
        if($found.Count){Record gpu manual-model-and-package-review}else{Record gpu absent-skipped}
    }catch{Record gpu unknown-skipped}
}
foreach($name in $removals){
    try{
        $items=@(Get-AppxPackage -Name $name | Where-Object {$_.Name -eq $name})
        if(!$items.Count){Record $name absent;continue}
        if($items.Count -ne 1 -or $items[0].NonRemovable -ne $false -or $items[0].IsFramework -ne $false -or
            $items[0].IsResourcePackage -ne $false -or $items[0].SignatureKind -ne 'Store') {throw 'protected'}
        $dependent=Get-AppxPackage | Where-Object {$_.Dependencies.Name -contains $name}
        if($dependent){throw 'dependency'}
        Remove-AppxPackage -Package $items[0].PackageFullName -ErrorAction Stop
        if(Get-AppxPackage -Name $name){throw 'unconfirmed'}
        Record $name removed-current-user
    }catch{Record $name pending}
}
function Invoke-Winget([string]$arguments,[int]$timeout){
    $p=Start-Process -FilePath $exe -ArgumentList $arguments -NoNewWindow -PassThru
    try{
        if(!$p.WaitForExit($timeout)){ $script:busy=$true; throw 'still active' }
        return $p.ExitCode
    }finally{$p.Dispose()}
}
$busy=$false
if($apps.Count -and ![Net.NetworkInformation.NetworkInterface]::GetIsNetworkAvailable()){
    foreach($id in $apps){Record $id offline}
}elseif($apps.Count){
    try{
        $desktop=Get-AppxPackage -Name Microsoft.DesktopAppInstaller | Where-Object {$_.PublisherId -eq '8wekyb3d8bbwe' -and $_.SignatureKind -in 'Store','System'}
        $exe=Join-Path $desktop.InstallLocation winget.exe
        if((Get-AuthenticodeSignature -LiteralPath $exe).Status -ne 'Valid'){throw 'WinGet'}
        $i=0
        foreach($id in $apps){
            if($busy -or [DateTime]::UtcNow -gt $until){Record $id deferred;continue}
            $i++
            Write-Progress -Activity "Nexus $i / $($apps.Count)" -Status $id -PercentComplete (100*($i-1)/$apps.Count)
            $common="--id $id --exact --source winget --disable-interactivity --accept-source-agreements"
            try{
                Record $id checking
                $rc=Invoke-Winget "list $common" 25000
                if($rc -eq 0){Record $id present;continue}
                # APPINSTALLER_CLI_ERROR_NO_APPLICATIONS_FOUND. Never install after a failed query.
                if($rc -ne -1978335212){Record $id query-failed;continue}
                Record $id installing
                for($try=1;$try -le 2;$try++){
                    $rc=Invoke-Winget "install $common --silent --no-upgrade --accept-package-agreements" 150000
                    $check=Invoke-Winget "list $common" 25000
                    if($check -eq 0){break}
                    if($check -ne -1978335212 -or $rc -in 3010,1641){throw 'pending verification'}
                    if($try -eq 2 -or $rc -eq 0){throw 'unverified'}
                    Start-Sleep -Seconds 4
                }
                Record $id verified
            }catch{Record $id pending}
        }
        Write-Progress -Activity Nexus -Completed
    }catch{
        foreach($id in $apps){if($states[$id] -eq 'waiting'){Record $id deferred}}
        Record WinGet unavailable-resume-later
    }
}
if($nexus){
    try{
        if(![Environment]::Is64BitOperatingSystem -or $busy){throw 'unsupported'}
        $repo='https://api.github.com/repos/Gustavoxzz/Nexus/releases'
        $r=Invoke-RestMethod "$repo/latest" -TimeoutSec 20 -MaximumRedirection 0
        if($r.draft -or $r.prerelease -or $r.tag_name -cnotmatch '^v([0-9]+\.[0-9]+\.[0-9]+)$'){throw 'tag'}
        $version=[version]$Matches[1]
        $existing=Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Nexus.Windows.x64_is1' -ErrorAction SilentlyContinue
        if($existing -and [version]$existing.DisplayVersion -ge $version){Record Nexus present;return}
        $name="Nexus-Setup-$version-x64.exe"
        $asset=@($r.assets | Where-Object {$_.name -ceq $name})
        if($asset.Count -ne 1 -or $asset[0].digest -notmatch '^sha256:[a-f0-9]{64}$' -or
            $asset[0].browser_download_url -cne "https://github.com/Gustavoxzz/Nexus/releases/download/v$version/$name"){throw 'source'}
        # Never execute an unsigned installer automatically.
        if(!$admin){throw 'manual'}
        $file=Join-Path "$env:windir\Logs" ("Nexus-"+[guid]::NewGuid().ToString('N')+".exe")
        try{
            Invoke-WebRequest -UseBasicParsing $asset[0].browser_download_url -OutFile $file -TimeoutSec 100
            if((Get-Item $file).Length -ne $asset[0].size -or
               "sha256:$((Get-FileHash $file -Algorithm SHA256).Hash)" -ne $asset[0].digest){throw 'digest'}
            $sig=Get-AuthenticodeSignature $file
            if($sig.Status -ne 'Valid'){Record Nexus unsigned-or-untrusted-manual-review}
            else{Record Nexus publisher-pinning-required}
        }finally{if(Test-Path -LiteralPath $file){Remove-Item -LiteralPath $file}}
    }catch{Record Nexus pending}
}
Record queue review-results
