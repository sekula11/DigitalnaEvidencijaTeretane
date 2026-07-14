using System.Collections.ObjectModel;
using System.Windows.Input;
using Teretana.App.Infrastructure;
using Teretana.App.Services;
using Teretana.Data.Dtos;
using Teretana.Data.Entities;
using Teretana.Data.Services;

namespace Teretana.App.ViewModels;

public sealed class UsersViewModel : ObservableObject
{
    private readonly UserService _service;
    private readonly IUserMessageService _messages;
    private readonly int _currentUserId;
    private readonly UserRole _currentRole;
    private UserRow? _selectedUser;
    private string _username = string.Empty;
    private string _fullName = string.Empty;
    private string _password = string.Empty;
    private string _resetPassword = string.Empty;
    private UserRole _selectedRole = UserRole.Recepcija;

    public UsersViewModel(UserService service, IUserMessageService messages,
        int currentUserId, UserRole currentRole)
    {
        _service = service;
        _messages = messages;
        _currentUserId = currentUserId;
        _currentRole = currentRole;
        AddCommand = new AsyncRelayCommand(AddAsync);
        DeactivateCommand = new AsyncRelayCommand(DeactivateAsync);
        ActivateCommand = new AsyncRelayCommand(ActivateAsync);
        ResetPasswordCommand = new AsyncRelayCommand(ResetPasswordAsync);
    }

    public ObservableCollection<UserRow> Users { get; } = [];
    public IReadOnlyList<UserRole> Roles { get; } = Enum.GetValues<UserRole>();
    public ICommand AddCommand { get; }
    public ICommand DeactivateCommand { get; }
    public UserRow? SelectedUser
    {
        get => _selectedUser;
        set
        {
            if (!SetProperty(ref _selectedUser, value)) return;
            OnPropertyChanged(nameof(CanActivateSelected));
            OnPropertyChanged(nameof(CanDeactivateSelected));
        }
    }
    public string Username { get => _username; set => SetProperty(ref _username, value); }
    public string FullName { get => _fullName; set => SetProperty(ref _fullName, value); }
    public string Password { get => _password; set => SetProperty(ref _password, value); }
    public string ResetPassword { get => _resetPassword; set => SetProperty(ref _resetPassword, value); }
    public UserRole SelectedRole { get => _selectedRole; set => SetProperty(ref _selectedRole, value); }
    public bool CanActivateSelected => SelectedUser is { IsActive: false };
    public bool CanDeactivateSelected => SelectedUser is { IsActive: true };
    public ICommand ActivateCommand { get; }
    public ICommand ResetPasswordCommand { get; }

    public async Task LoadAsync()
    {
        try
        {
            var data = await _service.GetAsync();
            Users.Clear();
            foreach (var item in data) Users.Add(item);
        }
        catch (Exception ex) { _messages.Error(ex.Message); }
    }

    private async Task AddAsync()
    {
        try
        {
            await _service.AddAsync(Username, FullName, Password, SelectedRole, _currentRole);
            Username = FullName = Password = string.Empty;
            SelectedRole = UserRole.Recepcija;
            _messages.Info("Korisnički nalog je dodat.");
            await LoadAsync();
        }
        catch (Exception ex) { _messages.Error(ex.Message); }
    }

    private async Task DeactivateAsync()
    {
        if (SelectedUser is null) { _messages.Error("Odaberite korisnika."); return; }
        if (!_messages.Confirm($"Deaktivirati nalog {SelectedUser.Username}?")) return;
        try
        {
            await _service.DeactivateAsync(SelectedUser.Id, _currentUserId, _currentRole);
            SelectedUser = null;
            await LoadAsync();
        }
        catch (Exception ex) { _messages.Error(ex.Message); }
    }

    private async Task ActivateAsync()
    {
        if (SelectedUser is null) { _messages.Error("Odaberite korisnika."); return; }
        if (!_messages.Confirm($"Ponovo aktivirati nalog {SelectedUser.Username}?")) return;
        try
        {
            await _service.ActivateAsync(SelectedUser.Id, _currentRole);
            SelectedUser = null;
            await LoadAsync();
        }
        catch (Exception ex) { _messages.Error(ex.Message); }
    }

    private async Task ResetPasswordAsync()
    {
        if (SelectedUser is null) { _messages.Error("Odaberite korisnika kojem mijenjate lozinku."); return; }
        if (!_messages.Confirm($"Postaviti novu lozinku za nalog {SelectedUser.Username}?")) return;
        try
        {
            await _service.ResetPasswordAsync(SelectedUser.Id, ResetPassword, _currentRole);
            ResetPassword = string.Empty;
            _messages.Info("Nova lozinka je uspješno postavljena.");
        }
        catch (Exception ex) { _messages.Error(ex.Message); }
    }
}
