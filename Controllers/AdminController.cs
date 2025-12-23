using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TaskManagementAPI.Models;
using TaskManagementAPI.Services;

namespace TaskManagementAPI.Controllers
{
    [ApiController]
    [Route("api/admin")]
    [Authorize(Roles = "admin")]
    public class AdminController : ControllerBase
    {
        private readonly UserService _userService;
        private readonly TaskService _taskService;
        private readonly AuthService _authService;

        public AdminController(UserService userService, TaskService taskService, AuthService authService)
        {
            _userService = userService;
            _taskService = taskService;
            _authService = authService;
        }

        #region Member Management

        [HttpPost("members")]
        public async Task<IActionResult> CreateMember([FromBody] RegisterRequest registerRequest)
        {
            if (string.IsNullOrEmpty(registerRequest.Email) || string.IsNullOrEmpty(registerRequest.Password))
            {
                return BadRequest(new { message = "Email and password are required" });
            }

            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var result = await _authService.RegisterAsync(registerRequest, userId);

            if (!result)
            {
                return BadRequest(new { message = "Email already exists" });
            }

            return Ok(new { message = "Member created successfully" });
        }

        [HttpGet("members")]
        public async Task<IActionResult> GetAllMembers()
        {
            var members = await _userService.GetAllUsersAsync();
            return Ok(members);
        }

        [HttpGet("members/{id}")]
        public async Task<IActionResult> GetMember(int id)
        {
            var member = await _userService.GetUserByIdAsync(id);
            if (member == null)
            {
                return NotFound(new { message = "Member not found" });
            }

            return Ok(member);
        }

        [HttpPut("members/{id}")]
        public async Task<IActionResult> UpdateMember(int id, [FromBody] RegisterRequest updateRequest)
        {
            var result = await _userService.UpdateUserAsync(id, updateRequest);
            if (!result)
            {
                return NotFound(new { message = "Member not found" });
            }

            return Ok(new { message = "Member updated successfully" });
        }

        [HttpDelete("members/{id}")]
        public async Task<IActionResult> DeleteMember(int id)
        {
            var result = await _userService.DeleteUserAsync(id);
            if (!result)
            {
                return NotFound(new { message = "Member not found" });
            }

            return Ok(new { message = "Member deleted successfully" });
        }

        #endregion

        #region Task Management

        [HttpPost("tasks")]
        public async Task<IActionResult> CreateTask([FromBody] Tasks task)
        {
            if (string.IsNullOrEmpty(task.Title))
            {
                return BadRequest(new { message = "Title is required" });
            }

            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            task.CreatedBy = userId;

            var taskId = await _taskService.CreateTaskAsync(task);
            return Ok(new { id = taskId, message = "Task created successfully" });
        }

        [HttpGet("tasks")]
        public async Task<IActionResult> GetAllTasks([FromQuery] string? status, [FromQuery] DateTime? deadline)
        {
            var tasks = await _taskService.GetAllTasksAsync(status, deadline);
            return Ok(tasks);
        }

        [HttpGet("tasks/{id}")]
        public async Task<IActionResult> GetTask(int id)
        {
            var task = await _taskService.GetTaskByIdAsync(id);
            if (task == null)
            {
                return NotFound(new { message = "Task not found" });
            }

            return Ok(task);
        }

        [HttpPut("tasks/{id}")]
        public async Task<IActionResult> UpdateTask(int id, [FromBody] Tasks task)
        {
            var result = await _taskService.UpdateTaskAsync(id, task);
            if (!result)
            {
                return NotFound(new { message = "Task not found" });
            }

            return Ok(new { message = "Task updated successfully" });
        }

        [HttpDelete("tasks/{id}")]
        public async Task<IActionResult> DeleteTask(int id)
        {
            var result = await _taskService.DeleteTaskAsync(id);
            if (!result)
            {
                return NotFound(new { message = "Task not found" });
            }

            return Ok(new { message = "Task deleted successfully" });
        }

        #endregion

        #region Task Assignment

        [HttpPost("tasks/assign")]
        public async Task<IActionResult> AssignTask([FromBody] AssignTaskRequest assignRequest)
        {
            var result = await _taskService.AssignTaskAsync(assignRequest.TaskId, assignRequest.MemberId, assignRequest.Deadline);
            if (!result)
            {
                return BadRequest(new { message = "Failed to assign task" });
            }

            return Ok(new { message = "Task assigned successfully" });
        }

        [HttpPost("tasks/{taskId}/unassign")]
        public async Task<IActionResult> UnassignTask(int taskId)
        {
            var result = await _taskService.UnassignTaskAsync(taskId);
            if (!result)
            {
                return BadRequest(new { message = "Failed to unassign task" });
            }

            return Ok(new { message = "Task unassigned successfully" });
        }

        #endregion
    }
}