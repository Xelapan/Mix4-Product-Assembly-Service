using MediatR;
using mix4_product_assembly_service.Common.Mediator;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Common.Pipelines;

public class TransactionBehavior<TRequest, TResponse>(EnsambleCafDbContext dbContext)
    : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (request is not ICommand<TResponse>)
        {
            return await next();
        }

        if (dbContext.Database.CurrentTransaction != null)
        {
            var response = await next();
            await dbContext.SaveChangesAsync(cancellationToken);
            return response;
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var response = await next();
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return response;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
