using System;
using System.Collections.Generic;
using System.Text;

namespace MinScheduler.Core
{
    public interface IJobFactory
    {
        IScheduledJob? Create(string jobType);
    }
}
