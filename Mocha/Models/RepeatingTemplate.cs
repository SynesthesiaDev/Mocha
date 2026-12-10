// Copyright (c) 2026 SynesthesiaDev <synesthesiadev@proton.me>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using Codon.Binary;
using Codon.Optionals;
using Mocha.Extensions;
using Mocha.Models.Repeating;
using Mocha.Util;
using Nocturne.Database.API;
using Nocturne.Database.Migrations;

namespace Mocha.Models;

public record RepeatingTemplate(
    Guid Id,
    Guid OwningUserId,
    string Title,
    string? Description,
    Guid? ProjectId,
    EnergyLevel? EnergyLevel,
    bool IsPrivacySensitive,
    RepeatFrequency RepeatFrequency,
    RepeatDays RepeatDays,
    int RepeatInterval,
    int? DayOfMonth,
    DateOnly? LastGeneratedDate,
    bool IsPaused,
    DateOnly StartDate,
    DateOnly? EndDate
)
{
    public static readonly IBinaryCodec<RepeatingTemplate> BINARY_CODEC = BinaryCodecs
        .For<RepeatingTemplate>()
        .Field(BinaryCodecs.GUID, c => c.Id)
        .Field(BinaryCodecs.GUID, c => c.OwningUserId)
        .Field(BinaryCodecs.STRING, c => c.Title)
        .Field(BinaryCodecs.STRING.Optional(), c => Optional.Of<string>(c.Description))
        .Field(BinaryCodecs.GUID.Optional(), c => Optional.Of<Guid>(c.ProjectId))
        .Field(BinaryCodecs.Enum<EnergyLevel>().Optional(), c => Optional.Of<EnergyLevel>(c.EnergyLevel))
        .Field(BinaryCodecs.BOOLEAN, c => c.IsPrivacySensitive)
        .Field(BinaryCodecs.Enum<RepeatFrequency>(), c => c.RepeatFrequency)
        .Field(BinaryCodecs.Flags<RepeatDays>(), c => c.RepeatDays)
        .Field(BinaryCodecs.INT, c => c.RepeatInterval)
        .Field(BinaryCodecs.INT.Optional(), c => Optional.Of<int>(c.DayOfMonth))
        .Field(ExtraCodecs.DATE_ONLY_BINARY.Optional(), c => Optional.Of<DateOnly>(c.LastGeneratedDate))
        .Field(BinaryCodecs.BOOLEAN, c => c.IsPaused)
        .Field(ExtraCodecs.DATE_ONLY_BINARY, c => c.StartDate)
        .Field(ExtraCodecs.DATE_ONLY_BINARY.Optional(), c => Optional.Of<DateOnly>(c.EndDate))
        .Build((id, owninguserid, title, description, projectid, energylevel, isprivacysensitive, repeatfrequency, repeatdays, repeatinterval, dayofmonth, lastgenerateddate, ispaused, startdate, enddate) => new RepeatingTemplate(id, owninguserid, title, description.ToNullableClass(), projectid.ToNullableStruct(), energylevel.ToNullableStruct(), isprivacysensitive, repeatfrequency, repeatdays, repeatinterval, dayofmonth.ToNullableStruct(), lastgenerateddate.ToNullableStruct(), ispaused, startdate, enddate.ToNullableStruct()));

    public static readonly NocturneCollection<Guid, RepeatingTemplate> DATABASE_COLLECTION = Mocha.NOCTURNE_DATABASE.For(
        collectionKey: "repeating_templates",
        schemaVersion: 0,
        keySerializer: KeySerializers.GUID,
        NocturneSerializer.FromCodec(BINARY_CODEC),
        migrationStrategy: IMigrationStrategy.Migrations().Build()
    );

    public bool Occurs(DateOnly day)
    {
        if (day < StartDate || (EndDate is { } end && day > end)) return false;

        switch (RepeatFrequency)
        {
            case RepeatFrequency.Daily:
                return (day.DayNumber - StartDate.DayNumber) % RepeatInterval == 0;

            case RepeatFrequency.Weekly:
            {
                // align both to monday so stuff like "every 2 weeks" works
                var startMonday = StartDate.AddDays(-(((int)StartDate.DayOfWeek + 6) % 7));
                var dayMonday = day.AddDays(-(((int)day.DayOfWeek + 6) % 7));
                var weeks = (dayMonday.DayNumber - startMonday.DayNumber) / 7;
                return weeks % RepeatInterval == 0 && RepeatDays.HasFlag(day.DayOfWeek);
            }

            case RepeatFrequency.Monthly:
            {
                var months = (day.Year - StartDate.Year) * 12 + day.Month - StartDate.Month;
                var target = Math.Min(DayOfMonth ?? StartDate.Day, DateTime.DaysInMonth(day.Year, day.Month));
                return months % RepeatInterval == 0 && day.Day == target;
            }

            case RepeatFrequency.Yearly:
            {
                var years = day.Year - StartDate.Year;
                var target = Math.Min(StartDate.Day, DateTime.DaysInMonth(day.Year, StartDate.Month));
                return years % RepeatInterval == 0 && day.Month == StartDate.Month && day.Day == target;
            }
        }

        return false;
    }

    public IEnumerable<DateOnly> OccurrencesBetween(DateOnly from, DateOnly to)
    {
        for (var d = from; d <= to; d = d.AddDays(1))
            if (Occurs(d))
                yield return d;
    }

    public MochaTask Instantiate(User user, DateOnly date)
    {
        var task = MochaTask.Empty(user);
        return task with
        {
            Title = Title,
            Description = Description,
            ProjectId = ProjectId,
            ScheduledDate = date,
            EnergyLevel = EnergyLevel,
            CreatedAt = DateTimeOffset.Now,
            RepeatTemplateId = Id,
            IsPrivacySensitive = IsPrivacySensitive
        };
    }

    public static RepeatingTemplate Empty(User user) =>
        new RepeatingTemplate
        (
            Guid.NewGuid(),
            user.Guid,
            string.Empty,
            string.Empty,
            null,
            null,
            false,
            RepeatFrequency.Daily,
            RepeatDays.Monday,
            1,
            null,
            null,
            false,
            DateTimeOffset.Now.ToDateOnly(),
            null
        );
}
