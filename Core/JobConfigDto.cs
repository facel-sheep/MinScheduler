using System;
using System.Collections.Generic;
using System.Text;

namespace MinScheduler.Core
{
    public sealed class JobConfigDto
    {
        public string Id { get; set; } = string.Empty;
        public string JobType { get; set; } = string.Empty;
        public int IntervalSeconds { get; set; }    
        public ScheduleMode Mode { get; set; }
        public bool IsEnabled { get; set; } 

    }
}
