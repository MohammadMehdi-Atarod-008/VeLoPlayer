using System.Windows;
using System.Windows.Controls;
using VeLoPlayer.Models;
using VeLoPlayer.Services;

namespace VeLoPlayer.Views;

public partial class SettingsWindow : Window
{
    private readonly AppSettings _settings;

    public SettingsWindow(AppSettings settings)
    {
        InitializeComponent();
        _settings = settings;
        FlowDirection = FlowDirection.LeftToRight;
        FontFamily = new System.Windows.Media.FontFamily("Segoe UI");
        ThemeCombo.ItemsSource = ThemeService.Themes;
        ThemeCombo.SelectedItem = settings.Theme;
        if (ThemeCombo.SelectedItem is null) ThemeCombo.SelectedItem = "Midnight Ember";
        HideSecondsSlider.Value = settings.FullscreenControlsHideSeconds;
        HideSecondsLabel.Text = $"{settings.FullscreenControlsHideSeconds}s";
        HideSecondsSlider.ValueChanged += (_, _) => HideSecondsLabel.Text = $"{(int)HideSecondsSlider.Value}s";
        PlaylistVisibleCheck.IsChecked = settings.ShowPlaylist;
        ResumeCheck.IsChecked = settings.ResumeLastPosition;
        AutoNextCheck.IsChecked = settings.AutoPlayNext;
        HardwareCheck.IsChecked = settings.HardwareAcceleration;
        var wantedSpeed = settings.DefaultPlaybackRate.ToString(System.Globalization.CultureInfo.InvariantCulture);
        SpeedCombo.SelectedItem = SpeedCombo.Items.OfType<ComboBoxItem>().FirstOrDefault(i => string.Equals(i.Tag?.ToString(), wantedSpeed, StringComparison.OrdinalIgnoreCase));
        if (SpeedCombo.SelectedItem is null) SpeedCombo.SelectedIndex = 2;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        _settings.Theme = ThemeCombo.SelectedItem?.ToString() ?? "Midnight Ember";
        _settings.Language = "English";
        _settings.FullscreenControlsHideSeconds = (int)HideSecondsSlider.Value;
        _settings.ShowPlaylist = PlaylistVisibleCheck.IsChecked == true;
        _settings.ResumeLastPosition = ResumeCheck.IsChecked == true;
        _settings.AutoPlayNext = AutoNextCheck.IsChecked == true;
        _settings.HardwareAcceleration = HardwareCheck.IsChecked == true;
        if (SpeedCombo.SelectedItem is ComboBoxItem item && float.TryParse(item.Tag?.ToString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var speed))
            _settings.DefaultPlaybackRate = speed;
        ThemeService.Apply(_settings.Theme);
        LanguageService.Apply(_settings.Language);
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
