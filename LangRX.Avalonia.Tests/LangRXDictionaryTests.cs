using System.Collections;
using System.Globalization;
using System.Resources;
using Avalonia.Controls;
using Avalonia.Styling;
using Xunit;

namespace LangRX.Tests;

public sealed class LangRXDictionaryTests : IDisposable
{
    private static readonly ResourceManager TestManager =
        new("LangRX.Avalonia.Tests.TestResources", typeof(LangRXDictionaryTests).Assembly);

    private readonly CultureInfo _originalCulture = CultureInfo.CurrentCulture;
    private readonly CultureInfo _originalUICulture = CultureInfo.CurrentUICulture;
    private readonly CultureInfo? _originalDefaultCulture = CultureInfo.DefaultThreadCurrentCulture;
    private readonly CultureInfo? _originalDefaultUICulture = CultureInfo.DefaultThreadCurrentUICulture;

    public void Dispose()
    {
        CultureInfo.CurrentCulture = _originalCulture;
        CultureInfo.CurrentUICulture = _originalUICulture;
        CultureInfo.DefaultThreadCurrentCulture = _originalDefaultCulture;
        CultureInfo.DefaultThreadCurrentUICulture = _originalDefaultUICulture;
    }

    [Fact]
    public void Initialize_PopulatesNeutralStrings()
    {
        CultureInfo.CurrentUICulture = new CultureInfo("en-US");
        var dictionary = new LangRXDictionary();

        LangRXDictionary.Initialize(TestManager);

        Assert.Equal("Hello", dictionary["Greeting"]);
        Assert.Equal("Fallback", dictionary["OnlyNeutral"]);
    }

    [Fact]
    public void SetLanguage_SwitchesCultureAndAppliesFallback()
    {
        CultureInfo.CurrentUICulture = new CultureInfo("en-US");
        var dictionary = new LangRXDictionary();
        LangRXDictionary.Initialize(TestManager);

        LangRXDictionary.SetLanguage("es-ES");

        Assert.Equal("Hola", dictionary["Greeting"]);
        Assert.Equal("Fallback", dictionary["OnlyNeutral"]);
        Assert.Equal("es-ES", CultureInfo.CurrentCulture.Name);
        Assert.Equal("es-ES", CultureInfo.CurrentUICulture.Name);
        Assert.Equal("es-ES", CultureInfo.DefaultThreadCurrentCulture?.Name);
        Assert.Equal("es-ES", CultureInfo.DefaultThreadCurrentUICulture?.Name);
    }

    [Fact]
    public void SetLanguage_FallsBackToNeutralForUnsupportedCulture()
    {
        var dictionary = new LangRXDictionary();
        LangRXDictionary.Initialize(TestManager);

        LangRXDictionary.SetLanguage(new CultureInfo("fr-FR"));

        Assert.Equal("Hello", dictionary["Greeting"]);
        Assert.Equal("Fallback", dictionary["OnlyNeutral"]);
    }

    [Fact]
    public void Initialize_WithDifferentManager_ClearsStaleKeys()
    {
        var dictionary = new LangRXDictionary();
        var first = new StubResourceManager(new Dictionary<object, object> { ["OldKey"] = "OldValue" });
        var second = new StubResourceManager(new Dictionary<object, object> { ["NewKey"] = "NewValue" });

        LangRXDictionary.Initialize(first);
        Assert.Equal("OldValue", dictionary["OldKey"]);

        LangRXDictionary.Initialize(second);
        Assert.False(dictionary.ContainsKey("OldKey"));
        Assert.Equal("NewValue", dictionary["NewKey"]);
    }

    [Fact]
    public void Load_SkipsNonStringEntries()
    {
        var dictionary = new LangRXDictionary();
        var manager = new StubResourceManager(new Dictionary<object, object>
        {
            ["Text"] = "Visible",
            ["Count"] = 42
        });

        LangRXDictionary.Initialize(manager);

        Assert.Equal("Visible", dictionary["Text"]);
        Assert.False(dictionary.ContainsKey("Count"));
    }

    [Fact]
    public void ResourceType_LoadsResourceManagerFromTypedClass()
    {
        CultureInfo.CurrentUICulture = new CultureInfo("en-US");
        var dictionary = new LangRXDictionary
        {
            ResourceType = typeof(FakeResources)
        };

        Assert.Equal("Hello", dictionary["Greeting"]);
        Assert.True(dictionary.TryGetResource("OnlyNeutral", ThemeVariant.Default, out var value));
        Assert.Equal("Fallback", value);
    }

    [Fact]
    public void GuardClauses_RejectNullArguments()
    {
        Assert.Throws<ArgumentNullException>(() => LangRXDictionary.Initialize(null!));
        Assert.Throws<ArgumentNullException>(() => LangRXDictionary.SetLanguage((CultureInfo)null!));
    }

    // === Test Doubles ===

    private static class FakeResources
    {
        public static ResourceManager ResourceManager => TestManager;
    }

    private sealed class StubResourceManager(Dictionary<object, object> entries) : ResourceManager
    {
        public override ResourceSet GetResourceSet(CultureInfo culture, bool createIfNotExists, bool tryParents) =>
            new StubResourceSet(entries);

        public override string? GetString(string name, CultureInfo? culture) =>
            entries.TryGetValue(name, out var value) ? value as string : null;
    }

    private sealed class StubResourceSet(Dictionary<object, object> entries) : ResourceSet(new StubResourceReader(entries));

    private sealed class StubResourceReader(Dictionary<object, object> entries) : IResourceReader
    {
        public IDictionaryEnumerator GetEnumerator() => new Hashtable(entries).GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        public void Close() { }
        public void Dispose() { }
    }
}

