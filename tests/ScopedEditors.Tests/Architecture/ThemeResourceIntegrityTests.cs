using System.Text.RegularExpressions;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Themes;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;

namespace ScopedEditors.Tests.Architecture;

/// <summary>
/// Every key this package's markup asks for, its code names or its palette declares is one of <see cref="EditorColors"/>'
/// constants, and each the palette declares is resolved by the package's own markup, or listed as kept for hosts. Carried
/// across from ClaudeForge's <c>ThemeResourceIntegrityTests</c>.
/// </summary>
/// <remarks>
/// <para>
/// ⛔⛔ <b>Why the guard exists: two tokens were referenced nine times and declared zero times, and
/// nothing in the toolchain said a word.</b> An unresolvable <c>DynamicResource</c> is not a build
/// error, because Avalonia's XAML compiler defers it to runtime. It is not a runtime error either:
/// the property keeps its default and nothing is logged. A live UI Automation and screenshot pass
/// missed it as well, because every affected element depended on a state the pass never seeded. So
/// every danger signal in one editor rendered as ordinary text inside an invisible border.
/// </para>
/// <para>
/// ⚠ <b>Whatever the key is called.</b> Until <c>plans/00010</c>'s step 8 this read the keys that begin
/// with <c>LE.</c> alone, and six of the palette's do not: the four severities' and the two of a heading.
/// A key of Avalonia's or a theme's in this markup fails too, since a colour that is not the palette's is
/// none a host can replace.
/// </para>
/// <para>
/// That each colour is declared for each theme is <c>EditorColorsTests</c>' to hold, from the palette as it is
/// loaded. That no code looks a key up, but for the two of Fluent's own that the row's helper asks for, is
/// <see cref="AssemblyQualityTests"/>', from the IL. The literals are read here all the same, since a key spelt in
/// code is one a later rename of its constant would miss.
/// </para>
/// </remarks>
public sealed class ThemeResourceIntegrityTests
{
    private const string Palette = PackageSources.Project + "/Themes/EditorColors.axaml";

    /// <summary>The file that declares <see cref="EditorColors"/>' constants, each of which names its key and resolves none.</summary>
    private const string Constants = PackageSources.Project + "/Themes/EditorColors.cs";

    /// <summary>
    /// <c>{DynamicResource Foo}</c> or <c>{StaticResource Foo}</c>. Captures the whole key, so a failure names exactly what to
    /// add to the palette.
    /// </summary>
    private static readonly Regex ReferencePattern = new(@"\{\s*(?:Dynamic|Static)Resource\s+([^\s{}]+)\s*\}", RegexOptions.Compiled);

    /// <summary>Either extension however it is written, as an element or with another extension for its key among the ways.</summary>
    private static readonly Regex AnyReferencePattern = new(@"\b(?:Dynamic|Static)Resource(?:Extension)?\b", RegexOptions.Compiled);

    /// <summary>A resource declaration, <c>&lt;Foo x:Key="Bar"</c>, but for the dictionary of a theme's own values, whose key is the theme.</summary>
    private static readonly Regex DefinitionPattern = new(@"<(?!ResourceDictionary\s)[^<>]*?\sx:Key\s*=\s*""([^""{}]+)""", RegexOptions.Compiled);

    private static readonly Regex ThemeDictionaryPattern = new(@"<ResourceDictionary\s+x:Key\s*=\s*""(?:Light|Dark|Default)""", RegexOptions.Compiled);

    /// <summary>A key however it is declared, one that is a type among the ways.</summary>
    private static readonly Regex AnyDefinitionPattern = new(@"\bx:Key\b", RegexOptions.Compiled);

    /// <summary>A string literal in C# in the form of one of the palette's keys, a doc comment's attribute aside.</summary>
    private static readonly Regex LiteralPattern = new(@"""(LE\.[A-Za-z0-9_]+|App[A-Za-z0-9_]+Brush)""", RegexOptions.Compiled);

    /// <summary>A key this package declares for hosts, and never resolves itself.</summary>
    /// <param name="Key">The resource key.</param>
    /// <param name="Reason">Why it is declared even though nothing here uses it.</param>
    private sealed record KeptForHosts(string Key, string Reason);

