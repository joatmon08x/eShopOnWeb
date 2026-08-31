using System.Text.RegularExpressions;

namespace Microsoft.eShopWeb.AcceptanceTests.Support;

public static class HtmlHelpers
{
    public const string TokenTag = "__RequestVerificationToken";

    public static string GetRequestVerificationToken(string html)
    {
        const string pattern = @"name=""__RequestVerificationToken"" type=""hidden"" value=""([-A-Za-z0-9+=/\\_]+?)""";
        return RegexSearch(pattern, html);
    }

    public static string GetBasketItemId(string html)
    {
        const string pattern = @"name=""Items\[0\].Id"" value=""(\d+)""";
        return RegexSearch(pattern, html);
    }

    private static string RegexSearch(string pattern, string input)
    {
        var match = Regex.Match(input, pattern);
        if (!match.Success || match.Groups.Count < 2)
        {
            throw new InvalidOperationException($"Pattern not found in HTML: {pattern}");
        }

        return match.Groups[1].Value;
    }
}
