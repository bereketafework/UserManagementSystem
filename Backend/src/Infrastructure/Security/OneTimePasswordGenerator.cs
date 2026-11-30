// =============================================================================
// FILE    : OneTimePasswordGenerator.cs
// LAYER   : Infrastructure -> Security
// PURPOSE : Generates cryptographically random 12-character one-time passwords
//           combining uppercase, lowercase, digits, and safe symbols.
// =============================================================================
using System.Security.Cryptography;
using Application.Abstractions.Interfaces;

namespace Infrastructure.Security;

public sealed class OneTimePasswordGenerator : IOneTimePasswordGenerator
{
    private const string Upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
    private const string Lower = "abcdefghijkmnpqrstuvwxyz";
    private const string Digits = "23456789";
    private const string Symbols = "!@#$%^&*";
    private const string All = Upper + Lower + Digits + Symbols;
    private const int Length = 12;

    public string Generate()
    {
        char[] chars = new char[Length];
        chars[0] = PickChar(Upper);
        chars[1] = PickChar(Lower);
        chars[2] = PickChar(Digits);
        chars[3] = PickChar(Symbols);

        for (int i = 4; i < Length; i++)
        {
            chars[i] = PickChar(All);
        }

        RandomNumberGenerator.Shuffle(chars.AsSpan());
        return new string(chars);
    }

    private static char PickChar(string alphabet) =>
        alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)];
}
