# LangRX.Avalonia

Switch `.resx` localization languages in Avalonia applications at runtime without restarting or recreating windows. Avalonia port of [LangRX](https://github.com/BracoZS/LangRX).

## Highlights

- **Standard XAML binding:** Use `{DynamicResource KeyName}` like any regular `ResourceDictionary`.
- **Zero extra dependencies:** Built only on `Avalonia` and standard `.NET` `.resx` resources.
- **Instant updates:** `SetLanguage` refreshes all bound keys with a single `SetItems` notification.
- **Standard culture fallback:** Resolves specific → neutral language → invariant `.resx` per key.
- **Previewer-friendly:** Discovers `Properties.Resources` automatically when `ResourceType` is not set.

## Requirements

- Avalonia `12.2.1+` (`ResourceDictionary.SetItems` requires Avalonia `11.3+`)
- .NET `10.0` (LTS) or .NET `8.0` (target kept for compatibility; .NET 8 reached end of support in November 2026)
- Standard `.resx` files exposing a `Resources` class with a static `ResourceManager` property

## Quick Start

1. Reference `LangRX.Avalonia/LangRX.Avalonia.csproj` from your Avalonia app (or pack it locally with `dotnet pack LangRX.Avalonia`).
2. Merge `LangRXDictionary` in `App.axaml`:

```xml
<Application xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:lang="clr-namespace:LangRX;assembly=LangRX.Avalonia"
             x:Class="MyApp.App">
    <Application.Resources>
        <ResourceDictionary>
            <ResourceDictionary.MergedDictionaries>
                <lang:LangRXDictionary />
            </ResourceDictionary.MergedDictionaries>
        </ResourceDictionary>
    </Application.Resources>
</Application>
```

3. Point it at your resources in `App.axaml.cs`:

```csharp
using Avalonia.Markup.Xaml;
using LangRX;

public override void Initialize()
{
    LangRXDictionary.Initialize(Properties.Resources.ResourceManager);
    AvaloniaXamlLoader.Load(this);
}
```

4. Bind localized strings with `DynamicResource` in your views:

```xml
<TextBlock Text="{DynamicResource Greeting}" />
<Button Content="{DynamicResource ButtonChange}" Click="ChangeLanguage_Click" />
```

5. Switch the language at runtime:

```csharp
using LangRX;

LangRXDictionary.SetLanguage("es-ES");
```

## Usage Notes

- **XAML alternative:** Instead of calling `Initialize` in `App.axaml.cs`, you can pass `ResourceType="{x:Type props:Resources}"` on `<lang:LangRXDictionary />`. Avoid doing both to prevent loading twice on startup.
- **Auto-discovery:** `ResourceType` is optional when your class is named `Resources` and its namespace ends in `Properties` or contains `Resources`.
- **Single instance:** `LangRXDictionary` tracks the latest created instance for static `Initialize` / `SetLanguage` calls.
- **Threads and trimming:** `SetLanguage` updates `CurrentCulture`, `CurrentUICulture`, `DefaultThreadCurrentCulture`, and `DefaultThreadCurrentUICulture`, and dispatches reloads onto `Dispatcher.UIThread` when needed. Auto-discovery uses `AppDomain.CurrentDomain.GetAssemblies()`, so pass `ResourceType` or call `Initialize` explicitly in trimmed or NativeAOT apps.
- **Non-string entries:** Only string resources are copied into the dictionary.

## API

| Member | Description |
| --- | --- |
| `ResourceType` | Optional `Type` whose static `ResourceManager` property populates the dictionary from XAML. |
| `Initialize(ResourceManager)` | Sets the active `ResourceManager`, clears previous keys if the manager changed, and loads the current UI culture. |
| `SetLanguage(string)` | Switches culture by BCP 47 tag (e.g., `"en-US"`, `"es-ES"`) and reloads strings. |
| `SetLanguage(CultureInfo)` | Switches culture using a `CultureInfo` instance and reloads strings. |

## Demo and Tests

```bash
dotnet run --project LangRXDemo
dotnet test --project LangRX.Avalonia.Tests
```

## License

[MIT](LICENSE)
