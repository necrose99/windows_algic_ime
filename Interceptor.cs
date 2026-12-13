//Interceptor.cs
using System;
using System.IO;
using System.Collections.Generic;
using System.Windows.Input;
using System.Windows.Controls;
using YamlDotNet.Serialization;
using System.Net.Http;
using System.Threading.Tasks;


namespace WindowsAlgicIme
{
    public class AlgicConfig
    {
        [YamlMember(Alias = "base_layouts")]
        public Dictionary<string, Dictionary<string, string>> BaseLayouts { get; set; } = new();

        [YamlMember(Alias = "key_mappings")]
        public Dictionary<string, Dictionary<string, string>> KeyMappings { get; set; } = new();
    }

    public class Interceptor
    {
        private AlgicConfig? _config;
        private Dictionary<string, string> _activeResolvedMap = new();
        private string _activeLanguageProfile = "mia";
        private string _pendingDeadKey = string.Empty;

        public Interceptor()
        {
            LoadMappingsFromYaml();
            SetActiveProfile(_activeLanguageProfile);
        }

        private void LoadMappingsFromYaml()
        {
            try
            {
                string yamlPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "algic.yaml");
                if (!File.Exists(yamlPath)) return;

                string yamlContent = File.ReadAllText(yamlPath);
                var deserializer = new DeserializerBuilder()
                    .IgnoreUnmatchedProperties()
                    .Build();

                _config = deserializer.Deserialize<AlgicConfig>(yamlContent);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[!] Configuration file parsing failure: {ex.Message}");
            }
        }

        public void SetActiveProfile(string isoCode)
        {
            _activeLanguageProfile = isoCode;
            _pendingDeadKey = string.Empty;
            _activeResolvedMap = _config != null
                ? ResolveDialectMap(_config, isoCode)
                : new Dictionary<string, string>();
        }

        public Dictionary<string, string> ResolveDialectMap(AlgicConfig config, string isoCode)
        {
            var resolved = new Dictionary<string, string>();

            if (config.KeyMappings.TryGetValue(isoCode, out var dialectMap))
            {
                // 1. Load inherited US-International base rules if specified
                if (dialectMap.TryGetValue("inherits", out var baseName) &&
                    config.BaseLayouts.TryGetValue(baseName, out var baseRules))
                {
                    foreach (var kv in baseRules)
                        resolved[kv.Key] = kv.Value;
                }

                // 2. Apply dialect-specific overrides (e.g., s -> š, ' -> ’)
                foreach (var kv in dialectMap)
                {
                    if (kv.Key != "inherits")
                        resolved[kv.Key] = kv.Value;
                }
            }

            return resolved;
        }

        public void AlgicDynamicKeyInterceptor(object sender, KeyEventArgs e)
        {
            if (sender is not TextBox textBox || _activeResolvedMap.Count == 0) return;

            // In WPF, Alt+Key reports Key.System with the actual key in e.SystemKey
            Key actualKey = (e.Key == Key.System) ? e.SystemKey : e.Key;
            bool isShift = Keyboard.IsKeyDown(Key.LeftShift) || Keyboard.IsKeyDown(Key.RightShift);
            bool isAlt = Keyboard.IsKeyDown(Key.LeftAlt) || Keyboard.IsKeyDown(Key.RightAlt);

            string token = NormalizeKeyToken(actualKey, isShift);
            if (string.IsNullOrEmpty(token)) return;

            // Handle 2-step dead-key sequences inherited from us-intl (e.g., ' then e -> é)
            if (!string.IsNullOrEmpty(_pendingDeadKey))
            {
                string combo = _pendingDeadKey + token;
                _pendingDeadKey = string.Empty;

                if (_activeResolvedMap.TryGetValue(combo, out var composedGlyph))
                {
                    InsertGlyph(textBox, composedGlyph);
                    e.Handled = true;
                    return;
                }
            }

            // Single-key Alt / AltGr trigger (e.g., Alt+s -> š, Alt+Shift+S -> Š)
            if (isAlt && _activeResolvedMap.TryGetValue(token, out var targetGlyph))
            {
                InsertGlyph(textBox, targetGlyph);
                e.Handled = true;
                return;
            }

            // Check if this key starts a dead-key sequence (e.g., ' or ` or ^)
            if (!isAlt && (token == "'" || token == "`" || token == "^" || token == "\""))
            {
                foreach (var k in _activeResolvedMap.Keys)
                {
                    if (k.Length == 2 && k.StartsWith(token, StringComparison.Ordinal))
                    {
                        _pendingDeadKey = token;
                        e.Handled = true;
                        return;
                    }
                }
            }
        }

