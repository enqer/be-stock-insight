using Microsoft.AspNetCore.Http.HttpResults;
using StockInsight.Domain.Aggregates.Portfolios;
using StockInsight.Features.Common.Handlers;
using StockInsight.Infrastructure.Identity;
using StockInsight.Infrastructure.Persistence;

namespace StockInsight.Features.Portfolios.CreatePortfolio;

public static partial class CreatePortfolio
{
    internal sealed class Handler(AppDbContext dbContext, ICurrentUser currentUser) : IHandler
    {
        public async Task<Results<Created<Response>, ProblemHttpResult>> HandleAsync(Request request, CancellationToken cancellationToken)
        {
            Portfolio portfolio;
            try
            {
                portfolio = Portfolio.Create(request.Name, currentUser.Id);
            }
            catch (ArgumentException exception)
            {
                return TypedResults.Problem(exception.Message, statusCode: StatusCodes.Status400BadRequest);
            }

            dbContext.Portfolios.Add(portfolio);
            await dbContext.SaveChangesAsync(cancellationToken);
            return TypedResults.Created($"/portfolios/{portfolio.Id}", new Response(portfolio.Id));
        }
    }
}
