using MySql.Data.MySqlClient;
using TaskManagementAPI.Models;

namespace TaskManagementAPI.Services
{
    public class TaskService
    {
        private readonly DatabaseService _databaseService;

        public TaskService(DatabaseService databaseService)
        {
            _databaseService = databaseService;
        }

        public async Task<List<Tasks>> GetAllTasksAsync(string? status = null, DateTime? deadline = null)
        {
            var tasks = new List<Tasks>();

            using var connection = _databaseService.GetConnection();
            await connection.OpenAsync();

            var query = @"
                SELECT t.Id, t.Title, t.Description, t.Status, t.Deadline, 
                       t.AssignedTo, t.CreatedBy, t.CreatedAt, t.UpdatedAt,
                       u.Name as AssignedToName
                FROM Tasks t
                LEFT JOIN Users u ON t.AssignedTo = u.Id
                WHERE 1=1";

            if (!string.IsNullOrEmpty(status))
            {
                query += " AND t.Status = @Status";
            }

            if (deadline.HasValue)
            {
                query += " AND DATE(t.Deadline) = DATE(@Deadline)";
            }

            using var cmd = new MySqlCommand(query, connection);

            if (!string.IsNullOrEmpty(status))
            {
                cmd.Parameters.AddWithValue("@Status", status);
            }

            if (deadline.HasValue)
            {
                cmd.Parameters.AddWithValue("@Deadline", deadline.Value);
            }

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                tasks.Add(new Tasks
                {
                    Id = Convert.ToInt32(reader["Id"]),
                    Title = reader["Title"].ToString()!,
                    Description = reader["Description"].ToString()!,
                    Status = reader["Status"].ToString()!,
                    Deadline = reader["Deadline"] == DBNull.Value ? null : Convert.ToDateTime(reader["Deadline"]),
                    AssignedTo = reader["AssignedTo"] == DBNull.Value ? null : Convert.ToInt32(reader["AssignedTo"]),
                    CreatedBy = Convert.ToInt32(reader["CreatedBy"]),
                    CreatedAt = Convert.ToDateTime(reader["CreatedAt"]),
                    UpdatedAt = Convert.ToDateTime(reader["UpdatedAt"])
                });
            }

            return tasks;
        }

        public async Task<Tasks?> GetTaskByIdAsync(int id)
        {
            using var connection = _databaseService.GetConnection();
            await connection.OpenAsync();

            var query = @"
                SELECT t.Id, t.Title, t.Description, t.Status, t.Deadline, 
                       t.AssignedTo, t.CreatedBy, t.CreatedAt, t.UpdatedAt,
                       u.Name as AssignedToName
                FROM Tasks t
                LEFT JOIN Users u ON t.AssignedTo = u.Id
                WHERE t.Id = @Id";

            using var cmd = new MySqlCommand(query, connection);
            cmd.Parameters.AddWithValue("@Id", id);

            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new Tasks
                {
                    Id = Convert.ToInt32(reader["Id"]),
                    Title = reader["Title"].ToString()!,
                    Description = reader["Description"].ToString()!,
                    Status = reader["Status"].ToString()!,
                    Deadline = reader["Deadline"] == DBNull.Value ? null : Convert.ToDateTime(reader["Deadline"]),
                    AssignedTo = reader["AssignedTo"] == DBNull.Value ? null : Convert.ToInt32(reader["AssignedTo"]),
                    CreatedBy = Convert.ToInt32(reader["CreatedBy"]),
                    CreatedAt = Convert.ToDateTime(reader["CreatedAt"]),
                    UpdatedAt = Convert.ToDateTime(reader["UpdatedAt"])
                };
            }

