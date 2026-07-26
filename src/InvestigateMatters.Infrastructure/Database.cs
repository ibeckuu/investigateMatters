using InvestigateMatters.Application;
using InvestigateMatters.Domain;
using Microsoft.EntityFrameworkCore;

namespace InvestigateMatters.Infrastructure;

public sealed class InvestigateDbContext(DbContextOptions<InvestigateDbContext> options)
    : DbContext(options)
{
    public DbSet<SalesPerson> SalesPersons => Set<SalesPerson>();
    public DbSet<Item> Items => Set<Item>();
    public DbSet<InvestigateMatter> InvestigateMatters => Set<InvestigateMatter>();
    public DbSet<ItemHandling> ItemHandlings => Set<ItemHandling>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var sales = modelBuilder.Entity<SalesPerson>();
        sales.ToTable("salesPersons");
        sales.HasKey(x => x.SalesPersonId);
        sales.Property(x => x.SalesPersonId).HasColumnName("salesPersonID").ValueGeneratedOnAdd();
        sales.Property(x => x.KanjiLast).HasColumnName("kanjiLast").HasMaxLength(32).IsRequired();
        sales.Property(x => x.KanjiFirst).HasColumnName("kanjiFirst").HasMaxLength(32).IsRequired();
        sales.Property(x => x.KanaLast).HasColumnName("kanaLast").HasMaxLength(32).IsRequired();
        sales.Property(x => x.KanaFirst).HasColumnName("kanaFirst").HasMaxLength(32).IsRequired();
        sales.Ignore(x => x.KanjiFullName);
        sales.Ignore(x => x.KanaFullName);

        var items = modelBuilder.Entity<Item>();
        items.ToTable("items");
        items.HasKey(x => x.ItemNumber);
        items.Property(x => x.ItemNumber).HasColumnName("itemNumber").ValueGeneratedNever();
        items.Property(x => x.Description).HasColumnName("description").HasMaxLength(32).IsRequired();

        var matters = modelBuilder.Entity<InvestigateMatter>();
        matters.ToTable("investigateMatters");
        matters.HasKey(x => x.MatterId);
        matters.Property(x => x.MatterId).HasColumnName("matterID").ValueGeneratedOnAdd();
        matters.Property(x => x.SalesPersonId).HasColumnName("salesPerson");
        matters.Property(x => x.CustomerName).HasColumnName("customerName").HasMaxLength(32).IsRequired();
        matters.Property(x => x.ComplaintSheetNumber).HasColumnName("complaintSheetNumber").HasMaxLength(32);
        matters.Property(x => x.TecAcceptNumber).HasColumnName("tecAcceptNumber").HasMaxLength(32);
        matters.Property(x => x.Task).HasColumnName("task").HasMaxLength(32);
        matters.Property(x => x.ItemNumber).HasColumnName("itemNumber");
        matters.Property(x => x.EntryDate).HasColumnName("entryDate").HasColumnType("TEXT");
        matters.Property(x => x.DueDate).HasColumnName("dueDate").HasColumnType("TEXT");
        matters.Property(x => x.ReceiveDate).HasColumnName("receiveDate").HasColumnType("TEXT");
        matters.Property(x => x.FirstActionDate).HasColumnName("firstActionDate").HasColumnType("TEXT");
        matters.Property(x => x.FirstAction).HasColumnName("firstAction").HasMaxLength(128);
        matters.Property(x => x.Situation).HasColumnName("situation").HasMaxLength(128);
        matters.Property(x => x.ComplaintNumber).HasColumnName("complaintNumber");
        matters.Property(x => x.ComplaintOpenDate).HasColumnName("complaintOpenDate").HasColumnType("TEXT");
        matters.Property(x => x.LtdShippingDate).HasColumnName("LtdShippingDate").HasColumnType("TEXT");
        matters.Property(x => x.LtdAnswerDate).HasColumnName("LtdAnswerDate").HasColumnType("TEXT");
        matters.Property(x => x.LtdAnswer).HasColumnName("LtdAnswer").HasMaxLength(128);
        matters.Property(x => x.IsClosed).HasColumnName("isClosed").HasDefaultValue(false);
        matters.HasOne(x => x.SalesPerson).WithMany()
            .HasForeignKey(x => x.SalesPersonId).OnDelete(DeleteBehavior.Restrict);
        matters.HasOne(x => x.Item).WithMany()
            .HasForeignKey(x => x.ItemNumber).OnDelete(DeleteBehavior.Restrict);
        matters.HasIndex(x => new { x.EntryDate, x.MatterId });
        matters.HasIndex(x => new { x.IsClosed, x.EntryDate, x.MatterId });
        matters.HasIndex(x => x.SalesPersonId);
        matters.HasIndex(x => x.ItemNumber);

        var handlings = modelBuilder.Entity<ItemHandling>();
        handlings.ToTable("itemHandling");
        handlings.HasKey(x => x.HandlingId);
        handlings.Property(x => x.HandlingId).HasColumnName("handlingID").ValueGeneratedOnAdd();
        handlings.Property(x => x.EntryDate).HasColumnName("entryDate").HasColumnType("TEXT");
        handlings.Property(x => x.ReceiveDate).HasColumnName("receiveDate").HasColumnType("TEXT");
        handlings.Property(x => x.SalesPersonId).HasColumnName("salesPerson");
        handlings.Property(x => x.ItemNumber).HasColumnName("itemNumber");
        handlings.Property(x => x.ReceiveQty).HasColumnName("receiveQty").HasDefaultValue(0);
        handlings.Property(x => x.AfQty).HasColumnName("AfQty").HasDefaultValue(0);
        handlings.Property(x => x.IsClosed).HasColumnName("isClosed").HasDefaultValue(false);
        handlings.Property(x => x.HandlingDate).HasColumnName("handlingDate").HasColumnType("TEXT");
        handlings.Property(x => x.ReturnToSalesQty).HasColumnName("returnToSalesQty").HasDefaultValue(0);
        handlings.Property(x => x.ReturnToWarehouseQty).HasColumnName("returnToWarehouseQty").HasDefaultValue(0);
        handlings.Property(x => x.ReturnToLtdQty).HasColumnName("returnToLtdQty").HasDefaultValue(0);
        handlings.Property(x => x.ScrapeQty).HasColumnName("scrapeQty").HasDefaultValue(0);
        handlings.Property(x => x.HandlingDetail).HasColumnName("handlingDetail").HasMaxLength(256);
        handlings.HasOne(x => x.SalesPerson).WithMany()
            .HasForeignKey(x => x.SalesPersonId).OnDelete(DeleteBehavior.Restrict);
        handlings.HasOne(x => x.Item).WithMany()
            .HasForeignKey(x => x.ItemNumber).OnDelete(DeleteBehavior.Restrict);
        handlings.HasIndex(x => new { x.EntryDate, x.HandlingId });
        handlings.HasIndex(x => new { x.IsClosed, x.EntryDate, x.HandlingId });
        handlings.HasIndex(x => x.SalesPersonId);
        handlings.HasIndex(x => x.ItemNumber);
    }
}

