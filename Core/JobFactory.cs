using System;
using System.Collections.Generic;
using System.Text;
using MinScheduler.Jobs;

namespace MinScheduler.Core
{
    public sealed class JobFactory: IJobFactory
    {
        public IScheduledJob? Create(string jobType)
        {
            return jobType switch
            {
                "PrintTimeJob" => new PrinTimeJob(),
                "BackJob" => new BackupJob(),
                "CleanupJob" => new CleanupJob(),
                _ => null   
            };
        }
    }
}
