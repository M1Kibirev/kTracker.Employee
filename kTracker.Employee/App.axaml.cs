using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using kTracker.Employee.Interfaces;
using kTracker.Employee.Services;
using kTracker.Employee.ViewModels;
using kTracker.Employee.Views;

namespace kTracker.Employee;

public partial class App : Application
{
    private const string CLASS_NAME = "App.axaml.cs";

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override async void OnFrameworkInitializationCompleted()
    {
        var METHOD_NAME = "OnFrameworkInitializationCompleted";

        var apiService = ServiceManager.GetService<IApiService>();
        var statusService = ServiceManager.GetService<IStatusService>();
        var trackingManager = ServiceManager.GetService<ITrackingManager>();

        var mainViewModel = new MainViewModel(apiService, statusService, trackingManager);

        if (ApplicationLifetime is ISingleViewApplicationLifetime singleViewPlatform)
            singleViewPlatform.MainView = new MainView { DataContext = mainViewModel };

        try
        {
            if (await apiService.InitializeAsync())
            {
                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Авторизация прошла успешно");
                mainViewModel.NavigateToStatus();
            }
            else
            {
                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Пользователь не авторизирован");
                mainViewModel.NavigateToLogin();
            }
        }
        catch (Exception ex)
        {
            LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Ошибка при инициализации приложения", ex.Message);
            mainViewModel.NavigateToLogin();
        }

        base.OnFrameworkInitializationCompleted();
        LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Инициализация: UI");
    }
}
