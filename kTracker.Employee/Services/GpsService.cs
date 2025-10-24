using System;
using System.Threading.Tasks;
using kTracker.Employee.Requests;
using Serilog;
using Xamarin.Essentials;

namespace kTracker.Employee.Services
{
    public static class GpsService
    {
        private const string CLASS_NAME = "GpsService";

        public static async Task<UpdateLocationRequest> GetLocationAsync()
        {
            try
            {
                var request = new GeolocationRequest(GeolocationAccuracy.Medium);

                var location = await Geolocation.GetLocationAsync(request);

                return location == null
                    ? throw new Exception("Не удалось получить местоположение")
                    : new UpdateLocationRequest(location.Latitude, location.Longitude);
            }
            catch (Exception ex)
            {
                LoggerManager.Error(CLASS_NAME, ex.Message);
                throw;
            }
        }
    }
}
