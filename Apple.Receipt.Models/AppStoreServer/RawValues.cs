#nullable enable

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.Serialization;

namespace Apple.Receipt.Models.AppStoreServer
{
    /// <summary>
    /// Conversions between the values Apple sends and their typed form. A value that cannot be converted, for example an
    /// enum value added by Apple after this library was released, converts to null; the raw value stays available.
    /// </summary>
    internal static class RawValues
    {
        public static TEnum? ToEnum<TEnum>(string? raw) where TEnum : struct, Enum =>
            raw is not null && StringEnum<TEnum>.ByValue.TryGetValue(raw, out var value) ? value : null;

        public static TEnum? ToEnum<TEnum>(int? raw) where TEnum : struct, Enum
        {
            if (raw is null)
            {
                return null;
            }

            var value = (TEnum)Enum.ToObject(typeof(TEnum), raw.Value);
            return Enum.IsDefined(typeof(TEnum), value) ? value : null;
        }

        public static string ToRaw<TEnum>(TEnum value) where TEnum : struct, Enum =>
            StringEnum<TEnum>.ByEnum.TryGetValue(value, out var raw)
                ? raw
                : throw new ArgumentOutOfRangeException(nameof(value), value, $"Undefined {typeof(TEnum).Name} value.");

        public static DateTimeOffset? ToDate(long? milliseconds)
        {
            if (milliseconds is null)
            {
                return null;
            }

            try
            {
                return DateTimeOffset.FromUnixTimeMilliseconds(milliseconds.Value);
            }
            catch (ArgumentOutOfRangeException)
            {
                return null;
            }
        }

        public static long? ToRaw(DateTimeOffset? date) => date?.ToUnixTimeMilliseconds();

        public static Guid? ToGuid(string? raw) =>
            raw is not null && Guid.TryParseExact(raw, "D", out var value) ? value : null;

        private static class StringEnum<TEnum> where TEnum : struct, Enum
        {
            public static readonly Dictionary<string, TEnum> ByValue = new Dictionary<string, TEnum>(StringComparer.Ordinal);
            public static readonly Dictionary<TEnum, string> ByEnum = new Dictionary<TEnum, string>();

            static StringEnum()
            {
                foreach (var field in typeof(TEnum).GetFields(BindingFlags.Public | BindingFlags.Static))
                {
                    var raw = field.GetCustomAttribute<EnumMemberAttribute>()?.Value ?? field.Name;
                    var value = (TEnum)field.GetValue(null)!;
                    ByValue[raw] = value;
                    ByEnum[value] = raw;
                }
            }
        }
    }
}
