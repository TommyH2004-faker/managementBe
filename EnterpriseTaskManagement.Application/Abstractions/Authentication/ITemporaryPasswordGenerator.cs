namespace EnterpriseTaskManagement.Application.Abstractions.Authentication;

public interface ITemporaryPasswordGenerator
{
    string Generate();
}