using System.Collections.ObjectModel;
using System.Windows.Input;
using Teretana.App.Infrastructure;
using Teretana.App.Services;
using Teretana.Data.Dtos;
using Teretana.Data.Services;

namespace Teretana.App.ViewModels;

public sealed class MembersViewModel : ObservableObject
{
    private readonly MemberService _service;
    private readonly IUserMessageService _messages;
    private MemberRow? _selectedMember;
    private string _searchText = string.Empty;
    private bool _includeInactive;
    private string _firstName = string.Empty;
    private string _lastName = string.Empty;
    private string _phone = string.Empty;
    private string _email = string.Empty;
    private DateTime? _birthDate;

    public MembersViewModel(MemberService service, IUserMessageService messages)
    {
        _service = service;
        _messages = messages;
        SearchCommand = new AsyncRelayCommand(LoadAsync);
        NewCommand = new RelayCommand(ClearForm);
        SaveCommand = new AsyncRelayCommand(SaveAsync);
        DeactivateCommand = new AsyncRelayCommand(DeactivateAsync);
        ActivateCommand = new AsyncRelayCommand(ActivateAsync);
    }

    public event Action? DataChanged;
    public ObservableCollection<MemberRow> Members { get; } = [];
    public ICommand SearchCommand { get; }
    public ICommand NewCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand DeactivateCommand { get; }
    public ICommand ActivateCommand { get; }
    public bool CanActivateSelected => SelectedMember is { IsActive: false };
    public bool CanDeactivateSelected => SelectedMember is { IsActive: true };
    public string SearchText { get => _searchText; set => SetProperty(ref _searchText, value); }
    public bool IncludeInactive { get => _includeInactive; set { if (SetProperty(ref _includeInactive, value)) _ = LoadAsync(); } }
    public string FirstName { get => _firstName; set => SetProperty(ref _firstName, value); }
    public string LastName { get => _lastName; set => SetProperty(ref _lastName, value); }
    public string Phone { get => _phone; set => SetProperty(ref _phone, value); }
    public string Email { get => _email; set => SetProperty(ref _email, value); }
    public DateTime? BirthDate { get => _birthDate; set => SetProperty(ref _birthDate, value); }
    public MemberRow? SelectedMember
    {
        get => _selectedMember;
        set
        {
            if (!SetProperty(ref _selectedMember, value) || value is null) return;
            OnPropertyChanged(nameof(CanActivateSelected));
            OnPropertyChanged(nameof(CanDeactivateSelected));
            FirstName = value.FirstName;
            LastName = value.LastName;
            Phone = value.Phone ?? string.Empty;
            Email = value.Email ?? string.Empty;
            BirthDate = value.DateOfBirth?.ToDateTime(TimeOnly.MinValue);
        }
    }

    public async Task LoadAsync()
    {
        try
        {
            var data = await _service.GetAsync(SearchText, IncludeInactive);
            Members.Clear();
            foreach (var item in data) Members.Add(item);
        }
        catch (Exception ex) { _messages.Error(ex.Message); }
    }

    private async Task SaveAsync()
    {
        try
        {
            DateOnly? birthDate = BirthDate is null ? null : DateOnly.FromDateTime(BirthDate.Value);
            await _service.SaveAsync(SelectedMember?.Id, FirstName, LastName, Phone, Email, birthDate);
            _messages.Info(SelectedMember is null ? "Član je uspješno dodat." : "Podaci člana su izmijenjeni.");
            ClearForm();
            await LoadAsync();
            DataChanged?.Invoke();
        }
        catch (Exception ex) { _messages.Error(ex.Message); }
    }

    private async Task DeactivateAsync()
    {
        if (SelectedMember is null) { _messages.Error("Prvo odaberite člana."); return; }
        if (!_messages.Confirm($"Deaktivirati člana {SelectedMember.FullName}? Evidencija uplata ostaje sačuvana.")) return;
        try
        {
            await _service.DeactivateAsync(SelectedMember.Id);
            ClearForm();
            await LoadAsync();
            DataChanged?.Invoke();
        }
        catch (Exception ex) { _messages.Error(ex.Message); }
    }

    private async Task ActivateAsync()
    {
        if (SelectedMember is null) { _messages.Error("Prvo odaberite člana."); return; }
        if (!_messages.Confirm($"Ponovo aktivirati člana {SelectedMember.FullName}?")) return;
        try
        {
            await _service.ActivateAsync(SelectedMember.Id);
            ClearForm();
            await LoadAsync();
            DataChanged?.Invoke();
        }
        catch (Exception ex) { _messages.Error(ex.Message); }
    }

    private void ClearForm()
    {
        SelectedMember = null;
        OnPropertyChanged(nameof(CanActivateSelected));
        OnPropertyChanged(nameof(CanDeactivateSelected));
        FirstName = LastName = Phone = Email = string.Empty;
        BirthDate = null;
    }
}
