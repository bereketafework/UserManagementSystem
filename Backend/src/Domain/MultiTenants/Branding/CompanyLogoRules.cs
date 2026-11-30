// =============================================================================
// FILE    : CompanyLogoRules.cs
// LAYER   : Domain -> MultiTenants -> Branding
// PURPOSE : The single definition of an acceptable company logo:
//             - content type image/png, image/jpeg, image/webp or image/svg+xml
//             - 1 byte .. 512 KB
//             - the REAL bytes must match the declared type:
//                 PNG  89 50 4E 47 0D 0A 1A 0A
//                 JPEG FF D8 FF
//                 WEBP "RIFF" ???? "WEBP"
//                 SVG  UTF-8 text whose root element (after an optional BOM,
//                      XML declaration, comments, DOCTYPE and whitespace) is
//                      <svg, with no <script, <foreignObject, <!ENTITY,
//                      javascript: URL (also when hidden behind character
//                      references / whitespace) or on*= event handler.
// WHY     : The validator (400 keyed "File") and CompanyBrandingEntity.SetLogo
//           (invariant guard) share these rules, so they can never disagree.
//           The declared content type comes from the client and is never
//           trusted on its own.
// =============================================================================
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Domain.MultiTenants.Branding;

public static partial class CompanyLogoRules
{
    public const int MaxSizeBytes = 512 * 1024;
    public const int ContentTypeMaxLength = 50;

    public const string PngContentType = "image/png";
    public const string JpegContentType = "image/jpeg";
    public const string WebpContentType = "image/webp";
    public const string SvgContentType = "image/svg+xml";

    public const string InvalidFileMessage = "Logo must be a PNG, JPEG, WEBP or SVG image up to 512 KB.";
    public const string EmptyFileMessage = "The logo file is empty. " + InvalidFileMessage;
    public const string TooLargeMessage = "The logo file is larger than 512 KB. " + InvalidFileMessage;
    public const string UnsafeSvgMessage =
        "SVG logos must not contain scripts, event handlers, javascript: links or embedded HTML.";

    private const int RegexTimeoutMilliseconds = 1000;
    private const string ReplacementCharacter = "�";

    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    public static IReadOnlyList<string> AllowedContentTypes { get; } =
        [PngContentType, JpegContentType, WebpContentType, SvgContentType];

    private static ReadOnlySpan<byte> PngSignature => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private static ReadOnlySpan<byte> JpegSignature => [0xFF, 0xD8, 0xFF];

    // "image/PNG; charset=binary" -> "image/png"; null when nothing was declared.
    public static string? NormalizeContentType(string? contentType)
    {
        if (string.IsNullOrWhiteSpace(contentType))
        {
            return null;
        }

        string mediaType = contentType.Split(';', 2)[0].Trim();
        return mediaType.Length == 0 ? null : CultureInfo.InvariantCulture.TextInfo.ToLower(mediaType);
    }

    // Returns a human-readable reason when the file cannot be used as a logo, or null when it is acceptable.
    public static string? GetValidationError(ReadOnlySpan<byte> content, string? contentType)
    {
        if (content.IsEmpty)
        {
            return EmptyFileMessage;
        }

        if (content.Length > MaxSizeBytes)
        {
            return TooLargeMessage;
        }

        return NormalizeContentType(contentType) switch
        {
            PngContentType => content.StartsWith(PngSignature) ? null : NotValidImage("PNG"),
            JpegContentType => content.StartsWith(JpegSignature) ? null : NotValidImage("JPEG"),
            WebpContentType => IsWebp(content) ? null : NotValidImage("WEBP"),
            SvgContentType => GetSvgError(content),
            _ => InvalidFileMessage,
        };
    }

    private static string NotValidImage(string format) =>
        $"The logo file content is not a valid {format} image. {InvalidFileMessage}";

    private static bool IsWebp(ReadOnlySpan<byte> content) =>
        content.Length >= 12 && content[..4].SequenceEqual("RIFF"u8) && content.Slice(8, 4).SequenceEqual("WEBP"u8);

