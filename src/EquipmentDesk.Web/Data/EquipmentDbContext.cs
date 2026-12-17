using EquipmentDesk.Core;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EquipmentDesk.Web.Data;

/// <summary>
/// The equipment and its loans, and the sign-in tables that ASP.NET Core
/// Identity adds (AspNetUsers and the rest). The AddSignIn migration made those.
/// </summary>
public class EquipmentDbContext : IdentityDbContext<IdentityUser>
{
    public EquipmentDbContext(DbContextOptions<EquipmentDbContext> options) : base(options)
    {
    }

    public DbSet<Item> Items => Set<Item>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Identity's tables first: it sets up their keys and indexes itself.
        base.OnModelCreating(modelBuilder);

        var item = modelBuilder.Entity<Item>();
        item.ToTable("Items");
        item.Property(i => i.Name).HasMaxLength(ItemRules.NameMax).IsRequired();
        item.Property(i => i.Category).HasMaxLength(40).IsRequired();
        item.Property(i => i.Location).HasMaxLength(ItemRules.LocationMax).IsRequired();
        item.Property(i => i.Notes).HasMaxLength(ItemRules.NotesMax).IsRequired();
        item.Property(i => i.Shape).HasMaxLength(20).IsRequired().HasDefaultValue(Catalog.DefaultShape);

        // Store the status as a word, so the table can be read by eye.
        item.Property(i => i.Status).HasConversion<string>().HasMaxLength(20);

        // Worked out from the loans, not stored.
        item.Ignore(i => i.CurrentLoan);

        item.HasMany(i => i.Loans)
            .WithOne()
            .HasForeignKey(l => l.ItemId)
            .OnDelete(DeleteBehavior.Cascade);

        var loan = modelBuilder.Entity<Loan>();
        loan.ToTable("Loans");
        loan.Property(l => l.Team).HasMaxLength(40).IsRequired();
        loan.Ignore(l => l.IsOpen);
    }
}