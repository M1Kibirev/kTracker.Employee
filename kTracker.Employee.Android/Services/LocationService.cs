using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Graphics.Drawables;
using Android.OS;
using Android.Runtime;
using AndroidX.Core;
using AndroidX.Core.App;
using Avalonia.Controls.ApplicationLifetimes;
using kTracker.Employee.Android.Configuration;
using kTracker.Employee.Interfaces;
using kTracker.Employee.Responses;
using kTracker.Employee.Services;
using Serilog;

namespace kTracker.Employee.Android.Services
{
    [Service(ForegroundServiceType = ForegroundService.TypeLocation)]
    public class LocationService : Service
    {
        private const string CLASS_NAME = "LocationService.cs";

        private IBinder? _binder;

        private const int SERVICE_NOTIFICATION_ID = 1001;
        private const string SERVICE_NOTIFICATION_NAME = "tracking_service";

        private const int UPDATE_LOCATION_INTERVAL = 300000;

        private IApiService _apiService = null!;
        private IStatusService _statusService = null!;

        public bool IsRunning { get; private set; } = false;

        private Handler _locationHandler = null!;
        private Action _sendLocationAction = null!;

        private bool _isNotificationChannelCreated = false;

        public override IBinder? OnBind(Intent? intent) => _binder;

        public override void OnCreate()
        {
            base.OnCreate();

            var METHOD_NAME = "OnCreate";

            _binder ??= new ServiceBinder<LocationService>(this);

            _apiService = ServiceManager.GetService<IApiService>();
            _statusService = ServiceManager.GetService<IStatusService>();

            _statusService.StatusChanged += OnStatusChanged;
            _statusService.TimeRemainingChanged += OnTimeRemainingChanged;

            if (Looper.MainLooper != null)
                _locationHandler = new(Looper.MainLooper);
            else
            {
                var handlerThread = new HandlerThread("LocationServiceThread");
                handlerThread.Start();

                _locationHandler = new Handler(handlerThread.Looper!);
            }

            _sendLocationAction = async () =>
            {
                if (!IsRunning) return;

                try
                {
                    await SendLocationWithRetry();
                }
                catch
                {
                    LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Ошибка отправки местоположения");
                }
                finally
                {
                    _locationHandler.PostDelayed(_sendLocationAction, UPDATE_LOCATION_INTERVAL);
                    LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Отправка местоположения запланирована");
                }
            };

            LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Сервис создан");
        }

        private async Task SendLocationWithRetry()
        {
            var METHOD_NAME = "SendLocationWithRetry";

            var location = await GpsService.GetLocationAsync();

            await _apiService.SendLocationAsync(location);

            LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Местоположение отправлено");
        }

        public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
        {
            var METHOD_NAME = "OnStartCommand";

            var notification = CreateNotification();

            if (OperatingSystem.IsAndroidVersionAtLeast(29))
                ServiceCompat.StartForeground(this, SERVICE_NOTIFICATION_ID, notification, (int)ForegroundService.TypeLocation);
            else
                StartForeground(SERVICE_NOTIFICATION_ID, notification);

            Update();

            LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Сервис запущен");

            return base.OnStartCommand(intent, StartCommandFlags.Redelivery, startId);
        }

        public async void Update()
        {
            var METHOD_NAME = "Update";

            var response = await _apiService.GetNextShiftAsync();

            if (Avalonia.Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime)
            {
                Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                {
                    response.Switch(
                        message =>
                        {
                            _statusService.UpdateShiftStatus(null, null);
                            LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Следующая смена отсутствует");
                        },
                        shift =>
                        {
                            _statusService.UpdateShiftStatus(shift.NextShiftStartTime, shift.NextShiftEndTime);
                            LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Найдена следующая смена");
                        });
                });
            }
            else
            {
                response.Switch(
                    message =>
                    {
                        _statusService.UpdateShiftStatus(null, null);
                        LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Следующая смена отсутствует");
                    },
                    shift =>
                    {
                        _statusService.UpdateShiftStatus(shift.NextShiftStartTime, shift.NextShiftEndTime);
                        LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Найдена следующая смена");
                    });
            }

            LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Обновление сервиса успешно");
        }

