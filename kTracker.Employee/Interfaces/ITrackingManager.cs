using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace kTracker.Employee.Interfaces
{
    public interface ITrackingManager
    {
        void Start();
        void Stop();
        bool IsRunning { get; }
    }
}
