using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace kTracker.Employee.Interfaces
{
    public interface IStatusService
    {
        public bool IsWorkTime { get; }
        public DateTimeOffset? ShiftStartTime { get; }
        public DateTimeOffset? ShiftEndTime { get; }
        public TimeSpan? TimeRemaining { get; }

        public event EventHandler? StatusChanged;
        public event EventHandler? TimeRemainingChanged;
        public void UpdateShiftStatus(DateTimeOffset? shiftStart, DateTimeOffset? shiftEnd);
    }
}
