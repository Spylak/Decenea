using Decenea.Application.Abstractions.Persistance;
using Decenea.Domain.Aggregates.TestAggregate;
using Microsoft.EntityFrameworkCore;

namespace Decenea.Application.Features.Test.Grading;

public static class AttemptGrading
{
    /// <summary>Loads an attempt with its answers and every question's answer key, ready to grade.</summary>
    public static IQueryable<TestUser> WithGradingData(this IQueryable<TestUser> attempts) => attempts
        .Include(u => u.TestAnswers)
        .Include(u => u.Test)
        .ThenInclude(t => t!.TestQuestions)
        .ThenInclude(tq => tq.Question)
        .ThenInclude(q => q!.Answer)
        .AsSplitQuery();

    /// <summary>Grades a finished attempt once; returns false when there is nothing to do.</summary>
    public static bool GradeIfFinished(this TestUser attempt, DateTime nowUtc)
    {
        if (attempt.IsOpen || attempt.IsGraded || attempt.Test is null)
            return false;

        attempt.Grade(attempt.Test.TestQuestions, nowUtc);
        return true;
    }
}
