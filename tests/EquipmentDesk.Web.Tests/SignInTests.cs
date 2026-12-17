using System.Net;
using Xunit;

namespace EquipmentDesk.Web.Tests;

/// <summary>Registering, signing in and out, and what keeps a sign-in safe.</summary>
public class SignInTests : IClassFixture<EquipmentApp>
{
    private readonly EquipmentApp _app;

    public SignInTests(EquipmentApp app)
    {
        _app = app;
    }

    // Registers a new name in a browser of its own, and gives the name back.
    private async Task<string> NewSignInAsync()
    {
        var name = Pages.NewName();
        await _app.Browser().Register(name);
        return name;
    }

    [Fact]
    public async Task Registering_signs_you_in_and_opens_the_dashboard()
    {
        var browser = _app.Browser();
        var name = Pages.NewName();

        var response = await browser.Register(name);

        Assert.Equal("/", Pages.Where(response).AbsolutePath);
        var html = await browser.GetStringAsync("/");
        Assert.Contains("<h1>Dashboard</h1>", html);
        Assert.Contains($"Signed in as <strong>{name}</strong>", html);
        Assert.Contains("You are registered and signed in.", html);
    }

    [Fact]
    public async Task The_right_name_and_password_sign_you_in()
    {
        var name = await NewSignInAsync();
        var browser = _app.Browser();

        var response = await browser.SignIn(name);

        Assert.Equal("/", Pages.Where(response).AbsolutePath);
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/")).StatusCode);
    }

    [Fact]
    public async Task The_name_is_not_fussy_about_capitals_or_spaces()
    {
        var name = await NewSignInAsync();

        var response = await _app.Browser().SignIn("  " + name.ToUpperInvariant() + " ");

        Assert.Equal("/", Pages.Where(response).AbsolutePath);
    }

    [Fact]
    public async Task A_wrong_password_and_an_unknown_name_get_the_same_answer()
    {
        var name = await NewSignInAsync();

        var wrongPassword = await _app.Browser().SignIn(name, "not the password at all");
        var unknownName = await _app.Browser().SignIn(Pages.NewName());

        foreach (var response in new[] { wrongPassword, unknownName })
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Contains("That name and password do not match.", await response.Content.ReadAsStringAsync());
        }
    }

    [Fact]
    public async Task An_empty_field_is_asked_for_by_name()
    {
        var response = await _app.Browser().SignIn(Pages.NewName(), "");

        Assert.Contains("Enter your name and your password.", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Five_wrong_tries_lock_the_sign_in_even_against_the_right_password()
    {
        var name = await NewSignInAsync();
        var browser = _app.Browser();

        for (var i = 0; i < 5; i++)
        {
            await browser.SignIn(name, "a wrong guess, again");
        }

        var response = await browser.SignIn(name);

        Assert.Contains("Too many wrong tries", await response.Content.ReadAsStringAsync());
        Assert.Equal("/Account/Login", Pages.Where(await browser.GetAsync("/")).AbsolutePath);
    }

    [Fact]
    public async Task After_signing_in_you_land_where_you_were_going()
    {
        var name = await NewSignInAsync();
        var browser = _app.Browser();
        var signInPage = Pages.Where(await browser.GetAsync("/Equipment/Create"));

        Assert.Contains("value=\"/Equipment/Create\"", await browser.GetStringAsync(signInPage.PathAndQuery));
        var response = await browser.SignIn(name, returnUrl: "/Equipment?status=Overdue");
        Assert.Equal("/Equipment?status=Overdue", Pages.Where(response).PathAndQuery);
    }

    [Theory]
    [InlineData("https://example.com/")]
    [InlineData("//example.com/")]
    [InlineData("/\\example.com")]
    public async Task You_are_never_sent_to_another_site_after_signing_in(string returnUrl)
    {
        var name = await NewSignInAsync();

        var response = await _app.Browser().SignIn(name, returnUrl: returnUrl);

        var where = Pages.Where(response);
        Assert.Equal("localhost", where.Host);
        Assert.Equal("/", where.AbsolutePath);
    }

    [Fact]
    public async Task Signing_out_ends_the_sign_in_and_says_so()
    {
        var browser = _app.Browser();
        await browser.Register(Pages.NewName());

        var response = await browser.SignOut();

        Assert.Equal("/Account/Login", Pages.Where(response).AbsolutePath);
        Assert.Contains("You are signed out.", await browser.GetStringAsync("/Account/Login"));
        Assert.Equal("/Account/Login", Pages.Where(await browser.GetAsync("/")).AbsolutePath);
    }

    [Fact]
    public async Task Signing_out_takes_a_form_not_a_link()
    {
        var browser = _app.Browser();
        await browser.Register(Pages.NewName());

        var link = await browser.GetAsync("/Account/Logout");

        Assert.NotEqual(HttpStatusCode.OK, link.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/")).StatusCode);
    }

    [Fact]
    public async Task A_name_can_only_be_registered_once_whatever_its_capitals()
    {
        var name = await NewSignInAsync();
        var browser = _app.Browser();

        var again = await browser.Register(name.ToUpperInvariant());

        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        Assert.Contains("That name is taken.", await again.Content.ReadAsStringAsync());
        Assert.Equal("/Account/Login", Pages.Where(await browser.GetAsync("/")).AbsolutePath);
    }

    [Theory]
    [InlineData("ab", Pages.Password, Pages.Password, "Choose a name of 3 to 30 characters.")]
    [InlineData("NEW", "short", "short", "Use at least 10 characters.")]
    [InlineData("NEW", Pages.Password, "something else entirely", "The two passwords are not the same.")]
    [InlineData("bad name!", Pages.Password, Pages.Password, "Use only letters, numbers")]
    [InlineData("samepassword1", "SamePassword1", "SamePassword1", "Choose a password that is different from your name.")]
    public async Task What_is_wrong_is_said_beside_the_field_and_nothing_is_saved(string name, string password, string again, string message)
    {
        if (name == "NEW")
        {
            name = Pages.NewName();
        }

        var browser = _app.Browser();

        var response = await browser.Register(name, password, again);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains(message, html);
        Assert.Contains("Nothing was saved.", html);
        Assert.DoesNotContain(password, html);
        Assert.Equal("/Account/Login", Pages.Where(await browser.GetAsync("/")).AbsolutePath);
    }

    [Fact]
    public async Task A_form_without_its_token_is_refused()
    {
        var response = await _app.Browser().PostAsync("/Account/Register", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Name"] = Pages.NewName(),
            ["Password"] = Pages.Password,
            ["Again"] = Pages.Password,
        }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task The_sign_in_cookie_is_closed_to_scripts_and_to_other_sites()
    {
        var name = await NewSignInAsync();

        var response = await _app.Browser().SignIn(name);

        var cookie = response.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("EquipmentDesk.SignIn=", StringComparison.Ordinal));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("expires=", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Keep_me_signed_in_makes_the_cookie_outlast_the_browser()
    {
        var name = await NewSignInAsync();

        var response = await _app.Browser().SignIn(name, remember: true);

        var cookie = response.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("EquipmentDesk.SignIn=", StringComparison.Ordinal));
        Assert.Contains("expires=", cookie, StringComparison.OrdinalIgnoreCase);
    }
}
