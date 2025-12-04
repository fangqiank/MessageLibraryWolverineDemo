using MessageLibraryWolverineDemo.Services;

namespace MessageLibraryWolverineDemo.Extensions
{
    public static class SeedDataExtensions
    {
        public static IServiceCollection AddSeedDataService(this IServiceCollection services)
        {
            services.AddScoped<SeedDataService>();
            return services;
        }

        public static async Task<WebApplication> UseSeedDataAsync(
            this WebApplication app,
            bool seedOnStartup = false,
            bool forceReset = false)
        {
            using var scope = app.Services.CreateScope();
            var seedService = scope.ServiceProvider.GetRequiredService<SeedDataService>();
            var logger = scope.ServiceProvider.GetRequiredService<ILogger<SeedDataService>>();

            try
            {
                if (seedOnStartup)
                {
                    logger.LogInformation("Auto-seeding enabled. Starting seed data...");
                    await seedService.SeedAsync(forceReset);
                    logger.LogInformation("Auto-seeding completed.");
                }
                else
                {
                    logger.LogInformation("Auto-seeding disabled. Use /api/seed endpoint to seed manually.");
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error during database seeding");
                throw;
            }

            return app;
        }
    }
}
