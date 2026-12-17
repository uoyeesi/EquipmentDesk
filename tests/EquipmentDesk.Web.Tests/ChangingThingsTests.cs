using System.Net;
using Xunit;

namespace EquipmentDesk.Web.Tests;

/// <summary>
/// Pages that change things. Each test adds its own item to work on, so the
/// tests do not depend on each other or on the order they run in. Each test
/// signs in first, with a sign-in of its own.
/// </summary>
public class ChangingThingsTests : IClassFixture<EquipmentApp>, IAsyncLifetime
{
    private readonly EquipmentApp _app;
    private HttpClient _browser = null!;

    public ChangingThingsTests(EquipmentApp app)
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

    // Adds an item through the real form and returns its number.
    private async Task<int> Add(string name, string shape = "box")
    {
        var response = await _browser.PostForm("/Equipment/Create", "/Equipment/Create",
            ("Name", name), ("Category", "Office"), ("Location", "Test shelf"), ("Notes", ""), ("Shape", shape));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var address = response.Headers.Location!.OriginalString;
        return int.Parse(address[(address.LastIndexOf('/') + 1)..]);
    }

    private Task<string> PageFor(int id)
    {
        return _browser.GetStringAsync($"/Equipment/Details/{id}");
    }

    [Fact]
    public async Task A_form_sent_without_its_token_is_refused()
    {
        var response = await _browser.PostAsync("/Equipment/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Name"] = "Sneaked in",
            ["Category"] = "Office",
            ["Location"] = "Nowhere",
        }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.DoesNotContain("Sneaked in", await _browser.GetStringAsync("/Equipment"));
    }

    [Fact]
    public async Task An_empty_form_comes_back_with_its_problems()
    {
        var response = await _browser.PostForm("/Equipment/Create", "/Equipment/Create",
            ("Name", ""), ("Category", ""), ("Location", ""), ("Notes", ""), ("Shape", "box"));
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Nothing was saved.", html);
        Assert.Contains("Enter a name.", html);
        Assert.Contains("Choose a category.", html);
        Assert.Contains("Enter where it is kept.", html);
    }

    [Fact]
    public async Task A_new_item_is_saved_and_shown_with_its_picture()
    {
        var id = await Add("Test tripod", "ladder");

        var html = await PageFor(id);

        Assert.Contains("Test tripod", html);
        Assert.Contains("was added.", html);
        Assert.Contains("status-available", html);
        Assert.Contains("data-shape=\"ladder\"", html);
    }

    [Fact]
    public async Task Checking_out_and_returning_an_item_keeps_its_history()
    {
        var id = await Add("Test camera");

        var out1 = await _browser.PostForm($"/Equipment/Details/{id}", $"/Equipment/CheckOut/{id}",
            ("Loan.Team", "Finance team"), ("Loan.DueBack", "2026-12-21"));
        var onLoan = await PageFor(id);

        Assert.Equal(HttpStatusCode.Redirect, out1.StatusCode);
        Assert.Contains("status-onloan", onLoan);
        Assert.Contains("Finance team", onLoan);
        Assert.Contains("Dec 21, 2026", onLoan);
        Assert.Contains("Still out", onLoan);

        var back = await _browser.PostForm($"/Equipment/Details/{id}", $"/Equipment/Return/{id}");
        var returned = await PageFor(id);

        Assert.Equal(HttpStatusCode.Redirect, back.StatusCode);
        Assert.Contains("status-available", returned);
        Assert.Contains("<td>Finance team</td>", returned);
        Assert.DoesNotContain("Still out", returned);
    }

    [Fact]
    public async Task A_due_date_in_the_past_is_refused()
    {
        var id = await Add("Test cable");

        var response = await _browser.PostForm($"/Equipment/Details/{id}", $"/Equipment/CheckOut/{id}",
            ("Loan.Team", "Finance team"), ("Loan.DueBack", "2026-12-01"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("The due date cannot be in the past.", await response.Content.ReadAsStringAsync());
        Assert.Contains("status-available", await PageFor(id));
    }

    [Fact]
    public async Task A_check_out_with_nothing_chosen_names_both_problems()
    {
        var id = await Add("Test stand");

        var response = await _browser.PostForm($"/Equipment/Details/{id}", $"/Equipment/CheckOut/{id}",
            ("Loan.Team", ""), ("Loan.DueBack", ""));
        var html = await response.Content.ReadAsStringAsync();

        Assert.Contains("Choose who is borrowing it.", html);
        Assert.Contains("Enter the date it is due back.", html);
    }

    [Fact]
    public async Task An_item_on_loan_cannot_be_checked_out_again()
    {
        var id = await Add("Test speaker");
        await _browser.PostForm($"/Equipment/Details/{id}", $"/Equipment/CheckOut/{id}",
            ("Loan.Team", "Events team"), ("Loan.DueBack", "2026-12-20"));

        await _browser.PostForm($"/Equipment/Details/{id}", $"/Equipment/CheckOut/{id}",
            ("Loan.Team", "Finance team"), ("Loan.DueBack", "2026-12-22"));
        var html = await PageFor(id);

        Assert.Contains("That item is not available to check out.", html);
        Assert.Contains("Events team", html);
        Assert.DoesNotContain("Finance team</td>", html);
    }

    [Fact]
    public async Task An_item_can_go_for_repair_and_come_back()
    {
        var id = await Add("Test drill");

        await _browser.PostForm($"/Equipment/Details/{id}", $"/Equipment/SendForRepair/{id}");
        Assert.Contains("status-inrepair", await PageFor(id));

        await _browser.PostForm($"/Equipment/Details/{id}", $"/Equipment/Repaired/{id}");
        Assert.Contains("status-available", await PageFor(id));
    }

    [Fact]
    public async Task Editing_changes_the_details()
    {
        var id = await Add("Test lamp");

        var response = await _browser.PostForm($"/Equipment/Edit/{id}", $"/Equipment/Edit/{id}",
            ("Name", "Test floor lamp"), ("Category", "Facilities"), ("Location", "Lobby"), ("Notes", "Tall."), ("Shape", "box"));
        var html = await PageFor(id);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("Your changes were saved.", html);
        Assert.Contains("Test floor lamp", html);
        Assert.Contains("Lobby", html);
        Assert.Contains("Tall.", html);
    }

    [Fact]
    public async Task Resetting_puts_the_demo_data_back()
    {
        await Add("Test extra");

        var response = await _browser.PostForm("/", "/Home/Reset");
        var html = await _browser.GetStringAsync("/Equipment");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("Showing all 12 items.", html);
        Assert.DoesNotContain("Test extra", html);
    }
}
