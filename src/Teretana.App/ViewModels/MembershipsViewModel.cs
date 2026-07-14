using System.Collections.ObjectModel;
using System.Windows.Input;
using Teretana.App.Infrastructure;
using Teretana.App.Services;
using Teretana.Data.Dtos;
using Teretana.Data.Services;

namespace Teretana.App.ViewModels;

public sealed class MembershipsViewModel : ObservableObject
{
    private readonly MembershipService _service;
    private readonly PdfReceiptService _pdf;
    private readonly IUserMessageService _messages;
    private readonly int _userId;
    private readonly Teretana.Data.Entities.UserRole _currentRole;
    private SelectionItem? _selectedMember;
    private PackageRow? _selectedPackage;
    private PaymentRow? _selectedPayment;
    private string _searchText = string.Empty;

    public MembershipsViewModel(MembershipService service, PdfReceiptService pdf,
        IUserMessageService messages, int userId, Teretana.Data.Entities.UserRole currentRole)
    {
        _service = service;
        _pdf = pdf;
        _messages = messages;
        _userId = userId;
        _currentRole = currentRole;
        SearchCommand = new AsyncRelayCommand(LoadPaymentsAsync);
        RegisterCommand = new AsyncRelayCommand(RegisterAsync);
        PrintReceiptCommand = new AsyncRelayCommand(PrintReceiptAsync);
        CancelMembershipCommand = new AsyncRelayCommand(CancelMembershipAsync);
    }

    public event Action? DataChanged;
    public ObservableCollection<SelectionItem> Members { get; } = [];
    public ObservableCollection<PackageRow> Packages { get; } = [];
    public ObservableCollection<PaymentRow> Payments { get; } = [];
    public ICommand SearchCommand { get; }
    public ICommand RegisterCommand { get; }
    public ICommand PrintReceiptCommand { get; }
    public ICommand CancelMembershipCommand { get; }
    public string SearchText { get => _searchText; set => SetProperty(ref _searchText, value); }
    public SelectionItem? SelectedMember { get => _selectedMember; set => SetProperty(ref _selectedMember, value); }
    public PackageRow? SelectedPackage
    {
        get => _selectedPackage;
        set { if (SetProperty(ref _selectedPackage, value)) OnPropertyChanged(nameof(SelectedPackageInfo)); }
    }
    public PaymentRow? SelectedPayment { get => _selectedPayment; set => SetProperty(ref _selectedPayment, value); }
    public string SelectedPackageInfo => SelectedPackage is null
        ? "Odaberite paket" : $"{SelectedPackage.DurationDays} dana • {SelectedPackage.Price:N2} KM";

    public async Task LoadAsync()
    {
        try
        {
            var options = await _service.GetOptionsAsync();
            Members.Clear();
            foreach (var item in options.Members) Members.Add(item);
            Packages.Clear();
            foreach (var item in options.Packages) Packages.Add(item);
            await LoadPaymentsAsync();
        }
        catch (Exception ex) { _messages.Error(ex.Message); }
    }

    private async Task LoadPaymentsAsync()
    {
        try
        {
            var data = await _service.GetPaymentsAsync(SearchText);
            Payments.Clear();
            foreach (var item in data) Payments.Add(item);
        }
        catch (Exception ex) { _messages.Error(ex.Message); }
    }

    private async Task RegisterAsync()
    {
        if (SelectedMember is null || SelectedPackage is null)
        {
            _messages.Error("Odaberite člana i paket članarine."); return;
        }
        if (!_messages.Confirm($"Evidentirati uplatu {SelectedPackage.Price:N2} KM za {SelectedMember.DisplayName}?")) return;
        try
        {
            var receipt = await _service.RegisterAsync(SelectedMember.Id, SelectedPackage.Id, _userId);
            var path = _pdf.Generate(receipt);
            _messages.Info($"Članarina i uplata su evidentirane.\nRačun: {path}");
            await LoadPaymentsAsync();
            DataChanged?.Invoke();
        }
        catch (Exception ex) { _messages.Error(ex.Message); }
    }

    private async Task PrintReceiptAsync()
    {
        if (SelectedPayment is null) { _messages.Error("Odaberite uplatu iz tabele."); return; }
        try { _pdf.Generate(await _service.GetReceiptAsync(SelectedPayment.Id)); }
        catch (Exception ex) { _messages.Error(ex.Message); }
    }

    private async Task CancelMembershipAsync()
    {
        if (SelectedPayment is null) { _messages.Error("Odaberite uplatu iz tabele."); return; }
        var selected = SelectedPayment;
        if (!_messages.Confirm(
                $"Trajno poništiti račun {selected.ReceiptNumber}?\n\n" +
                "Biće obrisane i uplata i pripadajuća članarina.")) return;

        try
        {
            var receiptNumber = await _service.CancelAsync(selected.Id, _currentRole);
            var pdfDeleted = _pdf.Delete(receiptNumber);
            SelectedPayment = null;
            await LoadPaymentsAsync();
            DataChanged?.Invoke();
            _messages.Info(pdfDeleted
                ? "Uplata i članarina su poništene."
                : "Uplata i članarina su poništene, ali otvoreni PDF nije mogao biti obrisan.");
        }
        catch (Exception ex) { _messages.Error(ex.Message); }
    }
}
