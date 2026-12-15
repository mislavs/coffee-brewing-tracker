using CoffeeTracker.Application.Features.Recipes.Dtos;
using CoffeeTracker.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CoffeeTracker.Application.Features.Recipes.Queries;

public sealed record GetRecipesListQuery(Guid? BrewerId) : IRequest<IReadOnlyList<RecipeSummaryDto>>;

public sealed class GetRecipesListHandler(ApplicationDbContext dbContext)
    : IRequestHandler<GetRecipesListQuery, IReadOnlyList<RecipeSummaryDto>>
{
    public async Task<IReadOnlyList<RecipeSummaryDto>> Handle(
        GetRecipesListQuery request,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Recipes
            .AsNoTracking()
            .AsQueryable();

        if (request.BrewerId.HasValue)
        {
            query = query.Where(entity => entity.BrewerId == request.BrewerId.Value);
        }

        var recipes = await query
            .OrderBy(entity => entity.Name)
            .Select(entity => new
            {
                entity.Id,
                entity.Name,
                BrewerName = entity.Brewer.Name,
                entity.Description
            })
            .ToListAsync(cancellationToken);

        var recipeIds = recipes.Select(recipe => recipe.Id).ToList();
        if (recipeIds.Count == 0)
        {
            return [];
        }

        var grindStatsByRecipe = await RecipeGrindStats.LoadAsync(dbContext, recipeIds, cancellationToken);

        return recipes
            .Select(recipe => new RecipeSummaryDto(
                recipe.Id,
                recipe.Name,
                recipe.BrewerName,
                recipe.Description,
                grindStatsByRecipe.GetValueOrDefault(recipe.Id, [])))
            .ToList();
    }
}
