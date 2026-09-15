public class RoleResponse
{
    public Guid Id { get; set; }
    public string Code { get; set; } = default!;

    public string DisplayName { get; set; } = default!;
    public string Description { get; set; } = default!;
}