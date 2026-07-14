using Teretana.App.Infrastructure;
using Teretana.App.Services;
using Teretana.Data.Dtos;
using Teretana.Data.Entities;
using Teretana.Data.Services;

namespace Teretana.App.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private bool _initialized;
    private readonly IUserMessageService _messages;

    public MainViewModel(UserSession session, DashboardService dashboardService,
        MemberService memberService, PackageService packageService,
        MembershipService membershipService, UserService userService,
        PdfReceiptService pdf, IUserMessageService messages)
    {
        _messages = messages;
        Session = session;
        Dashboard = new DashboardViewModel(dashboardService, messages, session.Role);
        Members = new MembersViewModel(memberService, messages);
        Packages = new PackagesViewModel(packageService, messages, session.Role);
        Memberships = new MembershipsViewModel(membershipService, pdf, messages, session.Id, session.Role);
        Users = new UsersViewModel(userService, messages, session.Id, session.Role);

        Members.DataChanged += async () =>
        {
            if (IsAdmin) await Dashboard.LoadAsync();
            await Memberships.LoadAsync();
        };
        Packages.DataChanged += async () => await Memberships.LoadAsync();
        Memberships.DataChanged += async () =>
        {
            if (IsAdmin) await Dashboard.LoadAsync();
            await Members.LoadAsync();
        };
        LogoutCommand = new RelayCommand(Logout);
    }

    public event Action? LogoutRequested;
    public UserSession Session { get; }
    public string CurrentUserText => $"{Session.FullName} • {RoleText}";
    public string RoleText => Session.Role == UserRole.Administrator ? "Administrator" : "Recepcija";
    public bool IsAdmin => Session.Role == UserRole.Administrator;
    public int InitialTabIndex => IsAdmin ? 0 : 1;
    public System.Windows.Input.ICommand LogoutCommand { get; }
    public DashboardViewModel Dashboard { get; }
    public MembersViewModel Members { get; }
    public PackagesViewModel Packages { get; }
    public MembershipsViewModel Memberships { get; }
    public UsersViewModel Users { get; }

    public async Task InitializeAsync()
    {
        if (_initialized) return;
        _initialized = true;
        if (IsAdmin) await Dashboard.LoadAsync();
        await Members.LoadAsync();
        if (IsAdmin) await Packages.LoadAsync();
        await Memberships.LoadAsync();
        if (IsAdmin) await Users.LoadAsync();
    }

    private void Logout()
    {
        if (_messages.Confirm("Odjaviti se sa sistema?"))
            LogoutRequested?.Invoke();
    }
}
