using MinScheduler.Core;
using MinScheduler.Jobs;

namespace MinScheduler
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            ILogger logger = new CompositeLogger(
                             new ConsoleLogger(),
                             new FileLogger("logs.txt"));
            IJobFactory jobFactory = new JobFactory();
            var scheduler = new JobScheduler(logger,jobFactory);
            var configStore = new JobConfigStore("jobs.json",logger);

            scheduler.JobStarted += job =>
            {
                Console.WriteLine($"[事件] 任务开始:{job.Job.Name}, 状态:{job.Status}");
            };

            scheduler.JobCompleted += job =>
            {
                Console.WriteLine($"[事件] 任务完成:{job.Job.Name}, 状态:{job.Status},次数:{job.RunCount}");
            };

            scheduler.JobFailed += (job, ex) =>
            {
                Console.WriteLine($"[事件] 任务失败:{job.Job.Name}, 状态:{job.Status},异常信息:{ex.Message}");
            };

            var configs = await configStore.LoadAsync();

            if(configs.Count >0)
            {
                scheduler.LoadFromConfigs(configs);
            }
            else
            {
                scheduler.AddJob(
              id: "job1",
              job: new PrinTimeJob(),
              interval: TimeSpan.FromSeconds(5),
              mode: ScheduleMode.Recurring);

                scheduler.AddJob(
                    id: "job2",
                    job: new BackupJob(),
                    interval: TimeSpan.FromSeconds(10),
                    mode: ScheduleMode.Recurring);

                scheduler.AddJob(
                    id: "job3",
                    job: new CleanupJob(),
                    interval: TimeSpan.FromSeconds(7),
                    mode: ScheduleMode.Once);

            }
            scheduler.Start();

            Console.WriteLine();
            Console.WriteLine("输入命令：");
            Console.WriteLine("1         -> 查看所有任务");
            Console.WriteLine("2         -> 删除job2");
            Console.WriteLine("p job1    -> 暂停指定任务");
            Console.WriteLine("r job2    -> 恢复指定任务");
            Console.WriteLine("s         -> 保存当前任务配置");
            Console.WriteLine("q         -> 退出程序");
            Console.WriteLine();

            while (true)
            {
                var input = Console.ReadLine();

                if (input == "1")
                {
                    var jobs = scheduler.GetAllJobs();

                    Console.WriteLine("==== 当前任务列表 ====");
                    foreach (var job in jobs)
                    {
                        Console.WriteLine(
                            $"Id={job.Id},名称={job.Job.Name},模式={job.Mode},状态={job.Status}" +
                            $"次数={job.RunCount}, 下次执行={job.NextRunTime:HH:mm:ss}, 错误={job.LastError ?? "无"}");
                    }
                    Console.WriteLine("=====================");
                }
                else if (input == "2")
                {
                    var removed = scheduler.RemoveJob("job2");
                    Console.WriteLine(removed ? "成功删除job2" : "未找到job2");
                }
                else if (!string.IsNullOrWhiteSpace(input) && input.StartsWith("p "))
                {
                    var id = input.Substring(2).Trim();
                    var ok = scheduler.RemoveJob(id);
                    Console.WriteLine(ok ? $"成功暂停{id}" : $"未找到{id}");
                }
                else if(!string.IsNullOrWhiteSpace(input) && input.StartsWith("r "))
                {
                    var id = input.Substring(2).Trim();
                    var ok = scheduler.ResumeJob(id);
                    Console.WriteLine(ok ? $"成功恢复{id}" : $"未找到{id}");
                }
                else if(input == "s")
                {
                    var exportConfigs = scheduler.ExportConfigs();
                    await configStore.SaveAsync(exportConfigs);
                    Console.WriteLine("当前任务配置已保存");
                }
                else if (input?.Equals("q", StringComparison.OrdinalIgnoreCase) == true)
                {
                    break;
                }
            }

            var finalConfigs = scheduler.ExportConfigs();
            await configStore.SaveAsync(finalConfigs);

            await scheduler.StopAsync();
        }

       

    }
}
