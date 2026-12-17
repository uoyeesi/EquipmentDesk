namespace EquipmentDesk.Web.Models;

/// <summary>What the sign-in form sends back.</summary>
public class LoginForm
{
    public string? Name { get; set; }
    public string? Password { get; set; }

    /// <summary>Keep the sign-in after the browser is closed.</summary>
    public bool Remember { get; set; }

    /// <summary>The page someone was trying to open before they were asked to sign in.</summary>
    public string? ReturnUrl { get; set; }
}

/// <summary>What the registration form sends back.</summary>
public class RegisterForm
{
    public string? Name { get; set; }
    public string? Password { get; set; }

    /// <summary>The password typed a second time.</summary>
    public string? Again { get; set; }
}
