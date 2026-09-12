namespace EnterpriseTaskManagement.Domain.Common.Results.Errors;

public static class CommonErrors
{
    public static readonly Error NotFound =
        new(
            "Common.NotFound",
            "The requested resource was not found.");

    public static readonly Error Unauthorized =
        new(
            "Common.Unauthorized",
            "Unauthorized.");

    public static readonly Error Forbidden =
        new(
            "Common.Forbidden",
            "Access denied.");

    public static readonly Error Validation =
        new(
            "Common.Validation",
            "Validation failed.");
    public static readonly Error InternalServerError =
        new(
            "Common.InternalServerError",
            "An internal server error occurred.");
}