        private static void InsertGlyph(TextBox textBox, string glyph)
        {
            int caretIndex = textBox.CaretIndex;
            textBox.Text = textBox.Text.Insert(caretIndex, glyph);
            textBox.CaretIndex = caretIndex + glyph.Length;
        }

        private static string NormalizeKeyToken(Key key, bool isShift)
        {
            if (key >= Key.A && key <= Key.Z)
            {
                string letter = key.ToString().ToLowerInvariant();
                return isShift ? letter.ToUpperInvariant() : letter;
            }

            return key switch
            {
                Key.OemQuotes => isShift ? "\"" : "'",
                Key.Oem3      => isShift ? "~" : "`",
                Key.D6        => isShift ? "^" : "6",
                Key.OemPeriod => isShift ? ">" : ".",
                Key.D8        => isShift ? "*" : "8",
                _             => string.Empty
            };
        }
    }
}
// Inside AlgicConfig:
[YamlMember(Alias = "ime_dialect_settings")]
public Dictionary<string, Dictionary<string, string>> ImeDialectSettings { get; set; } = new();

// Inside Interceptor:
public Dictionary<string, Dictionary<string, string>> GetDialectTree()
    => _config?.ImeDialectSettings ?? new Dictionary<string, Dictionary<string, string>>();

public string GetActiveTriggersSummary()
{
    var pairs = new List<string>();
    foreach (var kv in _activeResolvedMap)
    {
        if (kv.Key.Length == 1) // Show single-key Alt triggers (e.g. s→š, S→Š)
            pairs.Add($"{kv.Key}→{kv.Value}");
    }
    return string.Join("  ", pairs);
}

private const string RepoBaseUrl = "https://github.com/necrose99/windows_algic_ime";

public async Task<bool> HotpatchYamlAsync(string? customRepoUrl = null)
{
    string baseUrl = (customRepoUrl ?? RepoBaseUrl).TrimEnd('/');
    string releaseYamlUrl = $"{baseUrl}/releases/latest/download/algic.yaml";
    string fallbackRawUrl = "https://githubusercontent.com";

    try
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("WindowsAlgicIme-Updater/1.0");

        string downloadedYaml;
        try
        {
            // 1. Prefer pinned latest GitHub Release asset
            downloadedYaml = await client.GetStringAsync(releaseYamlUrl);
        }
        catch (HttpRequestException)
        {
            // 2. Fallback to main branch raw file if no release tag exists yet
            downloadedYaml = await client.GetStringAsync(fallbackRawUrl);
        }

        var deserializer = new DeserializerBuilder().IgnoreUnmatchedProperties().Build();
        var parsed = deserializer.Deserialize<AlgicConfig>(downloadedYaml);
        if (parsed == null || parsed.KeyMappings.Count == 0) return false;

        string localYamlPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "algic.yaml");
        await File.WriteAllTextAsync(localYamlPath, downloadedYaml);

        _config = parsed;
        SetActiveProfile(_activeLanguageProfile);
        return true;
    }
    catch (Exception ex)
    {
        System.Diagnostics.Debug.WriteLine($"[!] YAML hotpatch failed: {ex.Message}");
        return false;
    }
}
