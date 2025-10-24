using System;
using Avalonia.Controls;
using kTracker.Employee.Interfaces;
using kTracker.Employee.Views;
using ReactiveUI;

namespace kTracker.Employee.ViewModels
{
    public class MainViewModel : ReactiveObject, INavigationService
    {
        private Control? _currentPage;
        public Control? CurrentPage { get => _currentPage; set => this.RaiseAndSetIfChanged(ref _currentPage, value); }

        private readonly ITrackingManager _trackingManager;

        private readonly LoginView _loginView;
        private readonly StatusView _statusView;

        public MainViewModel(IApiService apiService, IStatusService statusService, ITrackingManager trackingManager)
        {
            _trackingManager = trackingManager;

            _loginView = new LoginView { DataContext = new LoginViewModel(apiService, this) };

            _statusView = new StatusView { DataContext = new StatusViewModel(apiService, statusService, this) };
        }

        public void NavigateToLogin()
        {
            CurrentPage = _loginView;
            if (_trackingManager.IsRunning)
                _trackingManager.Stop();
        }

        public void NavigateToStatus()
        {
            CurrentPage = _statusView;

            if (_statusView.DataContext is StatusViewModel vm)
                vm.ReloadCommand.Execute().Subscribe();

            if (!_trackingManager.IsRunning)
                _trackingManager.Start();
        }
    }
}