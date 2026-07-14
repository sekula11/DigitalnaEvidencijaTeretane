using System.Collections.ObjectModel;
using System.Windows.Input;
using Teretana.App.Infrastructure;
using Teretana.App.Services;
using Teretana.Data.Dtos;
using Teretana.Data.Entities;
using Teretana.Data.Services;

namespace Teretana.App.ViewModels;

public sealed class DashboardViewModel : ObservableObject
{
    private readonly DashboardService _service;
    private readonly IUserMessageService _messages;
    private readonly UserRole _currentRole;
    private int _activeMembers;
    private int _expiredMemberships;
    private int _expiringSoon;
    private decimal _monthlyRevenue;

    public DashboardViewModel(DashboardService service, IUserMessageService messages, UserRole currentRole)
    {
        _service = service;
        _messages = messages;
        _currentRole = currentRole;
        RefreshCommand = new AsyncRelayCommand(LoadAsync);
    }

    public ICommand RefreshCommand { get; }
    public ObservableCollection<RevenuePoint> RevenueByMonth { get; } = [];
    public int ActiveMembers { get => _activeMembers; set => SetProperty(ref _activeMembers, value); }
    public int ExpiredMemberships { get => _expiredMemberships; set => SetProperty(ref _expiredMemberships, value); }
    public int ExpiringSoon { get => _expiringSoon; set => SetProperty(ref _expiringSoon, value); }
    public decimal MonthlyRevenue { get => _monthlyRevenue; set => SetProperty(ref _monthlyRevenue, value); }

    public async Task LoadAsync()
    {
        try
        {
            var data = await _service.GetAsync(_currentRole);
            ActiveMembers = data.ActiveMembers;
            ExpiredMemberships = data.ExpiredMemberships;
            ExpiringSoon = data.ExpiringSoon;
            MonthlyRevenue = data.MonthlyRevenue;
            RevenueByMonth.Clear();
            foreach (var item in data.RevenueByMonth) RevenueByMonth.Add(item);
        }
        catch (Exception ex) { _messages.Error(ex.Message); }
    }
}
