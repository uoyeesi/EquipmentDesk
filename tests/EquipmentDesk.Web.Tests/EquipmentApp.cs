using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EquipmentDesk.Web.Tests;

/// <summary>
/// Starts the real app in memory for one test class: the same pages, routing,
/// sign-in and database code, with two things swapped. The database is a throwaway
/// file, and the date is fixed, so results do not depend on the day the tests run.
/// </summary>
public class EquipmentApp : WebApplicationFactory<Program>
{
    /// <summary>The day it always is in these tests.</summary>
    public static readonly DateOnly Today = new(2026, 12, 14);

    private readonly string _databasePath =
        Path.Combine(Path.GetTempPath(), $"equipmentdesk-tests-{Guid.NewGuid():N}.db");

    /// <summary>The settings this copy of the app starts with. A subclass can add to them.</summary>
    protected virtual Dictionary<string, string?> Settings()
    {
        return new Dictionary<string, string?>
        {
            ["ConnectionStrings:Equipment"] = $"Data Source={_databasePath}",
        };
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var settings = Settings();
        foreach (var (key, value) in settings)
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(settings));

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(new FixedClock(Today));
        });
    }

    /// <summary>
    /// A client that behaves like a browser: it keeps cookies. It does not
    /// follow redirects by itself, so a test can see that one happened.
    /// </summary>
    public HttpClient Browser()
    {
        return CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
        });
    }

    /// <summary>A browser that has just registered a new sign-in, and so is signed in.</summary>
    public async Task<HttpClient> SignedInBrowser()
    {
        var browser = Browser();
        var response = await browser.Register(Pages.NewName());
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return browser;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing)
        {
            return;
        }

        // Let go of the database file, then remove it.
        SqliteConnection.ClearAllPools();
        foreach (var path in new[] { _databasePath, _databasePath + "-shm", _databasePath + "-wal" })
        {
            try
            {
                File.Delete(path);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }

    private sealed class FixedClock : TimeProvider
    {
        private readonly DateTimeOffset _now;

        public FixedClock(DateOnly today)
        {
            _now = new DateTimeOffset(today.Year, today.Month, today.Day, 12, 0, 0, TimeSpan.Zero);
        }

        public override DateTimeOffset GetUtcNow() => _now;

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}

/// <summary>The same app with registration closed in its settings.</summary>
public class ClosedEquipmentApp : EquipmentApp
{
    protected override Dictionary<string, string?> Settings()
    {
        var settings = base.Settings();
        settings["SignIn:AllowRegistration"] = "false";
        return settings;
    }
}
