using MySql.Data.MySqlClient;
using TaskManagementAPI.Models;

namespace TaskManagementAPI.Services
{
    public class UserService
    {
        private readonly DatabaseService _databaseService;

        public UserService(DatabaseService databaseService)
        {
            _databaseService = databaseService;
        }

        public async Task<List<User>> GetAllUsersAsync()
        {
            var users = new List<User>();

            using var connection = _databaseService.GetConnection();
            await connection.OpenAsync();

            var query = "SELECT Id, Email, Name, Role, CreatedAt, IsActive FROM Users";
            using var cmd = new MySqlCommand(query, connection);

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                users.Add(new User
                {
                    Id = Convert.ToInt32(reader["Id"]),
                    Email = reader["Email"].ToString()!,
                    Name = reader["Name"].ToString()!,
                    Role = reader["Role"].ToString()!,
                    CreatedAt = Convert.ToDateTime(reader["CreatedAt"]),
                    IsActive = Convert.ToBoolean(reader["IsActive"])
                });
            }

            return users;
        }

        public async Task<User?> GetUserByIdAsync(int id)
        {
            using var connection = _databaseService.GetConnection();
            await connection.OpenAsync();

            var query = "SELECT Id, Email, Name, Role, CreatedAt, IsActive FROM Users WHERE Id = @Id";
            using var cmd = new MySqlCommand(query, connection);
            cmd.Parameters.AddWithValue("@Id", id);

            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new User
                {
                    Id = Convert.ToInt32(reader["Id"]),
                    Email = reader["Email"].ToString()!,
                    Name = reader["Name"].ToString()!,
                    Role = reader["Role"].ToString()!,
                    CreatedAt = Convert.ToDateTime(reader["CreatedAt"]),
                    IsActive = Convert.ToBoolean(reader["IsActive"])
                };
            }

            return null;
        }

        public async Task<bool> UpdateUserAsync(int id, RegisterRequest updateRequest)
        {
            using var connection = _databaseService.GetConnection();
            await connection.OpenAsync();

            var query = "UPDATE Users SET Email = @Email, Name = @Name, Role = @Role WHERE Id = @Id";
            using var cmd = new MySqlCommand(query, connection);
            cmd.Parameters.AddWithValue("@Email", updateRequest.Email);
            cmd.Parameters.AddWithValue("@Name", updateRequest.Name);
            cmd.Parameters.AddWithValue("@Role", updateRequest.Role);
            cmd.Parameters.AddWithValue("@Id", id);

            var result = await cmd.ExecuteNonQueryAsync();
            return result > 0;
        }

        public async Task<bool> DeleteUserAsync(int id)
        {
            using var connection = _databaseService.GetConnection();
            await connection.OpenAsync();

            var query = "UPDATE Users SET IsActive = false WHERE Id = @Id";
            using var cmd = new MySqlCommand(query, connection);
            cmd.Parameters.AddWithValue("@Id", id);

            var result = await cmd.ExecuteNonQueryAsync();
            return result > 0;
        }
    }
}