using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TaskManagementAPI.Models;
using TaskManagementAPI.Services;

namespace TaskManagementAPI.Controllers
{
    [ApiController]
    [Route("api/member")]
    [Authorize(Roles = "member")]
    public class MemberController : ControllerBase
    {
        private readonly TaskService _taskService;

        public MemberController(TaskService taskService)
        {
            _taskService = taskService;
        }

        [HttpGet("tasks")]
        public async Task<IActionResult> GetAssignedTasks()
        {
            try
            {
                var memberId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
                var tasks = await _taskService.GetTasksByMemberAsync(memberId);
                return Ok(tasks);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error retrieving tasks", error = ex.Message });
            }
        }

        [HttpPut("tasks/{taskId}/status")]
        public async Task<IActionResult> UpdateTaskStatus(int taskId, [FromBody] UpdateStatusRequest statusRequest)
        {
            try
            {
                if (string.IsNullOrEmpty(statusRequest.Status) ||
                    (statusRequest.Status != "pending" && statusRequest.Status != "in progress" && statusRequest.Status != "completed"))
                {
                    return BadRequest(new { message = "Status must be 'pending', 'in progress', or 'completed'" });
                }

                var memberId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
                var result = await _taskService.UpdateTaskStatusAsync(taskId, statusRequest.Status, memberId);

                if (!result)
                {
                    return BadRequest(new { message = "Failed to update task status. Task may not exist or not assigned to you." });
                }

                return Ok(new { message = "Task status updated successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error updating task status", error = ex.Message });
            }
        }
    }

    public class UpdateStatusRequest
    {
        public string Status { get; set; } = string.Empty;
    }
}