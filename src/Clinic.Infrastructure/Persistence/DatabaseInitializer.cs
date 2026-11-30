using Clinic.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Clinic.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    /// <summary>
    /// Applies EF Core migrations and fills an empty database with demo data.
    /// </summary>
    public static async Task InitialiseDatabaseAsync(this IServiceProvider services, bool seedDemoData)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        var clock = scope.ServiceProvider.GetRequiredService<IClinicClock>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DatabaseInitializer));

        // Uses migrations when the project has them; otherwise creates the schema directly.
        if (db.Database.GetMigrations().Any())
            await db.Database.MigrateAsync();
        else
            await db.Database.EnsureCreatedAsync();

        if (!seedDemoData || await db.Doctors.AnyAsync())
            return;

        logger.LogInformation("Empty database detected. Adding demo doctors, patients and appointments...");

        var (doctors, patients, appointments) = DemoData.Create(clock.Now);
        db.Doctors.AddRange(doctors);
        db.Patients.AddRange(patients);
        db.Appointments.AddRange(appointments);
        await db.SaveChangesAsync();
    }
}
