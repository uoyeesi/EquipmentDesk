using System.Text.RegularExpressions;
using Xunit;

namespace EquipmentDesk.Web.Tests;

/// <summary>Small helpers for reading the pages the app sends back and filling in its forms.</summary>
public static class Pages
{
    /// <summary>The hidden token every form carries. A form sent without it is refused.</summary>
    public static string Token(string html)
    {
        var match = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        Assert.True(match.Success, "The page has no form token.");
        return match.Groups[1].Value;
    }

    /// <summary>The number of an item, read from the link to it on a page.</summary>
    public static int IdOf(string html, string itemName)
    {
        var match = Regex.Match(html, "href=\"/Equipment/Details/(\\d+)\">" + Regex.Escape(itemName) + "</a>");
        Assert.True(match.Success, $"The page has no link to {itemName}.");
        return int.Parse(match.Groups[1].Value);
    }

    /// <summary>
    /// Sends a form the way a browser would: it opens the page that holds the
    /// form, takes the token from it, and posts the fields with that token.
    /// </summary>
    public static async Task<HttpResponseMessage> PostForm(
        this HttpClient browser, string pageWithTheForm, string action, params (string Name, string Value)[] fields)
    {
        var token = Token(await browser.GetStringAsync(pageWithTheForm));
        var pairs = fields
            .Select(field => new KeyValuePair<string, string>(field.Name, field.Value))
            .Append(new KeyValuePair<string, string>("__RequestVerificationToken", token));

        return await browser.PostAsync(action, new FormUrlEncodedContent(pairs));
    }

    /// <summary>True when the first text comes before the second on the page.</summary>
    public static bool ComesBefore(string html, string first, string second)
    {
        var a = html.IndexOf(first, StringComparison.Ordinal);
        var b = html.IndexOf(second, StringComparison.Ordinal);
        return a >= 0 && b >= 0 && a < b;
    }
}