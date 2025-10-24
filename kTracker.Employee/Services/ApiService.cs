using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Avalonia.Controls;
using kTracker.Employee.Interfaces;
using kTracker.Employee.Requests;
using kTracker.Employee.Responses;
using OneOf;

namespace kTracker.Employee.Services
{
    public class ApiService : IApiService
    {
        private readonly HttpClient _client;
        private readonly IStorageService _tokenStorage;
        private readonly JsonSerializerOptions _jsonOptions;

        private const string CLASS_NAME = "ApiService.cs";

        private const string UNKNOWN_ERROR = "Неизвестная ошибка сервера";

        private const string ACCESS_TOKEN_KEY = "access_token_test";
        private const string REFRESH_TOKEN_KEY = "refresh_token_test";

        public ApiService(IStorageService tokenStorage, string address = "https://localhost7294/api/")
        {
            _client = new(new HttpClientHandler
            { ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator })
            { BaseAddress = new Uri(address) };

            _tokenStorage = tokenStorage;
            _jsonOptions = new() { PropertyNameCaseInsensitive = true };
        }

        public async Task<MessageResponse> LoginAsync(LoginRequest request)
        {
            var METHOD_NAME = "LoginAsync";

            try
            {
                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Попытка входа пользователя");

                var response = await _client.PostAsJsonAsync("auth/login/employee", request);
                var body = await response.Content.ReadAsStringAsync();
                var doc = JsonDocument.Parse(body);

                if (!response.IsSuccessStatusCode)
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Ошибка входа");
                    return new MessageResponse(false, doc.RootElement.GetProperty("message").GetString() ?? UNKNOWN_ERROR);
                }

                var authResponse = JsonSerializer.Deserialize<TokenResponse>(body, _jsonOptions);

                if (authResponse != null)
                {
                    _client.DefaultRequestHeaders.Authorization = new("Bearer", authResponse.AccessToken);

                    await _tokenStorage.SetAsync(ACCESS_TOKEN_KEY, authResponse.AccessToken);
                    await _tokenStorage.SetAsync(REFRESH_TOKEN_KEY, authResponse.RefreshToken);
                }
                else
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Ошибка входа");
                    return new MessageResponse(false, doc.RootElement.GetProperty("message").GetString() ?? UNKNOWN_ERROR);
                }

                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Успешный вход");
                return new MessageResponse(true, "Вы успешно авторизовались");
            }
            catch (JsonException ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Ошибка парсинга JSON", ex.Message);
                return new MessageResponse(false, "Ошибка парсинга JSON");
            }
            catch (HttpRequestException ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Ошибка сети", ex.Message);
                return new MessageResponse(false, "Ошибка сети");
            }
            catch (Exception ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Необработанное исключение", ex.Message);
                return new MessageResponse(false, "Внутренняя ошибка сервера");
            }
        }

        public async Task<MessageResponse> RefreshTokenAsync()
        {
            var METHOD_NAME = "RefreshTokenAsync";

            try
            {
                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Попытка обновления токена доступа");

                var refreshToken = await _tokenStorage.GetAsync(REFRESH_TOKEN_KEY);
                if (string.IsNullOrEmpty(refreshToken))
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Access токен не может быть обновлён без refresh токена");
                    return new MessageResponse(false, "Токен не получен");
                }

                var response = await _client.PutAsJsonAsync("auth/me/token",
                    new TokenRequest() { RefreshToken = refreshToken });

                var body = await response.Content.ReadAsStringAsync();
                var doc = JsonDocument.Parse(body);

                if (!response.IsSuccessStatusCode)
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Ошибка обновления токена");
                    await _tokenStorage.RemoveAsync(REFRESH_TOKEN_KEY);
                    return new MessageResponse(false, doc.RootElement.GetProperty("message").GetString() ?? UNKNOWN_ERROR);
                }

                var newTokens = JsonSerializer.Deserialize<TokenResponse>(body, _jsonOptions);
                if (newTokens == null)
                {
                    LoggerManager.Error(CLASS_NAME, METHOD_NAME, "Токен не получен после успешного ответа сервера");
                    return new MessageResponse(false, "Токен не получен");
                }

                _client.DefaultRequestHeaders.Authorization = new("Bearer", newTokens.AccessToken);

                await _tokenStorage.SetAsync(ACCESS_TOKEN_KEY, newTokens.AccessToken);
                await _tokenStorage.SetAsync(REFRESH_TOKEN_KEY, newTokens.RefreshToken);

                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Токены успешно обновлены");
                return new MessageResponse(true, "Токены успешно обновлены");
            }
            catch (JsonException ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Ошибка парсинга JSON", ex.Message);
                return new MessageResponse(false, "Ошибка парсинга JSON");
            }
            catch (HttpRequestException ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Ошибка сети", ex.Message);
                return new MessageResponse(false, "Ошибка сети");
            }
            catch (Exception ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Необработанное исключение", ex.Message);
                return new MessageResponse(false, "Внутренняя ошибка сервера");
            }
        }

        public async Task<MessageResponse> SendLocationAsync(UpdateLocationRequest request)
        {
            var METHOD_NAME = "SendLocationAsync";
            try
            {
                LoggerManager.Information(CLASS_NAME, METHOD_NAME,
                    $"Отправка местоположения: {request.Latitude}, {request.Longitude}");

                var response = await _client.PutAsJsonAsync("employee/location", request);

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    var refreshResponse = await RefreshTokenAsync();

                    if (refreshResponse.Success)
                        return await SendLocationAsync(request);
                }

                var body = await response.Content.ReadAsStringAsync();
                var doc = JsonDocument.Parse(body);


                if (!response.IsSuccessStatusCode)
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Ошибка отправки местоположения");
                    return new MessageResponse(false, doc.RootElement.GetProperty("message").GetString() ?? UNKNOWN_ERROR);
                }

                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Местоположение успешно отправлено");
                return new MessageResponse(true, "Местоположение успешно отправлено");
            }
            catch (JsonException ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Ошибка парсинга JSON", ex.Message);
                return new MessageResponse(false, "Ошибка парсинга JSON");
            }
            catch (HttpRequestException ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Ошибка сети", ex.Message);
                return new MessageResponse(false, "Ошибка сети");
            }
            catch (Exception ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Необработанное исключение", ex.Message);
                return new MessageResponse(false, "Внутренняя ошибка сервера");
            }
        }

        public async Task<OneOf<MessageResponse, NextShiftResponse>> GetNextShiftAsync()
        {
            var METHOD_NAME = "GetNextShiftAsync";

            try
            {
                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Запрос следующей смены");

                var response = await _client.GetAsync("employee/next-shift");

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    await RefreshTokenAsync();
                    return await GetNextShiftAsync();
                }

                var body = await response.Content.ReadAsStringAsync();
                var doc = JsonDocument.Parse(body);

                if (response.IsSuccessStatusCode)
                {
                    var nextShift = JsonSerializer.Deserialize<NextShiftResponse>(body, _jsonOptions);

                    if (nextShift != null)
                    {
                        LoggerManager.Information(CLASS_NAME, METHOD_NAME,
                            $"Получена информация о следующей смене: {nextShift.NextShiftStartTime} - {nextShift.NextShiftEndTime}");
                        return nextShift;
                    }
                    else
                    {
                        LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Ошибка получения смены");
                        return new MessageResponse(false, doc.RootElement.GetProperty("message").GetString() ?? UNKNOWN_ERROR);
                    }
                }
                else
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Ошибка получения смены");
                    return new MessageResponse(false, doc.RootElement.GetProperty("message").GetString() ?? UNKNOWN_ERROR);
                }
            }
            catch (JsonException ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Ошибка парсинга JSON", ex.Message);
                return new MessageResponse(false, "Ошибка парсинга JSON");
            }
            catch (HttpRequestException ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Ошибка сети", ex.Message);
                return new MessageResponse(false, "Ошибка сети");
            }
            catch (Exception ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Необработанное исключение", ex.Message);
                return new MessageResponse(false, "Внутренняя ошибка сервера");
            }
        }

        public async Task<MessageResponse> LogoutAsync()
        {
            var METHOD_NAME = "LogoutAsync";

            try
            {
                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Попытка выхода из системы");

                var response = await _client.DeleteAsync("auth/me/logout");

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    await RefreshTokenAsync();
                    return await LogoutAsync();
                }

                var body = await response.Content.ReadAsStringAsync();
                var doc = JsonDocument.Parse(body);

                if (!response.IsSuccessStatusCode)
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Ошибка выхода из системы");
                    return new MessageResponse(false, doc.RootElement.GetProperty("message").GetString() ?? UNKNOWN_ERROR);
                }

                _client.DefaultRequestHeaders.Authorization = null;

                await _tokenStorage.RemoveAsync(ACCESS_TOKEN_KEY);
                await _tokenStorage.RemoveAsync(REFRESH_TOKEN_KEY);

                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Успешный выход из системы");
                return new MessageResponse(true, "Успешный выход из системы");
            }
            catch (JsonException ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Ошибка парсинга JSON", ex.Message);
                return new MessageResponse(false, "Ошибка парсинга JSON");
            }
            catch (HttpRequestException ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Ошибка сети", ex.Message);
                return new MessageResponse(false, "Ошибка сети");
            }
            catch (Exception ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Необработанное исключение", ex.Message);
                return new MessageResponse(false, "Внутренняя ошибка сервера");
            }
        }

        public async Task<bool> InitializeAsync()
        {
            var METHOD_NAME = "InitializeAsync";

            try
            {
                var accessToken = await _tokenStorage.GetAsync(ACCESS_TOKEN_KEY);

                if (!string.IsNullOrEmpty(accessToken))
                {
                    _client.DefaultRequestHeaders.Authorization = new("Bearer", accessToken);

                    var isValid = await ValidateTokenAsync();
                    if (isValid)
                    {
                        LoggerManager.Information(CLASS_NAME, METHOD_NAME, "API сервис инициализирован валидным токеном");
                        return true;
                    }

                    var refreshResult = await RefreshTokenAsync();
                    if (refreshResult.Success)
                    {
                        LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Токен успешно обновлен при инициализации");
                        return true;
                    }
                }

                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "API сервис не инициализирован валидным токеном");
                return false;
            }
            catch (Exception ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Необработанное исключение", ex.Message);
                return false;
            }
        }

        public async Task<bool> ValidateTokenAsync()
        {
            var METHOD_NAME = "ValidateTokenAsync";

            try
            {
                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Проверка валидности токена");
                var response = await _client.GetAsync("auth/me/validate");

                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                LoggerManager.ExtendedError(CLASS_NAME, METHOD_NAME, "Необработанное исключение", ex.Message);
                return false;
            }
        }
    }
}
