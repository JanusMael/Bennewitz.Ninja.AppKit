using System.Reflection;
using System.Reflection.Emit;
using System.Text.RegularExpressions;
using Bennewitz.Ninja.AssemblyQuality;
using Bennewitz.Ninja.AssemblyQuality.Rules;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Converters;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;

namespace ScopedEditors.Tests.Architecture;

/// <summary>
/// The family's own assembly rules, <c>Bennewitz.Ninja.AssemblyQuality</c>, run over every assembly
/// this repository ships.
/// </summary>
/// <remarks>
/// <para>
/// ⛔ <b>Added after 2026.3.923 shipped two violations that nobody here knew to look for:</b>
/// BNAQ1001 (every new cancellation token had a default) and BNAQ1004 (both <c>.Avalonia</c>
/// namespaces shadowed Avalonia's root). The rules had been published the day before; nothing ran
/// them. A rule that exists but is not run is indistinguishable from no rule. The ids carry the
/// family prefix from AssemblyQuality 2026.3.925; earlier releases, and the history in
/// <c>PROGRESS.md</c>, call them AQ1001 to AQ1004.
/// </para>
/// <para>
/// ⚠ <b>Zero findings means nothing unless something was inspected.</b> The vacuity guard here is
/// that the scan contains EVERY shipped assembly, checked against the project list. After that,
/// <c>Inspected</c> counts only candidates that could have produced a finding, so a zero is accepted
/// only where zero is true, and each such case says why. <c>Skipped</c> must be empty wherever a rule
/// loads anything: a rule that could not load part of an assembly still counts the rest, so only that
/// list says the answer is partial. BNAQ1003 reads reference names and loads nothing, so it has
/// nothing to skip.
/// </para>
/// <para>
/// BNAQ1003's forbidden references come from <see cref="LayeringTests.Tiers"/> and
/// <see cref="LayeringTests.ForeignFamilies"/>, not from a copy: one table, two checks.
/// </para>
/// <para>
/// BNAQ1005's allowed names are the repository's two grant files, read at its root:
/// <c>AssemblyInfo.InternalsVisibleTo.cs</c>, which <c>repo-conventions grants</c> generates, and
/// <c>AssemblyInfo.InternalsVisibleTo.External.cs</c>. AppServices' tests run the same rule over its
/// own assemblies; until 2026-11-12 nothing ran it over these.
/// </para>
/// <para>
/// BNAQ1010 and BNAQ1011 sweep the Avalonia package alone, its compiled markup included (<c>plans/00010</c>, decision 14).
/// Each holds what the next control would get wrong, so it holds that control the day it is added. For these <c>Inspected</c>
/// counts the method bodies read, which a rule that had stopped matching would read all the same, so each sweep asserts through
/// the rule's reading that it still sees what the package does use, and runs over <see cref="ConfinedUseCanary"/> for what the
/// package never uses.
/// </para>
/// </remarks>
public sealed class AssemblyQualityTests
{
    private const string PaletteMarkup = "EditorColors.axaml";
    private const string RowMarkup = "PropertyEditorWrapper.axaml";

    private static readonly string[] ProjectNames = LoadProjectNames();
    private static readonly Assembly[] Shipped = [.. ProjectNames.Select(LoadFromOutput)];
    private static readonly Assembly AvaloniaPackage = Shipped.Single(assembly => assembly.GetName().Name == "ScopedEditors.AvaloniaUI");

    /// <summary>The one constructor of the palette's converter, which makes the brush it hands out, with no colour.</summary>
    private static readonly string ConvertersConstructor = typeof(EnvVarNameToBrushConverter).FullName + "::.ctor";

    /// <summary>The classes the two tables hold, which the walks build: the only ones that build a control in C#.</summary>
    private static readonly string[] TabledTypes =
    [
        .. CommonControls.All.Select(entry => entry.Type).Concat(CommonTemplates.All.Select(entry => entry.Type))
                             .Select(type => type.FullName!).Distinct().Order(StringComparer.Ordinal),
    ];

