using System.Windows.Input;
using Teretana.App.Infrastructure;
using Teretana.Data.Dtos;
using Teretana.Data.Services;

namespace Teretana.App.ViewModels;

public sealed class LoginViewModel : ObservableObject
{
    private readonly AuthService _authService;
    private string _username = string.Empty;
    private string _password = string.Empty;
    private string _errorMessage = string.Empty;

    public LoginViewModel(AuthService authService)
    {
        _authService = authService;
        LoginCommand = new AsyncRelayCommand(LoginAsync);
    }

    public event Action<UserSession>? LoginSucceeded;
    public ICommand LoginCommand { get; }
    public string Username { get => _username; set => SetProperty(ref _username, value); }
    public string Password { get => _password; set => SetProperty(ref _password, value); }
    public string ErrorMessage { get => _errorMessage; set => SetProperty(ref _errorMessage, value); }

    private async Task LoginAsync()
    {
        ErrorMessage = string.Empty;
        var session = await _authService.LoginAsync(Username, Password);
        if (session is null)
        {
            ErrorMessage = "Pogrešno korisničko ime ili lozinka.";
            return;
        }
        Password = string.Empty;
        LoginSucceeded?.Invoke(session);
    }
}
