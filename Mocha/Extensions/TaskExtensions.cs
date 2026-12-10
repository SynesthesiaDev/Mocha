// Copyright (c) 2026 SynesthesiaDev <synesthesiadev@proton.me>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

namespace Mocha.Extensions;

public static class TaskExtensions
{
    extension(Task task)
    {
        public void Then(Action action)
        {
            task.ContinueWith(_ => action);
        }
    }
}
