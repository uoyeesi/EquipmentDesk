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

## Decisions worth pointing out

- **The rules live in one place.** `Item` decides what may happen to it. Checking out an item that is already out, or returning one that is not on loan, is refused by the item itself, whatever a controller asks. The form rules are plain functions in the same library.
- **Overdue is worked out, never stored.** An item is overdue when its open loan is past its due date, so the answer is always right for today and no nightly job is needed to keep it so.
- **A form that succeeds redirects.** Refreshing the page afterwards never repeats the action.
- **Every form carries a token.** A request without it is refused, and a test checks that.
- **The address is not trusted.** Anyone can type anything after the question mark, so unknown filters and sort orders fall back to the defaults.
- **The date is something the app asks for.** It comes from a `TimeProvider`, which lets the tests fix the day and check "due in 2 days" exactly.
- **The database changes through migrations.** The picture column was added by a second migration, without losing the data already there.
- **The 3D viewer uses no library.** It is one file of plain JavaScript and WebGL, with models built from boxes and cylinders. A browser without WebGL simply goes without the pictures.

## Run it

You need the [.NET 11 SDK](https://dotnet.microsoft.com/download). Nothing else has to be installed; the database is a SQLite file created on first start.

```
git clone https://github.com/uoyeesi/EquipmentDesk.git
cd EquipmentDesk
dotnet run --project src/EquipmentDesk.Web
```

Open the address it prints.

## Tests

```
dotnet test
```

There are two sets. The first checks the rules by themselves: what can be checked out, returned or repaired, the form rules, and the search and sorting. The second starts the whole app in memory and uses its pages the way a browser would: it reads them, fills in forms and follows the redirects. Both run on every push.

## How it is put together

| Folder | What it is |
| --- | --- |
| `src/EquipmentDesk.Core` | The rules. Plain C# with no dependencies: `Item`, `Loan`, the form rules and the list logic. |
| `src/EquipmentDesk.Web` | The ASP.NET Core MVC site, the database (Entity Framework Core with SQLite) and the 3D viewer. |
| `tests/EquipmentDesk.Tests` | xUnit tests for the rules. |
| `tests/EquipmentDesk.Web.Tests` | xUnit tests that run the pages. |

## Limits of this demo

- There is no sign-in. Anyone who can reach the app can change the data, so it is not meant to be put on the internet as it is.
- The list is filtered and sorted in memory. That suits a few dozen items; a large table would do it in the database.
- The 3D models are simple shapes, not realistic renders, and the viewer is checked by hand rather than by the tests here.

## License

MIT. See [LICENSE](LICENSE).

Built by [Kevin Sokoli](https://uoyeesi.github.io).