namespace Teretana.App.Services;

public interface IUserMessageService
{
    void Info(string message);
    void Error(string message);
    bool Confirm(string message);
}
