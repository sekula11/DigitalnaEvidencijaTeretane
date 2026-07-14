using System.Windows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using QuestPDF.Infrastructure;
using Teretana.App.Services;
using Teretana.App.ViewModels;
using Teretana.Data;
using Teretana.Data.Services;

namespace Teretana.App;

public partial class App : Application
{
    private ServiceProvider? _services;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        QuestPDF.Settings.License = LicenseType.Community;

        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false)
            .Build();
        var connectionString = configuration.GetConnectionString("TeretanaDb")
            ?? throw new InvalidOperationException("Nedostaje connection string TeretanaDb.");

        var services = new ServiceCollection();
        services.AddPooledDbContextFactory<TeretanaDbContext>(options => options.UseSqlServer(connectionString));
        services.AddSingleton<PasswordService>();
        services.AddSingleton<DatabaseInitializer>();
        services.AddTransient<AuthService>();
        services.AddTransient<MemberService>();
        services.AddTransient<PackageService>();
        services.AddTransient<MembershipService>();
        services.AddTransient<DashboardService>();
        services.AddTransient<UserService>();
        services.AddSingleton<IUserMessageService, UserMessageService>();
        services.AddSingleton<PdfReceiptService>();
        services.AddTransient<LoginViewModel>();
        _services = services.BuildServiceProvider();

        try
        {
            // Kreira bazu i primjenjuje nove migracije.
            await _services.GetRequiredService<DatabaseInitializer>().InitializeAsync();
            if (e.Args.Contains("--initialize-only", StringComparer.OrdinalIgnoreCase))
            {
                Shutdown();
                return;
            }
            ShowLogin();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Aplikacija se nije mogla povezati sa SQL Serverom.\n\n" +
                "Provjerite da je SQLEXPRESS pokrenut.\n\nDetalj: " + ex.Message,
                "Greška baze", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    private void ShowLogin()
    {
        var provider = _services ?? throw new InvalidOperationException("Servisi nisu inicijalizovani.");
        var viewModel = provider.GetRequiredService<LoginViewModel>();
        var window = new LoginWindow { DataContext = viewModel };
        viewModel.LoginSucceeded += session =>
        {
            var mainViewModel = new MainViewModel(session,
                provider.GetRequiredService<DashboardService>(),
                provider.GetRequiredService<MemberService>(),
                provider.GetRequiredService<PackageService>(),
                provider.GetRequiredService<MembershipService>(),
                provider.GetRequiredService<UserService>(),
                provider.GetRequiredService<PdfReceiptService>(),
                provider.GetRequiredService<IUserMessageService>());
            var main = new MainWindow { DataContext = mainViewModel };
            mainViewModel.LogoutRequested += () =>
            {
                ShowLogin();
                main.Close();
            };
            MainWindow = main;
            main.Show();
            window.Close();
        };
        window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        base.OnExit(e);
    }
}
