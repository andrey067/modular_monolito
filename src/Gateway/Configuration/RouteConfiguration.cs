namespace YARP.Gateway.Configuration;

public interface IRouteConfiguration
{
    bool IsRouteAuthenticated(string path);
}

public class RouteConfiguration : IRouteConfiguration
{
    private readonly HashSet<string> _authenticatedRoutes = new(StringComparer.OrdinalIgnoreCase)
    {
        "/api/users",
        "/api/events",
        "/api/tickets",
        "/api/attendance"
    };

    private readonly HashSet<string> _publicRoutes = new(StringComparer.OrdinalIgnoreCase)
    {
        "/api/auth/login",
        "/api/auth/register",
        "/api/auth/jwks"
    };

    public bool IsRouteAuthenticated(string path)
    {
        if (_publicRoutes.Any(r => path.StartsWith(r, StringComparison.OrdinalIgnoreCase)))
            return false;

        return _authenticatedRoutes.Any(r => path.StartsWith(r, StringComparison.OrdinalIgnoreCase));
    }
}