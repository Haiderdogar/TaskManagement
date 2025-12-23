using MySql.Data.MySqlClient;
using TaskManagementAPI.Utilities;

namespace TaskManagementAPI.Services
{
    public class DatabaseService
    {
        private readonly string _connectionString;
        private readonly string _databaseName;

        public DatabaseService(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new ArgumentNullException("Database connection string is not configured");

            // Extract database name from connection string
            var builder = new MySqlConnectionStringBuilder(_connectionString);
            _databaseName = builder.Database;
        }

        public MySqlConnection GetConnection()
        {
            return new MySqlConnection(_connectionString);
        }

        public async Task InitializeDatabaseAsync()
        {
            // First connect without database to create it if needed
            var builder = new MySqlConnectionStringBuilder(_connectionString);
            var databaseName = builder.Database;
            builder.Database = ""; // Remove database name for initial connection
            var initialConnectionString = builder.ConnectionString;

            using var initialConnection = new MySqlConnection(initialConnectionString);
            await initialConnection.OpenAsync();

            // Create database if it doesn't exist
            var createDatabaseQuery = $"CREATE DATABASE IF NOT EXISTS {_databaseName}";
            using var createDbCmd = new MySqlCommand(createDatabaseQuery, initialConnection);
            await createDbCmd.ExecuteNonQueryAsync();
            Console.WriteLine($"Database '{_databaseName}' created or already exists");

            // Now connect to the specific database
            using var connection = GetConnection();
            await connection.OpenAsync();

            // Create Users table
            var createUsersTable = @"
                CREATE TABLE IF NOT EXISTS Users (
                    Id INT AUTO_INCREMENT PRIMARY KEY,
                    Email VARCHAR(255) UNIQUE NOT NULL,
                    PasswordHash VARCHAR(255) NOT NULL,
                    Name VARCHAR(255) NOT NULL,
                    Role ENUM('admin', 'member') NOT NULL DEFAULT 'member',
                    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
                    IsActive BOOLEAN DEFAULT true
                )";

            using var cmd1 = new MySqlCommand(createUsersTable, connection);
            await cmd1.ExecuteNonQueryAsync();
            Console.WriteLine("Users table created or already exists");

            // Create Tasks table
            var createTasksTable = @"
                CREATE TABLE IF NOT EXISTS Tasks (
                    Id INT AUTO_INCREMENT PRIMARY KEY,
                    Title VARCHAR(255) NOT NULL,
                    Description TEXT,
                    Status ENUM('pending', 'in progress', 'completed') DEFAULT 'pending',
                    Deadline DATETIME NULL,
                    AssignedTo INT NULL,
                    CreatedBy INT NOT NULL,
                    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
                    UpdatedAt DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
                    FOREIGN KEY (AssignedTo) REFERENCES Users(Id),
                    FOREIGN KEY (CreatedBy) REFERENCES Users(Id)
                )";

            using var cmd2 = new MySqlCommand(createTasksTable, connection);
            await cmd2.ExecuteNonQueryAsync();
            Console.WriteLine("Tasks table created or already exists");

            // Create default admin user if it doesn't exist
            await CreateDefaultAdminUserAsync(connection);
        }

        private async Task CreateDefaultAdminUserAsync(MySqlConnection connection)
        {
            var checkAdminQuery = "SELECT COUNT(*) FROM Users WHERE Role = 'admin'";
            using var checkAdminCmd = new MySqlCommand(checkAdminQuery, connection);
            var adminCount = Convert.ToInt32(await checkAdminCmd.ExecuteScalarAsync());

            if (adminCount == 0)
            {
                var passwordHasher = new PasswordHasher();
                var adminPasswordHash = passwordHasher.HashPassword("admin123");

                var insertAdminQuery = @"
                    INSERT INTO Users (Email, PasswordHash, Name, Role) 
                    VALUES ('admin@taskmanager.com', @PasswordHash, 'Administrator', 'admin')";

                using var insertAdminCmd = new MySqlCommand(insertAdminQuery, connection);
                insertAdminCmd.Parameters.AddWithValue("@PasswordHash", adminPasswordHash);

                var result = await insertAdminCmd.ExecuteNonQueryAsync();
                if (result > 0)
                {
                    Console.WriteLine("Default admin user created successfully!");
                    Console.WriteLine("Email: admin@taskmanager.com");
                    Console.WriteLine("Password: admin123");
                }
                else
                {
                    Console.WriteLine("Failed to create default admin user");
                }
            }
            else
            {
                Console.WriteLine("Admin user already exists");
            }
        }
    }
}