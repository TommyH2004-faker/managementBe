namespace EnterpriseTaskManagement.Application.DTOs;
 public class UserDetailResponseDto : EmployeeResponseDto
    {
        public string PhoneNumber { get; set; }
        public string AvatarUrl { get; set; }
        public string ManagerName { get; set; }
        public int TotalProjects { get; set; }
        public int TotalTasks { get; set; }
        public int CompletedTasks { get; set; }
        public DateTime? LastLoginAt { get; set; }
    }