using System.Text;

namespace MinScheduler.Core
{
    public sealed class FileLogger : ILogger
    {
        private readonly string _filePath;
        private readonly object _lock = new();

        public FileLogger(string filePath)
        {
            _filePath = filePath;
        }

        private void Write(string level,string message)
        {
            var log = $"[{level} {DateTime.Now:yyy-mm-dd hh:mm}] {message}";

            lock(_lock)
            {
                File.AppendAllText(_filePath, log + Environment.NewLine, Encoding.UTF8);
            }
        }

        public void Info(string message) => Write("INFO", message);
        public void Warn(string message) => Write("WARN", message);
        public void Error(string message) => Write("ERROR", message);
    }
}
