using System;
using System.IO;
using System.Collections.Generic;
using System.Windows.Input;
using System.Windows.Controls;
using YamlDotNet.Serialization;

namespace WindowsAlgicIme
{
    public class Interceptor
    {
        private Dictionary<string, Dictionary<string, string>>? _loadedKeymaps;
        private string _activeLanguageProfile = "mia";

        public Interceptor()
        {
            LoadMappingsFromYaml();
        }

        private void LoadMappingsFromYaml()
        {
            try
            {
                // AppDomain routing isolates your layout text file side-by-side with your runtime execution block
                string yamlPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "algic.yaml");
                if (!File.Exists(yamlPath)) return;

                string yamlContent = File.ReadAllText(yamlPath);
                var deserializer = new DeserializerBuilder().Build();
                var root = deserializer.Deserialize<Dictionary<string, object>>(yamlContent);
                
                if (root.ContainsKey("key_mappings"))
                {
                    _loadedKeymaps = deserializer.Deserialize<Dictionary<string, Dictionary<string, Dictionary<string, string>>>>(yamlContent)["key_mappings"];
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[!] Configuration file parsing lock failure: {ex.Message}");
            }
        }

        public void AlgicDynamicKeyInterceptor(object sender, KeyEventArgs e)
        {
            if (sender is TextBox textBox && _loadedKeymaps != null)
            {
                bool isAltPressed = Keyboard.IsKeyDown(Key.LeftAlt) || Keyboard.IsKeyDown(Key.RightAlt);
                if (isAltPressed && _loadedKeymaps.ContainsKey(_activeLanguageProfile))
                {
                    string physicalKey = e.Key.ToString().ToLower();
                    if (physicalKey == "oemquotes") physicalKey = "'";

                    var currentLanguageMap = _loadedKeymaps[_activeLanguageProfile];
                    if (currentLanguageMap.ContainsKey(physicalKey))
                    {
                        string targetUnicodeGlyph = currentLanguageMap[physicalKey];
                        int caretIndex = textBox.CaretIndex;
                        textBox.Text = textBox.Text.Insert(caretIndex, targetUnicodeGlyph);
                        textBox.CaretIndex = caretIndex + 1;
                        e.Handled = true;
                    }
                }
            }
        }
    }
}
