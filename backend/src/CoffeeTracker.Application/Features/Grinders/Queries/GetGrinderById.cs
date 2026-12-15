using CoffeeTracker.Application.Features.Grinders.Dtos;
using CoffeeTracker.Domain.Exceptions;
using CoffeeTracker.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CoffeeTracker.Application.Features.Grinders.Queries;

public sealed record GetGrinderByIdQuery(Guid Id) : IRequest<GrinderDto>;

public sealed class GetGrinderByIdHandler(ApplicationDbContext dbContext)
    : IRequestHandler<GetGrinderByIdQuery, GrinderDto>
{
    public async Task<GrinderDto> Handle(GetGrinderByIdQuery request, CancellationToken cancellationToken)
    {
        var grinder = await dbContext.Grinders
            .AsNoTracking()
            .Where(entity => entity.Id == request.Id)
            .Select(entity => new { entity.Id, entity.Name })
            .FirstOrDefaultAsync(cancellationToken);

        if (grinder is null)
        {
            throw new NotFoundException($"Grinder '{request.Id}' was not found.");
        }

        // Include the group without a recipe in the grinder totals.
        var groups = await dbContext.BrewLogEntries
            .Where(entry => entry.GrinderId == request.Id)
            .GroupBy(entry => new { entry.RecipeId, RecipeName = entry.Recipe!.Name })
            .Select(group => new
            {
                group.Key.RecipeId,
                group.Key.RecipeName,
                TotalBrews = group.Count(),
                TotalDose = group.Sum(entry => entry.Dose),
                Minimum = group.Min(entry => entry.GrindSize),
                Maximum = group.Max(entry => entry.GrindSize),
                Average = group.Average(entry => entry.GrindSize),
                BrewsWithGrindSize = group.Count(entry => entry.GrindSize.HasValue)
            })
            .ToListAsync(cancellationToken);

        var recipeStats = groups
            .Where(row => row.RecipeId.HasValue && row.Average.HasValue)
            .OrderBy(row => row.RecipeName)
            .Select(row => new GrinderRecipeStatsDto(
                row.RecipeId!.Value,
                row.RecipeName,
                Math.Round(row.Average!.Value, 2),
                row.BrewsWithGrindSize))
            .ToList();

        return new GrinderDto(
            grinder.Id,
            grinder.Name,
            groups.Sum(row => row.TotalBrews),
            groups.Sum(row => row.TotalDose),
            groups.Min(row => row.Minimum),
            groups.Max(row => row.Maximum),
            recipeStats);
    }
}
