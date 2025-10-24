using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Avalonia.Controls;
using Microsoft.Extensions.DependencyInjection;

namespace kTracker.Employee.Services
{
    /// <summary>
    /// Предоставляет статические методы для регистрации и использования сервисов.
    /// </summary>
    public static class ServiceManager
    {
        private const string CLASS_NAME = "ServiceManager";

        private readonly static IServiceCollection _services = new ServiceCollection();

        private static IServiceProvider? _provider;
        private readonly static object _locker = new();

        private static bool isInitialized = false;
        public static bool IsInitialized { get => isInitialized; set => isInitialized = value; }

        public static void Init()
        {
            var METHOD_NAME = "Init";

            lock (_locker)
            {
                try
                {
                    if (_provider != null)
                        throw new InvalidOperationException("ServiceProvider уже инициализирован");

                    _provider = _services.BuildServiceProvider();

                    IsInitialized = true;
                }
                catch (InvalidOperationException ex)
                {
                    LoggerManager.Error(CLASS_NAME, METHOD_NAME, ex.Message);
                }
            }
        }

        public static void AddService<TService, TImplementation>(ServiceLifetime lifetime = ServiceLifetime.Singleton)
            where TService : class
            where TImplementation : class, TService
        {
            var METHOD_NAME = "AddService";

            lock (_locker)
            {
                try
                {
                    if (_provider != null)
                        throw new InvalidOperationException("Невозможно добавить сервис после инициализации");

                    _services.Add(new ServiceDescriptor(
                        serviceType: typeof(TService),
                        implementationType: typeof(TImplementation),
                        lifetime: lifetime
                    ));
                }
                catch (InvalidOperationException ex)
                {
                    LoggerManager.Error(CLASS_NAME, METHOD_NAME, ex.Message);
                }
            }
        }

        public static void AddService<TService>(Func<IServiceProvider, TService> factory,
            ServiceLifetime lifetime = ServiceLifetime.Singleton)
            where TService : class
        {
            var METHOD_NAME = "AddService";

            lock (_locker)
            {
                try
                {
                    if (_provider != null)
                        throw new InvalidOperationException("Невозможно добавить сервис после инициализации");

                    _services.Add(new ServiceDescriptor(
                        typeof(TService),
                        factory,
                        lifetime
                    ));
                }
                catch (InvalidOperationException ex)
                {
                    LoggerManager.Error(CLASS_NAME, METHOD_NAME, ex.Message);
                }
            }
        }

        public static void SetService<TService>(TService instance)
            where TService : class
        {
            var METHOD_NAME = "SetService";

            lock (_locker)
            {
                try
                {
                    if (_provider != null)
                        throw new InvalidOperationException("Невозможно добавить сервис после инициализации");

                    _services.AddSingleton(typeof(TService), instance);
                }
                catch (InvalidOperationException ex)
                {
                    LoggerManager.Error(CLASS_NAME, METHOD_NAME, ex.Message);
                }
            }
        }

        public static T GetService<T>() where T : notnull
        {
            var METHOD_NAME = "GetService";

            try
            {
                if (_provider == null)
                    throw new InvalidOperationException("Сервис не инициализирован");

                return _provider.GetRequiredService<T>();
            }
            catch (InvalidOperationException ex)
            {
                LoggerManager.Error(CLASS_NAME, METHOD_NAME, ex.Message);
                throw;
            }
        }
    }
}
