using System.Windows;
using VeLoPlayer.Services;

namespace VeLoPlayer.Views;

public partial class OpenUrlWindow : Window
{
    public string? MediaUrl { get; private set; }

    public OpenUrlWindow()
    {
        InitializeComponent();
        FlowDirection = LanguageService.CurrentFlowDirection;
        FontFamily = new System.Windows.Media.FontFamily("Segoe UI");
        Loaded += (_, _) => UrlBox.Focus();
    }

    private void Open_Click(object sender, RoutedEventArgs e)
    {
        var value = UrlBox.Text.Trim();
        var allowedSchemes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "http", "https", "rtsp", "rtmp", "udp", "tcp", "ftp", "mms" };
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || !allowedSchemes.Contains(uri.Scheme))
        {
            MessageBox.Show(this, LanguageService.Text("Message_InvalidUrl"), "VeLo Player", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        MediaUrl = uri.AbsoluteUri;
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
