using EnterpriseTaskManagement.Domain.Enums;

namespace EnterpriseTaskManagement.Domain.Common.Results.Errors;

public static class CommonErrors
{
    public static readonly Error NotFound =
        new(
            "Common.NotFound",
            "The requested resource was not found.",
            ErrorType.NotFound);

    public static readonly Error Unauthorized =
        new(
            "Common.Unauthorized",
            "Unauthorized.",
            ErrorType.Unauthorized);

    public static readonly Error Forbidden =
        new(
            "Common.Forbidden",
            "Access denied.",
            ErrorType.Forbidden);

    public static readonly Error Validation =
        new(
            "Common.Validation",
            "Validation failed.",
            ErrorType.Validation);

    public static readonly Error InternalServerError =
        new(
            "Common.InternalServerError",
            "An internal server error occurred.",
            ErrorType.Failure);
}