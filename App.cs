// App.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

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
                Width = 560,
                Height = 410,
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
                Height = 70,
                FontSize = 18,
                AcceptsReturn = true,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 12)
            };
            inputField.PreviewKeyDown += interceptor.AlgicDynamicKeyInterceptor;

            // 5. Action Bar: Copy Text + Hotpatch YAML from GitHub Releases
            StackPanel buttonRow = new StackPanel { Orientation = Orientation.Horizontal };
            Button copyBtn = new Button
            {
                Content = "Copy Text",
                Width = 110,
                Height = 30,
                Margin = new Thickness(0, 0, 10, 0)
            };
            Button updateYamlBtn = new Button
            {
                Content = "Update YAML (GitHub)",
                Width = 160,
                Height = 30,
                Margin = new Thickness(0, 0, 10, 0)
            };
            TextBlock statusText = new TextBlock
            {
                VerticalAlignment = VerticalAlignment.Center,
                FontStyle = FontStyles.Italic
            };

            buttonRow.Children.Add(copyBtn);
            buttonRow.Children.Add(updateYamlBtn);
            buttonRow.Children.Add(statusText);

            var dialectTree = interceptor.GetDialectTree();

            void PopulateBranches(string preferredBranch = "central")
            {
                string? currentBranch = branchBox.SelectedItem as string ?? preferredBranch;
                branchBox.Items.Clear();
                dialectTree = interceptor.GetDialectTree();

                foreach (var branch in dialectTree.Keys)
                    branchBox.Items.Add(branch);

                if (branchBox.Items.Contains(currentBranch))
                    branchBox.SelectedItem = currentBranch;
                else if (branchBox.Items.Count > 0)
                    branchBox.SelectedIndex = 0;
            }

            branchBox.SelectionChanged += (_, _) =>
            {
                string? prevIso = (dialectBox.SelectedItem as DialectChoice)?.IsoCode;
                dialectBox.Items.Clear();

                if (branchBox.SelectedItem is string selectedBranch &&
                    dialectTree.TryGetValue(selectedBranch, out var nations))
                {
                    foreach (var kv in nations)
                        dialectBox.Items.Add(new DialectChoice(kv.Key.Trim(), kv.Value.Trim()));

                    if (dialectBox.Items.Count > 0)
                    {
                        var target = dialectBox.Items.OfType<DialectChoice>()
                            .FirstOrDefault(d => d.IsoCode == (prevIso ?? "mia"));
                        dialectBox.SelectedItem = target ?? dialectBox.Items[0];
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

            copyBtn.Click += (_, _) =>
            {
                if (!string.IsNullOrEmpty(inputField.Text))
                {
                    Clipboard.SetText(inputField.Text);
                    statusText.Text = "Copied to clipboard!";
                }
            };

            updateYamlBtn.Click += async (_, _) =>
            {
                updateYamlBtn.IsEnabled = false;
                statusText.Text = "Fetching latest algic.yaml...";
                bool ok = await interceptor.HotpatchYamlAsync();
                if (ok)
                {
                    PopulateBranches();
                    statusText.Text = "Definitions hotpatched!";
                }
                else
                {
                    statusText.Text = "Update failed (kept local YAML).";
                }
                updateYamlBtn.IsEnabled = true;
            };

            PopulateBranches("central");

            panel.Children.Add(branchLabel);
            panel.Children.Add(branchBox);
            panel.Children.Add(dialectLabel);
            panel.Children.Add(dialectBox);
            panel.Children.Add(activeMappingsHint);
            panel.Children.Add(inputLabel);
            panel.Children.Add(inputField);
            panel.Children.Add(buttonRow);

            mainWindow.Content = panel;
            mainWindow.Show();
        }
    }
}
