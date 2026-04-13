using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Proj_OmniLink;

public static class ProfileManager
{
    private static readonly string FolderPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "OmniLink");
    private static readonly string FilePath = Path.Combine(FolderPath, "nodes.json");

    public static void SaveProfiles(List<FtpProfile> profiles)
    {
        if (!Directory.Exists(FolderPath)) Directory.CreateDirectory(FolderPath);

        foreach (var p in profiles)
        {
            if (!string.IsNullOrEmpty(p.Password) && !p.Password.StartsWith("ENC:"))
            {
                // Šifrování hesla pomocí DPAPI
                var data = Encoding.UTF8.GetBytes(p.Password);
                var encrypted = ProtectedData.Protect(data, null, DataProtectionScope.CurrentUser);
                p.Password = "ENC:" + Convert.ToBase64String(encrypted);
            }
        }

        File.WriteAllText(FilePath, JsonSerializer.Serialize(profiles));
    }

    public static List<FtpProfile> LoadProfiles()
    {
        if (!File.Exists(FilePath)) return new List<FtpProfile>();

        var json = File.ReadAllText(FilePath);
        var profiles = JsonSerializer.Deserialize<List<FtpProfile>>(json) ?? new List<FtpProfile>();

        foreach (var p in profiles)
        {
            if (p.Password.StartsWith("ENC:"))
            {
                // Dešifrování hesla
                var encrypted = Convert.FromBase64String(p.Password.Substring(4));
                var decrypted = ProtectedData.Unprotect(encrypted, null, DataProtectionScope.CurrentUser);
                p.Password = Encoding.UTF8.GetString(decrypted);
            }
        }
        return profiles;
    }
}