    /// <summary>
    /// Keys declared for hosts: the ONLY exemption from the reverse check, each with its reason.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⚠ A package cannot see its consumers, so "is this declared key used?" has no answer here for a
    /// key that exists for hosts to resolve in their own markup. Such a key is listed rather than the
    /// check dropped, and it is not deleted to quiet the check either: removing a key from a published
    /// package breaks any host that resolves it.
    /// </para>
    /// <para>
    /// ⛔ <b>The list checks itself</b>, in
    /// <see cref="Every_key_kept_for_hosts_is_still_declared_and_still_unused_here"/>. An entry whose key
    /// is no longer declared, or that this package has started to resolve, fails there. An allow-list
    /// that can outlive its reason is how a dead-token guard quietly stops mattering.
    /// </para>
    /// </remarks>
    private static readonly KeptForHosts[] KeysKeptForHosts =
    [
        new("LE.DangerBorder",
            "The border of a warning banner, paired with LE.DangerText. Its known consumer was "
            + "OpenCodeForge's keybind editor, which left OpenForge2k's tree in that repository's "
            + "plans/00003 Phase 0; no app there resolves it as of 2026-09-23."),
        new("LE.DangerText",
            "Warning and problem text, with the same known consumer and the same state as "
            + "LE.DangerBorder. The package's own banner, DangerAssessmentTemplate's, deliberately takes "
            + "its severity's key instead: see PropertyEditorWrapper.axaml."),
        new("LE.EnvVarNameToBrush",
            "The palette's one converter, an EnvVarNameToBrushConverter whose brush is LE.EnvVarBrush, "
            + "which a host binds as {StaticResource LE.EnvVarNameToBrush} to colour an environment "
            + "variable's name (plans/00010, decision 5). The package's own views colour a name by the "
            + "class EnvVar instead. ClaudeForge's environment view declares an instance of its own, which "
            + "gives no colour until it is given a brush, and is told of this key after the release "
            + "(decision 17)."),
    ];

    /// <summary>The markup asks for a key of the palette's, or for a resource its own file declares, a converter of the row's among them.</summary>
    [Fact]
    public void Every_key_the_markup_asks_for_is_one_of_EditorColors_constants_or_its_own_file_s()
    {
        KeyScan scan = Scan();

        string[] unknown =
        [
            .. from asked in scan.AskedForInMarkup
               from file in asked.Value
               where !scan.Constants.Contains(asked.Key) && (file == Palette || !scan.IsDeclaredIn(asked.Key, file))
               select $"  {asked.Key}  (in {file})",
        ];

        Assert.True(
            unknown.Length == 0,
            $"{unknown.Length} key(s) the markup asks for are neither one of EditorColors' constants nor declared in the file that asks:\n"
            + string.Join('\n', unknown)
            + "\n\nAn unresolvable DynamicResource does not fail the build, does not throw, and logs "
            + "nothing: Avalonia leaves the property at its default, so the control just renders "
            + "unstyled. Give each a constant and a declaration in src/ScopedEditors.AvaloniaUI/Themes/EditorColors.axaml, or "
            + $"correct the reference. The constants are: {string.Join(", ", scan.Constants.Order(StringComparer.Ordinal))}.");
    }

    /// <summary>
    /// The same for a key named in C# anywhere but in <see cref="EditorColors"/> itself.
    /// </summary>
    /// <remarks>
    /// ⚠ <b>Quieter than the markup case, not louder.</b> A lookup in code that finds nothing takes
    /// whatever it was written to fall back to, so the control still gets a colour, just never the
    /// declared default or a host's override of the key that was meant.
    /// </remarks>
    [Fact]
    public void Every_key_named_in_code_is_one_of_EditorColors_constants()
    {
        KeyScan scan = Scan();

        Assert.Empty(scan.NamedInCode.Where(named => !scan.Constants.Contains(named.Key))
                                     .Select(named => $"{named.Key} in {string.Join(", ", named.Value)}"));
    }

    /// <summary>The palette declares each constant and no other key, and no other file declares one of them.</summary>
    [Fact]
    public void The_palette_declares_each_of_EditorColors_constants_and_no_other_key()
    {
        KeyScan scan = Scan();

        Assert.Equal(
            scan.Constants.Order(StringComparer.Ordinal),
            scan.Declared.Where(key => key.Value.Contains(Palette)).Select(key => key.Key).Order(StringComparer.Ordinal));
        Assert.Empty(scan.Declared.Where(key => scan.Constants.Contains(key.Key) && key.Value.Any(file => file != Palette)).Select(key => key.Key));
    }

    /// <summary>
    /// The inverse direction: a declared token nothing uses is dead theme surface, or the correct
    /// spelling of a key something asks for under a typo.
    /// </summary>
    [Fact]
    public void Every_key_the_palette_declares_is_used_here_or_kept_for_hosts()
    {
        KeyScan scan = Scan();
        HashSet<string> kept = new(KeysKeptForHosts.Select(k => k.Key), StringComparer.Ordinal);

        string[] unused = [.. scan.Declared.Keys.Where(key => !scan.IsUsed(key) && !kept.Contains(key)).Order(StringComparer.Ordinal)];

        MessageAssert.Equal(
            0,
            unused.Length,
            $"{unused.Length} key(s) are declared but resolved by neither the markup nor "
            + $"the C# of {PackageSources.Project}: {string.Join(", ", unused)}.\n\n"
            + "Wire each one up or delete it, and check first whether one is the correct spelling of a key "
            + "that markup or code asks for under a typo. A key that "
            + "exists for hosts to resolve goes in KeysKeptForHosts, with its reason.");
    }

