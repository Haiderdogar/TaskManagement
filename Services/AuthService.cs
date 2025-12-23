using MySql.Data.MySqlClient;
using TaskManagementAPI.Models;
using TaskManagementAPI.Utilities;

namespace TaskManagementAPI.Services
{
    public class AuthService
    {
        private readonly ConnectionService _connectionService;
        private readonly PasswordHasher _passwordHasher;
        private readonly JwtHelper _jwtHelper;

        public AuthService(ConnectionService connectionService, PasswordHasher passwordHasher, JwtHelper jwtHelper)
        {
            _connectionService = connectionService;
            _passwordHasher = passwordHasher;
            _jwtHelper = jwtHelper;
        }

        public async Task<string?> LoginAsync(LoginRequest loginRequest)
        {
            using var connection = _connectionService.GetConnection();
            await connection.OpenAsync();

            var query = "SELECT * FROM Users WHERE Email = @Email AND IsActive = true";
            using var cmd = new MySqlCommand(query, connection);
            cmd.Parameters.AddWithValue("@Email", loginRequest.Email);

            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                var storedHash = reader["PasswordHash"].ToString();
                if (_passwordHasher.VerifyPassword(loginRequest.Password, storedHash!))
                {
                    var user = new User
                    {
                        Id = Convert.ToInt32(reader["Id"]),
                        Email = reader["Email"].ToString()!,
                        Name = reader["Name"].ToString()!,
                        Role = reader["Role"].ToString()!
                    };

                    return _jwtHelper.GenerateToken(user);
                }
            }

            return null;
        }

        public async Task<bool> RegisterAsync(RegisterRequest registerRequest, int createdBy)
        {
            using var connection = _connectionService.GetConnection();
            await connection.OpenAsync();

            // Check if email already exists
            var checkEmailQuery = "SELECT COUNT(*) FROM Users WHERE Email = @Email";
            using var checkEmailCmd = new MySqlCommand(checkEmailQuery, connection);
            checkEmailCmd.Parameters.AddWithValue("@Email", registerRequest.Email);

            var emailCount = Convert.ToInt32(await checkEmailCmd.ExecuteScalarAsync());
            if (emailCount > 0)
            {
                return false;
            }

            // Hash password and insert new user
            var passwordHash = _passwordHasher.HashPassword(registerRequest.Password);

            var insertQuery = @"
                INSERT INTO Users (Email, PasswordHash, Name, Role) 
                VALUES (@Email, @PasswordHash, @Name, @Role)";

            using var insertCmd = new MySqlCommand(insertQuery, connection);
            insertCmd.Parameters.AddWithValue("@Email", registerRequest.Email);
            insertCmd.Parameters.AddWithValue("@PasswordHash", passwordHash);
            insertCmd.Parameters.AddWithValue("@Name", registerRequest.Name);
            insertCmd.Parameters.AddWithValue("@Role", registerRequest.Role);

            var result = await insertCmd.ExecuteNonQueryAsync();
            return result > 0;
        }
    }
}