
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;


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
        int level)
    {
        Code = code.Trim();

        Name = name.Trim();

        Description = description?.Trim() ?? string.Empty;

        Level = level;

        IsActive = true;
    }



    public string Code {get; private set;} = default!;


    public string Name {get; private set;} = default!;


    public string Description {get; private set;} = string.Empty;



    /// <summary>
    /// Cấp bậc chức vụ
    /// 1: Staff
    /// 2: Senior
    /// 3: Manager
    /// </summary>
    public int Level {get; private set;}


    public bool IsActive {get; private set;}



    public static Result<Position> Create(
        string code,
        string name,
        string description,
        int level)
    {

        if(string.IsNullOrWhiteSpace(code))
            return Result.Failure<Position>(
                CommonErrors.Validation);



        if(string.IsNullOrWhiteSpace(name))
            return Result.Failure<Position>(
                CommonErrors.Validation);



        if(level <=0)
            return Result.Failure<Position>(
                CommonErrors.Validation);



        return Result.Success(
            new Position(
                code,
                name,
                description,
                level));
    }




    public Result Update(
        string name,
        string description,
        int level)
    {
        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure(
                CommonErrors.Validation);

        if (level <= 0)
            return Result.Failure(
                CommonErrors.Validation);


        Name = name.Trim();

        Description = description?.Trim() ?? string.Empty;

        Level = level;


        return Result.Success();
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
}