    /// <summary>What each sweep confines, and where it is allowed, by the class of <see cref="ConfinedUseCanary"/> that uses each.</summary>
    private static readonly Dictionary<string, ConfinedUse[]> Sweeps = new(StringComparer.Ordinal)
    {
        [nameof(ConfinedUseCanary.Colours)] = AllowedInThePalette(
            ConfinedUse.Constructing("Avalonia.Media.Color"),
            ConfinedUse.Constructing("Avalonia.Media.IBrush") with { IncludingSubtypes = true, AllowedInMethods = [ConvertersConstructor] },
            ConfinedUse.AnyMemberOf("Avalonia.Media.Colors"),
            ConfinedUse.AnyMemberOf("Avalonia.Media.Brushes") with { AllowedInMethods = [$"{typeof(EditorColors).FullName}::get_{nameof(EditorColors.NoFill)}"] },
            ConfinedUse.AnyMemberOf("Avalonia.Media.KnownColors"),
            ConfinedUse.Member("Avalonia.Media.Color", "Parse"),
            ConfinedUse.Member("Avalonia.Media.Color", "TryParse"),
            ConfinedUse.Member("Avalonia.Media.Color", "FromRgb"),
            ConfinedUse.Member("Avalonia.Media.Color", "FromArgb"),
            ConfinedUse.Member("Avalonia.Media.Color", "FromUInt32"),
            ConfinedUse.Member("Avalonia.Media.Brush", "Parse"),
            ConfinedUse.Member("Avalonia.Media.SolidColorBrush", "Parse"),
            ConfinedUse.Member("Avalonia.Media.HsvColor", "ToRgb"),
            ConfinedUse.Member("Avalonia.Media.HsvColor", "op_Explicit"),
            ConfinedUse.Member("Avalonia.Media.HslColor", "ToRgb"),
            ConfinedUse.Member("Avalonia.Media.HslColor", "op_Explicit"),

            // What holds a colour, and is made from a text or a number that names one.
            ConfinedUse.Constructing("Avalonia.Media.IPen") with { IncludingSubtypes = true },
            ConfinedUse.Constructing("Avalonia.Media.IEffect") with { IncludingSubtypes = true },
            ConfinedUse.Member("Avalonia.Media.Effect", "Parse"),
            ConfinedUse.Member("Avalonia.Media.BoxShadow", "Parse"),
            ConfinedUse.Member("Avalonia.Media.BoxShadows", "Parse"),
            ConfinedUse.Constructing("Avalonia.Media.BrushConverter"),
            ConfinedUse.Constructing("Avalonia.Media.EffectConverter"),
            ConfinedUse.Constructing("Avalonia.Markup.Xaml.Converters.ColorToBrushConverter"),
            ConfinedUse.Member("Avalonia.Markup.Xaml.Converters.ColorToBrushConverter", "Convert")),
        [nameof(ConfinedUseCanary.Lookups)] = AllowedInThePalette(
            ConfinedUse.Constructing("Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension"),

            // The row's markup takes its converter by one, whose key ThemeResourceIntegrityTests holds to its own file.
            ConfinedUse.Constructing("Avalonia.Markup.Xaml.MarkupExtensions.StaticResourceExtension") with { AllowedInMarkup = [RowMarkup] },
            ConfinedUse.Member("Avalonia.Controls.ResourceNodeExtensions", "FindResource"),
            ConfinedUse.Member("Avalonia.Controls.ResourceNodeExtensions", "TryFindResource") with { KeyParameter = 1 },
            ConfinedUse.Member("Avalonia.Controls.ResourceNodeExtensions", "TryGetResource"),
            ConfinedUse.Member("Avalonia.Controls.ResourceNodeExtensions", "GetResourceObservable"),
            ConfinedUse.Member("Avalonia.Controls.IResourceNode", "TryGetResource") with { IncludingSubtypes = true }),
        [nameof(ConfinedUseCanary.Windows)] = [ConfinedUse.Constructing("Avalonia.Controls.Window") with { IncludingSubtypes = true }],
        [nameof(ConfinedUseCanary.Themes)] =
        [
            ConfinedUse.Member("Avalonia.Application", "RequestedThemeVariant"),
            ConfinedUse.Member("Avalonia.Application", "RequestedThemeVariantProperty"),
            ConfinedUse.Member("Avalonia.Controls.ThemeVariantScope", "RequestedThemeVariant"),
            ConfinedUse.Member("Avalonia.Controls.ThemeVariantScope", "RequestedThemeVariantProperty"),
            ConfinedUse.Member("Avalonia.Controls.TopLevel", "RequestedThemeVariant") with { IncludingSubtypes = true },
            ConfinedUse.Member("Avalonia.Controls.TopLevel", "RequestedThemeVariantProperty") with { IncludingSubtypes = true },
        ],
        [nameof(ConfinedUseCanary.TheApplication)] = [ConfinedUse.Member("Avalonia.Application", "Current")],
        [nameof(ConfinedUseCanary.Flyouts)] =
            [ConfinedUse.Constructing("Avalonia.Controls.Primitives.FlyoutBase") with { IncludingSubtypes = true, ExceptTypesTheScanDeclares = true }],
        [nameof(ConfinedUseCanary.DataTemplates)] =
        [
            ConfinedUse.Constructing("Avalonia.Controls.Templates.IDataTemplate") with
            {
                IncludingSubtypes = true, ExceptTypesTheScanDeclares = true, AllowedInMarkup = [RowMarkup],
            },
        ],
        [nameof(ConfinedUseCanary.Controls)] =
        [
            ConfinedUse.Constructing("Avalonia.Controls.Control") with
            {
                IncludingSubtypes = true, ExceptTypesTheScanDeclares = true, AllowedInMarkup = [RowMarkup], AllowedInTypes = TabledTypes,
            },
        ],
    };

