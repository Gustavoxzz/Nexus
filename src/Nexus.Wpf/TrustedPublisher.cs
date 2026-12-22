namespace ResetExplode;

/// <summary>Somente nomes de assinante explicitamente reconhecidos são aceitos.</summary>
public static class TrustedPublisher
{
    public static bool IsAllowed(string vendor, string? commonName)
    {
        if (string.IsNullOrWhiteSpace(commonName)) return false;
        string[] names = vendor switch
        {
            "NVIDIA" => ["NVIDIA Corporation", "NVIDIA"],
            "AMD" => ["Advanced Micro Devices, Inc.", "Advanced Micro Devices, Inc", "Advanced Micro Devices"],
            "CORSAIR" => ["Corsair Memory, Inc.", "Corsair Gaming, Inc.", "Corsair Components, Inc."],
            _ => []
        };
        return names.Any(name => string.Equals(name, commonName.Trim(), StringComparison.OrdinalIgnoreCase));
    }
    public static bool IsOfficialDownload(string vendor, Uri? uri)
    {
        if (uri is null || uri.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(uri.UserInfo)) return false;
        string domain = vendor switch { "NVIDIA" => "nvidia.com", "AMD" => "amd.com", _ => "" };
        return domain.Length > 0 && (string.Equals(uri.IdnHost, domain, StringComparison.OrdinalIgnoreCase) || uri.IdnHost.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase));
    }
}
