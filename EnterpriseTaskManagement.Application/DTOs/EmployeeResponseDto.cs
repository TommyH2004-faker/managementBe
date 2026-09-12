namespace EnterpriseTaskManagement.Application.DTOs;

 public class EmployeeResponseDto
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public string EmployeeCode { get; set; } = default!;
        public string FullName { get; set; } = default!;
        public string Email { get; set; } = default!;
        public string Username { get; set; } = default!;
        public Guid? DepartmentId { get; set; }
        public string DepartmentName { get; set; }
        public Guid PositionId { get; set; }
        public string PositionName { get; set; } = default!;
        public string PositionLevelName { get; set; }
        public DateTime? JoinedDate { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedDate { get; set; }
    }