    /// <summary>
    /// What one rule of every sweep's confinements reports and reads in this assembly, whose IL is large enough that a reading
    /// for each sweep would take most of the suite's time.
    /// </summary>
    private static readonly Lazy<(AssemblyRuleResult Result, ConfinedUseReading Reading)> InTheseTests = new(() =>
    {
        ConfinedUseRule rule = new([.. Sweeps.Values.SelectMany(confined => confined)]);
        AssemblyScanContext scan = AssemblyScanContext.Of(typeof(ConfinedUseCanary).Assembly);
        return (rule.Analyze(scan), rule.Read(scan));
    });

    /// <summary>Each class of the canary: a sweep with none, or a class with no sweep, fails as the theory is read.</summary>
    public static TheoryData<string> Canaries =>
        new(typeof(ConfinedUseCanary).GetNestedTypes(BindingFlags.NonPublic).Where(type => type is { IsAbstract: true, IsSealed: true }).Select(type => type.Name));

    [Fact]
    public void Every_shipped_assembly_is_in_the_scan()
    {
        Assert.NotEmpty(ProjectNames);
        Assert.Equal(ProjectNames.Length, Shipped.Length);
    }

    [Fact]
    public void BNAQ1001_no_public_method_takes_a_defaulted_cancellation_token()
    {
        AssemblyRuleResult result = new CancellationTokenRule().Analyze(AssemblyScanContext.Of(Shipped));

        Assert.Empty(result.Findings);
        Assert.Empty(result.Skipped);
        // ⓘ Inspected is legitimately ZERO here: no public API in this family takes a
        // CancellationToken. The rule still runs, so the first defaulted token anyone adds
        // raises Inspected AND a finding, and this fails.
    }

