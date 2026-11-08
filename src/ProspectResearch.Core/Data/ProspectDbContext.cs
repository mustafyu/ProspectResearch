using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ProspectResearch.Core.Accounts;
using ProspectResearch.Core.AI;
using ProspectResearch.Core.Collector;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Geo;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Nav;
using ProspectResearch.Core.Organisations;
using ProspectResearch.Core.Relevance;

namespace ProspectResearch.Core.Data;

/// <summary>
/// Describes our database for Entity Framework (EF) Core: which tables exist and where the file is.
/// Only code in the Data, Accounts, AI, Relevance, Events, Organisations, Nav, Collector and Geo folders should use this class directly.
/// </summary>
// ": IdentityUserContext<AppUser>" builds on EF's DbContext and adds the tables ASP.NET Core Identity
// needs for user accounts (AspNetUsers and a few small helper tables). We add our own tables below.
public class ProspectDbContext : IdentityUserContext<AppUser>
{
    // By default the database file lives in your user's AppData folder, e.g.
    // C:\Users\<you>\AppData\Local\ProspectResearch\prospects.db
    // It's outside the project, so it can never be committed, and it stays the same
    // no matter which folder you run the program from.
    public static readonly string DefaultDatabasePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ProspectResearch",
        "prospects.db");

    // The settings come from outside (which database, where). That's the standard EF Core way:
    // ASP.NET Core can then create the context itself, which Identity needs.
    public ProspectDbContext(DbContextOptions<ProspectDbContext> options) : base(options)
    {
    }

    // The "Companies" table. Each Company object is one row.
    // "=>" is a shortcut for a property that just returns something.
    public DbSet<Company> Companies => Set<Company>();

    // The "InviteCodes" table: one row per invite code.
    public DbSet<InviteCode> InviteCodes => Set<InviteCode>();

    // The "TriggerEvents" table: tenders, awards and other events the collector found (see Events/).
    public DbSet<TriggerEvent> TriggerEvents => Set<TriggerEvent>();

    // The "TenderBidders" table: everyone who bid on an award, from TED's award files (see Events/).
    public DbSet<TenderBidder> TenderBidders => Set<TenderBidder>();

    // The "Organisations" table: what Brønnøysund says about the winners and buyers (see Organisations/).
    public DbSet<Organisation> Organisations => Set<Organisation>();

    // The "SeenJobAds" table: the NAV job ads the collector has already checked (see Nav/).
    public DbSet<SeenJobAd> SeenJobAds => Set<SeenJobAd>();

    // The "KnownLeaders" table: the current daglig leder of each contractor we follow (see Organisations/).
    public DbSet<KnownLeader> KnownLeaders => Set<KnownLeader>();

    // The "FeedCursors" table: where each change feed was read up to (see Collector/).
    public DbSet<FeedCursor> FeedCursors => Set<FeedCursor>();

    // The "TenderChecks" table: the AI's answers about tenders the rules couldn't sort (see Relevance/).
    public DbSet<TenderCheck> TenderChecks => Set<TenderCheck>();

    // The "AiCalls" table: every call to Claude with its tokens and cost (see AI/AiSpending).
    public DbSet<AiCall> AiCalls => Set<AiCall>();

    // The "CollectorRuns" table: when each collection step last started and ended (see Collector/).
    public DbSet<CollectorRun> CollectorRuns => Set<CollectorRun>();

    // The "MunicipalityPoints" table: a point inside each municipality, for distances (see Geo/).
    public DbSet<MunicipalityPoint> MunicipalityPoints => Set<MunicipalityPoint>();

    /// <summary>
    /// The settings for our SQLite file. An empty path means the default location above.
    /// Used by everything that creates the context: the API, the console app and the repository.
    /// </summary>
    public static DbContextOptions<ProspectDbContext> CreateOptions(string? databasePath)
    {
        return new DbContextOptionsBuilder<ProspectDbContext>()
            .UseSqlite(ConnectionStringFor(databasePath))
            .Options;
    }

    /// <summary>
    /// The SQLite "connection string" (where the database file is) for a path. An empty path means the
    /// default location. Also makes sure the folder exists, before SQLite tries to create the file.
    /// </summary>
    public static string ConnectionStringFor(string? databasePath)
    {
        var path = string.IsNullOrWhiteSpace(databasePath) ? DefaultDatabasePath : databasePath;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        return $"Data Source={path}";
    }

    // EF calls this to ask "what do the tables look like?"
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Let Identity describe its user tables first. Without this line they'd be missing their keys.
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Company>(company =>
        {
            // The org number is unique for every company, so we use it as the key.
            // "c => c.OrgNumber" means "given a company c, use its OrgNumber".
            company.HasKey(c => c.OrgNumber);
        });

        modelBuilder.Entity<InviteCode>(invite =>
        {
            // An index makes looking codes up fast; IsUnique makes the database refuse duplicates.
            invite.HasIndex(i => i.Code).IsUnique();
        });

        modelBuilder.Entity<TriggerEvent>(e =>
        {
            // The same event must never be saved twice: the database refuses a second row with the same
            // source, source ID and contractor. EventStore looks events up by this too, so it's also fast.
            e.HasIndex(x => new { x.Source, x.SourceId, x.ContractorKey }).IsUnique();

            // Searches pick recent events, and later the events of one contractor: indexes make both fast.
            e.HasIndex(x => x.PublishedOn);
            e.HasIndex(x => x.ContractorOrgNumber);

            // Save the type as text ("OpenTender") instead of a number.
            e.Property(x => x.Type).HasConversion<string>();

            // SQLite doesn't remember that our times are UTC, so mark them as UTC again when they're read.
            e.Property(x => x.FirstSeenAt)
                .HasConversion(time => time, time => DateTime.SpecifyKind(time, DateTimeKind.Utc));
            e.Property(x => x.LastSeenAt)
                .HasConversion(time => time, time => DateTime.SpecifyKind(time, DateTimeKind.Utc));
        });

        modelBuilder.Entity<TenderBidder>(b =>
        {
            // The bidders of one notice are always read and replaced together: this index makes that fast.
            b.HasIndex(x => new { x.Source, x.SourceId });
            b.HasIndex(x => x.OrgNumber);
        });

        modelBuilder.Entity<Organisation>(o =>
        {
            // The org number is unique for every organisation, so it's the key (like Company's).
            o.HasKey(x => x.OrgNumber);
            o.Property(x => x.FetchedAt)
                .HasConversion(time => time, time => DateTime.SpecifyKind(time, DateTimeKind.Utc));
        });

        modelBuilder.Entity<SeenJobAd>(a =>
        {
            // NAV's ad ID is unique, so it's the key. The other index makes "where did we get to?" fast.
            a.HasKey(x => x.Uuid);
            a.HasIndex(x => x.FeedModifiedAt);
            a.Property(x => x.FeedModifiedAt)
                .HasConversion(time => time, time => DateTime.SpecifyKind(time, DateTimeKind.Utc));
            a.Property(x => x.SeenAt)
                .HasConversion(time => time, time => DateTime.SpecifyKind(time, DateTimeKind.Utc));
        });

        modelBuilder.Entity<KnownLeader>(l =>
        {
            l.HasKey(x => x.OrgNumber);
            l.Property(x => x.CheckedAt)
                .HasConversion(time => time, time => DateTime.SpecifyKind(time, DateTimeKind.Utc));
        });

        modelBuilder.Entity<MunicipalityPoint>(p =>
        {
            p.HasKey(x => x.Number);
        });

        modelBuilder.Entity<FeedCursor>(c =>
        {
            c.HasKey(x => x.Name);
            c.Property(x => x.Position)
                .HasConversion(time => time, time => DateTime.SpecifyKind(time, DateTimeKind.Utc));
        });

        modelBuilder.Entity<TenderCheck>(c =>
        {
            // One check per notice: the source and its ID together are the key.
            c.HasKey(x => new { x.Source, x.SourceId });
            // Save the kind as text ("Telecom") instead of a number.
            c.Property(x => x.Kind).HasConversion<string>();
            c.Property(x => x.CheckedAt)
                .HasConversion(time => time, time => DateTime.SpecifyKind(time, DateTimeKind.Utc));
        });

        modelBuilder.Entity<AiCall>(a =>
        {
            // The monthly limit adds up this month's calls: this index makes finding them fast.
            a.HasIndex(x => x.At);
            a.Property(x => x.At)
                .HasConversion(time => time, time => DateTime.SpecifyKind(time, DateTimeKind.Utc));
        });

        modelBuilder.Entity<CollectorRun>(r =>
        {
            r.HasKey(x => x.Step);
            // IsRunning and LastRunFailed are worked out from the times, not stored.
            r.Ignore(x => x.IsRunning);
            r.Ignore(x => x.LastRunFailed);
            // Mark the times as UTC again when they're read (SQLite forgets it).
            r.Property(x => x.StartedAt)
                .HasConversion(time => time, time => DateTime.SpecifyKind(time, DateTimeKind.Utc));
            r.Property(x => x.FinishedAt)
                .HasConversion(time => time, time => time == null ? null : DateTime.SpecifyKind(time.Value, DateTimeKind.Utc));
            r.Property(x => x.SucceededAt)
                .HasConversion(time => time, time => time == null ? null : DateTime.SpecifyKind(time.Value, DateTimeKind.Utc));
        });
    }
}
