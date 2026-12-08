using Decenea.Application.Abstractions.Persistance;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Decenea.IntegrationTests.Infrastructure;

public static class Database
{
    /// <summary>Runs a read against the test database outside any request.</summary>
    public static async Task<T> QueryAsync<T>(this DeceneaApiFactory factory, Func<IDeceneaDbContext, Task<T>> query)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IDeceneaDbContext>();
        return await query(db);
    }

    public static Task<List<Domain.Aggregates.TestAggregate.TestUser>> TestUsersAsync(this DeceneaApiFactory factory, string testId) =>
        factory.QueryAsync(db => db.Set<Domain.Aggregates.TestAggregate.TestUser>()
            .AsNoTracking()
            .Where(u => u.TestId == testId)
            .ToListAsync());
}
