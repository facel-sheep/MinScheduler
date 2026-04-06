using MinScheduler.Core;    

namespace MinScheduler.Jobs
{
    public sealed class CleanupJob : IScheduledJob
    {
        public string Name => "临时文件清理任务";

        public async Task ExecuteAsync(CancellationToken cancellationToken)
        {
            Console.WriteLine("开始清理临时文件...");
            await Task.Delay(1000, cancellationToken);

            if(DateTime.Now.Second %2==0) 
            {
                throw new InvalidOperationException("模拟清理失败：文件被占用。");
            }
            
            Console.WriteLine("临时文件清理完成!");
        }
    }
}
