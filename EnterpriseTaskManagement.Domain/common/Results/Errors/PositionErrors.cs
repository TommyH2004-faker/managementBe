using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums;

namespace EnterpriseTaskManagement.Domain.Common.Results.Errors;

public static class PositionErrors
{
    public static readonly Error NotFound =
        new("Position.NotFound", "Position was not found.", ErrorType.NotFound);
    public static readonly Error HasAssociatedEmployees =
        new("Position.HasAssociatedEmployees", "Position cannot be deleted because it has associated employees.", ErrorType.Conflict);
    public static readonly Error CodeRequired =
        new("Position.Code.Required", "Position code is required.", ErrorType.Validation);

    public static readonly Error CodeTooLong =
        new("Position.Code.TooLong", "Position code must not exceed 50 characters.", ErrorType.Validation);

    public static readonly Error CodeInvalid =
        new("Position.Code.Invalid", "Position code may contain only uppercase letters, numbers, and underscores.", ErrorType.Validation);

    public static readonly Error CodeAlreadyExists =
        new("Position.Code.AlreadyExists", "Position code already exists.", ErrorType.Conflict);

    public static readonly Error NameRequired =
        new("Position.Name.Required", "Position name is required.", ErrorType.Validation);

    public static readonly Error NameTooLong =
        new("Position.Name.TooLong", "Position name must not exceed 150 characters.", ErrorType.Validation);

    public static readonly Error DescriptionTooLong =
        new("Position.Description.TooLong", "Position description must not exceed 500 characters.", ErrorType.Validation);

    public static readonly Error InvalidLevel =
        new("Position.Level.Invalid", "Position level must be between 1 and 5.", ErrorType.Validation);

    public static readonly Error AlreadyActive =
        new("Position.AlreadyActive", "Position is already active.", ErrorType.Validation);

    public static readonly Error AlreadyInactive =
        new("Position.AlreadyInactive", "Position is already inactive.", ErrorType.Validation);

    public static readonly Error HasEmployees =
        new("Position.HasEmployees", "Position cannot be deactivated while employees are assigned to it.", ErrorType.Conflict);
}