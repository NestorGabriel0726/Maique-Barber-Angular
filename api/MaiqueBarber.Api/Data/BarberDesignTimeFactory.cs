using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MaiqueBarber.Api.Data;

public sealed class BarberDesignTimeFactory : IDesignTimeDbContextFactory<BarberDbContext>
{
    public BarberDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__Barber")
            ?? "Host=127.0.0.1;Port=5432;Database=maique_barber;Username=maique;Password=maique_dev_only";

        var options = new DbContextOptionsBuilder<BarberDbContext>()
            .UseNpgsql(connection)
            .Options;
        return new BarberDbContext(options);
    }
}
