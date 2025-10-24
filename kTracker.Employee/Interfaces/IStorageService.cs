using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using kTracker.Employee.Services;

namespace kTracker.Employee.Interfaces
{
    public interface IStorageService
    {
        public Task<string?> GetAsync(string key);
        public Task<bool> SetAsync(string key, string value);
        public Task<bool> RemoveAsync(string key);
    }
}
