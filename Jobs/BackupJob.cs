using MinScheduler.Core;

namespace MinScheduler.Jobs
{
    public class BackupJob : IScheduledJob
    {
        public string Name => "数据备份任务";

        public async Task ExecuteAsync(CancellationToken cancellationToken)
        {
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] 开始执行数据备份任务...");
            await Task.Delay(2000, cancellationToken);
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] 数据备份完成!");
        }
    }
}
