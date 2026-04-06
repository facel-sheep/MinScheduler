namespace MinScheduler.Core
{
    public interface IScheduledJob
    {
        string Name { get; }
        Task ExecuteAsync(CancellationToken cancellationToken);
    }
}
