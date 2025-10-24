using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive;
using System.Text;
using System.Threading.Tasks;
using kTracker.Employee.Interfaces;
using kTracker.Employee.Requests;
using kTracker.Employee.Services;
using ReactiveUI;
using Serilog;

namespace kTracker.Employee.ViewModels
{
    public class LoginViewModel : ReactiveObject
    {
        private readonly IApiService _apiService;
        private readonly INavigationService _navigationService;

        private const string CLASS_NAME = "LoginViewModel.cs";

        private string _username = string.Empty;
        public string Username { get => _username; set => this.RaiseAndSetIfChanged(ref _username, value); }

        private string _password = string.Empty;
        public string Password { get => _password; set => this.RaiseAndSetIfChanged(ref _password, value); }

        private string? _errorMessage;
        public string? ErrorMessage { get => _errorMessage; set => this.RaiseAndSetIfChanged(ref _errorMessage, value); }

        public ReactiveCommand<Unit, Unit> LoginCommand { get; }

        public LoginViewModel(IApiService apiService, INavigationService navigationService)
        {
            _apiService = apiService;
            _navigationService = navigationService;
            LoginCommand = ReactiveCommand.CreateFromTask(LoginAsync);
        }

        private async Task LoginAsync()
        {
            var METHOD_NAME = "LoginAsync";

            try
            {
                if (!string.IsNullOrWhiteSpace(Username) && !string.IsNullOrWhiteSpace(Password))
                {
                    ErrorMessage = string.Empty;

                    var loginRequest = new LoginRequest(Username, Password);
                    var response = await _apiService.LoginAsync(loginRequest);

                    if (response.Success)
                    {
                        LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Успешный вход");
                        _navigationService.NavigateToStatus();
                    }
                    else
                    {
                        ErrorMessage = response.Message ?? "Неизвестная ошибка сервера";
                        LoggerManager.Warning(CLASS_NAME, METHOD_NAME, ErrorMessage);
                    }

                    Password = string.Empty;
                }
                else
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Попытка входа с пустыми полями");
                    ErrorMessage = "Поля не должны быть пустыми";
                }
            }
            catch (Exception ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Произошла ошибка при входе", ex.Message);
                ErrorMessage = "Произошла ошибка при входе";
            }
        }
    }
}
