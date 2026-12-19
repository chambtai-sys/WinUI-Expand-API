using System.Windows;

namespace WpfSample;

public partial class MainWindow : Window
{
    public MainWindow(string expandStatus)
    {
        InitializeComponent();
        StatusText.Text = $"ExpandResult: {expandStatus}";
    }

    private void ClassicButton_Click(object sender, RoutedEventArgs e)
    {
        BeforeStatus.Text = "Classic button clicked.";
    }

    private void FluentButton_Click(object sender, RoutedEventArgs e)
    {
        AfterStatus.Text = "Fluent button clicked.";
    }
}
