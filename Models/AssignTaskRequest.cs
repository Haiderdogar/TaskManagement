namespace TaskManagementAPI.Models
{
    public class AssignTaskRequest
    {
        public int TaskId { get; set; }
        public int MemberId { get; set; }
        public DateTime Deadline { get; set; }
    }
}