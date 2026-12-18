namespace EnterpriseTaskManagement.Application.DTOs
{
    /// <summary>
    /// DTO được trả về từ Query
    /// </summary>
    public class PositionResponseDto
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = default!;
        public string Name { get; set; } = default!;
        public string Description { get; set; } = string.Empty;
        public Guid? DepartmentId { get; set; }
        public string? DepartmentName { get; set; }

        public bool IsActive { get; set; }
        public int EmployeeCount { get; set; }
        public DateTime CreatedDate { get; set; }
    }
}