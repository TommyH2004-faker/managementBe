
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;


namespace EnterpriseTaskManagement.Domain.Entities.Organization;


public sealed class EmployeeProfile : AggregateRoot
{

    private EmployeeProfile()
    {

    }


    private EmployeeProfile(
        Guid userId,
        string employeeCode,
        string fullName,
        string email,
        Guid departmentId,
        Guid positionId)
    {
        UserId = userId;

        EmployeeCode = employeeCode.Trim();

        FullName = fullName.Trim();

        Email = email.Trim();

        DepartmentId = departmentId;

        PositionId = positionId;

        IsActive = true;
    }



    /// <summary>
    /// Identity User
    /// </summary>
    public Guid UserId {get; private set;}



    public string EmployeeCode {get; private set;} = default!;



    public string FullName {get; private set;} = default!;



    public string Email {get; private set;} = default!;



    public Guid DepartmentId {get; private set;}



    public Guid PositionId {get; private set;}



    public DateTime? JoinedDate {get; private set;}

    public Department Department { get; private set; } = default!;

    public Position Position { get; private set; } = default!;

    public bool IsActive {get; private set;}



    public static Result<EmployeeProfile> Create(
        Guid userId,
        string employeeCode,
        string fullName,
        string email,
        Guid departmentId,
        Guid positionId)
    {

        if(string.IsNullOrWhiteSpace(employeeCode))
            return Result.Failure<EmployeeProfile>(
                CommonErrors.Validation);


        if(string.IsNullOrWhiteSpace(fullName))
            return Result.Failure<EmployeeProfile>(
                CommonErrors.Validation);



        return Result.Success(
            new EmployeeProfile(
                userId,
                employeeCode,
                fullName,
                email,
                departmentId,
                positionId));
    }



    public Result ChangeDepartment(
        Guid departmentId)
    {
        DepartmentId = departmentId;

        return Result.Success();
    }



    public Result ChangePosition(
        Guid positionId)
    {
        PositionId = positionId;

        return Result.Success();
    }



    public Result SetJoinedDate(
        DateTime date)
    {
        JoinedDate = date;

        return Result.Success();
    }



    public Result Deactivate()
    {
        IsActive = false;

        return Result.Success();
    }

}