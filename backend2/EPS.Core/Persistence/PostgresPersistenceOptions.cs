using System;
using NHibernate.Dialect;
using Npgsql;

namespace app.Persistence
{
    public sealed class PostgresPersistenceOptions
    {
        public PostgresPersistenceOptions(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException("PostgreSQL connection string is required.", nameof(connectionString));
            }

            ConnectionString = NormalizeConnectionString(connectionString);
        }

        public string ConnectionString { get; }

        public bool ShowSql { get; set; }

        public bool FormatSql { get; set; } = true;

        public Type DialectType { get; set; } = typeof(PostgreSQLDialect);

        private static string NormalizeConnectionString(string value)
        {
            if (Uri.TryCreate(value, UriKind.Absolute, out var uri)
                && (string.Equals(uri.Scheme, "postgresql", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(uri.Scheme, "postgres", StringComparison.OrdinalIgnoreCase)))
            {
                var userInfo = uri.UserInfo;
                var separator = userInfo.IndexOf(':');
                if (separator <= 0 || separator == userInfo.Length - 1)
                {
                    throw new ArgumentException("PostgreSQL URI must include username and password.", nameof(value));
                }

                var builder = new NpgsqlConnectionStringBuilder
                {
                    Host = uri.Host,
                    Port = uri.IsDefaultPort ? 5432 : uri.Port,
                    Database = Uri.UnescapeDataString(uri.AbsolutePath.Trim('/')),
                    Username = Uri.UnescapeDataString(userInfo.Substring(0, separator)),
                    Password = Uri.UnescapeDataString(userInfo.Substring(separator + 1)),
                    SslMode = SslMode.Require
                };

                return builder.ConnectionString;
            }

            var connectionStringBuilder = new NpgsqlConnectionStringBuilder(value)
            {
                SslMode = SslMode.Require
            };

            return connectionStringBuilder.ConnectionString;
        }
    }
}
