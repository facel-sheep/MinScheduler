namespace MinScheduler.Core
{
    public sealed class ConsoleLogger : ILogger
    {
        public void Info(string message)
        {
            Console.WriteLine($"[INFO {DateTime.Now:HH:mm:ss}]{message}");
        }
        public void Error(string message)
        {
            Console.WriteLine($"[ERROR {DateTime.Now:HHM:mm:ss}] {message}");
        }
        public void Warn(string message)
        {
            Console.WriteLine($"[WARN {DateTime.Now:HH:mm:ss}] {message}");
        }
    }
}
