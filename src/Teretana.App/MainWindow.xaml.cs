using System.Windows;
using Teretana.App.ViewModels;

namespace Teretana.App;

public partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();

    // Učitava podatke kada se glavni prozor otvori.
    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
            await viewModel.InitializeAsync();
    }
}
