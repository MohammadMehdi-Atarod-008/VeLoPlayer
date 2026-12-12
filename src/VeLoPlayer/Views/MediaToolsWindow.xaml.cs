using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;
using VeLoPlayer.Services;

namespace VeLoPlayer.Views;

public partial class MediaToolsWindow : Window
{
    private readonly IMediaEngine _engine;
    private readonly Action<string, Exception>? _errorLog;
    private bool _initializing = true;


    public MediaToolsWindow(IMediaEngine engine, Action<string, Exception>? errorLog = null)
    {
        InitializeComponent();
        FlowDirection = LanguageService.CurrentFlowDirection;
        FontFamily = new System.Windows.Media.FontFamily("Segoe UI");
        _engine = engine ?? throw new ArgumentNullException(nameof(engine));
        _errorLog = errorLog;
        LoadTracksAndDevices();
        BuildEqualizerBands();
        _initializing = false;
        EqualizerCombo.SelectedIndex = 0;
        AspectRatioCombo.SelectedIndex = 0;
        var rate = _engine.CurrentRate.ToString(System.Globalization.CultureInfo.InvariantCulture);
        SpeedCombo.SelectedItem = SpeedCombo.Items.OfType<ComboBoxItem>().FirstOrDefault(item => item.Tag?.ToString() == rate);
        if (SpeedCombo.SelectedItem is null) SpeedCombo.SelectedIndex = 2;
    }

