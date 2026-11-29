using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DataProcessor.Model;

/// <summary>
/// Design-time factory used by the EF Core CLI 
/// The connection string here is only used to build the model for migration generation
/// </summary>
public class FootballDwhContextFactory : IDesignTimeDbContextFactory<FootballDwhContext>
{
    public FootballDwhContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<FootballDwhContext>()
            .UseNpgsql("Host=localhost;Port=5432;Database=football_dwh;Username=postgres;Password=postgres")
            .Options;

        return new FootballDwhContext(options);
    }
}