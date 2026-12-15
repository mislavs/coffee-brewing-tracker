using CoffeeTracker.Application.Features.Recipes.Dtos;
using CoffeeTracker.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoffeeTracker.Application.Features.Recipes.Queries;

internal static class RecipeGrindStats
{
    public static async Task<Dictionary<Guid, List<RecipeGrindStatsDto>>> LoadAsync(
        ApplicationDbContext dbContext,
        IReadOnlyCollection<Guid> recipeIds,
        CancellationToken cancellationToken)
    {
        var rows = await dbContext.BrewLogEntries
            .Where(entry => entry.RecipeId.HasValue && recipeIds.Contains(entry.RecipeId.Value))
            .Where(entry => entry.GrindSize.HasValue)
            .GroupBy(entry => new
            {
                RecipeId = entry.RecipeId!.Value,
                entry.GrinderId,
                GrinderName = entry.Grinder.Name
            })
            .Select(group => new
            {
                group.Key.RecipeId,
                group.Key.GrinderId,
                group.Key.GrinderName,
                AverageGrindSize = group.Average(entry => entry.GrindSize!.Value),
                BrewCount = group.Count()
            })
            .ToListAsync(cancellationToken);

        // Keep midpoint-to-even rounding and the application's name ordering.
        return rows.GroupBy(row => row.RecipeId)
            .ToDictionary(
                group => group.Key,
                group => group.OrderBy(row => row.GrinderName)
                    .Select(row => new RecipeGrindStatsDto(
                        row.GrinderId,
                        row.GrinderName,
                        Math.Round(row.AverageGrindSize, 2),
                        row.BrewCount))
                    .ToList());
    }
}
