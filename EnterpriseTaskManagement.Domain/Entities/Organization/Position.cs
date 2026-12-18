
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using System.Text.RegularExpressions;


namespace EnterpriseTaskManagement.Domain.Entities.Organization;


public sealed class Position : AggregateRoot
{

    private Position()
    {

    }


    private Position(
        string code,
        string name,
        string description,
        Guid? departmentId = null
        )
    {
        Code = code.Trim();

        Name = name.Trim();

        Description = description?.Trim() ?? string.Empty;

        DepartmentId = departmentId.HasValue && departmentId.Value != Guid.Empty
            ? departmentId.Value
            : null;

        IsActive = true;
    }

    public string Code {get; private set;} = default!;

    public string Name {get; private set;} = default!;

    public string Description {get; private set;} = string.Empty;

    public Guid? DepartmentId { get; private set; }

    public Department? Department { get; private set; }

    public bool IsActive {get; private set;}

    public static Result<Position> Create(
        string code,
        string name,
        string description,
        Guid? departmentId = null)
    {

        if (string.IsNullOrWhiteSpace(code))
            return Result.Failure<Position>(PositionErrors.CodeRequired);

        if (code.Length > 50)
            return Result.Failure<Position>(PositionErrors.CodeTooLong);

        if (!Regex.IsMatch(code, "^[A-Z0-9_]+$"))
            return Result.Failure<Position>(PositionErrors.CodeInvalid);



        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure<Position>(PositionErrors.NameRequired);

        if (name.Length > 150)
            return Result.Failure<Position>(PositionErrors.NameTooLong);

        if (description?.Length > 500)
            return Result.Failure<Position>(PositionErrors.DescriptionTooLong);


        return Result.Success(
            new Position(
                code,
                name,
                description ?? string.Empty,
                departmentId));
    }

    public Result Update(
        string name,
        string code,
        string description,
        bool isActive,
        Guid? departmentId = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure(PositionErrors.NameRequired);

        if (name.Length > 150)
            return Result.Failure(PositionErrors.NameTooLong);

        if (description?.Length > 500)
            return Result.Failure(PositionErrors.DescriptionTooLong);

        if (string.IsNullOrWhiteSpace(code))
            return Result.Failure(PositionErrors.CodeRequired);

        if (code.Length > 50)
            return Result.Failure(PositionErrors.CodeTooLong);

     

        Name = name.Trim();
        Code = code.Trim();
        Description = description?.Trim() ?? string.Empty;
        DepartmentId = departmentId.HasValue && departmentId.Value != Guid.Empty
            ? departmentId.Value
            : null;

        IsActive = isActive;

        return Result.Success();
    }

        public Result Activate()
    {
        if (IsActive)
            return Result.Failure(PositionErrors.AlreadyActive);

        IsActive = true;

        return Result.Success();
    }

    public Result Deactivate()
    {
        if (!IsActive)
            return Result.Failure(PositionErrors.AlreadyInactive);

        IsActive = false;

        return Result.Success();
    }
}