using System.Text.RegularExpressions;

namespace PetProject.API.Common.Extensions;

public static partial class StringExtensions
{
    public static string ToDisplayName(this string value)
    {
        return SplitCamelCaseRegex().Replace(value, " $1");
    }


    [GeneratedRegex("(?<!^)([A-Z])")]
    private static partial Regex SplitCamelCaseRegex();
}