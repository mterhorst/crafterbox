using CrafterBox.Interop.ImageMagick;
using System.Diagnostics.CodeAnalysis;
using System.Net.Mime;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CrafterBox.Models
{
    public sealed record DataUri(
        [property: JsonIgnore] MagickFormat MimeType,
        [property: JsonIgnore] string Data)
    {
        private const string s_prefix = "data:";
        private const string s_separator = ";base64,";

        [JsonConstructor]
        public DataUri(string dataUri) : this(ParseDataUri(dataUri)) { }

        public static DataUri FromBase64(string base64Data, MagickFormat mimeType) =>
            new(mimeType, base64Data);

        public override string ToString()
        {
            var mimeType = MimeType switch
            {
                MagickFormat.Jpeg => MediaTypeNames.Image.Jpeg,
                MagickFormat.Jpg => "image/jpg",
                MagickFormat.Png => MediaTypeNames.Image.Png,
                MagickFormat.Webp => MediaTypeNames.Image.Webp,
                _ => MediaTypeNames.Application.Octet
            };

            return $"{s_prefix}{mimeType}{s_separator}{Data}";
        }

        private static DataUri ParseDataUri(string dataUri)
        {
            if (!dataUri.StartsWith(s_prefix, StringComparison.OrdinalIgnoreCase))
                throw new FormatException($"Invalid data URI: missing '{s_prefix}' prefix.");

            var separatorIndex = dataUri.IndexOf(s_separator, s_prefix.Length, StringComparison.OrdinalIgnoreCase);
            if (separatorIndex < 0)
                throw new FormatException($"Invalid data URI: missing '{s_separator}' separator.");

            var mimeTypeStr = dataUri[s_prefix.Length..separatorIndex];
            var data = dataUri[(separatorIndex + s_separator.Length)..];

            var mimeType = mimeTypeStr switch
            {
                MediaTypeNames.Image.Jpeg => MagickFormat.Jpeg,
                "image/jpg" => MagickFormat.Jpg,
                MediaTypeNames.Image.Png => MagickFormat.Png,
                MediaTypeNames.Image.Webp => MagickFormat.Webp,
                _ => MagickFormat.Unknown
            };

            return new DataUri(mimeType, data);
        }

        [return: NotNullIfNotNull(nameof(dataUri))]
        public static implicit operator DataUri?(string? dataUri) => dataUri is not null ? new DataUri(dataUri) : null;

        [return: NotNullIfNotNull(nameof(dataUri))]
        public static implicit operator string?(DataUri? dataUri) => dataUri?.ToString();
    }

    public sealed class DataUriJsonConverter : JsonConverter<DataUri>
    {
        public override DataUri? Read(ref Utf8JsonReader reader,
                                      Type typeToConvert,
                                      JsonSerializerOptions options) =>
            reader.GetString();

        public override void Write(Utf8JsonWriter writer,
                                   DataUri? dataUri,
                                   JsonSerializerOptions options) =>
            writer.WriteStringValue(dataUri?.ToString());
    }
}
