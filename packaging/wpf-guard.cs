// Compiled on Windows for the setup bootstrapper only (.NET Framework 4.x).
using System;
using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;
using Microsoft.Win32;

internal static class InstallGuard
{
    const string Key = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Nexus.Windows.x64_is1";
    static readonly SecurityIdentifier Admin = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
    static readonly SecurityIdentifier SystemAccount = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);
    static readonly SecurityIdentifier Users = new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null);

    static void Check(FileSystemInfo entry)
    {
        entry.Refresh();
        if ((entry.Attributes & FileAttributes.ReparsePoint) != 0) throw new IOException("link");
        var dir = entry as DirectoryInfo;
        FileSystemSecurity acl = dir == null ? (FileSystemSecurity)((FileInfo)entry).GetAccessControl() : dir.GetAccessControl();
        var owner = acl.GetOwner(typeof(SecurityIdentifier));
        if (!Admin.Equals(owner) && !SystemAccount.Equals(owner)) throw new UnauthorizedAccessException("owner");
        foreach (FileSystemAccessRule rule in acl.GetAccessRules(true, true, typeof(SecurityIdentifier)))
        {
            if (rule.AccessControlType != AccessControlType.Allow || Admin.Equals(rule.IdentityReference) ||
                SystemAccount.Equals(rule.IdentityReference)) continue;
            if ((rule.FileSystemRights & ~(FileSystemRights.ReadAndExecute | FileSystemRights.Synchronize)) != 0)
                throw new UnauthorizedAccessException("acl");
        }
        if (dir != null) foreach (var sub in dir.EnumerateFileSystemInfos()) Check(sub);
    }

    static int Main(string[] args)
    {
        try
        {
            string path = args[0];
            string alternative = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Nexus");
            if (!String.Equals(path, @"C:\Nexus", StringComparison.OrdinalIgnoreCase) &&
                !String.Equals(path, alternative, StringComparison.OrdinalIgnoreCase)) return 2;
            var dir = new DirectoryInfo(path);
            using (var key = Registry.LocalMachine.OpenSubKey(Key))
            {
                if (key != null)
                {
                    if (!String.Equals(((string)key.GetValue("InstallLocation")).TrimEnd('\\'), path, StringComparison.OrdinalIgnoreCase)) return 3;
                    if (!dir.GetAccessControl().AreAccessRulesProtected) return 4;
                    Check(dir);
                    return 0;
                }
            }
            if (File.Exists(path)) return 5;
            // Reuse only an empty folder with the same protection after uninstall.
            if (dir.Exists)
            {
                if ((dir.Attributes & FileAttributes.ReparsePoint) != 0 ||
                    !dir.GetAccessControl().AreAccessRulesProtected || dir.GetFileSystemInfos().Length != 0) return 5;
                Check(dir);
                return 0;
            }
            var acl = new DirectorySecurity();
            acl.SetAccessRuleProtection(true, false);
            acl.SetOwner(Admin);
            foreach (var id in new[] { Admin, SystemAccount, Users })
                acl.AddAccessRule(new FileSystemAccessRule(id, id == Users ? FileSystemRights.ReadAndExecute : FileSystemRights.FullControl,
                    InheritanceFlags.ObjectInherit | InheritanceFlags.ContainerInherit, PropagationFlags.None, AccessControlType.Allow));
            dir.Create(acl);
            if (!dir.GetAccessControl().AreAccessRulesProtected) return 6;
            Check(dir);
            return 0;
        }
        catch (UnauthorizedAccessException e) { return e.Message == "owner" ? 8 : e.Message == "acl" ? 9 : 10; }
        catch (IOException e) { return e.Message == "link" ? 11 : 12; }
        catch (Exception e) { return e.HResult; }
    }
}
