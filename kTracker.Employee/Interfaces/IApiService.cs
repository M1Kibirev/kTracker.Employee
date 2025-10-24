using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using kTracker.Employee.Requests;
using kTracker.Employee.Responses;
using kTracker.Employee.Services;
using OneOf;

namespace kTracker.Employee.Interfaces
{
    public interface IApiService
    {
        public Task<MessageResponse> LoginAsync(LoginRequest request);
        public Task<MessageResponse> RefreshTokenAsync();
        public Task<MessageResponse> LogoutAsync();
        public Task<MessageResponse> SendLocationAsync(UpdateLocationRequest request);
        public Task<OneOf<MessageResponse, NextShiftResponse>> GetNextShiftAsync();
        public Task<bool> InitializeAsync();
        public Task<bool> ValidateTokenAsync();
    }
}
