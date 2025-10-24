using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Android.OS;

namespace kTracker.Employee.Android.Configuration
{
    public class ServiceBinder<TService>(TService service) : Binder
    {
        public TService Service { get; } = service;
    }
}