            return null;
        }

        public async Task<int> CreateTaskAsync(Tasks task)
        {
            using var connection = _databaseService.GetConnection();
            await connection.OpenAsync();

            var query = @"
                INSERT INTO Tasks (Title, Description, Status, Deadline, AssignedTo, CreatedBy) 
                VALUES (@Title, @Description, @Status, @Deadline, @AssignedTo, @CreatedBy);
                SELECT LAST_INSERT_ID();";

            using var cmd = new MySqlCommand(query, connection);
            cmd.Parameters.AddWithValue("@Title", task.Title);
            cmd.Parameters.AddWithValue("@Description", task.Description);
            cmd.Parameters.AddWithValue("@Status", task.Status);
            cmd.Parameters.AddWithValue("@Deadline", task.Deadline ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@AssignedTo", task.AssignedTo ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@CreatedBy", task.CreatedBy);

            var result = await cmd.ExecuteScalarAsync();
            return Convert.ToInt32(result);
        }

        public async Task<bool> UpdateTaskAsync(int id, Tasks task)
        {
            using var connection = _databaseService.GetConnection();
            await connection.OpenAsync();

            var query = @"
                UPDATE Tasks 
                SET Title = @Title, Description = @Description, Status = @Status, 
                    Deadline = @Deadline, AssignedTo = @AssignedTo, UpdatedAt = CURRENT_TIMESTAMP
                WHERE Id = @Id";

            using var cmd = new MySqlCommand(query, connection);
            cmd.Parameters.AddWithValue("@Title", task.Title);
            cmd.Parameters.AddWithValue("@Description", task.Description);
            cmd.Parameters.AddWithValue("@Status", task.Status);
            cmd.Parameters.AddWithValue("@Deadline", task.Deadline ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@AssignedTo", task.AssignedTo ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@Id", id);

            var result = await cmd.ExecuteNonQueryAsync();
            return result > 0;
        }

        public async Task<bool> DeleteTaskAsync(int id)
        {
            using var connection = _databaseService.GetConnection();
            await connection.OpenAsync();

            var query = "DELETE FROM Tasks WHERE Id = @Id";
            using var cmd = new MySqlCommand(query, connection);
            cmd.Parameters.AddWithValue("@Id", id);

            var result = await cmd.ExecuteNonQueryAsync();
            return result > 0;
        }

        public async Task<bool> AssignTaskAsync(int taskId, int memberId, DateTime deadline)
        {
            using var connection = _databaseService.GetConnection();
            await connection.OpenAsync();

            var query = @"
                UPDATE Tasks 
                SET AssignedTo = @MemberId, Status = 'pending', Deadline = @Deadline, UpdatedAt = CURRENT_TIMESTAMP
                WHERE Id = @TaskId";

            using var cmd = new MySqlCommand(query, connection);
            cmd.Parameters.AddWithValue("@MemberId", memberId);
            cmd.Parameters.AddWithValue("@Deadline", deadline);
            cmd.Parameters.AddWithValue("@TaskId", taskId);

            var result = await cmd.ExecuteNonQueryAsync();
            return result > 0;
        }

        public async Task<bool> UnassignTaskAsync(int taskId)
        {
            using var connection = _databaseService.GetConnection();
            await connection.OpenAsync();

            var query = @"
                UPDATE Tasks 
                SET AssignedTo = NULL, Status = 'pending', UpdatedAt = CURRENT_TIMESTAMP
                WHERE Id = @TaskId";

            using var cmd = new MySqlCommand(query, connection);
            cmd.Parameters.AddWithValue("@TaskId", taskId);

            var result = await cmd.ExecuteNonQueryAsync();
            return result > 0;
        }

        public async Task<List<Tasks>> GetTasksByMemberAsync(int memberId)
        {
            var tasks = new List<Tasks>();

            using var connection = _databaseService.GetConnection();
            await connection.OpenAsync();

            var query = @"
        SELECT t.Id, t.Title, t.Description, t.Status, t.Deadline, 
               t.AssignedTo, t.CreatedBy, t.CreatedAt, t.UpdatedAt,
               u.Name as AssignedToName
        FROM Tasks t
        LEFT JOIN Users u ON t.AssignedTo = u.Id
        WHERE t.AssignedTo = @MemberId";

            using var cmd = new MySqlCommand(query, connection);
            cmd.Parameters.AddWithValue("@MemberId", memberId);

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                tasks.Add(new Tasks
                {
                    Id = Convert.ToInt32(reader["Id"]),
                    Title = reader["Title"].ToString()!,
                    Description = reader["Description"].ToString()!,
                    Status = reader["Status"].ToString()!,
                    Deadline = reader["Deadline"] == DBNull.Value ? null : Convert.ToDateTime(reader["Deadline"]),
                    AssignedTo = reader["AssignedTo"] == DBNull.Value ? null : Convert.ToInt32(reader["AssignedTo"]),
                    CreatedBy = Convert.ToInt32(reader["CreatedBy"]),
                    CreatedAt = Convert.ToDateTime(reader["CreatedAt"]),
                    UpdatedAt = Convert.ToDateTime(reader["UpdatedAt"])
                });
            }

            return tasks;
        }

        public async Task<bool> UpdateTaskStatusAsync(int taskId, string status, int memberId)
        {
            using var connection = _databaseService.GetConnection();
            await connection.OpenAsync();

            var query = @"
        UPDATE Tasks 
        SET Status = @Status, UpdatedAt = CURRENT_TIMESTAMP
        WHERE Id = @TaskId AND AssignedTo = @MemberId";

            using var cmd = new MySqlCommand(query, connection);
            cmd.Parameters.AddWithValue("@Status", status);
            cmd.Parameters.AddWithValue("@TaskId", taskId);
            cmd.Parameters.AddWithValue("@MemberId", memberId);

            var result = await cmd.ExecuteNonQueryAsync();
            return result > 0;
        }
    }
}