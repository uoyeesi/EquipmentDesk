using System.Text.RegularExpressions;
using Xunit;

namespace EquipmentDesk.Web.Tests;

/// <summary>Small helpers for reading the pages the app sends back and filling in its forms.</summary>
public static class Pages
{
    /// <summary>The password every test sign-in uses.</summary>
    public const string Password = "correct horse battery";

    /// <summary>A name no other test has used.</summary>
    public static string NewName() => "user" + Guid.NewGuid().ToString("N")[..8];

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

    /// <summary>Where a redirect points, as a full address on this app.</summary>
    public static Uri Where(HttpResponseMessage response)
    {
        var status = (int)response.StatusCode;
        Assert.True(status >= 300 && status < 400, $"Expected a redirect, but the answer was {status}.");
        Assert.NotNull(response.Headers.Location);
        return new Uri(new Uri("https://localhost"), response.Headers.Location!);
    }

    /// <summary>Registers with the form, which also signs this browser in.</summary>
    public static Task<HttpResponseMessage> Register(this HttpClient browser, string name, string password = Password, string? again = null)
    {
        return browser.PostForm("/Account/Register", "/Account/Register",
            ("Name", name), ("Password", password), ("Again", again ?? password));
    }

    /// <summary>Signs in with the form.</summary>
    public static Task<HttpResponseMessage> SignIn(
        this HttpClient browser, string name, string password = Password, string? returnUrl = null, bool remember = false)
    {
        var fields = new List<(string Name, string Value)> { ("Name", name), ("Password", password) };
        if (returnUrl is not null)
        {
            fields.Add(("ReturnUrl", returnUrl));
        }

        if (remember)
        {
            fields.Add(("Remember", "true"));
        }

        return browser.PostForm("/Account/Login", "/Account/Login", fields.ToArray());
    }

    /// <summary>Signs out with the form in the sidebar.</summary>
    public static Task<HttpResponseMessage> SignOut(this HttpClient browser)
    {
        return browser.PostForm("/Equipment", "/Account/Logout");
    }

    /// <summary>True when the first text comes before the second on the page.</summary>
    public static bool ComesBefore(string html, string first, string second)
    {
        var a = html.IndexOf(first, StringComparison.Ordinal);
        var b = html.IndexOf(second, StringComparison.Ordinal);
        return a >= 0 && b >= 0 && a < b;
    }
}