using CoffeeTracker.Application.Features.Recipes.Dtos;
using CoffeeTracker.Domain.Exceptions;
using CoffeeTracker.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CoffeeTracker.Application.Features.Recipes.Queries;

public sealed record GetRecipeByIdQuery(Guid Id) : IRequest<RecipeDto>;

public sealed class GetRecipeByIdHandler(ApplicationDbContext dbContext)
    : IRequestHandler<GetRecipeByIdQuery, RecipeDto>
{
    public async Task<RecipeDto> Handle(GetRecipeByIdQuery request, CancellationToken cancellationToken)
    {
        var recipe = await dbContext.Recipes
            .AsNoTracking()
            .Where(entity => entity.Id == request.Id)
            .Select(entity => new
            {
                entity.Id,
                entity.Name,
                BrewerName = entity.Brewer.Name,
                entity.BrewerId,
                entity.Description
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (recipe is null)
        {
            throw new NotFoundException($"Recipe '{request.Id}' was not found.");
        }

        var grindStats = await RecipeGrindStats.LoadAsync(dbContext, [recipe.Id], cancellationToken);

        return new RecipeDto(
            recipe.Id,
            recipe.Name,
            recipe.BrewerName,
            recipe.BrewerId,
            recipe.Description,
            grindStats.GetValueOrDefault(recipe.Id, []));
    }
}
