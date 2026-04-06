using System;
using System.Collections.Generic;
using System.Text;
using MinScheduler.Core;

namespace MinScheduler.Jobs
{
    public  sealed class PrinTimeJob: IScheduledJob
    {
        public string Name => "时间打印任务";

        public async Task ExecuteAsync(CancellationToken cancellationToken)
        {
            await Task.Delay(300,cancellationToken);
            Console.WriteLine($"[{DateTime.Now:HH:MM:SS}] 当前时间: {DateTime.Now}");
        }
    }
}
