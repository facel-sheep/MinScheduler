using System;
using System.Collections.Generic;
using System.Text;

namespace MinScheduler.Core
{
    public interface ILogger
    {
        void Info(string message);
        void Error(string message);
        void Warn(string message);
    }
}
