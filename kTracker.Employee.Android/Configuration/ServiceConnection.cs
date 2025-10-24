using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Android.Content;
using Android.OS;
using kTracker.Employee.Android.Services;

namespace kTracker.Employee.Android.Configuration
{
    public class ServiceConnection<TService> : Java.Lang.Object, IServiceConnection
    {
        public TService? Bound { get; private set; }
        public bool IsBound { get; private set; }

        public event Action<TService>? OnConnected;

        public void OnServiceConnected(ComponentName? name, IBinder? service)
        {
            if (service != null)
            {
                var binder = (ServiceBinder<TService>)service;
                Bound = binder.Service;
                IsBound = true;
                OnConnected?.Invoke(Bound);
            }
            else
                throw new NullReferenceException();
        }

        public void OnServiceDisconnected(ComponentName? name)
        {
            Bound = default;
            IsBound = false;
        }
    }
}
