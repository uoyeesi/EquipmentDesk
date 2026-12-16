using EquipmentDesk.Core;
using Microsoft.EntityFrameworkCore;

namespace EquipmentDesk.Web.Data;

/// <summary>Loads and saves equipment. The rules live in EquipmentDesk.Core.</summary>
public class EquipmentStore
{
    private readonly EquipmentDbContext _db;
    private readonly TimeProvider _clock;

    public EquipmentStore(EquipmentDbContext db, TimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    /// <summary>Today's date where the app is running.</summary>
    public DateOnly Today => DateOnly.FromDateTime(_clock.GetLocalNow().DateTime);

    /// <summary>Brings the database up to date, and adds the demo data the first time.</summary>
    public async Task PrepareAsync()
    {
        await _db.Database.MigrateAsync();

        if (!await _db.Items.AnyAsync())
        {
            _db.Items.AddRange(DemoData.Create(Today));
            await _db.SaveChangesAsync();
        }
    }

    /// <summary>Every item with its loans, by name.</summary>
    public async Task<List<Item>> AllAsync()
    {
        return await _db.Items
            .AsNoTracking()
            .Include(i => i.Loans)
            .OrderBy(i => i.Name)
            .ToListAsync();
    }
    /// <summary>Puts the demo back the way it started, with dates set from today.</summary>
    public async Task ResetAsync()
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();

        await _db.Set<Loan>().ExecuteDeleteAsync();
        await _db.Items.ExecuteDeleteAsync();

        _db.Items.AddRange(DemoData.Create(Today));
        await _db.SaveChangesAsync();

        await transaction.CommitAsync();
    }
    /// <summary>One item with its loans, or null if there is no such item.</summary>
    public async Task<Item?> FindAsync(int id)
    {
        return await _db.Items
            .Include(i => i.Loans)
            .FirstOrDefaultAsync(i => i.Id == id);
    }
    public async Task AddAsync(Item item)
    {
        _db.Items.Add(item);
        await _db.SaveChangesAsync();
    }

    /// <summary>Saves the changes made to items that were loaded with FindAsync.</summary>
    public async Task SaveAsync()
    {
        await _db.SaveChangesAsync();
    }
}
