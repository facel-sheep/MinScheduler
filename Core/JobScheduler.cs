using System.Collections.Concurrent;
using System.Runtime.CompilerServices;


namespace MinScheduler.Core
{
    public sealed class JobScheduler
    {
        private readonly ConcurrentDictionary<string, ScheduledJobInfo> _jobs = new();
        private readonly ILogger _logger;
        private readonly IJobFactory _jobFactory;
        private CancellationTokenSource? _cts;
        private Task? _schedulerTask;
        private readonly SemaphoreSlim _semaphore;

        public JobScheduler(ILogger logger,IJobFactory jobFactory,int maxConcurrency = 3)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _jobFactory = jobFactory ?? throw new ArgumentNullException(nameof(jobFactory));

            _semaphore = new SemaphoreSlim(maxConcurrency);
        }


        public event Action<ScheduledJobInfo> JobStarted; 
        public event Action<ScheduledJobInfo> JobCompleted;
        public event Action<ScheduledJobInfo, Exception>? JobFailed;

        public void AddJob(string id,IScheduledJob job,TimeSpan interval,ScheduleMode mode)
        {
            if(string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("任务Id不能为空。", nameof(id));

            ArgumentNullException.ThrowIfNull(job);

            if (interval < TimeSpan.Zero)
                throw new ArgumentException("时间间隔不能小于0", nameof(interval)); 

            var jobInfo = new ScheduledJobInfo(id, job, interval,mode);

            if (!_jobs.TryAdd(id, jobInfo))
                throw new InvalidOperationException($"任务{id}已存在。");

            _logger.Info($"已添加任务：{job.Name}, 模式: {mode}, 间隔: {interval.TotalNanoseconds} 秒");   
        }
        public bool RemoveJob(string id)
        {
            if(_jobs.TryRemove(id,out var removed))
            {
                removed.Status = JobStatus.Stopped;
                _logger.Warn($"任务已移除：{removed.Job.Name}");
                return true;
            }
            return false;
        }
        public bool PauseJob(string id)
        {
            if (!_jobs.TryGetValue(id, out var jobInfo))
                return false;

            if (jobInfo.Status == JobStatus.Completed || jobInfo.Status == JobStatus.Stopped)
                return false;

            if(jobInfo.IsRunning)
            {
                _logger.Warn($"无法暂停正在运行的任务：{jobInfo.Job.Name}");
                return false;
            }

            jobInfo.Status = JobStatus.Paused;
            _logger.Warn($"任务已暂停：{jobInfo.Job.Name}");
            return true;

        }

        public bool ResumeJob(string id)
        {
            if (!_jobs.TryGetValue(id, out var jobInfo))
                return false;

            if(jobInfo.Status != JobStatus.Paused)
                return false;

            jobInfo.Status = JobStatus.Waiting;
            jobInfo.NextRunTime = DateTime.Now.AddSeconds(1);
            _logger.Info($"任务已恢复：{jobInfo.Job.Name}");
            return true;
        }


        public IReadOnlyCollection<ScheduledJobInfo> GetAllJobs()
        {
            return _jobs.Values.OrderBy(x => x.Id).ToList().AsReadOnly();
        }

        public List<JobConfigDto> ExportConfigs()
        {
            return _jobs.Values
                .Select(job => new JobConfigDto
                {
                    Id = job.Id,
                    JobType = job.Job.GetType().Name,
                    IntervalSeconds = (int)job.Interval.TotalSeconds,
                    Mode = job.Mode,
                    IsEnabled = job.Status != JobStatus.Stopped
                })
                .OrderBy(x => x.Id)
                .ToList();
        }

        public void LoadFromConfigs(IEnumerable<JobConfigDto>   configs)
        {
            foreach(var config in configs)
            {
                if (!config.IsEnabled)
                    continue;

                var job = _jobFactory.Create(config.JobType);
                if(job == null)
                {
                    _logger.Warn($"无法识别任务类型：{config.JobType},已跳过");
                    continue;
                }

                try
                {
                    AddJob(
                        id: config.Id,
                        job: job,
                        interval: TimeSpan.FromSeconds(config.IntervalSeconds),
                        mode: config.Mode);
                }
                catch(Exception ex)
                {
                    _logger.Error($"加载任务失败：{config.Id},错误:{ex.Message}");
                }
            }
        }

        public void Start()
        {
            if (_schedulerTask != null && !_schedulerTask.IsCompleted)
            {
                _logger.Warn("调度器已经运行，无需重复启动");
                return;
            }
            _cts = new CancellationTokenSource();
            _schedulerTask = RunSchedulerAsync(_cts.Token);
            _logger.Info("调度器已启动");
        }
        public async Task StopAsync()
        {
            if (_cts == null)
                return;

            _logger.Warn("正在停止调度器..."); 

            _cts.Cancel();

            if(_schedulerTask != null)
            {
                try
                {
                    await _schedulerTask;
                }
                catch(OperationCanceledException) 
                {

                }
            }

            foreach(var job in _jobs.Values)
            {
                if (!job.IsRunning)
                    job.Status = JobStatus.Stopped;
            }


            _cts.Dispose();
            _cts = null;
            _schedulerTask = null;

            _logger.Info("调度器已停止");
        }

        private async Task RunSchedulerAsync(CancellationToken cancellationToken) 
        {
            while(!cancellationToken.IsCancellationRequested)
            {
                var now = DateTime.Now;

                foreach(var pair in _jobs)
                {
                    var jobInfo = pair.Value;

                    if (jobInfo.IsRunning)
                        continue;

                    if (jobInfo.Status == JobStatus.Running)
                        continue;       
                        
                    if(now >= jobInfo.NextRunTime)
                    {
                        _ = ExecuteJobAsync(jobInfo,cancellationToken);
                    }

                    await Task.Delay(300,cancellationToken);
                }
            }
        }

        private async Task ExecuteJobAsync(ScheduledJobInfo jobInfo,CancellationToken cancellationToken)
        {
            await _semaphore.WaitAsync(cancellationToken);

            jobInfo.IsRunning = true;
            jobInfo.Status = JobStatus.Running;
            jobInfo.LastError = null;

            try
            {
                _logger.Info($"开始执行任务：{jobInfo.Job.Name}");
                JobStarted?.Invoke(jobInfo);

                await jobInfo.Job.ExecuteAsync(cancellationToken);

                jobInfo.RunCount++;
                jobInfo.RetryCount = 0;

                if (jobInfo.Mode == ScheduleMode.Once)
                {
                    jobInfo.Status = JobStatus.Completed;
                    jobInfo.NextRunTime = DateTime.MaxValue;
                }
                else
                {
                    jobInfo.Status = JobStatus.Waiting;
                    jobInfo.NextRunTime = DateTime.Now.Add(jobInfo.Interval);
                }

                _logger.Info($"任务执行完成: {jobInfo.Job.Name}, 累计执行: {jobInfo.RunCount}次");
                JobCompleted?.Invoke(jobInfo);
            }
            catch(OperationCanceledException) 
            {
                jobInfo.Status = JobStatus.Stopped;
                _logger.Warn($"任务被取消：{jobInfo.Job.Name}");
            }
            catch(Exception ex)
            {
                jobInfo.RetryCount++;

               jobInfo.LastError = ex.Message;

               if(jobInfo.RetryCount <= jobInfo.MaxRetryCount)
                {
                    jobInfo.Status = JobStatus.Waiting;
                    jobInfo.NextRunTime = DateTime.Now.AddSeconds(2);

                    _logger.Warn($"任务失败，准备重试 {jobInfo.RetryCount}/{jobInfo.MaxRetryCount}:{jobInfo.Job.Name}");
                }
               else
                {
                    jobInfo.Status = JobStatus.Failed;
                    jobInfo.LastError = ex.Message;

                    _logger.Error($"任务最终失败:{jobInfo.Job.Name},错误:{ex.Message}");
                    JobFailed?.Invoke(jobInfo, ex);
                }
            }
            finally
            {
                jobInfo.IsRunning = false;

                _semaphore.Release();
            }
        }

    }
}
