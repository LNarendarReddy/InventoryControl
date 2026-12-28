using System.Security.Cryptography;
using System.Text;

namespace NSRetail.Web.Api.Core;

/// <summary>Produces the same stored value as Utility.Encrypt in the Windows app, so both use the same users.</summary>
public class PasswordCipher
{
    private readonly byte[] key;
    private readonly byte[] iv;

    public PasswordCipher(IConfiguration configuration)
    {
        string? passphrase = configuration["PasswordCipher:Passphrase"], salt = configuration["PasswordCipher:SaltHex"];
        if (string.IsNullOrEmpty(passphrase) || string.IsNullOrEmpty(salt))
            throw new InvalidOperationException("PasswordCipher is missing in appsettings.Local.json. See appsettings.Local.example.json.");
#pragma warning disable SYSLIB0041 // The stored passwords depend on this older derivation.
        using var derive = new PasswordDeriveBytes(passphrase, Convert.FromHexString(salt));
        key = derive.GetBytes(32);
        iv = derive.GetBytes(16);
#pragma warning restore SYSLIB0041
    }

    public string Encrypt(string value)
    {
        using var aes = Aes.Create();
        aes.Key = key;
        return Convert.ToBase64String(aes.EncryptCbc(Encoding.UTF8.GetBytes(value), iv));
    }
}