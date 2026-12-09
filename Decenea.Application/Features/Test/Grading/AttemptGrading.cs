using Decenea.Application.Abstractions.Persistance;
using Decenea.Domain.Aggregates.TestAggregate;
using Microsoft.EntityFrameworkCore;

namespace Decenea.Application.Features.Test.Grading;

public static class AttemptGrading
{
    /// <summary>Loads an attempt with its answers and its paper's question versions (with answer keys), ready to grade.</summary>
    public static IQueryable<TestUser> WithGradingData(this IQueryable<TestUser> attempts) => attempts
        .Include(u => u.TestAnswers)
        .Include(u => u.Paper)
        .ThenInclude(p => p.QuestionVersion)
        .Include(u => u.Test)
        .AsSplitQuery();

    /// <summary>Grades a finished attempt once; returns false when there is nothing to do.</summary>
    public static bool GradeIfFinished(this TestUser attempt, DateTime nowUtc)
    {
        if (attempt.IsOpen || attempt.AutoGradedAt is not null)
            return false;

        attempt.Grade(nowUtc);
        return true;
    }
}
