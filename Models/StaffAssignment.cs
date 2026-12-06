using System.ComponentModel.DataAnnotations;

namespace QLessProject.Models
{
    public class StaffAssignment
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        public int DepartmentId { get; set; }

        public int CounterId { get; set; }

        public DateTime AssignedAt { get; set; } = DateTime.Now;
    }
}