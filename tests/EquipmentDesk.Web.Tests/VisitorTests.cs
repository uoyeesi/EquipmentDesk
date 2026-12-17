using System.Net;
using Xunit;

namespace EquipmentDesk.Web.Tests;

/// <summary>Someone who has not signed in: what they can open, and what they cannot.</summary>
public class VisitorTests : IClassFixture<EquipmentApp>
{
    private readonly EquipmentApp _app;

    public VisitorTests(EquipmentApp app)
    {
        _app = app;
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/Equipment")]
    [InlineData("/Equipment?status=Overdue")]
    [InlineData("/Equipment/Create")]
    [InlineData("/Equipment/Details/1")]
    public async Task Every_page_sends_a_visitor_to_sign_in_and_remembers_where_they_were_going(string page)
    {
        var response = await _app.Browser().GetAsync(page);

        var where = Pages.Where(response);
        Assert.Equal("/Account/Login", where.AbsolutePath);
        Assert.Equal("?ReturnUrl=" + page, Uri.UnescapeDataString(where.Query));
    }

    [Fact]
    public async Task A_visitor_cannot_add_lend_or_reset_and_nothing_changes()
    {
        var visitor = _app.Browser();
        foreach (var action in new[] { "/Equipment/Create", "/Equipment/CheckOut/1", "/Equipment/Return/1", "/Home/Reset" })
        {
            var response = await visitor.PostAsync(action, new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = "Sneaked in",
                ["Loan.Team"] = "Finance team",
            }));

            Assert.Equal("/Account/Login", Pages.Where(response).AbsolutePath);
        }

        var someone = await _app.SignedInBrowser();
        var dashboard = await someone.GetStringAsync("/");
        Assert.Contains("12 pieces of equipment", dashboard);
        Assert.Contains("On loan</span><span class=\"count-number\">5</span>", dashboard);
        Assert.DoesNotContain("Sneaked in", await someone.GetStringAsync("/Equipment"));
    }

    [Fact]
    public async Task The_sign_in_and_register_pages_are_open_to_everyone()
    {
        var visitor = _app.Browser();

        var signIn = await visitor.GetAsync("/Account/Login");
        var register = await visitor.GetAsync("/Account/Register");

        Assert.Equal(HttpStatusCode.OK, signIn.StatusCode);
        Assert.Equal(HttpStatusCode.OK, register.StatusCode);
        Assert.Contains("autocomplete=\"current-password\"", await signIn.Content.ReadAsStringAsync());
        Assert.Contains("autocomplete=\"new-password\"", await register.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task The_sign_in_page_shows_no_menu_and_no_data()
    {
        var html = await _app.Browser().GetStringAsync("/Account/Login");

        Assert.DoesNotContain(">Dashboard</a>", html);
        Assert.DoesNotContain("Projector", html);
    }

    [Fact]
    public async Task A_mistyped_address_is_explained_even_before_signing_in()
    {
        var response = await _app.Browser().GetAsync("/nowhere/at/all");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("That page is not here", await response.Content.ReadAsStringAsync());
    }
}
