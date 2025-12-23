using MySql.Data.MySqlClient;

namespace TaskManagementAPI.Services
{
    public class ConnectionService
    {
        private readonly string _connectionString;

        public ConnectionService(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new ArgumentNullException("Database connection string is not configured");
        }

        public MySqlConnection GetConnection()
        {
            return new MySqlConnection(_connectionString);
        }
    }
}