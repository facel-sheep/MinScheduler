using System;
using System.Collections.Generic;
using System.Text;

namespace MinScheduler.Core
{
    public sealed class ScheduledJobInfo
    {
        public string Id { get; set; }
        public IScheduledJob Job { get; set; }
        public TimeSpan Interval { get; set; }
        public DateTime NextRunTime { get; set; }   
        public bool IsRunning { get; set; }
        public JobStatus Status { get; set; }
        public ScheduleMode Mode { get; set; }
        public int RunCount { get; set; }
        public string? LastError { get; set; }
        public int RetryCount { get; set; } = 0;
        public int MaxRetryCount { get; set; } = 3;

        public ScheduledJobInfo(
            string id,
            IScheduledJob job,
            TimeSpan interval,
            ScheduleMode mode)
        {
            Id = id;
            Job = job;
            Interval = interval;
            Mode = mode;
            NextRunTime = DateTime.Now.Add(interval);
            Status = JobStatus.Waiting;
        }
    }
}