    private void TryEngineAction(string operation, Action action, bool notifyUser = true)
    {
        try { action(); }
        catch (Exception ex)
        {
            try { _errorLog?.Invoke($"Media tools operation failed: {operation}.", ex); }
            catch { /* Diagnostics must not interrupt the UI. */ }
            if (notifyUser && IsLoaded)
                MessageBox.Show(this, $"The operation could not be completed.\n\n{ex.Message}",
                    "VeLo Player", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void LoadTracksAndDevices()
    {
        var audioTracks = new List<MediaTrackInfo> { new(-1, "Disable audio") };
        audioTracks.AddRange(_engine.GetAudioTracks());
        AudioTrackCombo.ItemsSource = audioTracks;
        AudioTrackCombo.SelectedItem = audioTracks.FirstOrDefault(t => t.Id == _engine.CurrentAudioTrack) ?? audioTracks[0];

        var devices = new List<AudioDeviceInfo> { new(null, "System default") };
        devices.AddRange(_engine.GetAudioDevices());
        AudioDeviceCombo.ItemsSource = devices;
        AudioDeviceCombo.SelectedIndex = 0;

        var subtitles = new List<MediaTrackInfo> { new(-1, "Subtitles off") };
        subtitles.AddRange(_engine.GetSubtitleTracks());
        SubtitleTrackCombo.ItemsSource = subtitles;
        SubtitleTrackCombo.SelectedItem = subtitles.FirstOrDefault(t => t.Id == _engine.CurrentSubtitleTrack) ?? subtitles[0];
    }

    private void BuildEqualizerBands()
    {
        EqualizerBandPanel.Children.Clear();
        var bands = _engine.GetEqualizerBands();
        for (var index = 0; index < bands.Count; index++)
        {
            var bandIndex = index;
            var panel = new StackPanel { Margin = new Thickness(5, 0, 5, 0), VerticalAlignment = VerticalAlignment.Stretch };
            var gain = new TextBlock { Text = $"{bands[index].Gain:0.0}", FontSize = 10, HorizontalAlignment = HorizontalAlignment.Center };
            var slider = new Slider { Minimum = -12, Maximum = 12, Value = bands[index].Gain, Orientation = Orientation.Vertical, Height = 105, Width = 24, Margin = new Thickness(0, 3, 0, 3) };
            slider.ValueChanged += (_, e) =>
            {
                if (_initializing) return;
                gain.Text = $"{e.NewValue:0.0}";
                _engine.SetEqualizerBand((uint)bandIndex, (float)e.NewValue);
            };
            var frequency = new TextBlock { Text = FormatFrequency(bands[index].Frequency), FontSize = 9, HorizontalAlignment = HorizontalAlignment.Center, Foreground = (System.Windows.Media.Brush)FindResource("SecondaryTextBrush") };
            panel.Children.Add(gain);
            panel.Children.Add(slider);
            panel.Children.Add(frequency);
            EqualizerBandPanel.Children.Add(panel);
        }
    }

    private static string FormatFrequency(float frequency) => frequency >= 1000 ? $"{frequency / 1000:0.#}k" : $"{frequency:0}";

    private void AudioTrackCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_initializing && AudioTrackCombo.SelectedItem is MediaTrackInfo item && item.Id >= -1)
            TryEngineAction("select audio track", () => _engine.SelectAudioTrack(item.Id));
    }

    private void SubtitleTrackCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_initializing && SubtitleTrackCombo.SelectedItem is MediaTrackInfo item)
            TryEngineAction("select subtitle track", () => _engine.SelectSubtitleTrack(item.Id));
    }

    private void AudioDeviceCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_initializing && AudioDeviceCombo.SelectedItem is AudioDeviceInfo item)
            TryEngineAction("select audio output", () => _engine.SetAudioOutputDevice(item.Id));
    }

    private void EqualizerCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_initializing || EqualizerCombo.SelectedItem is not ComboBoxItem item) return;
        TryEngineAction("apply equalizer preset", () =>
        {
            _engine.ApplyEqualizerPreset(item.Content?.ToString() ?? "Normal");
            BuildEqualizerBands();
        });
    }

    private void LoadSubtitle_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Select external subtitle",
            Filter = "Subtitle files|*.srt;*.ass;*.ssa;*.sub;*.vtt|All files|*.*"
        };
        if (dialog.ShowDialog(this) == true)
        {
            TryEngineAction("load external subtitle", () =>
            {
                if (!_engine.AddExternalSubtitle(dialog.FileName))
                    MessageBox.Show(this, "LibVLC could not add this subtitle file to the current media.", "VeLo Player", MessageBoxButton.OK, MessageBoxImage.Warning);
                else LoadTracksAndDevices();
            });
        }
    }

    private void AudioDelaySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_initializing || AudioDelayLabel is null) return;
        AudioDelayLabel.Text = $"{e.NewValue:0} ms";
        TryEngineAction("set audio delay", () => _engine.SetAudioDelayMilliseconds(e.NewValue), notifyUser: false);
    }

    private void SubtitleDelaySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_initializing || SubtitleDelayLabel is null) return;
        SubtitleDelayLabel.Text = $"{e.NewValue:0} ms";
        TryEngineAction("set subtitle delay", () => _engine.SetSubtitleDelayMilliseconds(e.NewValue), notifyUser: false);
    }

    private void SpeedCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_initializing || SpeedCombo.SelectedItem is not ComboBoxItem item) return;
        if (float.TryParse(item.Tag?.ToString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var rate))
            TryEngineAction("set playback speed", () => _engine.SetRate(rate));
    }

    private void AspectRatioCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_initializing || AspectRatioCombo.SelectedItem is not ComboBoxItem item) return;
        TryEngineAction("set aspect ratio", () => _engine.SetAspectRatio(item.Tag?.ToString()));
    }

    private void DeinterlaceCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (!_initializing) TryEngineAction("toggle deinterlace", () => _engine.SetDeinterlace(DeinterlaceCheck.IsChecked == true));
    }

    private void BrightnessSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e) { if (!_initializing && BrightnessSlider is not null) TryEngineAction("set brightness", () => _engine.SetBrightness(e.NewValue), notifyUser: false); }
    private void ContrastSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e) { if (!_initializing && ContrastSlider is not null) TryEngineAction("set contrast", () => _engine.SetContrast(e.NewValue), notifyUser: false); }
    private void SaturationSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e) { if (!_initializing && SaturationSlider is not null) TryEngineAction("set saturation", () => _engine.SetSaturation(e.NewValue), notifyUser: false); }
    private void GammaSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e) { if (!_initializing && GammaSlider is not null) TryEngineAction("set gamma", () => _engine.SetGamma(e.NewValue), notifyUser: false); }
    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