    [Fact]
    public void BNAQ1002_no_leak_prone_type_appears_in_the_public_surface()
    {
        AssemblyRuleResult result = new SurfaceLeakRule().Analyze(AssemblyScanContext.Of(Shipped));

        Assert.Empty(result.Findings);
        Assert.Empty(result.Skipped);
        // ⓘ Inspected is legitimately ZERO here: no shipped assembly references a covered namespace,
        // System.Text.Json.Nodes or Newtonsoft.Json.Linq, so no signature here can name one of their
        // types. Before 2026.3.925 the count included every public member and an Inspected > 0 check
        // passed on a rule that could never fire. The rule still runs, so the first public member
        // that exposes one of those types raises Inspected AND a finding, and this fails.
    }

    [Fact]
    public void BNAQ1003_no_assembly_references_what_its_tier_forbids()
    {
        List<string> findings = [];

        foreach (LayeringTests.Tier tier in LayeringTests.Tiers)
        {
            Assembly assembly = Shipped.Single(a => a.GetName().Name == tier.Project);
            string[] forbidden = [.. tier.ForbiddenPackages.Concat(LayeringTests.ForeignFamilies)];

            AssemblyRuleResult result =
                new ForbiddenReferenceRule(forbidden).Analyze(AssemblyScanContext.Of(assembly));

            Assert.True(result.Inspected > 0, $"BNAQ1003 inspected no references of {tier.Project}.");
            findings.AddRange(result.Findings.Select(f => f.ToString()));
        }

        Assert.Empty(findings);
        // ⓘ No Skipped check here: this rule reads each assembly's reference names from metadata and
        // loads nothing, so it has nothing to skip. With Semi.Avalonia or CommunityToolkit.Mvvm hidden
        // from the test output it stayed green, while the rules that load references skipped or threw.
    }

    [Fact]
    public void BNAQ1004_no_namespace_segment_shadows_a_referenced_root()
    {
        AssemblyRuleResult result = new NamespaceShadowRule().Analyze(AssemblyScanContext.Of(Shipped));

        Assert.Empty(result.Findings);
        Assert.Empty(result.Skipped);
        Assert.True(result.Inspected > 0, "BNAQ1004 inspected no namespaces, so it proved nothing.");
    }

    [Fact]
    public void BNAQ1005_every_friend_grant_names_an_allowed_assembly()
    {
        string[] allowed =
        [
            .. GrantedNames("AssemblyInfo.InternalsVisibleTo.cs"),
            .. GrantedNames("AssemblyInfo.InternalsVisibleTo.External.cs"),
        ];

        AssemblyRuleResult result = new FriendGrantRule(allowed).Analyze(AssemblyScanContext.Of(Shipped));

        Assert.Empty(result.Findings);
        Assert.Empty(result.Skipped);
        Assert.True(result.Inspected > 0, "BNAQ1005 inspected no grant, but every shipped assembly "
            + "compiles the generated grants, so the scan missed them.");
    }

    // -----------------------------------------------------------------------
    // The sweeps over the Avalonia package
    // -----------------------------------------------------------------------

