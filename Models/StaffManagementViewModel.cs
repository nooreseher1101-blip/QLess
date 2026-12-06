using Microsoft.AspNetCore.Identity;
using QLessProject.Models;

namespace QLessProject.ViewModels
{
    public class StaffManagementViewModel
    {
        public IEnumerable<IdentityUser> Users { get; set; }
            = new List<IdentityUser>();

        public IEnumerable<Department> Departments { get; set; }
            = new List<Department>();

        public IEnumerable<Counter> Counters { get; set; }
            = new List<Counter>();

        public Dictionary<string, StaffAssignment> Assignments { get; set; }
            = new Dictionary<string, StaffAssignment>();

        public Dictionary<string, IList<string>> UserRoles { get; set; }
            = new Dictionary<string, IList<string>>();
    }
}