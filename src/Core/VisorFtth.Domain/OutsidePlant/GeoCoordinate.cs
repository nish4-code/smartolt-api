namespace VisorFtth.Domain.OutsidePlant;

public readonly record struct GeoCoordinate(double Latitude, double Longitude)
{
    private const double EarthRadiusMeters = 6371000.0;

    public double CalculateDistanceMeters(GeoCoordinate target)
    {
        var dLat = DegreesToRadians(target.Latitude - Latitude);
        var dLon = DegreesToRadians(target.Longitude - Longitude);
        var lat1 = DegreesToRadians(Latitude);
        var lat2 = DegreesToRadians(target.Latitude);

        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(lat1) * Math.Cos(lat2) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return Math.Round(EarthRadiusMeters * c, 1);
    }

    private static double DegreesToRadians(double degrees) => degrees * Math.PI / 180.0;
}
