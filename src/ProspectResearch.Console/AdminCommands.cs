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
/// (The "--" tells dotnet that what follows is for our program, not for dotnet itself.)
/// </summary>
public static class AdminCommands
{
    public static async Task RunAsync(string[] args)
    {
        // Set up the same services the web API uses for accounts: database + Identity + our rules.
        var services = new ServiceCollection();
        services.AddLogging(); // Identity writes log messages, so it needs logging to exist
        services.AddAccounts(databasePath: null);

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
            default:
                PrintHelp();
                break;
        }
    }

    private static async Task CreateAdminAsync(AccountAdminService admin)
    {
        Console.Write("Email: ");
        var email = (Console.ReadLine() ?? "").Trim();
        Console.Write("Name: ");
        var name = (Console.ReadLine() ?? "").Trim();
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
        var note = (Console.ReadLine() ?? "").Trim();
        Console.Write("Valid for how many days? (Enter = 14): ");
        var daysText = (Console.ReadLine() ?? "").Trim();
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

    private static void PrintHelp()
    {
        Console.WriteLine("Admin commands:");
        Console.WriteLine("  create-admin    create an admin account");
        Console.WriteLine("  create-invite   create an invite code for a new user");
        Console.WriteLine("  list-invites    show all invite codes and whether they're used");
        Console.WriteLine("Example: dotnet run --project src/ProspectResearch.Console -- create-invite");
    }

    // Reads a password without showing it on screen: each key shows as "*".
    private static string ReadPassword()
    {
        // When input comes from a file or another program (not a person typing), just read the line.
        if (Console.IsInputRedirected)
        {
            return Console.ReadLine() ?? "";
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
