// Copyright (c) 2026 SynesthesiaDev <synesthesiadev@proton.me>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using Codon.Binary;
using Mocha.Extensions;
using Nocturne.Database.API;
using Nocturne.Database.Migrations;
using Synesthesia.Utils.Extensions;

namespace Mocha.Models;

/// <summary>
/// Stores pre-computed weekly summary instead of computing it on every Homepage load
/// </summary>
/// <param name="UserId"></param>
/// <param name="CardioPoints"></param>
/// <param name="CardioRelative"></param>
/// <param name="Steps"></param>
/// <param name="StepsRelative"></param>
/// <param name="SleepAvg"></param>
/// <param name="SleepAvgRelative"></param>
/// <param name="TasksCompleted"></param>
/// <param name="TasksCompletedRelative"></param>
public record ComputedWeeklySummary(
    int Week,
    Guid UserId,
    long CardioPoints,
    double CardioRelative,
    long Steps,
    double StepsRelative,
    double SleepAvg,
    double SleepAvgRelative,
    int TasksCompleted,
    double TasksCompletedRelative
)
{
    public static readonly IBinaryCodec<ComputedWeeklySummary> BINARY_CODEC = BinaryCodecs.For<ComputedWeeklySummary>()
        .Field(BinaryCodecs.INT, c => c.Week)
        .Field(BinaryCodecs.GUID, c => c.UserId)
        .Field(BinaryCodecs.LONG, c => c.CardioPoints)
        .Field(BinaryCodecs.DOUBLE, c => c.CardioRelative)
        .Field(BinaryCodecs.LONG, c => c.Steps)
        .Field(BinaryCodecs.DOUBLE, c => c.StepsRelative)
        .Field(BinaryCodecs.DOUBLE, c => c.SleepAvg)
        .Field(BinaryCodecs.DOUBLE, c => c.SleepAvgRelative)
        .Field(BinaryCodecs.INT, c => c.TasksCompleted)
        .Field(BinaryCodecs.DOUBLE, c => c.TasksCompletedRelative)
        .Build((week, userid, cardiopoints, cardiorelative, steps, stepsrelative, sleepavg, sleepavgrelative, taskscompleted, taskscompletedrelative) => new ComputedWeeklySummary(week, userid, cardiopoints, cardiorelative, steps, stepsrelative, sleepavg, sleepavgrelative, taskscompleted, taskscompletedrelative));

    /// <summary>
    /// Collection is indexed by user id (Guid) instead of its own id as other models
    /// </summary>
    public static readonly NocturneCollection<Guid, ComputedWeeklySummary> DATABASE_COLLECTION = Mocha.NOCTURNE_DATABASE.For(
        collectionKey: "computed_weekly_summaries",
        schemaVersion: 0, KeySerializers.GUID,
        valueSerializer: NocturneSerializer.FromCodec(BINARY_CODEC),
        migrationStrategy: IMigrationStrategy.Migrations().Build()
    );

    public static ComputedWeeklySummary Compute(User user, DateTimeOffset currentDate)
    {
        long steps = 0;
        long cardioPoints = 0;
        long lastSteps = 0L;
        long lastCardioPoints = 0L;

        List<double> sleeps = [];
        List<double> lastSleeps = [];

        var lastWeek = DateTimeOffsetExtensions.GetWeekRange(1);

        // english doesn't have word for "the week before last week" and I couldn't come up with anything better so here, czech variable name!
        var predoposledniWeek = DateTimeOffsetExtensions.GetWeekRange(2);

        foreach (var day in Day.DATABASE_COLLECTION.FindAllWhere(d => d.User == user.Guid))
        {
            var health = day.LatestHealthStatistics;
            if (day.Date >= lastWeek.Start && day.Date < lastWeek.End)
            {
                steps += health.Steps;
                cardioPoints += health.CardioPoints;
                sleeps.Add(health.SleepDuration);
            }

            if (day.Date >= predoposledniWeek.Start && day.Date < predoposledniWeek.End)
            {
                lastSteps += health.Steps;
                lastCardioPoints += health.CardioPoints;
                lastSleeps.Add(health.SleepDuration);
            }
        }

        int completedTasks = 0;
        int lastCompletedTasks = 0;
        foreach (var task in MochaTask.DATABASE_COLLECTION.FindAllWhere(t => t.OwningUserId == user.Guid))
        {
            if (!task.CompletedAt.HasValue) continue;
            var date = task.CompletedAt.Value.ToDateOnly();
            if (date >= lastWeek.Start && date < lastWeek.End)
            {
                completedTasks++;
            }

            if (date >= predoposledniWeek.Start && date < predoposledniWeek.End)
            {
                lastCompletedTasks++;
            }
        }

        var sleepAvg = sleeps.Average();
        var lastSleepAvg = lastSleeps.Average();

        var cardioPointsRelativePercentage = percentChange(cardioPoints, lastCardioPoints).FloorToDecimalDigits(0);
        var stepsRelativePercentage = percentChange(steps, lastSteps).FloorToDecimalDigits(0);
        var sleepAvgRelativePercentage = percentChange(sleepAvg, lastSleepAvg).FloorToDecimalDigits(0);
        var completedTasksRelativePercentage = percentChange(completedTasks, lastCompletedTasks).FloorToDecimalDigits(0);

        return new ComputedWeeklySummary
        (
            Week: currentDate.GetWeekOfYear(),
            UserId: user.Guid,
            CardioPoints: cardioPoints,
            CardioRelative: cardioPointsRelativePercentage,
            Steps: steps,
            StepsRelative: stepsRelativePercentage,
            SleepAvg: sleepAvg,
            SleepAvgRelative: sleepAvgRelativePercentage,
            TasksCompleted: completedTasks,
            TasksCompletedRelative: completedTasksRelativePercentage

        );
    }

    private static double percentChange(double current, double previous)
    {
        if (previous == 0)
            return 0.0;

        return (current - previous) / Math.Abs(previous) * 100;
    }
}
