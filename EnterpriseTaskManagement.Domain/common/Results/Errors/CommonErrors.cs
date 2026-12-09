using EnterpriseTaskManagement.Domain.Enums;

namespace EnterpriseTaskManagement.Domain.Common.Results.Errors;

public static class CommonErrors
{
    public static readonly Error NotFound =
        new(
            "Common.NotFound",
            "Không tìm thấy dữ liệu yêu cầu.",
            ErrorType.NotFound);

    public static readonly Error Unauthorized =
        new(
            "Common.Unauthorized",
            "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.",
            ErrorType.Unauthorized);

    public static readonly Error Forbidden =
        new(
            "Common.Forbidden",
            "Bạn không có quyền thực hiện thao tác này.",
            ErrorType.Forbidden);

    public static readonly Error Validation =
        new(
            "Common.Validation",
            "Dữ liệu nhập vào chưa hợp lệ. Vui lòng kiểm tra lại.",
            ErrorType.Validation);

    public static readonly Error InternalServerError =
        new(
            "Common.InternalServerError",
            "Hệ thống đang gặp sự cố tạm thời. Vui lòng thử lại sau.",
            ErrorType.Failure);
}
