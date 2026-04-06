using System;
using System.Collections.Generic;
using System.Text;

namespace MinScheduler.Core
{
    public sealed class CompositeLogger : ILogger
    {
        private readonly ILogger[] _loggers;

        public CompositeLogger(params ILogger[] loggers)
        {
            _loggers = loggers;
        }

        public void Info(string message)
        {
            foreach (var logger in _loggers)
                logger.Info(message);
        }

        public void Warn(string message)
        {
            foreach (var logger in _loggers)
                logger.Warn(message);
        }

        public void Error(string message)
        {
            foreach (var logger in _loggers)
                logger.Error(message);
        }
    }
}