    private static string? GetSvgError(ReadOnlySpan<byte> content)
    {
        string text;
        try
        {
            text = StrictUtf8.GetString(content);
        }
        catch (DecoderFallbackException)
        {
            return NotValidImage("SVG");
        }

        if (ContainsUnsafeSvgContent(text))
        {
            return UnsafeSvgMessage;
        }

        return HasSvgRootElement(text) ? null : NotValidImage("SVG");
    }

    // Skips the optional BOM, XML declaration / processing instructions, comments, DOCTYPE and whitespace.
    private static bool HasSvgRootElement(string text)
    {
        ReadOnlySpan<char> rest = text.AsSpan().TrimStart('﻿').TrimStart();

        while (TrySkipPrologItem(ref rest))
        {
            rest = rest.TrimStart();
        }

        // "<svg ", "<svg>", "<svg/" or a prefixed root such as "<svg:svg".
        return rest.Length > 4
            && rest.StartsWith("<svg", StringComparison.OrdinalIgnoreCase)
            && (char.IsWhiteSpace(rest[4]) || rest[4] is '>' or '/' or ':');
    }

    private static bool TrySkipPrologItem(ref ReadOnlySpan<char> rest)
    {
        string? terminator = GetPrologItemTerminator(rest);
        if (terminator is null)
        {
            return false;
        }

        int end = rest.IndexOf(terminator, StringComparison.Ordinal);
        if (end < 0)
        {
            return false;
        }

        rest = rest[(end + terminator.Length)..];
        return true;
    }

    private static string? GetPrologItemTerminator(ReadOnlySpan<char> text)
    {
        if (text.StartsWith("<?", StringComparison.Ordinal))
        {
            return "?>";
        }

        if (text.StartsWith("<!--", StringComparison.Ordinal))
        {
            return "-->";
        }

        return text.StartsWith("<!DOCTYPE", StringComparison.OrdinalIgnoreCase) ? ">" : null;
    }

    private static bool ContainsUnsafeSvgContent(string text) =>
        text.Contains("<!ENTITY", StringComparison.OrdinalIgnoreCase)
        || DangerousElement().IsMatch(text)
        || EventHandlerAttribute().IsMatch(text)
        || ContainsJavaScriptUrl(text);

    // Browsers decode character references and ignore tabs / new lines inside URLs, so
    // "java&#x09;script&colon;" still runs. Normalise both before searching.
    private static bool ContainsJavaScriptUrl(string text)
    {
        string decoded = CharacterReference().Replace(text, DecodeCharacterReference);
        string compact = string.Concat(decoded.Where(ch => ch > ' '));

        return compact.Contains("javascript:", StringComparison.OrdinalIgnoreCase);
    }

    private static string DecodeCharacterReference(Match match)
    {
        Group dec = match.Groups["dec"];
        if (dec.Success)
        {
            return int.TryParse(dec.ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture, out int code)
                ? ToText(code)
                : ReplacementCharacter;
        }

        Group hex = match.Groups["hex"];
        if (hex.Success)
        {
            return int.TryParse(hex.ValueSpan, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int code)
                ? ToText(code)
                : ReplacementCharacter;
        }

        // Named references: &colon; -> ":"; &Tab; and &NewLine; are whitespace and dropped anyway.
        return string.Equals(match.Groups["name"].Value, "colon", StringComparison.OrdinalIgnoreCase) ? ":" : string.Empty;
    }

    private static string ToText(int codePoint) =>
        codePoint is > 0 and <= 0x10FFFF and not (>= 0xD800 and <= 0xDFFF)
            ? char.ConvertFromUtf32(codePoint)
            : ReplacementCharacter;

    // <script, <foreignObject - also namespace-prefixed, e.g. <svg:script.
    [GeneratedRegex("<(?:[a-z0-9_.-]+:)?(?:script|foreignobject)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeoutMilliseconds)]
    private static partial Regex DangerousElement();

    // onload=, onclick = , <svg/onload=... (attribute name starting with "on" followed by "=").
    [GeneratedRegex("""(?:^|[\s/"'])on[a-z]+\s*=""", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeoutMilliseconds)]
    private static partial Regex EventHandlerAttribute();

    [GeneratedRegex("&(?:#(?<dec>[0-9]+)|#x(?<hex>[0-9a-f]+)|(?<name>colon|tab|newline));?", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeoutMilliseconds)]
    private static partial Regex CharacterReference();
}
