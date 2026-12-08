#nullable enable

using System;
using System.Text;

namespace Apple.Receipt.Verificator.Services.Internal
{
    internal static class Base64Url
    {
        public static string Encode(ReadOnlySpan<byte> data) =>
            Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        /// <summary>
        /// Decodes unpadded base64url (RFC 7515 section 2). Returns null for any other character, padding or impossible length.
        /// </summary>
        public static byte[]? TryDecode(ReadOnlySpan<char> text)
        {
            if (text.Length % 4 == 1)
            {
                return null;
            }

            var builder = new StringBuilder(text.Length + 3);
            foreach (var c in text)
            {
                if (c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z' || c >= '0' && c <= '9')
                {
                    builder.Append(c);
                }
                else if (c == '-')
                {
                    builder.Append('+');
                }
                else if (c == '_')
                {
                    builder.Append('/');
                }
                else
                {
                    return null;
                }
            }

            builder.Append('=', (4 - text.Length % 4) % 4);
            var buffer = new byte[builder.Length / 4 * 3];
            return Convert.TryFromBase64String(builder.ToString(), buffer, out var written)
                ? buffer.AsSpan(0, written).ToArray()
                : null;
        }
    }
}
