using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Resources;
using Avalonia.Controls;
using Avalonia.Threading;

namespace LangRX;

/// <summary>Avalonia resource dictionary that loads <c>.resx</c> strings and updates them at runtime.</summary>
public class LangRXDictionary : ResourceDictionary
{
    // === State ===

    private static LangRXDictionary? _instance;
    private static ResourceManager? _resourceManager;
    private Type? _resourceType;

    // === Construction & Properties ===

    /// <summary>Creates the dictionary, auto-discovers a <c>Resources</c> type when unset, and loads the current UI culture.</summary>
    public LangRXDictionary()
    {
        _instance = this;
        _resourceManager ??= FindResourceManager();
        Load(CultureInfo.CurrentUICulture);
    }

    /// <summary>Sets the resources type from XAML: <c>ResourceType="{x:Type props:Resources}"</c>.</summary>
    public Type? ResourceType
    {
        get => _resourceType;
        set
        {
            _resourceType = value;
            if (value != null && GetResourceManager(value) is { } manager) Initialize(manager);
        }
    }

    // === Public API ===

    /// <summary>Sets the ResourceManager used to populate the dictionary.</summary>
    public static void Initialize(ResourceManager resourceManager)
    {
        ArgumentNullException.ThrowIfNull(resourceManager);

        var clearPrevious = _resourceManager != null && !ReferenceEquals(_resourceManager, resourceManager);
        _resourceManager = resourceManager;
        Reload(CultureInfo.CurrentUICulture, clearPrevious);
    }

    /// <summary>Switches the app culture by code and reloads the dictionary.</summary>
    public static void SetLanguage(string cultureCode) => SetLanguage(new CultureInfo(cultureCode));

    /// <summary>Switches the app culture and reloads the dictionary.</summary>
    public static void SetLanguage(CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);

        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        Reload(culture, clearPrevious: false);
    }

    // === Loading & Discovery ===

    private static void Reload(CultureInfo culture, bool clearPrevious)
    {
        if (_instance is not { } instance) return;

        if (Dispatcher.UIThread.CheckAccess()) instance.Load(culture, clearPrevious);
        else Dispatcher.UIThread.Post(() => instance.Load(culture, clearPrevious));
    }

    private void Load(CultureInfo culture, bool clearPrevious = false)
    {
        var manager = _resourceManager;
        var neutral = manager?.GetResourceSet(CultureInfo.InvariantCulture, createIfNotExists: true, tryParents: true);
        if (manager == null || neutral == null) return;

        if (clearPrevious) Clear();

        // The neutral set lists every key and `GetString` applies the fallback per key.
        // `SetItems` raises a single change notification for all of them.
        var items = neutral.Cast<DictionaryEntry>()
            .Where(entry => entry.Key is string && entry.Value is string)
            .Select(entry =>
            {
                var key = (string)entry.Key;
                return new KeyValuePair<object, object?>(key, manager.GetString(key, culture));
            });

        SetItems(items);
    }

    // Best effort, so the XAML previewer shows texts without `Initialize`.
    private static ResourceManager? FindResourceManager()
    {
        string[] frameworks = ["System", "Microsoft", "mscorlib", "netstandard", "Avalonia"];

        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            var fullName = assembly.FullName;
            if (fullName == null || frameworks.Any(prefix => fullName.StartsWith(prefix, StringComparison.Ordinal)))
                continue;

            var type = GetLoadableTypes(assembly).FirstOrDefault(IsResources);
            if (type != null && GetResourceManager(type) is { } manager)
                return manager;
        }

        return null;
    }

    private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.OfType<Type>();
        }
        catch
        {
            return [];
        }
    }

    private static bool IsResources(Type type) =>
        type.Name == "Resources" &&
        (type.Namespace?.EndsWith("Properties", StringComparison.Ordinal) == true ||
         type.Namespace?.Contains("Resources", StringComparison.Ordinal) == true);

    private static ResourceManager? GetResourceManager(Type type) =>
        type.GetProperty("ResourceManager", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
            ?.GetValue(null) as ResourceManager;
}
