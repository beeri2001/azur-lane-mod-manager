using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace AzurLaneModManager.Tests.Support.Catalogs;

/// <summary>
/// The shape of a database's tables, for the tests that make sure a database's version is raised whenever its tables change (see DatabaseSchemas).
/// </summary>
public static class DatabaseTables
{
    /// <summary>
    /// A short fingerprint of the tables the context's model creates in SQLite: the same on every platform, and different as soon as a table, a column, a key or an
    ///  index changes.
    /// Nothing is opened or written.
    /// </summary>
    public static string Fingerprint<TContext>(Func<DbContextOptions<TContext>, TContext> createContext) where TContext : DbContext
    {
        DbContextOptions<TContext> options = new DbContextOptionsBuilder<TContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        using TContext database = createContext(options);

        string script = database.Database.GenerateCreateScript().ReplaceLineEndings("\n");
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(script));

        return Convert.ToHexString(hash)[..16];
    }
}
