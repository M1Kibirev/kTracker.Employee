using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Android.Content;
using Android.OS;
using AndroidX.Work;
using kTracker.Employee.Interfaces;

namespace kTracker.Employee.Android.Services
{
    public class TrackingManager(Context context) : ITrackingManager
    {
        private readonly Context _context = context;

        public bool IsRunning { get; private set; }

        public void Start()
        {
            var intent = new Intent(_context, typeof(LocationService));

            if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
                _context.StartForegroundService(intent);
            else
                _context.StartService(intent);

            var periodicWorkRequest = PeriodicWorkRequest.Builder
                .From<ShiftWorker>(TimeSpan.FromHours(1))
                .Build();

            WorkManager.GetInstance(_context)
                .EnqueueUniquePeriodicWork(
                    "TrackingTask",
                    ExistingPeriodicWorkPolicy.Keep!,
                    periodicWorkRequest);

            IsRunning = true;
        }

        public void Stop()
        {
            var intent = new Intent(_context, typeof(LocationService));
            _context.StopService(intent);

            var workManager = WorkManager.GetInstance(_context);
            workManager.CancelAllWork();

            IsRunning = false;
        }
    }
}
