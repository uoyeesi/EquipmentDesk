using System.Net;
using Xunit;

namespace EquipmentDesk.Web.Tests;

/// <summary>With "SignIn:AllowRegistration" set to false.</summary>
public class ClosedRegistrationTests : IClassFixture<ClosedEquipmentApp>
{
    private readonly ClosedEquipmentApp _app;

    public ClosedRegistrationTests(ClosedEquipmentApp app)
    {
        _app = app;
    }

    // One test, because the order matters: the first sign-in, then the rest.
    [Fact]
    public async Task Only_the_first_sign_in_can_be_made_so_a_new_copy_is_never_locked_to_everyone()
    {
        var first = _app.Browser();
        Assert.Equal("/", Pages.Where(await first.Register(Pages.NewName())).AbsolutePath);

        var second = _app.Browser();
        Assert.Contains("Registration is closed", await second.GetStringAsync("/Account/Register"));
        Assert.DoesNotContain("/Account/Register", await second.GetStringAsync("/Account/Login"));

        var name = Pages.NewName();
        var sent = await second.PostForm("/Account/Login", "/Account/Register",
            ("Name", name), ("Password", Pages.Password), ("Again", Pages.Password));
        Assert.Equal(HttpStatusCode.OK, sent.StatusCode);
        Assert.Contains("Registration is closed", await sent.Content.ReadAsStringAsync());
        Assert.Contains("That name and password do not match.", await (await second.SignIn(name)).Content.ReadAsStringAsync());
    }
}
