using System.Net;
using Xunit;

namespace EquipmentDesk.Web.Tests;

/// <summary>
/// Pages that only show things. These tests change nothing, so they share one
/// copy of the demo data. Each test signs in first, with a sign-in of its own.
/// </summary>
public class ReadingPagesTests : IClassFixture<EquipmentApp>, IAsyncLifetime
{
    private readonly EquipmentApp _app;
    private HttpClient _browser = null!;

    public ReadingPagesTests(EquipmentApp app)
    {
        _app = app;
    }

    public async Task InitializeAsync()
    {
        _browser = await _app.SignedInBrowser();
    }

    public Task DisposeAsync()
    {
        return Task.CompletedTask;
    }

    [Fact]
    public async Task The_dashboard_counts_each_status()
    {
        var html = await _browser.GetStringAsync("/");

        Assert.Contains("12 pieces of equipment", html);
        Assert.Contains("Available</span><span class=\"count-number\">5</span>", html);
        Assert.Contains("On loan</span><span class=\"count-number\">5</span>", html);
        Assert.Contains("Overdue</span><span class=\"count-number\">2</span>", html);
        Assert.Contains("In repair</span><span class=\"count-number\">2</span>", html);
    }

    [Fact]
    public async Task The_dashboard_lists_what_is_due_back_soonest_first()
    {
        var html = await _browser.GetStringAsync("/");

        Assert.True(Pages.ComesBefore(html, "Loaner laptop, 14 inch", "Extension cord reel"));
        Assert.True(Pages.ComesBefore(html, "Extension cord reel", "Webcam kit"));
        Assert.Contains("3 days overdue", html);
        Assert.Contains("due today", html);
    }

    [Fact]
    public async Task The_list_shows_everything_by_default()
    {
        var html = await _browser.GetStringAsync("/Equipment");

        Assert.Contains("Showing all 12 items.", html);
        Assert.Contains("Step ladder", html);
        Assert.True(Pages.ComesBefore(html, "Conference speakerphone", "Webcam kit"));
    }

    [Theory]
    [InlineData("/Equipment?status=Overdue", "Showing 2 of 12 items.")]
    [InlineData("/Equipment?status=OnLoan", "Showing 5 of 12 items.")]
    [InlineData("/Equipment?q=laptop", "Showing 2 of 12 items.")]
    [InlineData("/Equipment?status=Available&q=laptop", "Showing 1 of 12 items.")]
    [InlineData("/Equipment?q=submarine", "Showing 0 of 12 items.")]
    public async Task Filters_and_search_narrow_the_list(string address, string summary)
    {
        var html = await _browser.GetStringAsync(address);

        Assert.Contains(summary, html);
    }

    [Fact]
    public async Task Sorting_by_due_date_changes_the_order()
    {
        var html = await _browser.GetStringAsync("/Equipment?sort=due");

        Assert.True(Pages.ComesBefore(html, "Loaner laptop, 14 inch", "Extension cord reel"));
        Assert.True(Pages.ComesBefore(html, "Webcam kit", "Conference speakerphone"));
        Assert.Contains("aria-sort=\"ascending\"", html);
    }

    [Fact]
    public async Task Nonsense_in_the_address_is_ignored()
    {
        var html = await _browser.GetStringAsync("/Equipment?status=Stolen&sort=price&dir=sideways");

        Assert.Contains("Showing all 12 items.", html);
    }

    [Fact]
    public async Task An_item_page_shows_its_loan_and_its_picture()
    {
        var id = Pages.IdOf(await _browser.GetStringAsync("/Equipment"), "Projector");

        var html = await _browser.GetStringAsync($"/Equipment/Details/{id}");

        Assert.Contains("Training team", html);
        Assert.Contains("due in 2 days", html);
        Assert.Contains("data-shape=\"projector\"", html);
        Assert.Contains("Mark as returned", html);
    }

    [Theory]
    [InlineData("/Equipment/Details/99999")]
    [InlineData("/nowhere/at/all")]
    public async Task An_address_that_does_not_exist_gets_a_proper_page(string address)
    {
        var response = await _browser.GetAsync(address);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("That page is not here", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task The_add_form_offers_every_picture()
    {
        var html = await _browser.GetStringAsync("/Equipment/Create");

        Assert.Contains("Add equipment", html);
        foreach (var shape in EquipmentDesk.Core.Catalog.Shapes)
        {
            Assert.Contains($"value=\"{shape.Key}\"", html);
        }
    }
}