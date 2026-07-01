using System.Windows;
using WasteWaterMonitoring.ViewModels;

namespace WasteWaterMonitoring;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        DataContext = new MainViewModel();
    }
}