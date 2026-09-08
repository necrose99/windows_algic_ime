# ⌨️ Dynamic Algic Input Method & Keyboard Matrix

This repository provides an uncompiled, runtime-extensible keyboard configuration framework engineered for low-resource language documentation. While originally designed to support the unique orthography of **Miami-Illinois / Myaamia (`mia`)**, the underlying architecture is dialect-agnostic. It empowers linguists and developers to map specialized keys for neighboring and related Algic language cousin families—including **Fox/Meskwaki (`sac`)**, **Kickapoo (`kic`)**, **Potawatomi (`pot`)**, **Shawnee (`sha`)**, **Blackfoot (`bft`)**, and **Lenape/Delaware (`unm`/`mua`)**.

Because many words, phonemes, and grammatical patterns are shared or similar across these tribes, having an adaptable typing layout facilitates seamless data collection, multi-dialect ingestion, and lexicon normalization.

---

## 🎨 Design Philosophy: Extension Without Recompilation
Traditional input method editors (IMEs) rely on hardcoded switch statements or fixed system tables that require compilation cycles to update. **This layout engine reads bindings directly from your configuration file at application initialization.**

If you need to add a new character mapping, correct a glyph, or build a custom profile for an adjacent language community, **you simply update the text values inside `algic.yaml`.** The changes cascade into your Windows (C#/XAML) and Linux (Bash/IBus) operational environments automatically on the next runtime initialization.

---

## 🛠️ Mapping Your Tribe's Layout (`algic.yaml`)

To append or adjust keyboard triggers, add your rules under the `key_mappings` block in your root `algic.yaml` data file. The engine matches your active system modifier (e.g., `Alt` key) with the designated trigger key to output the correct target Unicode glyph.

```yaml
# Add or modify this block inside your root algic.yaml file
key_mappings:
  # Miami-Illinois / Myaamia Profile
  mia:
    s: "š"
    z: "ž"
    c: "č"
    
  # Potawatomi (Includes macrons and glottal stop captures)
  pot:
    s: "š"
    z: "ž"
    c: "č"
    a: "ā"
    e: "ē"
    i: "ī"
    o: "ō"
    u: "û"
    "'": "’" # Automatic curly glottal character tracking
    
  # Meskwaki / Fox Profile
  sac:
    s: "š"
    c: "č"
    a: "ā"
    e: "ē"
    i: "ī"
    o: "ō"
    
  # Kickapoo Profile (Binds common characters + theta markers if required)
  kic:
    s: "š"
    c: "č"
    t: "θ"
```

---

## 🚀 Environment Deployment & Orchestration

### 🖥️ Windows Environment Setup (C# / XAML App Layer)
The engine automatically clones `algic.yaml` right beside the compiled assembly binaries. 
1. Open the project profile workspace in **VS Code**.
2. Press **`F5`** (or execute `dotnet run` inside the child submodule directory).
3. Select your target dialect via the UI selector dropdown. 
4. Hold down **`Left Alt`** or **`Right Alt`** and hit your trigger keys inside the live ingestion box to print the targeted language glyphs natively.

