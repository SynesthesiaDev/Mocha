// Copyright (c) 2026 SynesthesiaDev <synesthesiadev@proton.me>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using Mocha.Extensions;
using Mocha.Models;
using Serilog;

namespace Mocha.Util;

public static class RepeatingTaskProcessor
{
    public static void Run(User user)
    {
        var today = DateTimeOffset.Now.ToDateOnly();

        var templates = RepeatingTemplate.DATABASE_COLLECTION
            .FindAllWhere(t => t.OwningUserId == user.Guid && !t.IsPaused);

        foreach (var template in templates)
        {
            if (template.LastGeneratedDate == today) continue;

            if (template.Occurs(today))
            {
                var task = template.Instantiate(user, today);
                MochaTask.DATABASE_COLLECTION.Insert(task.Id, task);
                Log.Information("Created repeating task {Title}", task.Title);
            }

            RepeatingTemplate.DATABASE_COLLECTION.Insert(template.Id, template with { LastGeneratedDate = today });
        }
    }
}
