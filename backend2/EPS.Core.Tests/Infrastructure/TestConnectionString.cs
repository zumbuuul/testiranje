namespace EPS.Core.Tests.Infrastructure;

internal static class TestConnectionString
{
    public static string Read()
    {
        var value = Environment.GetEnvironmentVariable("SUPABASE_POSTGRES_CONNECTION_STRING")
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__SupabasePostgres");

        if (!string.IsNullOrWhiteSpace(value))
        {
            return value;
        }

        var directory = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (directory is not null)
        {
            var dotenvPath = Path.Combine(directory.FullName, ".env");
            if (File.Exists(dotenvPath))
            {
                value = File.ReadLines(dotenvPath)
                    .Select(line => line.Trim())
                    .Where(line => line.Length > 0 && !line.StartsWith('#'))
                    .Select(line => line.Split('=', 2))
                    .Where(parts => parts.Length == 2 && parts[0].Trim() == "SUPABASE_POSTGRES_CONNECTION_STRING")
                    .Select(parts => parts[1].Trim().Trim('"', '\''))
                    .FirstOrDefault();

                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Podesi SUPABASE_POSTGRES_CONNECTION_STRING ili ConnectionStrings__SupabasePostgres pre pokretanja komponentnih testova.");
    }
}
