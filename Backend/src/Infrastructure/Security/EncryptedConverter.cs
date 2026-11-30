// =============================================================================
// FILE    : EncryptedConverter.cs
// LAYER   : Infrastructure -> Security
// PURPOSE : EF Core ValueConverter that transparently encrypts a property when
//           saving and decrypts it when reading.
// USAGE   : in an IEntityTypeConfiguration:
//             builder.Property(e => e.NationalId)
//                    .HasConversion(new EncryptedConverter<string>());
// WHY     : Sensitive data is encrypted at rest without changing Domain code.
//           Note: encrypted columns cannot be searched/sorted in SQL.
// =============================================================================
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Infrastructure.Security;

public sealed class EncryptedConverter<T> : ValueConverter<T, string>
{
    public EncryptedConverter()
        : base(
            v => SerializeAndEncrypt(v),
            v => DecryptAndDeserialize(v))
    {
    }

    private static string SerializeAndEncrypt(T value)
    {
        if (Equals(value, default(T)))
        {
            return null!;
        }

        string json = JsonSerializer.Serialize(value);
        return EncryptionService.Encrypt(json);
    }

    private static T DecryptAndDeserialize(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return default!;
        }

        string json = EncryptionService.Decrypt(value);
        return JsonSerializer.Deserialize<T>(json)!;
    }
}