        private void UpdateNotification()
        {
            var notification = CreateNotification();
            var notificationManager = (NotificationManager)GetSystemService(NotificationService)!;
            notificationManager.Notify(SERVICE_NOTIFICATION_ID, notification);
        }

        private void OnStatusChanged(object? sender, EventArgs e)
        {
            var METHOD_NAME = "OnStatusChanged";

            if (_statusService == null) return;

            if (IsRunning != _statusService.IsWorkTime)
            {
                IsRunning = _statusService.IsWorkTime;

                if (IsRunning)
                {
                    _locationHandler.PostDelayed(_sendLocationAction, 0);
                    LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Отправка местоположения запущена");
                    Update();
                }
                else
                {
                    _locationHandler.RemoveCallbacks(_sendLocationAction);
                    LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Отправка местоположения остановлена");
                    Update();
                }
            }
        }

        private void OnTimeRemainingChanged(object? sender, EventArgs e)
        {
            if (_statusService == null) return;

            UpdateNotification();
        }

        public override void OnTaskRemoved(Intent? rootIntent)
        {
            var METHOD_NAME = "OnTaskRemoved";

            LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Приложение закрыто");

            base.OnTaskRemoved(rootIntent);
        }

        public override bool StopService(Intent? intent)
        {
            var METHOD_NAME = "StopService";

            _statusService.StatusChanged -= OnStatusChanged;

            if (_locationHandler?.Looper != Looper.MainLooper)
                _locationHandler?.Looper?.Quit();

            _locationHandler?.RemoveCallbacks(_sendLocationAction);

            IsRunning = false;

            ServiceCompat.StopForeground(this, ServiceCompat.StopForegroundRemove);
            StopSelf();

            LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Сервис остановлен");

            return base.StopService(intent);
        }

        public override void OnDestroy()
        {
            var METHOD_NAME = "OnDestroy";

            _statusService.StatusChanged -= OnStatusChanged;

            if (_locationHandler?.Looper != Looper.MainLooper)
                _locationHandler?.Looper?.Quit();

            _locationHandler?.RemoveCallbacks(_sendLocationAction);

            IsRunning = false;

            ServiceCompat.StopForeground(this, ServiceCompat.StopForegroundRemove);
            StopSelf();

            LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Сервис уничтожен");

            base.OnDestroy();
        }

        private Notification CreateNotification()
        {
            var intent = new Intent(this, typeof(MainActivity));

            var pendingIntent = PendingIntent.GetActivity(this, 0, intent,
                PendingIntentFlags.UpdateCurrent |
                (OperatingSystem.IsAndroidVersionAtLeast(31) ? PendingIntentFlags.Mutable : PendingIntentFlags.Immutable));

            if (OperatingSystem.IsAndroidVersionAtLeast(26) && !_isNotificationChannelCreated)
            {
                var channelId = SERVICE_NOTIFICATION_NAME;
                var channel = new NotificationChannel(
                    channelId,
                    "Foreground Service Channel",
                    NotificationImportance.Low);

                channel.EnableVibration(false);
                channel.SetShowBadge(false);
                channel.LockscreenVisibility = NotificationVisibility.Public;

                var notificationManager = (NotificationManager)GetSystemService(NotificationService)!;
                notificationManager.CreateNotificationChannel(channel);

                _isNotificationChannelCreated = true;
            }

            var builder = new Notification.Builder(this, SERVICE_NOTIFICATION_NAME)
                .SetContentText(GetNotificationText())
                .SetSmallIcon(Resource.Drawable.icon)
                .SetContentIntent(pendingIntent)
                .SetOngoing(true);

            if (OperatingSystem.IsAndroidVersionAtLeast(31))
            {
                builder.SetForegroundServiceBehavior((int)NotificationForegroundService.Immediate);
            }

            return builder.Build();
        }

        private string GetNotificationText()
        {
            if (_statusService == null)
                return "Загрузка статуса...";

            return _statusService.IsWorkTime
                ? $"Вы на смене: {_statusService.TimeRemaining?.ToString(@"hh\:mm\:ss") ?? "--:--:--"}"
                : $"Вы не на смене: {_statusService.TimeRemaining?.ToString(@"hh\:mm\:ss") ?? "--:--:--"}";
        }
    }
}