    /// <summary>
    /// No colour and no brush of any type is made, parsed or taken from Avalonia's named ones outside the palette's markup,
    /// <c>EditorColors.axaml</c>, but for <c>EditorColors.NoFill</c>, which paints nothing, and the brush the palette's
    /// converter hands out, made with no colour of its own. A pen, a shadow and an effect hold a colour, so none is made either.
    /// </summary>
    /// <remarks>
    /// The members are those by which Avalonia 12.1.3 gives a colour, or what holds one, from no other, read from its public API on
    /// 2026-12-22. One a converter gives through <c>TypeDescriptor</c> passes unseen.
    /// ⚠ The reading does not say which constructor made that brush, and a <c>SolidColorBrush</c> has three that take a colour,
    /// so the converter's IL is read at the use.
    /// </remarks>
    [Fact]
    public void BNAQ1010_no_colour_or_brush_is_made_outside_the_palette_s_markup_but_two_that_hold_no_colour()
    {
        ConfinedUseReading reading = Sweep(nameof(ConfinedUseCanary.Colours));

        Assert.Contains(reading.Uses, use => IsIn(use, PaletteMarkup) && use.Member == "Avalonia.Media.SolidColorBrush::.ctor");
        ConfinedUseMatch[] inCSharp = [.. reading.Uses.Where(use => !IsIn(use, PaletteMarkup)).OrderBy(use => use.Member, StringComparer.Ordinal)];
        Assert.Equal(
            [
                (UseKind.Read, "Avalonia.Media.Brushes::Transparent", typeof(EditorColors).FullName!),
                (UseKind.Construction, "Avalonia.Media.SolidColorBrush::.ctor", typeof(EnvVarNameToBrushConverter).FullName!),
            ],
            inCSharp.Select(use => (use.Kind, use.Member, DeclaringType(use.Method))));

        ConstructorInfo converters = Assert.Single(typeof(EnvVarNameToBrushConverter).GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance));
        Assert.Empty(ConstructorCalledIn(converters, inCSharp[1].ILOffset).GetParameters());
    }

    /// <summary>
    /// No resource is looked up outside the palette's markup, but by a key traced to a parameter marked
    /// <c>[ResourceKey]</c>, as the row's helper looks up the control themes Fluent gives two buttons, and but for the converter
    /// the row's markup takes from its own resources.
    /// </summary>
    /// <remarks>⚠ A dictionary read by its indexer or <c>TryGetValue</c> is no lookup this sees, as in AppServices' sweep.</remarks>
    [Fact]
    public void BNAQ1010_no_resource_is_looked_up_outside_the_palette_s_markup_but_by_the_row_s_helper()
    {
        ConfinedUseReading reading = Sweep(nameof(ConfinedUseCanary.Lookups));

        Assert.Contains(reading.Uses, use => IsIn(use, PaletteMarkup) && use.Member.StartsWith("Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension", StringComparison.Ordinal));
        Assert.Contains(reading.Uses, use => IsIn(use, RowMarkup));
        Assert.All(reading.Uses.Where(use => IsIn(use, RowMarkup)),
            use => Assert.StartsWith("Avalonia.Markup.Xaml.MarkupExtensions.StaticResourceExtension", use.Member, StringComparison.Ordinal));
        Assert.Equal(
            [("Avalonia.Controls.ResourceNodeExtensions::TryFindResource", $"{typeof(EditorRowPass).FullName}::ThemeOf")],
            reading.Uses.Where(use => !IsIn(use, PaletteMarkup) && !IsIn(use, RowMarkup)).Select(use => (use.Member, use.Method)));
    }

    /// <summary>
    /// The package opens no window, one of its own included, requests no theme, never reads the application and constructs no
    /// flyout but one of a class of its own, of which it has none: a window or a theme of its own would be out of step with the
    /// host's, and a flyout built where it is shown is walked by no test.
    /// </summary>
    /// <remarks>It uses none of them, so nothing here shows that the rules still match: the canary does.</remarks>
    [Theory]
    [InlineData(nameof(ConfinedUseCanary.Windows))]
    [InlineData(nameof(ConfinedUseCanary.Themes))]
    [InlineData(nameof(ConfinedUseCanary.TheApplication))]
    [InlineData(nameof(ConfinedUseCanary.Flyouts))]
    public void BNAQ1010_the_package_uses_nothing_of_what_is_confined_to_nowhere(string sweep)
    {
        Assert.Empty(Sweep(sweep).Uses);
    }

    /// <summary>
    /// Every data template the package constructs is of a class of its own, which <see cref="CommonTemplates"/> holds, but for
    /// the eleven the row's markup writes, which the walks over a row of each editor read.
    /// </summary>
    [Fact]
    public void BNAQ1010_every_data_template_is_of_a_class_of_the_package_s_or_one_of_the_row_s_eleven()
    {
        ConfinedUseReading reading = Sweep(nameof(ConfinedUseCanary.DataTemplates));

        Assert.Equal(11, reading.Uses.Count(use => IsIn(use, RowMarkup) && use.Kind == UseKind.Construction));
    }

    /// <summary>
    /// Every control the package constructs, but one of a class of its own, is built in a class of the two tables, or in the
    /// row's markup: anywhere else it would be walked by nothing, and its name, its tooltip and its id read by no test.
    /// </summary>
    [Fact]
    public void BNAQ1010_every_control_is_built_in_a_class_of_the_two_tables_or_in_the_row_s_markup()
    {
        ConfinedUseReading reading = Sweep(nameof(ConfinedUseCanary.Controls));

        Assert.Contains(reading.Uses, use => IsIn(use, RowMarkup) && use.Kind == UseKind.Construction);

        // A class that derives from a control chains to its constructor, which the reading lists and never reports.
        Assert.Empty(TabledTypes.Except(reading.Uses.Select(use => DeclaringType(use.Method))));
    }

    /// <summary>
    /// Each sweep's confinements, run over this assembly, report each method of their class of <see cref="ConfinedUseCanary"/>,
    /// at its line, and each matches one of them: a release of AssemblyQuality or of Avalonia after which one no longer matches
    /// would read the package clean, whatever it did.
    /// </summary>
    [Theory]
    [MemberData(nameof(Canaries))]
    public void BNAQ1010_each_sweep_reports_every_member_it_confines_where_its_canary_uses_it(string sweep)
    {
        Type canary = typeof(ConfinedUseCanary).GetNestedType(sweep, BindingFlags.NonPublic)!;
        (AssemblyRuleResult result, ConfinedUseReading reading) = InTheseTests.Value;
        ConfinedUseMatch[] uses = [.. reading.Uses.Where(use => DeclaringType(use.Method) == canary.FullName && Sweeps[sweep].Contains(use.Confinement))];

        Assert.Empty(result.Skipped);
        Assert.Equal(
            canary.GetMethods(BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly).Select(method => method.Name).Order(StringComparer.Ordinal),
            uses.Select(use => use.Method[(use.Method.LastIndexOf("::", StringComparison.Ordinal) + 2)..]).Order(StringComparer.Ordinal));
        Assert.All(uses, use =>
        {
            Assert.False(use.Allowed, $"{use.Member} is allowed in {use.Method}.");
            Assert.Contains(result.Findings, finding => finding.Source == use.Source && finding.Subject.Contains(use.Member, StringComparison.Ordinal));
        });

        // Avalonia's KnownColors is internal, so no test can name it.
        Assert.Equal(
            Sweeps[sweep].Where(confined => confined.TypeName != "Avalonia.Media.KnownColors").Select(confined => confined.ToString()).Order(StringComparer.Ordinal),
            uses.Select(use => use.Confinement.ToString()).Distinct().Order(StringComparer.Ordinal));
    }

    /// <summary>
    /// The one parameter marked <c>[ResourceKey]</c> takes a key of <c>FluentTextBoxKeys</c> wherever it is given one, and is
    /// given each: BNAQ1011 follows each key from the mark to where it arises.
    /// </summary>
    [Fact]
    public void BNAQ1011_every_key_the_row_s_helper_looks_up_is_one_of_FluentTextBoxKeys_and_each_is_given()
    {
        HelperKeyRule rule = new();
        AssemblyScanContext scan = AssemblyScanContext.Of(AvaloniaPackage);

        AssemblyRuleResult result = rule.Analyze(scan);
        HelperKeyReading reading = rule.Read(scan);

        Assert.True(result.Findings.Count == 0, $"BNAQ1011 reported {result.Findings.Count}:\n  " + string.Join("\n  ", result.Findings));
        Assert.True(result.Inspected > 0, "BNAQ1011 read no call to a marked parameter, as a misspelt attribute leaves.");
        Assert.Empty(result.Skipped);

        string[] keys = [.. typeof(FluentTextBoxKeys).GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                                                     .Where(field => field.IsLiteral && field.FieldType == typeof(string))
                                                     .Select(field => field.Name)
                                                     .Order(StringComparer.Ordinal)];
        MarkedParameter marked = Assert.Single(reading.Parameters);
        Assert.Equal($"{typeof(EditorRowPass).FullName}::ThemeOf", marked.Method);
        Assert.Equal(typeof(FluentTextBoxKeys).FullName, marked.KeyClass);
        Assert.Equal(keys, marked.Fields.Order(StringComparer.Ordinal));
        Assert.Equal(
            keys,
            reading.Calls.SelectMany(call => call.Values)
                         .Where(value => value.Kind == KeyValueKind.Field)
                         .Select(value => value.Text[(value.Text.LastIndexOf("::", StringComparison.Ordinal) + 2)..])
                         .Distinct()
                         .Order(StringComparer.Ordinal));
    }

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    /// <summary>What <paramref name="sweep"/>'s rule reads in the Avalonia package, once it has reported nothing and skipped nothing.</summary>
    private static ConfinedUseReading Sweep(string sweep)
    {
        ConfinedUseRule rule = new(Sweeps[sweep]);
        AssemblyScanContext scan = AssemblyScanContext.Of(AvaloniaPackage);
        AssemblyRuleResult result = rule.Analyze(scan);

        Assert.True(result.Findings.Count == 0, $"BNAQ1010 over {sweep} reported {result.Findings.Count}:\n  " + string.Join("\n  ", result.Findings));
        Assert.True(result.Inspected > 0, "BNAQ1010 read no method body of the Avalonia package.");
        Assert.Empty(result.Skipped);
        return rule.Read(scan);
    }

    /// <summary>Each of <paramref name="confined"/>, allowed in the palette's markup beside where it is allowed already.</summary>
    private static ConfinedUse[] AllowedInThePalette(params ConfinedUse[] confined) =>
        [.. confined.Select(use => use with { AllowedInMarkup = [PaletteMarkup, .. use.AllowedInMarkup] })];

    /// <summary>Whether <paramref name="use"/> is in the code compiled from the markup file called <paramref name="markup"/>.</summary>
    private static bool IsIn(ConfinedUseMatch use, string markup) => Path.GetFileName(use.Source?.File) == markup;

    /// <summary>The constructor that <paramref name="caller"/> calls at <paramref name="offset"/> of its IL.</summary>
    private static MethodBase ConstructorCalledIn(ConstructorInfo caller, int offset)
    {
        byte[] il = caller.GetMethodBody()!.GetILAsByteArray()!;
        Assert.Equal((byte)OpCodes.Newobj.Value, il[offset]);
        return caller.Module.ResolveMethod(BitConverter.ToInt32(il, offset + 1))!;
    }

    /// <summary>The type of a method AssemblyQuality names as <c>Type::Method</c>.</summary>
    private static string DeclaringType(string method) => method.Split("::")[0];

    /// <summary>The names a grant file at the repository root grants to, comment lines left out.</summary>
    private static IEnumerable<string> GrantedNames(string file) =>
        File.ReadLines(Path.Combine(RepoRoot(), file))
            .Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal))
            .SelectMany(line => Regex.Matches(line, "InternalsVisibleTo\\(\"([^\"]+)\"\\)").Select(m => m.Groups[1].Value));

    private static Assembly LoadFromOutput(string name)
    {
        string path = Path.Combine(AppContext.BaseDirectory, name + ".dll");
        Assert.True(File.Exists(path), $"{name}.dll is not in the test output, so it cannot be scanned.");
        return Assembly.LoadFrom(path);
    }

    private static string[] LoadProjectNames() =>
    [
        .. Directory.GetFiles(Path.Combine(RepoRoot(), "src"), "ScopedEditors*.csproj", SearchOption.AllDirectories)
            .Select(Path.GetFileNameWithoutExtension)
            .Select(n => n!)
            .Order(StringComparer.Ordinal),
    ];

    private static string RepoRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);

        while (directory is not null && !Directory.EnumerateFiles(directory.FullName, "*.slnx").Any())
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return directory.FullName;
    }
}
