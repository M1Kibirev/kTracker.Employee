using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive;
using System.Text;
using System.Threading.Tasks;
using kTracker.Employee.Interfaces;
using kTracker.Employee.Requests;
using kTracker.Employee.Services;
using kTracker.Employee.Views;
using ReactiveUI;
using Serilog;

namespace kTracker.Employee.ViewModels
{
    public class StatusViewModel : ReactiveObject
    {
        private const string CLASS_NAME = "StatusViewModel.cs";

        private readonly IApiService _apiService;
        private readonly IStatusService _statusService;
        private readonly INavigationService _navigationService;

        private string? _statusTitle;
        public string? StatusTitle { get => _statusTitle; set => this.RaiseAndSetIfChanged(ref _statusTitle, value); }

        private string? _timeRemaining;
        public string? TimeRemaining { get => _timeRemaining; set => this.RaiseAndSetIfChanged(ref _timeRemaining, value); }

        public ReactiveCommand<Unit, Unit> LogoutCommand { get; }
        public ReactiveCommand<Unit, Unit> ReloadCommand { get; }

        public StatusViewModel(IApiService apiService, IStatusService statusService, INavigationService navigationService)
        {
            _apiService = apiService;
            _statusService = statusService;
            _navigationService = navigationService;

            _statusService.TimeRemainingChanged += OnTimeRemainingChanged;

            LogoutCommand = ReactiveCommand.CreateFromTask(LogoutAsync);
            ReloadCommand = ReactiveCommand.CreateFromTask(ReloadAsync);
        }

        private void OnTimeRemainingChanged(object? sender, EventArgs e)
        {
            StatusTitle = _statusService.IsWorkTime ? "Вы на смене" : "Вы не на смене";
            TimeRemaining = _statusService.TimeRemaining?.ToString(@"hh\:mm\:ss") ?? "--:--:--";
        }

        private async Task LogoutAsync()
        {
            var METHOD_NAME = "LogoutAsync";

            try
            {
                var response = await _apiService.LogoutAsync();

                if (response.Success)
                {
                    LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Успешный выход из системы");
                    _navigationService.NavigateToLogin();
                }
                else
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Сервер отклонил запрос выхода");
                }
            }
            catch (Exception ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Ошибка при выходе из системы", ex.Message);
            }
        }

        private async Task ReloadAsync()
        {
            var METHOD_NAME = "ReloadAsync";

            var response = await _apiService.GetNextShiftAsync();

            response.Switch(
                message =>
                {
                    LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Следующей смены не существует");
                    _statusService.UpdateShiftStatus(null, null);
                },
                shift =>
                {
                    LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Получена следующая смена");
                    _statusService.UpdateShiftStatus(shift.NextShiftStartTime, shift.NextShiftEndTime);
                });
        }
    }
}
