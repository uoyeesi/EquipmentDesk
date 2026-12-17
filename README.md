# Equipment desk

[![Build and test](https://github.com/uoyeesi/EquipmentDesk/actions/workflows/ci.yml/badge.svg)](https://github.com/uoyeesi/EquipmentDesk/actions/workflows/ci.yml)

A small ASP.NET Core MVC app for lending out shared equipment: what there is, who has it, and when it is due back.

This is a demonstration project. The equipment, the teams and the loans are made up, and one button puts the data back to how it started.

## What it does

- **Dashboard.** A count for each status, and what is due back next.
- **Equipment list.** Search, filter by status and sort by any column. The settings are kept in the address, so a filtered list can be bookmarked or shared.
- **Item pages.** The details of one item, its loan history, and the actions that fit its state: check out, mark as returned, send for repair, back in service.
- **Forms.** Add and edit equipment, with any problem shown beside the field it belongs to.
- **3D pictures.** Each item has a small model you can turn with the mouse, touch or arrow keys.
- **Sign-in.** Only someone signed in can see the equipment or change anything. Register with a name and a password.

## Decisions worth pointing out

- **The rules live in one place.** `Item` decides what may happen to it. Checking out an item that is already out, or returning one that is not on loan, is refused by the item itself, whatever a controller asks. The form rules are plain functions in the same library.
- **Overdue is worked out, never stored.** An item is overdue when its open loan is past its due date, so the answer is always right for today and no nightly job is needed to keep it so.
- **A form that succeeds redirects.** Refreshing the page afterwards never repeats the action.
- **Every form carries a token.** A request without it is refused, and a test checks that.
- **The address is not trusted.** Anyone can type anything after the question mark, so unknown filters and sort orders fall back to the defaults.
- **The date is something the app asks for.** It comes from a `TimeProvider`, which lets the tests fix the day and check "due in 2 days" exactly.
- **The database changes through migrations.** The picture column was added by a second migration, and the sign-in tables by a third, without losing the data already there.
- **Sign-in through ASP.NET Core Identity.** Identity stores passwords as slow hashes and counts wrong tries. `AccountController` and its views are written for this app, so the sign-in pages look like the rest of it and the code can be read in one place.
- **Every page is closed unless it says otherwise.** `Program.cs` requires a signed-in user for all controllers at once. Only signing in, registering and the pages for errors and missing addresses are marked `[AllowAnonymous]`, so a new page cannot be left open by forgetting an attribute.
- **The same answer for a wrong name and a wrong password.** And signing in with a name that has no sign-in still checks the password against a made-up one, so the time taken does not give away which names exist.
- **Five wrong passwords lock a sign-in for 15 minutes.** Even the right password is refused until then.
- **Signing out is a form, not a link.** A link could be followed by another site's page; a form carries the token, like every other form here.
- **The 3D viewer uses no library.** It is one file of plain JavaScript and WebGL, with models built from boxes and cylinders. A browser without WebGL simply goes without the pictures.

## Run it

You need the [.NET 11 SDK](https://dotnet.microsoft.com/download). Nothing else has to be installed; the database is a SQLite file created on first start.

```
git clone https://github.com/uoyeesi/EquipmentDesk.git
cd EquipmentDesk
dotnet run --project src/EquipmentDesk.Web
```

Open the address it prints, and register. Registering signs you in.

## Settings

In `src/EquipmentDesk.Web/appsettings.json`:

| Setting | What it does |
| --- | --- |
| `SignIn:AllowRegistration` | `true` (the default) lets anyone who can reach the app register. Set it to `false` to stop new sign-ins. The first sign-in can always be made, so a new copy of the app is never locked to everyone. |

## Tests

```
dotnet test
```

There are two sets. The first checks the rules by themselves: what can be checked out, returned or repaired, the form rules, and the search and sorting. The second starts the whole app in memory and uses its pages the way a browser would: it signs in, reads the pages, fills in forms and follows the redirects. It also checks that every page sends a visitor to sign in, and that a sign-in locks after five wrong tries. Both run on every push.

## How it is put together

| Folder | What it is |
| --- | --- |
| `src/EquipmentDesk.Core` | The rules. Plain C# with no dependencies: `Item`, `Loan`, the form rules and the list logic. |
| `src/EquipmentDesk.Web` | The ASP.NET Core MVC site, the database (Entity Framework Core with SQLite) and the 3D viewer. |
| `tests/EquipmentDesk.Tests` | xUnit tests for the rules. |
| `tests/EquipmentDesk.Web.Tests` | xUnit tests that run the pages, sign-in included. |

## Limits of this demo

- Everyone signed in can do everything. There are no roles, so anyone who registers can lend out equipment or reset the data.
- There is no password reset. The app keeps no email address, so it has no way to check who is asking. A forgotten password means a new sign-in.
- The lock after five wrong tries is per name. Someone who knows a name can keep it locked by guessing wrong on purpose.
- It is not meant to be put on the internet as it is. That would need HTTPS, a real database server, and registration closed or limited.
- The list is filtered and sorted in memory. That suits a few dozen items; a large table would do it in the database.
- The 3D models are simple shapes, not realistic renders, and the viewer is checked by hand rather than by the tests here.

## License

MIT. See [LICENSE](LICENSE).

Built by [Kevin Sokoli](https://uoyeesi.github.io).