    [Fact]
    public void Every_key_kept_for_hosts_is_still_declared_and_still_unused_here()
    {
        KeyScan scan = Scan();
        List<string> problems = [];

        foreach (KeptForHosts entry in KeysKeptForHosts)
        {
            if (!scan.Declared.ContainsKey(entry.Key))
            {
                problems.Add(
                    $"{entry.Key} is listed but no longer declared. Remove the entry: the list vouches "
                    + "only for keys that exist.");
            }
            else if (scan.IsUsed(entry.Key))
            {
                problems.Add(
                    $"{entry.Key} is listed, but this package now resolves it. Remove the entry, so the "
                    + "reverse check covers the key again if it ever goes unused.");
            }
        }

        Assert.True(
            problems.Count == 0,
            "KeysKeptForHosts has outlived its reasons:\n  " + string.Join("\n  ", problems));
    }

    /// <summary>
    /// <see cref="EditorColors"/>' constants, and the keys the package declares, its markup asks for and its code names: each with
    /// the files it is in, so a failure says where to look.
    /// </summary>
    private sealed record KeyScan(
        IReadOnlySet<string> Constants,
        IReadOnlyDictionary<string, SortedSet<string>> Declared,
        IReadOnlyDictionary<string, SortedSet<string>> AskedForInMarkup,
        IReadOnlyDictionary<string, SortedSet<string>> NamedInCode)
    {
        public bool IsUsed(string key) => AskedForInMarkup.ContainsKey(key) || NamedInCode.ContainsKey(key);

        public bool IsDeclaredIn(string key, string file) => Declared.TryGetValue(key, out SortedSet<string>? files) && files.Contains(file);
    }

    /// <summary>
    /// Reads them all. A scan that finds nothing proves nothing, so each pattern is held to what it must find: every reference
    /// and every declaration in the markup, however it is written, and every constant, in the file that declares them.
    /// </summary>
    private static KeyScan Scan()
    {
        Dictionary<string, SortedSet<string>> declared = new(StringComparer.Ordinal);
        Dictionary<string, SortedSet<string>> fromMarkup = new(StringComparer.Ordinal);
        Dictionary<string, SortedSet<string>> fromCode = new(StringComparer.Ordinal);

        foreach (PackageSources.SourceText file in PackageSources.MarkupText())
        {
            AddEach(declared, DefinitionPattern, file);
            AddEach(fromMarkup, ReferencePattern, file);
            Assert.True(
                AnyReferencePattern.Count(file.Text) == ReferencePattern.Count(file.Text),
                $"{file.Path} looks a resource up in a form ReferencePattern does not read, so its key would go unseen.");
            Assert.True(
                AnyDefinitionPattern.Count(file.Text) == DefinitionPattern.Count(file.Text) + ThemeDictionaryPattern.Count(file.Text),
                $"{file.Path} declares a resource in a form DefinitionPattern does not read, so its key would go unseen.");
        }

        IReadOnlyList<PackageSources.SourceText> code = PackageSources.CSharp();
        foreach (PackageSources.SourceText file in code.Where(file => file.Path != Constants))
        {
            AddEach(fromCode, LiteralPattern, file);
        }

        // No code outside the constants names a key today, which by itself reads the same as a pattern that has stopped matching
        // and as a scan that has lost the folders a lookup would come back in.
        HashSet<string> constants = [.. EditorColorsTests.Constants(typeof(EditorColors))];
        Assert.Equal(
            constants.Order(StringComparer.Ordinal),
            LiteralPattern.Matches(code.Single(file => file.Path == Constants).Text).Select(match => match.Groups[1].Value).Order(StringComparer.Ordinal));
        Assert.Contains(code, file => file.Path.StartsWith(PackageSources.Project + "/Converters/", StringComparison.Ordinal));
        Assert.Contains(code, file => file.Path.StartsWith(PackageSources.Project + "/Controls/", StringComparison.Ordinal));

        return new KeyScan(constants, declared, fromMarkup, fromCode);
    }

    private static void AddEach(Dictionary<string, SortedSet<string>> keys, Regex pattern, PackageSources.SourceText file)
    {
        foreach (Match match in pattern.Matches(file.Text))
        {
            string key = match.Groups[1].Value;
            if (!keys.TryGetValue(key, out SortedSet<string>? files))
            {
                keys[key] = files = new SortedSet<string>(StringComparer.Ordinal);
            }

            files.Add(file.Path);
        }
    }
}
