using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls.ApplicationLifetimes;
using kTracker.Employee.Interfaces;
using ReactiveUI;

namespace kTracker.Employee.Services
{
    public class StatusService : ReactiveObject, IStatusService, IDisposable
    {
        private bool _isWorkTime;
        public bool IsWorkTime
        {
            get => _isWorkTime;
            private set => this.RaiseAndSetIfChanged(ref _isWorkTime, value);
        }

        private DateTimeOffset? _shiftStartTime;
        public DateTimeOffset? ShiftStartTime
        {
            get => _shiftStartTime;
            private set => this.RaiseAndSetIfChanged(ref _shiftStartTime, value);
        }

        private DateTimeOffset? _shiftEndTime;
        public DateTimeOffset? ShiftEndTime
        {
            get => _shiftEndTime;
            private set => this.RaiseAndSetIfChanged(ref _shiftEndTime, value);
        }

        private TimeSpan? _timeRemaining;
        public TimeSpan? TimeRemaining
        {
            get => _timeRemaining;
            private set => this.RaiseAndSetIfChanged(ref _timeRemaining, value);
        }

        public event EventHandler? StatusChanged;
        public event EventHandler? TimeRemainingChanged;

        private readonly object _locker = new();
        private readonly CancellationTokenSource _cts = new();

        public StatusService() => StartMonitoring();

        public void UpdateShiftStatus(DateTimeOffset? shiftStart, DateTimeOffset? shiftEnd)
        {
            lock (_locker)
            {
                ShiftStartTime = shiftStart;
                ShiftEndTime = shiftEnd;
            }

            RecalculateStatus(forceUpdate: true);
        }

        private void StartMonitoring()
        {
            Task.Run(async () =>
            {
                while (!_cts.IsCancellationRequested)
                {
                    RecalculateStatus();
                    await Task.Delay(1000, _cts.Token);
                }
            }, _cts.Token);
        }

        private void RecalculateStatus(bool forceUpdate = false)
        {
            DateTimeOffset? start, end;

            lock (_locker)
            {
                start = ShiftStartTime;
                end = ShiftEndTime;
            }

            var now = DateTimeOffset.Now;
            var newStatus = start.HasValue && end.HasValue && now >= start && now < end;
            TimeSpan? newTimeRemaining = null;

            if (start.HasValue && end.HasValue)
            {
                if (newStatus)
                    newTimeRemaining = end.Value - now;
                else if (now < start.Value)
                    newTimeRemaining = start.Value - now;
            }

            bool timeRemainingChanged = newTimeRemaining != TimeRemaining;

            if (Avalonia.Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime)
            {
                if (forceUpdate || newStatus != IsWorkTime)
                {
                    Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                    {
                        IsWorkTime = newStatus;
                        TimeRemaining = newTimeRemaining;
                        StatusChanged?.Invoke(this, EventArgs.Empty);
                    });
                }

                if (timeRemainingChanged)
                {
                    Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                    {
                        IsWorkTime = newStatus;
                        TimeRemaining = newTimeRemaining;
                        TimeRemainingChanged?.Invoke(this, EventArgs.Empty);
                    });
                }
            }
            else
            {
                if (forceUpdate || newStatus != IsWorkTime)
                {
                    IsWorkTime = newStatus;
                    TimeRemaining = newTimeRemaining;
                    StatusChanged?.Invoke(this, EventArgs.Empty);
                }

                if (timeRemainingChanged)
                {
                    IsWorkTime = newStatus;
                    TimeRemaining = newTimeRemaining;
                    TimeRemainingChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        public void Dispose()
        {
            GC.SuppressFinalize(this);
        }
    }
}