public sealed class InvestigateDbContextFactory(string databasePath)
{
    public string DatabasePath { get; } = Path.GetFullPath(databasePath);

    public InvestigateDbContext Create()
    {
        var directory = Path.GetDirectoryName(DatabasePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var options = new DbContextOptionsBuilder<InvestigateDbContext>()
            .UseSqlite($"Data Source={DatabasePath};Foreign Keys=True;Default Timeout=5")
            .EnableDetailedErrors()
            .Options;
        return new InvestigateDbContext(options);
    }
}

public sealed class DatabaseInitializer(InvestigateDbContextFactory factory) : IDatabaseInitializer
{
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await using var db = factory.Create();
        await db.Database.EnsureCreatedAsync(cancellationToken);
        await db.Database.ExecuteSqlRawAsync("PRAGMA foreign_keys = ON;", cancellationToken);
        await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode = WAL;", cancellationToken);
    }
}

public static class AppPaths
{
    public static string RootDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "InvestigateMatters");

    public static string DatabasePath => Path.Combine(RootDirectory, "Data", "investigate-matters.db");
    public static string BackupDirectory => Path.Combine(RootDirectory, "Backups");
}

public sealed record ApplicationServices(
    IInvestigateMatterService Matters,
    IItemHandlingService Handlings,
    IMasterDataService Masters,
    IExcelExportService ExcelExport,
    IExcelImportService ExcelImport,
    IDatabaseInitializer DatabaseInitializer);

public static class ApplicationComposition
{
    public static ApplicationServices Create(string? databasePath = null)
    {
        var factory = new InvestigateDbContextFactory(databasePath ?? AppPaths.DatabasePath);
        return new ApplicationServices(
            new InvestigateMatterService(factory),
            new ItemHandlingService(factory),
            new MasterDataService(factory),
            new ExcelExportService(factory),
            new ExcelImportService(factory),
            new DatabaseInitializer(factory));
    }
}
