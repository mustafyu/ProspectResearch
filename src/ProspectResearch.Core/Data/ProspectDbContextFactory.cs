using Microsoft.EntityFrameworkCore.Design;

namespace ProspectResearch.Core.Data;

/// <summary>
/// Only for the "dotnet ef" migration tool. It needs a way to create the database class while you're
/// developing ("design time"), outside the running app. It uses the default database location.
/// The app itself never uses this class.
/// </summary>
public class ProspectDbContextFactory : IDesignTimeDbContextFactory<ProspectDbContext>
{
    public ProspectDbContext CreateDbContext(string[] args)
    {
        return new ProspectDbContext(ProspectDbContext.CreateOptions(null));
    }
}
