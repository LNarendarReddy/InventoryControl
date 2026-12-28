using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;

namespace NSRetail.Web.Api.Core;

/// <summary>
/// Reads the settings that deploy\Install.ps1 encrypted with Windows (DPAPI). They can be decrypted only on the computer
/// that encrypted them, so no key is needed in the code or in Git.
/// </summary>
public static class ProtectedSettings
{
    private const string Prefix = "dpapi:";

    [SupportedOSPlatform("windows")]
    public static void AddDecryptedValues(this ConfigurationManager configuration)
    {
        var values = configuration.AsEnumerable().Where(entry => entry.Value?.StartsWith(Prefix) == true)
            .ToDictionary(entry => entry.Key, entry => (string?)Encoding.UTF8.GetString(ProtectedData.Unprotect(
                Convert.FromBase64String(entry.Value![Prefix.Length..]), null, DataProtectionScope.LocalMachine)));
        configuration.AddInMemoryCollection(values);
    }
}