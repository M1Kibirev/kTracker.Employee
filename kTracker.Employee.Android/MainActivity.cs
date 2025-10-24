using System;
using System.Collections.Generic;
using Android;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using AndroidX.Core.App;
using Avalonia;
using Avalonia.Android;
using Avalonia.ReactiveUI;
using kTracker.Employee.Android.Services;
using kTracker.Employee.Interfaces;
using kTracker.Employee.Services;
using Microsoft.Extensions.DependencyInjection;

namespace kTracker.Employee.Android;

[Activity(
    Label = "kTracker",
    Theme = "@style/MyTheme.NoActionBar",
    Icon = "@drawable/icon",
    LaunchMode = LaunchMode.SingleTask,
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public class MainActivity : AvaloniaMainActivity<App>
{
    private const string CLASS_NAME = "MainActivity.cs";

    private const string SERVICE_MANAGER_IS_RUNNING_KEY = "service_manager";
    private const string REFRESH_TOKEN_KEY = "refresh_token";

    public static string[] PermissionsLocation => new Lazy<string[]>(() =>
    {
        var permissions = new List<string>();

        if (OperatingSystem.IsAndroidVersionAtLeast(28))
            permissions.Add(Manifest.Permission.ForegroundService);

        if (OperatingSystem.IsAndroidVersionAtLeast(29))
            permissions.Add(Manifest.Permission.AccessBackgroundLocation);

        if (OperatingSystem.IsAndroidVersionAtLeast(33))
            permissions.Add(Manifest.Permission.PostNotifications);

        permissions.Add(Manifest.Permission.AccessCoarseLocation);
        permissions.Add(Manifest.Permission.AccessFineLocation);

        return [.. permissions];
    }).Value;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        var METHOD_NAME = "OnCreate";

        if (!HasPermissions())
            ActivityCompat.RequestPermissions(this, PermissionsLocation, 0);

        if (!LoggerManager.IsInitialized)
            LoggerManager.Init();

        LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Инициализация: LoggerManager");

        if (!ServiceManager.IsInitialized)
        {
            ServiceManager.AddService<IStorageService, StorageService>();
            LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Инициализация: TokenStorage");

            ServiceManager.AddService<IApiService>(sp =>
            {
                var tokenStorage = sp.GetRequiredService<IStorageService>();
                return new ApiService(tokenStorage);
            });
            LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Инициализация: ApiService");

            ServiceManager.AddService<IStatusService, StatusService>();
            LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Инициализация: StatusService");

            ServiceManager.AddService<ITrackingManager>(sp =>
            {
                return new TrackingManager(this);
            });
            LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Инициализация: TrackingManager");

            ServiceManager.Init();
            LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Инициализация: ServiceManager");
        }

        LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Инициализация: Andoid");

        base.OnCreate(savedInstanceState);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        LoggerManager.Information(CLASS_NAME, "OnDestroy", "Activity destroyed");
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        LoggerManager.Information(CLASS_NAME, "OnNewIntent", "Activity reused");
    }

    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder)
    {
        return base.CustomizeAppBuilder(builder)
            .WithInterFont()
            .UseReactiveUI();
    }

    bool HasPermissions()
    {
        foreach (var permission in PermissionsLocation)
            if (ActivityCompat.CheckSelfPermission(this, permission) != Permission.Granted)
                return false;
        return true;
    }
}
