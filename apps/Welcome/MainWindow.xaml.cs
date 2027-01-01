using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Collections.Generic;
using System.Linq;

namespace nova_welcome;

public sealed partial class MainWindow : Window
{
    private enum Step { Welcome, DeviceCheck, RecommendedApps, Drivers, Privacy, Review, Progress, Completion }
    private Step _step = Step.Welcome;
    private readonly Dictionary<Step, string> _subtitles = new()
    {
        [Step.Welcome] = "Klidný průvodce prvním spuštěním. Nic se neinstaluje automaticky — vše je volitelné.",
        [Step.DeviceCheck] = "Stav zařízení je poctivě nedostupný, dokud není připojen reálný provider.",
        [Step.RecommendedApps] = "Uživatel sám vybírá aplikace. Instalace přes winget jen po explicitním souhlasu.",
        [Step.Drivers] = "Ovladače: doporučení z reálné detekce; instalace není implementována.",
        [Step.Privacy] = "Soukromí a preference — volby se ukládají (připraveno).",
        [Step.Review] = "Přehled vybraných volitelných operací před spuštěním.",
        [Step.Progress] = "Žádné skutečné instalace — stav poctivě nedostupný.",
        [Step.Completion] = "Předání do Control Centeru.",
    };
    private readonly Step[] _steps = { Step.Welcome, Step.DeviceCheck, Step.RecommendedApps, Step.Drivers, Step.Privacy, Step.Review, Step.Progress, Step.Completion };

    public MainWindow()
    {
        InitializeComponent();
        AppWindow.SetIcon("Assets/AppIcon.ico");
        UpdateUI();
    }

    private void UpdateUI()
    {
        StepTitle.Text = _step.ToString() switch
        {
            "Welcome" => "Vítejte",
            "DeviceCheck" => "Kontrola zařízení",
            "RecommendedApps" => "Doporučené aplikace",
            "Drivers" => "Ovladače",
            "Privacy" => "Soukromí a preference",
            "Review" => "Kontrola a souhlas",
            "Progress" => "Průběh",
            "Completion" => "Dokončení",
            _ => _step.ToString()
        };
        StepSubtitle.Text = _subtitles[_step];
        ContentPanel.Children.Clear();
        var info = new TextBlock
        {
            Text = $"Krok {_steps.ToList().IndexOf(_step) + 1} z {_steps.Length}.",
            FontSize = 12,
            Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextFillColorSecondaryBrush"]
        };
        ContentPanel.Children.Add(info);
        BackBtn.IsEnabled = _step != Step.Welcome;
        SkipBtn.IsEnabled = _step != Step.Completion;
        NextBtn.IsEnabled = _step != Step.Completion;
        if (_step == Step.Completion)
        {
            NextBtn.Content = "Dokončit";
        }
        else
        {
            NextBtn.Content = "Další";
        }
    }

    private void NextBtn_Click(object sender, RoutedEventArgs e)
    {
        var idx = Array.IndexOf(_steps, _step);
        if (idx < _steps.Length - 1)
        {
            _step = _steps[idx + 1];
            UpdateUI();
        }
    }

    private void BackBtn_Click(object sender, RoutedEventArgs e)
    {
        var idx = Array.IndexOf(_steps, _step);
        if (idx > 0)
        {
            _step = _steps[idx - 1];
            UpdateUI();
        }
    }

    private void SkipBtn_Click(object sender, RoutedEventArgs e)
    {
        var idx = Array.IndexOf(_steps, _step);
        if (idx < _steps.Length - 1)
        {
            _step = _steps[idx + 1];
            UpdateUI();
        }
    }
}