using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProspectResearch.Core.Accounts;
using ProspectResearch.Core.Data;

// No "namespace" line on purpose: the project is called ProspectResearch.Console, and a namespace with
// that name would make "Console.WriteLine" look for a ProspectResearch.Console class instead of .NET's Console.

/// <summary>
/// Admin commands for managing accounts from the terminal. Run them with "--" and the command name:
///   dotnet run --project src/ProspectResearch.Console -- create-admin
///   dotnet run --project src/ProspectResearch.Console -- create-invite
///   dotnet run --project src/ProspectResearch.Console -- list-invites
///   dotnet run --project src/ProspectResearch.Console -- reset-password
/// (The "--" tells dotnet that what follows is for our program, not for dotnet itself.)
/// Add "--database &lt;path&gt;" to use another database file than the default, e.g. a test database:
///   dotnet run --project src/ProspectResearch.Console -- create-invite --database C:\temp\test.db
/// </summary>
public static class AdminCommands
{
    public static async Task RunAsync(string[] args)
    {
        // null = no --database given: use the default database location.
        var databasePath = OptionValue(args, "--database");

        // Set up the same services the web API uses for accounts: database + Identity + our rules.
        var services = new ServiceCollection();
        services.AddLogging(); // Identity writes log messages, so it needs logging to exist
        services.AddAccounts(databasePath);

        // "using" cleans the services up when the command is done.
        // A "scope" is one unit of work: here, one command. It gets its own database connection.
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        // Make sure the database has the latest tables (including the new account tables).
        await scope.ServiceProvider.GetRequiredService<ProspectDbContext>().Database.MigrateAsync();

        var admin = scope.ServiceProvider.GetRequiredService<AccountAdminService>();

        switch (args[0])
        {
            case "create-admin":
                await CreateAdminAsync(admin);
                break;
            case "create-invite":
                await CreateInviteAsync(admin);
                break;
            case "list-invites":
                await ListInvitesAsync(admin);
                break;
            case "reset-password":
                await ResetPasswordAsync(admin);
                break;
            default:
                PrintHelp();
                break;
        }
    }

    private static async Task CreateAdminAsync(AccountAdminService admin)
    {
        Console.Write("Email: ");
        var email = ReadAnswer();
        Console.Write("Name: ");
        var name = ReadAnswer();
        Console.Write("Password (at least 10 characters): ");
        var password = ReadPassword();
        Console.Write("Same password again: ");
        var repeated = ReadPassword();

        if (password != repeated)
        {
            Console.WriteLine("The passwords don't match. Nothing was created.");
            return;
        }

        var problems = await admin.CreateAdminAsync(email, name, password);
        if (problems.Count == 0)
        {
            Console.WriteLine($"Admin account created for {email}.");
            return;
        }

        Console.WriteLine("The account wasn't created:");
        foreach (var problem in problems)
        {
            Console.WriteLine($"  - {problem}");
        }
    }

    private static async Task CreateInviteAsync(AccountAdminService admin)
    {
        Console.Write("Who is it for? (a note for yourself, Enter = none): ");
        var note = ReadAnswer();
        Console.Write("Valid for how many days? (Enter = 14): ");
        var daysText = ReadAnswer();
        var days = int.TryParse(daysText, out var parsed) && parsed > 0 ? parsed : 14;

        var invite = await admin.CreateInviteAsync(note, days);

        Console.WriteLine();
        Console.WriteLine($"Invite code: {invite.Code}");
        Console.WriteLine($"Valid until: {invite.ExpiresAt.ToLocalTime():yyyy-MM-dd HH:mm}");
        Console.WriteLine("Give this code to the person. It works once.");
    }

    private static async Task ListInvitesAsync(AccountAdminService admin)
    {
        var invites = await admin.ListInvitesAsync();
        if (invites.Count == 0)
        {
            Console.WriteLine("No invite codes yet. Create one with: -- create-invite");
            return;
        }

        foreach (var invite in invites)
        {
            var status = invite.IsUsed ? $"used {invite.UsedAt!.Value.ToLocalTime():yyyy-MM-dd}"
                : invite.IsExpired ? "expired"
                : $"open until {invite.ExpiresAt.ToLocalTime():yyyy-MM-dd}";
            // ",-16" pads the text to 16 characters, so the columns line up.
            Console.WriteLine($"{invite.Code,-16} {status,-22} {invite.Note}");
        }
    }

