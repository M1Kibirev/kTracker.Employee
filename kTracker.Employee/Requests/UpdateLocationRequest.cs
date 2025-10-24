namespace kTracker.Employee.Requests
{
    public class UpdateLocationRequest(double latitude, double longitude)
    {
        public double Latitude { get; set; } = latitude;
        public double Longitude { get; set; } = longitude;
    }
}
