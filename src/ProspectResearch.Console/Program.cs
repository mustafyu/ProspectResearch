using System.Text;

// The console app: commands for collecting events, trying the search, and managing accounts. It's only a
// "screen": every command hands the real work to Core, so the web API can reuse the same code.
// Run a command with "--" and its name, e.g. "dotnet run --project src/ProspectResearch.Console -- leads ...".
// ("args" holds whatever was typed after "--".) Without a command it prints the list of commands.

// Make the Windows terminal show Norwegian letters (æ, ø, å) correctly.
Console.OutputEncoding = Encoding.UTF8;

if (args.Length == 0)
{
    AdminCommands.PrintHelp();
    return;
}

switch (args[0])
{
    // "collect" fetches events (tenders, awards, job ads, new companies, new leaders) into the database.
    case "collect":
        await CollectCommand.RunAsync(args);
        break;

    // "events" lists the collected events in one county (see EventsCommand.cs).
    case "events":
        await EventsCommand.RunAsync(args);
        break;

    // "leads" runs the search for a rental firm (see LeadsCommand.cs).
    case "leads":
        await LeadsCommand.RunAsync(args);
        break;

    // "relevance-set" turns a labelled review file into the test set; "evaluate-relevance" measures the search
    // against it (see RelevanceSetCommand.cs and EvaluateRelevanceCommand.cs). The exit code says if the gate passed.
    case "relevance-set":
        await RelevanceSetCommand.RunAsync(args);
        break;

    case "evaluate-relevance":
        Environment.ExitCode = await EvaluateRelevanceCommand.RunAsync(args);
        break;

    // "check-relevance-set" asks the AI about the test set and saves its verdicts (see CheckRelevanceSetCommand.cs).
    case "check-relevance-set":
        await CheckRelevanceSetCommand.RunAsync(args);
        break;

    // "export-review" writes the quality review's rows to a CSV file for labelling (see ExportReviewCommand.cs).
    case "export-review":
        await ExportReviewCommand.RunAsync(args);
        break;

    // "check-tenders" runs the AI check of the tenders no hard rule decides (see CheckTendersCommand.cs).
    case "check-tenders":
        await CheckTendersCommand.RunAsync(args);
        break;

    // Everything else is an admin command (or unknown: then AdminCommands prints the help).
    default:
        await AdminCommands.RunAsync(args);
        break;
}
