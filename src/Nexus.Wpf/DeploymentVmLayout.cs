using System.IO;
using S=Schneegans.Unattend;

namespace ResetExplode;

// Session only. The upstream library owns the partition, format, DISM and boot scripts.
// A selector in the guest is necessary because the normal generated selector also accepts real disks.
internal sealed record DeploymentVmLayout(S.PartitionLayout Layout,int SystemMiB,int? RecoveryMiB,
    int MinimumGiB,int MaximumGiB,bool Confirmed)
{
    internal S.UnattendedPartitionSettings Build()
    {
        if(!Confirmed||!Enum.IsDefined(Layout)||SystemMiB is <300 or >4096||
           RecoveryMiB is <1000 or >8192||MinimumGiB<64||MaximumGiB<MinimumGiB||
           MaximumGiB>(Layout==S.PartitionLayout.GPT?4000:2047))
            throw new InvalidDataException("Confirme a VM e confira os intervalos de tamanho das partições e do disco.");
        // No arbitrary index, command, diskpart or free-form input. Fail closed on WMI errors,
        // multiple disks, an unrecognized hypervisor, an occupied drive letter or a firmware mismatch.
        var selector=FormattableString.Invariant($$"""
            Option Explicit
            Dim wmi, computers, machine, disks, disk, shell, firmware, fs, capacity
            Set wmi = GetObject("winmgmts:\\.\root\cimv2")
            Set computers = wmi.InstancesOf("Win32_ComputerSystem")
            If computers.Count <> 1 Then WScript.Quit 1
            For Each machine In computers
              If IsNull(machine.Manufacturer) Then WScript.Quit 1
              If UCase(Trim(machine.Manufacturer)) <> "QEMU" Then WScript.Quit 1
            Next
            Set shell = CreateObject("WScript.Shell")
            If shell.Run("wpeutil.exe UpdateBootInfo", 0, True) <> 0 Then WScript.Quit 1
            firmware = shell.RegRead("HKLM\SYSTEM\CurrentControlSet\Control\PEFirmwareType")
            If firmware <> 1 And firmware <> 2 Then WScript.Quit 1
            If firmware <> {{(Layout==S.PartitionLayout.GPT?2:1)}} And {{(Layout==S.PartitionLayout.Automatic?"False":"True")}} Then WScript.Quit 1
            Set fs = CreateObject("Scripting.FileSystemObject")
            If fs.DriveExists("S") Or fs.DriveExists("W") Or fs.DriveExists("R") Then WScript.Quit 1
            Set disks = wmi.InstancesOf("Win32_DiskDrive")
            If disks.Count <> 1 Then WScript.Quit 1
            For Each disk In disks
              If IsNull(disk.Model) Or IsNull(disk.Index) Or IsNull(disk.Partitions) Or IsNull(disk.Size) Then WScript.Quit 1
              If IsNull(disk.InterfaceType) Or IsNull(disk.MediaType) Then WScript.Quit 1
              If UCase(Trim(disk.Model)) <> "QEMU HARDDISK" Then WScript.Quit 1
              If disk.InterfaceType <> "IDE" And disk.InterfaceType <> "SCSI" Then WScript.Quit 1
              If disk.MediaType <> "Fixed hard disk media" Then WScript.Quit 1
              If disk.Index <> 0 Or disk.Partitions <> 0 Then WScript.Quit 1
              capacity = CDbl(disk.Size) / 1073741824
              If capacity < {{MinimumGiB}} Or capacity > {{MaximumGiB}} Then WScript.Quit 1
              WScript.Echo "0"
              WScript.Quit 0
            Next
            WScript.Quit 1
            """);
        return new(new S.ScriptTargetDiskSettings(selector),Layout,
            RecoveryMiB.HasValue?S.RecoveryMode.Partition:S.RecoveryMode.None,SystemMiB,RecoveryMiB??1000);
    }
}
