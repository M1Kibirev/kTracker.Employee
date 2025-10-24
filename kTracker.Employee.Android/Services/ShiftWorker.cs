using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Android.Content;
using AndroidX.Work;
using kTracker.Employee.Android.Configuration;

namespace kTracker.Employee.Android.Services
{
    public class ShiftWorker(Context context, WorkerParameters workerParams)
        : Worker(context, workerParams)
    {
        private readonly Context _context = context;

        public override Result DoWork()
        {
            var connection = new ServiceConnection<LocationService>();

            var intent = new Intent(_context, typeof(LocationService));
            _context.BindService(intent, connection, Bind.AutoCreate);

            connection.OnConnected += service => service.Update();

            connection.OnServiceDisconnected(null);

            return Result.InvokeSuccess();
        }
    }
}
