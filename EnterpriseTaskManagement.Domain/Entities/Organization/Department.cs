
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;

namespace EnterpriseTaskManagement.Domain.Entities.Organization;

public sealed class Department : AggregateRoot
{
    private Department()
    {
    }

    private Department(
        string code,
        string name,
        string description,
        bool isActive)
    {
        Code = code.Trim();
        Name = name.Trim();
        Description = description?.Trim() ?? string.Empty;
        IsActive = isActive;
    }


    public string Code { get; private set; } = default!;


    public string Name { get; private set; } = default!;


    public string Description { get; private set; } = string.Empty;

    /// <summary>
    /// UserId trong Identity
    /// </summary>
    public Guid? ManagerUserId { get; private set; }


    public bool IsActive { get; private set; }


    public static Result<Department> Create(
        string code,
        string name,
        string? description,
        bool isActive)
    {
        if (string.IsNullOrWhiteSpace(code))
            return Result.Failure<Department>(
                CommonErrors.Validation);


        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure<Department>(
                CommonErrors.Validation);


        return Result.Success(
            new Department(
                code,
                name,
                description ?? string.Empty,
                isActive));
    }


    public Result AssignManager(Guid userId)
    {
        if (!IsActive)
            return Result.Failure(DepartmentError.Inactive);

        ManagerUserId = userId;

        return Result.Success();
    }

    public void SetManager(Guid? userId)
    {
        ManagerUserId = userId.HasValue && userId.Value != Guid.Empty
            ? userId.Value
            : null;
    }


    public Result Activate()
    {
        IsActive = true;

        return Result.Success();
    }


    public Result Deactivate()
    {
        IsActive = false;

        return Result.Success();
    }

        public Result Update(
        string code,
        bool isActive,
        string name,
        string description)
    {
        if (string.IsNullOrWhiteSpace(code))
            return Result.Failure(
                CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure(
                CommonErrors.Validation);
        
        IsActive = isActive;
        Code = code.Trim();
        Name = name.Trim();
        Description = description?.Trim() ?? string.Empty;

        return Result.Success();
    }
}