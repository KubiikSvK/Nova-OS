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
        [Step.Welcome] = "Klidny pruvodce prvnim spustenim. Nic se neinstaluje automaticky - vse je volitelne.",
        [Step.DeviceCheck] = "Stav zarizeni je poctive nedostupny, dokud neni pripojen realny provider.",
        [Step.RecommendedApps] = "Uzivatel sam vybira aplikace. Instalace pres winget jen po explicitnim souhlasu.",
        [Step.Drivers] = "Ovladace: doporuceni z realne detekce; instalace neni implementovana.",
        [Step.Privacy] = "Soukromi a preference - volby se ukladaji (pripraveno).",
        [Step.Review] = "Prehled vybranych volitelnych operaci pred spustenim.",
        [Step.Progress] = "Zadne skutecne instalace - stav poctive nedostupny.",
        [Step.Completion] = "Predani do Control Centru.",
    };
    private readonly Step[] _steps = { Step.Welcome, Step.DeviceCheck, Step.RecommendedApps, Step.Drivers, Step.Privacy, Step.Review, Step.Progress, Step.Completion };

    public MainWindow()
    {
        InitializeComponent();
        AppWindow.Resize(new Windows.Graphics.SizeInt32(1400,900));
        AppWindow.SetIcon("Assets/AppIcon.ico");
        UpdateUI();
    }

    private void UpdateUI()
    {
        StepTitle.Text = _step.ToString() switch
        {
            "Welcome" => "Vitejte",
            "DeviceCheck" => "Kontrola zarizeni",
            "RecommendedApps" => "Doporucene aplikace",
            "Drivers" => "Ovladace",
            "Privacy" => "Soukromi a preference",
            "Review" => "Kontrola a souhlas",
            "Progress" => "Prubeh",
            "Completion" => "Dokonceni",
            _ => _step.ToString()
        };
        StepSubtitle.Text = _subtitles[_step];
        var idx = Array.IndexOf(_steps, _step) + 1;
        StepIndicator.Text = $"Krok {idx} z {_steps.Length}.";
        StepProgress.Value = idx;
        ContentPanel.Children.Clear();
        BackBtn.IsEnabled = _step != Step.Welcome;
        SkipBtn.IsEnabled = _step != Step.Completion;
        NextBtn.IsEnabled = _step != Step.Completion;
        if (_step == Step.Completion)
        {
            NextBtn.Content = "Dokoncit";
        }
        else
        {
            NextBtn.Content = "Dalsi";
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
