// App.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using YamlDotNet.Serialization;

namespace WindowsAlgicIme
{
    public record DialectChoice(string IsoCode, string DisplayName)
    {
        public override string ToString() => $"{IsoCode} — {DisplayName}";
    }

    public class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            Interceptor interceptor = new Interceptor();

            Window mainWindow = new Window
            {
                Title = "Algic IME Configuration Panel (necrose99)",
                Width = 540,
                Height = 360,
                WindowStartupLocation = WindowStartupLocation.CenterScreen
            };

            StackPanel panel = new StackPanel { Margin = new Thickness(20) };

            // 1. Branch Selector (populated from ime_dialect_settings in algic.yaml)
            TextBlock branchLabel = new TextBlock
            {
                Text = "Algonquian / Algic Branch:",
                Margin = new Thickness(0, 0, 0, 5),
                FontWeight = FontWeights.Bold
            };
            ComboBox branchBox = new ComboBox { Height = 30, Margin = new Thickness(0, 0, 0, 12) };

            // 2. Dialect / Nation Selector
            TextBlock dialectLabel = new TextBlock
            {
                Text = "Active Dialect / Language Profile:",
                Margin = new Thickness(0, 0, 0, 5),
                FontWeight = FontWeights.Bold
            };
            ComboBox dialectBox = new ComboBox { Height = 30, Margin = new Thickness(0, 0, 0, 12) };

            // 3. Live Mapping Preview
            TextBlock activeMappingsHint = new TextBlock
            {
                Text = "Alt + Key triggers: (select a dialect)",
                Margin = new Thickness(0, 0, 0, 12),
                FontStyle = FontStyles.Italic
            };

            // 4. Ingestion Testing Box
            TextBlock inputLabel = new TextBlock
            {
                Text = "Active Ingestion Testing Input Zone (Hold Alt + Trigger):",
                Margin = new Thickness(0, 0, 0, 6),
                FontWeight = FontWeights.Bold
            };
            TextBox inputField = new TextBox
            {
                Height = 60,
                FontSize = 18,
                AcceptsReturn = true,
                TextWrapping = TextWrapping.Wrap
            };
            inputField.PreviewKeyDown += interceptor.AlgicDynamicKeyInterceptor;

            // Populate dropdowns dynamically from loaded algic.yaml
            var dialectTree = interceptor.GetDialectTree();
            foreach (var branch in dialectTree.Keys)
            {
                branchBox.Items.Add(branch);
            }

            branchBox.SelectionChanged += (_, _) =>
            {
                dialectBox.Items.Clear();
                if (branchBox.SelectedItem is string selectedBranch &&
                    dialectTree.TryGetValue(selectedBranch, out var nations))
                {
                    foreach (var kv in nations)
                    {
                        dialectBox.Items.Add(new DialectChoice(kv.Key.Trim(), kv.Value.Trim()));
                    }
                    if (dialectBox.Items.Count > 0)
                    {
                        // Default to 'mia' when opening Central Algonquian
                        var miaItem = dialectBox.Items.OfType<DialectChoice>().FirstOrDefault(d => d.IsoCode == "mia");
                        dialectBox.SelectedItem = miaItem ?? dialectBox.Items[0];
                    }
                }
            };

            dialectBox.SelectionChanged += (_, _) =>
            {
                if (dialectBox.SelectedItem is DialectChoice choice)
                {
                    interceptor.SetActiveProfile(choice.IsoCode);
                    var activeKeys = interceptor.GetActiveTriggersSummary();
                    activeMappingsHint.Text = string.IsNullOrEmpty(activeKeys)
                        ? $"Profile [{choice.IsoCode}]: using base US-International"
                        : $"Profile [{choice.IsoCode}] Alt triggers: {activeKeys}";
                    inputField.Focus();
                }
            };

            // Select "central" (and "mia") automatically on startup
            if (branchBox.Items.Contains("central"))
                branchBox.SelectedItem = "central";
            else if (branchBox.Items.Count > 0)
                branchBox.SelectedIndex = 0;

            panel.Children.Add(branchLabel);
            panel.Children.Add(branchBox);
            panel.Children.Add(dialectLabel);
            panel.Children.Add(dialectBox);
            panel.Children.Add(activeMappingsHint);
            panel.Children.Add(inputLabel);
            panel.Children.Add(inputField);

            mainWindow.Content = panel;
            mainWindow.Show();
        }
    }
}