    // For a user who forgot their password: you set a new one and tell them, and they can change it
    // themselves on the settings page afterwards.
    private static async Task ResetPasswordAsync(AccountAdminService admin)
    {
        Console.Write("Email of the account: ");
        var email = ReadAnswer();
        Console.Write("New password (at least 10 characters): ");
        var password = ReadPassword();
        Console.Write("Same password again: ");
        var repeated = ReadPassword();

        if (password != repeated)
        {
            Console.WriteLine("The passwords don't match. Nothing was changed.");
            return;
        }

        var problems = await admin.ResetPasswordAsync(email, password);
        if (problems.Count == 0)
        {
            Console.WriteLine($"New password set for {email}. They're logged out everywhere and can log in with it now.");
            return;
        }

        Console.WriteLine("The password wasn't changed:");
        foreach (var problem in problems)
        {
            Console.WriteLine($"  - {problem}");
        }
    }

    /// <summary>Prints every command the console app has. Also shown when it's run without a command.</summary>
    public static void PrintHelp()
    {
        Console.WriteLine("Admin commands:");
        Console.WriteLine("  create-admin    create an admin account");
        Console.WriteLine("  create-invite   create an invite code for a new user");
        Console.WriteLine("  list-invites    show all invite codes and whether they're used");
        Console.WriteLine("  reset-password  give a user a new password (when they forgot theirs)");
        Console.WriteLine("Other commands:");
        Console.WriteLine("  collect         fetch tenders and awards (TED, Doffin), contractors' job ads (NAV), new companies and");
        Console.WriteLine("                  new daglig leder (Brønnøysund), then the Brønnøysund facts");
        Console.WriteLine("                  (or: collect ted, doffin, nav, brreg or organisations; add --from-scratch to read everything again)");
        Console.WriteLine("  events          list the collected events in one county, e.g. events --county 15 (add --days 60)");
        Console.WriteLine("  evaluate-relevance  precision/recall per rental type against the test set, saved in docs/test-runs (--name, --compare, --verdicts)");
        Console.WriteLine("  check-relevance-set the AI's verdicts for the test set, saved next to it (--model sonnet|haiku; --dry-run first)");
        Console.WriteLine("  relevance-set   turn a labelled review file into the test set (--labels file --database copy)");
        Console.WriteLine("  export-review   the quality review's rows as CSV for labelling (docs/RELEVANCE_GUIDE.md)");
        Console.WriteLine("  check-tenders   the AI check of tenders no hard rule decides (--dry-run first; --max 3 for a test; --model haiku)");
        Console.WriteLine("  leads           the search for a rental firm, e.g. leads --depot \"Storgata 1, 6413 Molde\" --radius 50 --rents scaffolding,lifts");
        Console.WriteLine("Example: dotnet run --project src/ProspectResearch.Console -- create-invite");
        Console.WriteLine("Add --database <path> to use another database file (e.g. for testing).");
    }

    // The value after an option, e.g. OptionValue(["create-invite", "--database", "test.db"], "--database")
    // gives "test.db". Null if the option isn't there, or has no value after it.
    private static string? OptionValue(string[] args, string option)
    {
        var index = Array.IndexOf(args, option);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }

    // Reads one line of input and cleans it up. "﻿" is an invisible marker (a "BOM") that PowerShell
    // can put in front of piped input; Trim removes spaces at the start and end.
    private static string ReadAnswer()
    {
        return (Console.ReadLine() ?? "").Replace("﻿", "").Trim();
    }

    // Reads a password without showing it on screen: each key shows as "*".
    private static string ReadPassword()
    {
        // When input comes from a file or another program (not a person typing), just read the line.
        // (Only the invisible BOM is removed: spaces may be part of a password.)
        if (Console.IsInputRedirected)
        {
            return (Console.ReadLine() ?? "").Replace("﻿", "");
        }

        var password = new StringBuilder();
        while (true)
        {
            // intercept: true = don't print the key that was pressed.
            var key = Console.ReadKey(intercept: true);

            if (key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                return password.ToString();
            }

            if (key.Key == ConsoleKey.Backspace)
            {
                if (password.Length > 0)
                {
                    password.Length--;      // remove the last character
                    Console.Write("\b \b"); // and its "*" on screen
                }
                continue;
            }

            if (!char.IsControl(key.KeyChar))
            {
                password.Append(key.KeyChar);
                Console.Write('*');
            }
        }
    }
}
