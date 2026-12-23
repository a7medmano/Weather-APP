namespace Weather.Api.Services;

public static class ConnectionStrings
{
    /// <summary>
    /// Render (and most hosts) hand out a libpq-style URL: postgres://user:pass@host:port/db.
    /// Npgsql wants key=value, so translate it here.
    /// </summary>
    public static string FromDatabaseUrl(string databaseUrl)
    {
        var uri = new Uri(databaseUrl);
        var userInfo = uri.UserInfo.Split(':', 2);
        var user = Uri.UnescapeDataString(userInfo[0]);
        var password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty;
        var database = uri.AbsolutePath.TrimStart('/');
        var port = uri.Port > 0 ? uri.Port : 5432;

        return $"Host={uri.Host};Port={port};Database={database};Username={user};Password={password};" +
               "SSL Mode=Prefer;Trust Server Certificate=true;Pooling=true;Maximum Pool Size=20";
    }
}
