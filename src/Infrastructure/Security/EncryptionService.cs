// =============================================================================
// FILE    : EncryptionService.cs
// LAYER   : Infrastructure -> Security
// PURPOSE : AES encryption/decryption of strings (random IV prepended to the
//           cipher text, Base64 output).
// WHY     : Used to protect sensitive column values (e.g. dedicated tenant DB
//           credentials, personal data) through EncryptedConverter. Static so
//           EF Core value converters (which cannot use DI) can call it.
//           Initialised once at startup by SecurityConfiguration.
// =============================================================================
using System.Security.Cryptography;
using System.Text;

namespace Infrastructure.Security;

public static class EncryptionService
{
    private static readonly Lock KeyLock = new();
    private static byte[]? _key;

    public static void Initialize(string base64Key)
    {
        byte[] key = Convert.FromBase64String(base64Key);
        if (key.Length is not (16 or 24 or 32))
        {
            throw new InvalidOperationException("Encryption key must be 16, 24 or 32 bytes (Base64 encoded).");
        }

        lock (KeyLock)
        {
            _key = key;
        }
    }

    public static string Encrypt(string plainText)
    {
        if (string.IsNullOrEmpty(plainText) || _key is null)
        {
            return plainText;
        }

        using var aes = Aes.Create();
        aes.Key = _key;
        aes.GenerateIV();

        using ICryptoTransform encryptor = aes.CreateEncryptor();
        byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
        byte[] cipherBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);

        byte[] result = new byte[aes.IV.Length + cipherBytes.Length];
        Buffer.BlockCopy(aes.IV, 0, result, 0, aes.IV.Length);
        Buffer.BlockCopy(cipherBytes, 0, result, aes.IV.Length, cipherBytes.Length);

        return Convert.ToBase64String(result);
    }

    public static string Decrypt(string cipherText)
    {
        if (string.IsNullOrEmpty(cipherText) || _key is null)
        {
            return cipherText;
        }

        byte[] fullCipher = Convert.FromBase64String(cipherText);

        using var aes = Aes.Create();
        aes.Key = _key;

        byte[] iv = new byte[aes.BlockSize / 8];
        byte[] cipher = new byte[fullCipher.Length - iv.Length];
        Buffer.BlockCopy(fullCipher, 0, iv, 0, iv.Length);
        Buffer.BlockCopy(fullCipher, iv.Length, cipher, 0, cipher.Length);
        aes.IV = iv;

        using ICryptoTransform decryptor = aes.CreateDecryptor();
        byte[] plainBytes = decryptor.TransformFinalBlock(cipher, 0, cipher.Length);

        return Encoding.UTF8.GetString(plainBytes);
    }
}
