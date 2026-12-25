using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using VisorFtth.Infrastructure.MultiTenancy;

namespace VisorFtth.Infrastructure.Persistence;

public sealed class FtthDbContextDesignTimeFactory : IDesignTimeDbContextFactory<FtthDbContext>
{
    public FtthDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Host=localhost;Port=5432;Database=visor_ftth;Username=visor_ftth;Password=visor_ftth_dev_password";

        var optionsBuilder = new DbContextOptionsBuilder<FtthDbContext>();
        optionsBuilder.UseNpgsql(connectionString);

        return new FtthDbContext(optionsBuilder.Options, new TenantContext());
    }
}
