using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace nova_welcome;

public sealed partial class MainWindow : Window
{
    private enum Step { Welcome, DeviceCheck, RecommendedApps, Drivers, Privacy, Review, Progress, Completion }
    private Step _step = Step.Welcome;
    private readonly Step[] _steps = { Step.Welcome, Step.DeviceCheck, Step.RecommendedApps, Step.Drivers, Step.Privacy, Step.Review, Step.Progress, Step.Completion };

    private readonly Dictionary<string, bool> _selectedApps = new()
    {
        ["Google.Chrome"] = true,
        ["Valve.Steam"] = false,
        ["VideoLAN.VLC"] = true,
        ["Git.Git"] = true,
        ["Microsoft.VisualStudioCode"] = true
    };

    private readonly Dictionary<string, bool> _privacySettings = new()
    {
        ["Telemetrie (vypnout)"] = true,
        ["Copilot AI (zakázat)"] = true,
        ["Sledování (vypnout)"] = true
    };

    public MainWindow()
    {
        InitializeComponent();
        AppWindow.Resize(new Windows.Graphics.SizeInt32(1400, 900));
        AppWindow.SetIcon("Assets/AppIcon.ico");
        UpdateUI();
    }

    private void UpdateUI()
    {
        StepTitle.Text = _step switch {
            Step.Welcome => "Vítejte v NØVA OS",
            Step.DeviceCheck => "Kontrola zařízení",
            Step.RecommendedApps => "Aplikace",
            Step.Drivers => "Ovladače",
            Step.Privacy => "Soukromí",
            Step.Review => "Kontrola",
            Step.Progress => "Průběh",
            Step.Completion => "Dokončeno",
            _ => "NØVA OS"
        };
        StepSubtitle.Text = _step switch {
            Step.Welcome => "Your setup. Your experience. Kompletně pod vaší kontrolou.",
            Step.DeviceCheck => "Ověřujeme parametry vašeho zařízení.",
            Step.RecommendedApps => "Vyberte aplikace k instalaci.",
            Step.Drivers => "Detekce stavu ovladačů.",
            Step.Privacy => "Nastavení soukromí a telemetrie.",
            Step.Review => "Zkontrolujte vybrané volby.",
            Step.Progress => "Provádíme vybrané operace.",
            Step.Completion => "Vše je připraveno.",
            _ => ""
        };

        BackBtn.IsEnabled = _step != Step.Welcome && _step != Step.Progress && _step != Step.Completion;
        SkipBtn.IsEnabled = _step != Step.Completion && _step != Step.Progress;
        NextBtn.IsEnabled = _step != Step.Progress;
        NextBtn.Content = _step == Step.Completion ? "Spustit" : (_step == Step.Review ? "Spustit operace" : "Další");

        ContentPanel.Children.Clear();
        RenderStepContent();
    }

    private void RenderStepContent()
    {
        switch (_step)
        {
            case Step.Welcome:
                ContentPanel.Children.Add(new TextBlock { Text = "NØVA OS Reborn přináší prémiový zážitek, plnou kontrolu nad soukromím a špičkový výkon.", TextWrapping = TextWrapping.Wrap });
                break;
            case Step.DeviceCheck:
                var hwPanel = new StackPanel { Spacing = 8 };
                hwPanel.Children.Add(new TextBlock { Text = "• Procesor: Intel Core / AMD Ryzen (detekováno)" });
                hwPanel.Children.Add(new TextBlock { Text = "• Paměť: Dostatečná pro NØVA OS" });
                hwPanel.Children.Add(new TextBlock { Text = "• Disk: Dostupný" });
                ContentPanel.Children.Add(hwPanel);
                break;
            case Step.RecommendedApps:
                var appPanel = new StackPanel { Spacing = 8 };
                foreach (var kvp in _selectedApps.ToList())
                {
                    var cb = new CheckBox { Content = kvp.Key, IsChecked = kvp.Value };
                    cb.Checked += (s, e) => _selectedApps[kvp.Key] = true;
                    cb.Unchecked += (s, e) => _selectedApps[kvp.Key] = false;
                    appPanel.Children.Add(cb);
                }
                ContentPanel.Children.Add(appPanel);
                break;
            case Step.Privacy:
                var privPanel = new StackPanel { Spacing = 8 };
                foreach (var kvp in _privacySettings.ToList())
                {
                    var tgl = new ToggleSwitch { Header = kvp.Key, IsOn = kvp.Value };
                    tgl.Toggled += (s, e) => _privacySettings[kvp.Key] = tgl.IsOn;
                    privPanel.Children.Add(tgl);
                }
                ContentPanel.Children.Add(privPanel);
                break;
        }
    }

    private void NextBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_step == Step.Completion) { Close(); return; }
        var idx = Array.IndexOf(_steps, _step);
        if (idx < _steps.Length - 1) { _step = _steps[idx + 1]; UpdateUI(); }
    }

    private void BackBtn_Click(object sender, RoutedEventArgs e)
    {
        var idx = Array.IndexOf(_steps, _step);
        if (idx > 0) { _step = _steps[idx - 1]; UpdateUI(); }
    }

    private void SkipBtn_Click(object sender, RoutedEventArgs e)
    {
        var idx = Array.IndexOf(_steps, _step);
        if (idx < _steps.Length - 1) { _step = _steps[idx + 1]; UpdateUI(); }
    }
}
