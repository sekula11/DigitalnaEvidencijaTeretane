using System.Windows;

namespace Teretana.App.Services;

public sealed class UserMessageService : IUserMessageService
{
    public void Info(string message) => MessageBox.Show(message, "Teretana",
        MessageBoxButton.OK, MessageBoxImage.Information);
    public void Error(string message) => MessageBox.Show(message, "Greška",
        MessageBoxButton.OK, MessageBoxImage.Warning);
    public bool Confirm(string message) => MessageBox.Show(message, "Potvrda",
        MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
}
