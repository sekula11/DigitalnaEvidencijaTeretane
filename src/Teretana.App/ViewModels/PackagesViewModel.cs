using System.Collections.ObjectModel;
using System.Windows.Input;
using Teretana.App.Infrastructure;
using Teretana.App.Services;
using Teretana.Data.Dtos;
using Teretana.Data.Services;

namespace Teretana.App.ViewModels;

public sealed class PackagesViewModel : ObservableObject
{
    private readonly PackageService _service;
    private readonly IUserMessageService _messages;
    private readonly Teretana.Data.Entities.UserRole _currentRole;
    private PackageRow? _selectedPackage;
    private string _name = string.Empty;
    private int _durationDays = 30;
    private decimal _price = 40;

    public PackagesViewModel(PackageService service, IUserMessageService messages,
        Teretana.Data.Entities.UserRole currentRole)
    {
        _service = service;
        _messages = messages;
        _currentRole = currentRole;
        NewCommand = new RelayCommand(ClearForm);
        SaveCommand = new AsyncRelayCommand(SaveAsync);
        DeactivateCommand = new AsyncRelayCommand(DeactivateAsync);
        ActivateCommand = new AsyncRelayCommand(ActivateAsync);
    }

    public event Action? DataChanged;
    public ObservableCollection<PackageRow> Packages { get; } = [];
    public ICommand NewCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand DeactivateCommand { get; }
    public ICommand ActivateCommand { get; }
    public bool CanActivateSelected => SelectedPackage is { IsActive: false };
    public bool CanDeactivateSelected => SelectedPackage is { IsActive: true };
    public string Name { get => _name; set => SetProperty(ref _name, value); }
    public int DurationDays { get => _durationDays; set => SetProperty(ref _durationDays, value); }
    public decimal Price { get => _price; set => SetProperty(ref _price, value); }
    public PackageRow? SelectedPackage
    {
        get => _selectedPackage;
        set
        {
            if (!SetProperty(ref _selectedPackage, value)) return;
            OnPropertyChanged(nameof(CanActivateSelected));
            OnPropertyChanged(nameof(CanDeactivateSelected));
            if (value is null) return;
            Name = value.Name;
            DurationDays = value.DurationDays;
            Price = value.Price;
        }
    }

    public async Task LoadAsync()
    {
        try
        {
            var data = await _service.GetAsync();
            Packages.Clear();
            foreach (var item in data) Packages.Add(item);
        }
        catch (Exception ex) { _messages.Error(ex.Message); }
    }

    private async Task SaveAsync()
    {
        try
        {
            await _service.SaveAsync(SelectedPackage?.Id, Name, DurationDays, Price, _currentRole);
            _messages.Info(SelectedPackage is null ? "Paket je dodat." : "Paket je izmijenjen.");
            ClearForm();
            await LoadAsync();
            DataChanged?.Invoke();
        }
        catch (Exception ex) { _messages.Error(ex.Message); }
    }

    private async Task DeactivateAsync()
    {
        if (SelectedPackage is null) { _messages.Error("Prvo odaberite paket."); return; }
        if (!_messages.Confirm("Deaktivirati paket? Stare članarine i uplate ostaju sačuvane.")) return;
        try
        {
            await _service.DeactivateAsync(SelectedPackage.Id, _currentRole);
            ClearForm();
            await LoadAsync();
            DataChanged?.Invoke();
        }
        catch (Exception ex) { _messages.Error(ex.Message); }
    }

    private async Task ActivateAsync()
    {
        if (SelectedPackage is null) { _messages.Error("Prvo odaberite paket."); return; }
        if (!_messages.Confirm($"Ponovo aktivirati paket {SelectedPackage.Name}?")) return;
        try
        {
            await _service.ActivateAsync(SelectedPackage.Id, _currentRole);
            ClearForm();
            await LoadAsync();
            DataChanged?.Invoke();
        }
        catch (Exception ex) { _messages.Error(ex.Message); }
    }

    private void ClearForm()
    {
        SelectedPackage = null;
        Name = string.Empty;
        DurationDays = 30;
        Price = 40;
        OnPropertyChanged(nameof(CanActivateSelected));
        OnPropertyChanged(nameof(CanDeactivateSelected));
    }
}
