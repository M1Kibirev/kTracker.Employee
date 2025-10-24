using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using kTracker.Employee.Interfaces;
using kTracker.Employee.Services;
using Xamarin.Essentials;

namespace kTracker.Employee.Android.Services
{
    public class StorageService : IStorageService
    {
        private const string CLASS_NAME = "StorageService";

        public async Task<string?> GetAsync(string key)
        {
            var METHOD_NAME = "GetAsync";

            try
            {
                LoggerManager.Information(CLASS_NAME, METHOD_NAME, $"Попытка возврата по ключу {key}");
                var value = await SecureStorage.GetAsync(key);

                if (value != null)
                {
                    LoggerManager.Information(CLASS_NAME, METHOD_NAME, $"Успешный возврат по ключу {key}");
                    return value;
                }
                else
                {
                    LoggerManager.Error(CLASS_NAME, METHOD_NAME, $"Ошибка возврата по ключу {key}");
                    return null;
                }
            }
            catch
            {
                LoggerManager.Error(CLASS_NAME, METHOD_NAME, $"Ошибка возврата по ключу {key}");
                return null;
            }
        }

        public async Task<bool> SetAsync(string key, string value)
        {
            var METHOD_NAME = "SetAsync";

            try
            {
                LoggerManager.Information(CLASS_NAME, METHOD_NAME, $"Попытка сохранения {value}");
                SecureStorage.Remove(key);
                await SecureStorage.SetAsync(key, value);
                LoggerManager.Information(CLASS_NAME, METHOD_NAME, $"Значение сохранено");
                return true;
            }
            catch
            {
                LoggerManager.Information(CLASS_NAME, METHOD_NAME, $"Ошибка сохранения значения {value}");
                return false;
            }
        }

        public Task<bool> RemoveAsync(string key)
        {
            var METHOD_NAME = "RemoveAsync";

            try
            {
                LoggerManager.Information(CLASS_NAME, METHOD_NAME, $"Попытка удаления по ключу {key}");
                var removed = SecureStorage.Remove(key);
                LoggerManager.Information(CLASS_NAME, METHOD_NAME, $"Значение удалено");
                return Task.FromResult(removed);
            }
            catch
            {
                LoggerManager.Information(CLASS_NAME, METHOD_NAME, $"Ошибка удаления по ключу {key}");
                return Task.FromResult(false);
            }
        }
    }
}
