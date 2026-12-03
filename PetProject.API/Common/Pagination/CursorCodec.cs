using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;

namespace PetProject.API.Common.Pagination;

public static class CursorCodec
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);


    public static string Encode<T>(T value)
    {
        byte[] json = JsonSerializer.SerializeToUtf8Bytes(value, SerializerOptions);

        return WebEncoders.Base64UrlEncode(json);
    }


    public static bool TryDecode<T>(string cursor, [NotNullWhen(true)] out T? value)
    {
        try
        {
            byte[] json = WebEncoders.Base64UrlDecode(cursor);
            value = JsonSerializer.Deserialize<T>(json, SerializerOptions);

            return value is not null;
        }
        catch (FormatException)
        {
            value = default(T?);

            return false;
        }
        catch (JsonException)
        {
            value = default(T?);

            return false;
        }
    }
}