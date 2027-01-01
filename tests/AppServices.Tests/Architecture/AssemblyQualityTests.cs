using System.Reflection;
using System.Text.RegularExpressions;
using Avalonia.Controls;
using Bennewitz.Ninja.AppServices.AvaloniaUI;
using Bennewitz.Ninja.AppServices.AvaloniaUI.Dialogs;
using Bennewitz.Ninja.AssemblyQuality;
using Bennewitz.Ninja.AssemblyQuality.Rules;

namespace AppServices.Tests.Architecture;

/// <summary>
/// The family's own assembly rules, <c>Bennewitz.Ninja.AssemblyQuality</c>, run over every assembly
/// this repository ships.
/// </summary>
/// <remarks>
/// <para>
/// ⛔ <b>Added after 2026.3.923 shipped two violations that nobody here knew to look for:</b>
/// BNAQ1001 (every new cancellation token had a default) and BNAQ1004 (both <c>.Avalonia</c> namespaces
/// shadowed Avalonia's root). The rules had been published the day before; nothing ran them. A rule
/// that exists but is not run is indistinguishable from no rule. Until AssemblyQuality 2026.3.925
/// the IDs were <c>AQ1001</c>–<c>AQ1004</c>; the numbers did not change.
/// </para>
/// <para>
/// ⚠ <b>Zero findings means nothing unless something was inspected, and nothing was skipped.</b>
/// The vacuity guard here is that the scan contains EVERY shipped assembly, checked against the
/// project list. After that, each rule reports an inspected count above zero, meaning it met
/// something that could have produced a finding, and an empty <c>Skipped</c>, meaning nothing it
/// needed failed to load, so its answer is complete. An inspected count of zero is accepted only
/// where zero is true, and each such case says why.
/// </para>
/// <para>
/// BNAQ1003's forbidden references come from <see cref="LayeringTests.Tiers"/> and
/// <see cref="LayeringTests.ForeignFamilies"/>, not from a copy: one table, two checks.
/// </para>
/// <para>
/// BNAQ1010 and BNAQ1011 sweep the Avalonia package alone, <c>plans/00007</c>'s decisions 3 and 8: no
/// window but its own classes, no colour or brush outside <c>DialogColors</c>, no resource looked up outside
/// its helper, and every key that helper is given one of its constants; and <c>plans/00006</c>'s decision 9:
/// no theme requested outside <c>AvaloniaThemeService</c>, and no flyout and no data template but of a class of the
/// package's, which the tests' tables then hold. Each sweep also asserts its positive controls
/// through the rule's reading, since <c>Inspected</c> counts the method bodies read, which a matcher that had
/// stopped matching would still read.
/// </para>
/// </remarks>
public sealed class AssemblyQualityTests
{
    private static readonly string[] ProjectNames = LoadProjectNames();
    private static readonly Assembly[] Shipped = [.. ProjectNames.Select(LoadFromOutput)];
    private static readonly Assembly AvaloniaPackage = Shipped.Single(a => a.GetName().Name == "AppServices.AvaloniaUI");

    /// <summary>The Avalonia package's colour dictionary, the one type allowed the colour members decision 8 names.</summary>
    private static readonly string Palette = typeof(DialogColors).FullName!;

    /// <summary>The theme service, the one type allowed to request a theme (<c>plans/00006</c>, decision 9).</summary>
    private static readonly string ThemeService = typeof(AvaloniaThemeService).FullName!;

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
        Assert.True(result.Inspected > 0, "BNAQ1001 inspected no cancellation tokens, but this "
            + "repository's launch and share contracts take them, so the scan missed them.");
        AssertNothingSkipped("BNAQ1001", result);
    }

    /// <summary>
    /// No Win32 or interop type appears in a public signature, and neither does a type from the
    /// rule's own leak-prone set.
    /// </summary>
    /// <remarks>
    /// ⚠ <b>The rule's default set alone inspects nothing here.</b> It names JSON DOM namespaces, and
    /// no shipped assembly references a JSON library, so on its own the rule reports that it had
    /// nothing to check (measured on 2026.3.925). The namespaces added here are ones every shipped
    /// assembly really reaches: <c>AppServices</c> references <c>Microsoft.Win32.Registry</c>, and
    /// <c>System.Runtime</c> brings the rest to every one of them. A registry key, safe handle or
    /// marshalling type in a public signature makes a contract Windows-shaped and binds every
    /// consumer to platform plumbing it never chose; a <c>Process</c> or <c>ProcessStartInfo</c>
    /// there turns a test seam into API every consumer can call.
    /// </remarks>
    [Fact]
    public void BNAQ1002_no_platform_or_leak_prone_type_appears_in_the_public_surface()
    {
        SurfaceLeakRule rule = new(["Microsoft.Win32", "System.Runtime.InteropServices", "System.Diagnostics"]);
        AssemblyRuleResult result = rule.Analyze(AssemblyScanContext.Of(Shipped));

        Assert.Empty(result.Findings);
        Assert.True(result.Inspected > 0, "BNAQ1002 inspected no public members, but every shipped "
            + "assembly reaches Microsoft.Win32 and System.Runtime.InteropServices, so the scan missed them.");
        AssertNothingSkipped("BNAQ1002", result);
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
            AssertNothingSkipped($"BNAQ1003 on {tier.Project}", result);
            findings.AddRange(result.Findings.Select(f => f.ToString()));
        }

        Assert.Empty(findings);
    }

    [Fact]
    public void BNAQ1004_no_namespace_segment_shadows_a_referenced_root()
    {
        // Internal types too: the shadow is a compile error inside the declaring assembly, so it
        // bites internal code exactly as hard as public code.
        AssemblyRuleResult result =
            NamespaceShadowRule.IncludingInternalTypes().Analyze(AssemblyScanContext.Of(Shipped));

        Assert.Empty(result.Findings);
        Assert.True(result.Inspected > 0, "BNAQ1004 inspected no namespaces, so it proved nothing.");
        AssertNothingSkipped("BNAQ1004", result);
    }

    /// <summary>
    /// Every grant compiled into a shipped assembly names an assembly the repository's two grant files
    /// allow: the generated list of every assembly it builds, and the hand-written External file's
    /// names for the maintainer's other repositories.
    /// </summary>
    /// <remarks>
    /// Read from the compiled assemblies, so a grant from anywhere else, a stray attribute, a project
    /// item or a generator, fails here even where <c>repo-conventions check</c> cannot see it. A name
    /// in the External file is allowed by design; <c>check</c> covers that file.
    /// </remarks>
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
        Assert.True(result.Inspected > 0, "BNAQ1005 inspected no grant, but every shipped assembly "
            + "compiles the generated grants, so the scan missed them.");
        AssertNothingSkipped("BNAQ1005", result);
    }

    /// <summary>
    /// No method in the Avalonia package constructs a window but one of the window classes it declares, read
    /// from its IL (<c>plans/00007</c>, decision 3): every window it builds is a class a test constructs
    /// without an owner or a lifetime, and showing it is a step of its own.
    /// </summary>
    /// <remarks>
    /// The positive control is each window class's constructor chaining to <c>Window</c>'s, which BNAQ1010
    /// lists as a <c>Chain</c> and never reports: the reading must list one for every window class the
    /// package declares, so a matcher that had stopped matching fails here rather than reading clean. An
    /// abstract class counts, since its constructor chains to <c>Window</c>'s as its subclass's chains to
    /// its own. That each class is in the tests' table of windows is
    /// <c>DialogAccessibilityTests.Every_window_class_the_package_declares_is_in_the_table</c>'s to hold.
    /// </remarks>
    [Fact]
    public void BNAQ1010_no_method_constructs_a_window_but_one_of_the_package_s_own_classes()
    {
        ConfinedUseRule rule = new(
        [
            ConfinedUse.Constructing("Avalonia.Controls.Window") with
            {
                IncludingSubtypes = true,
                ExceptTypesTheScanDeclares = true,
            },
        ]);
        AssemblyScanContext scan = AssemblyScanContext.Of(AvaloniaPackage);

        AssemblyRuleResult result = rule.Analyze(scan);
        ConfinedUseReading reading = rule.Read(scan);

        AssertNoFindings("BNAQ1010 over windows", result);
        Assert.True(result.Inspected > 0, "BNAQ1010 read no method body of the Avalonia package.");
        AssertNothingSkipped("BNAQ1010 over windows", result);

        string[] declared = [.. AvaloniaPackage.GetTypes()
            .Where(type => typeof(Window).IsAssignableFrom(type))
            .Select(type => type.FullName!)
            .Order(StringComparer.Ordinal)];
        string[] chained = [.. reading.Uses
            .Where(use => use.Kind == UseKind.Chain)
            .Select(use => DeclaringType(use.Method))
            .Distinct()
            .Order(StringComparer.Ordinal)];
        Assert.NotEmpty(declared);
        Assert.True(declared.SequenceEqual(chained),
            "BNAQ1010 must list a chain to Window's constructor from every window class the package declares.\n\n"
            + "Declared:\n  " + string.Join("\n  ", declared) + "\n\nRead:\n  " + Describe(reading));
    }

    /// <summary>
    /// Nothing in the Avalonia package outside <c>DialogColors</c> makes a colour or a brush, read from its
    /// IL: no <c>Color</c> constructed, and no brush of any type, anything that implements <c>IBrush</c>; no
    /// <c>Color.Parse</c>, <c>TryParse</c>, <c>FromRgb</c>, <c>FromArgb</c> or <c>FromUInt32</c>, no
    /// <c>Parse</c> of a brush, and no <c>ToRgb</c> or cast of <c>HsvColor</c> or <c>HslColor</c> called; no member of
    /// <c>Colors</c>, <c>Brushes</c> or <c>KnownColors</c> read; and no pen, shadow or effect made, each of which
    /// holds a colour, nor a converter that makes one, however the source spells the use
    /// (<c>plans/00007</c>, decision 8).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Constructing a <c>Color</c> includes <c>default</c>, an <c>initobj</c>. <c>KnownColors</c> is internal
    /// to Avalonia, which reflection syntax reaches, and a name that resolved to nothing would be in
    /// <c>Skipped</c>. The positive controls are the three uses <c>DialogColors</c> makes: <c>Color.Parse</c>
    /// and the brush's constructor for each key, and <c>Brushes.Transparent</c> for the fill that paints
    /// nothing.
    /// </para>
    /// <para>
    /// Decision 8 lists <c>SolidColorBrush</c> and <c>ImmutableSolidColorBrush</c> and no conversion. Every
    /// brush type and the two <c>ToRgb</c> conversions are held by the maintainer's choice of 2026-12-01,
    /// after the step's judge planted a <c>LinearGradientBrush</c> and an <c>HsvColor.ToRgb</c> that the list
    /// let through. The pens, the shadows, the effects, the converters, the casts and <c>SolidColorBrush.Parse</c>
    /// came on 2026-12-22, from Avalonia 12.1.3's public API, after a review of ScopedEditors' sweep planted some of
    /// them. <see cref="ColourCanary"/> uses each member, since the package uses three of them.
    /// </para>
    /// </remarks>
    [Fact]
    public void BNAQ1010_no_colour_or_brush_is_made_outside_DialogColors()
    {
        ConfinedUseRule rule = new(Colours);
        AssemblyScanContext scan = AssemblyScanContext.Of(AvaloniaPackage);

        AssemblyRuleResult result = rule.Analyze(scan);
        ConfinedUseReading reading = rule.Read(scan);

        AssertNoFindings("BNAQ1010 over colours", result);
        Assert.True(result.Inspected > 0, "BNAQ1010 read no method body of the Avalonia package.");
        AssertNothingSkipped("BNAQ1010 over colours", result);
        AssertReads(reading,
            (UseKind.Call, "Avalonia.Media.Color::Parse", Palette),
            (UseKind.Construction, "Avalonia.Media.Immutable.ImmutableSolidColorBrush::.ctor", Palette),
            (UseKind.Read, "Avalonia.Media.Brushes::Transparent", Palette));
    }

    /// <summary>
    /// The colour sweep's rule, run over this assembly, reports each method of <see cref="ColourCanary"/> at its line, and
    /// each member it confines is used by one of them: a member that had stopped matching would read the package clean.
    /// </summary>
    [Fact]
    public void BNAQ1010_the_colour_sweep_s_rule_reports_each_member_it_confines_where_ColourCanary_uses_it()
    {
        // Avalonia's KnownColors is internal, so no test can name it.
        AssertReportsEachUseIn(typeof(ColourCanary), Colours, confined => confined.TypeName != "Avalonia.Media.KnownColors");
    }

    /// <summary>
    /// The Avalonia package makes no flyout and no data template but of a class it declares, read from its IL: each such
    /// class is in the tests' tables, whose rows are walked, and one built where it is used, as a <c>Flyout</c> or a
    /// static <c>FuncDataTemplate</c>, would be walked by nothing (<c>plans/00006</c>, decision 9).
    /// </summary>
    /// <remarks>
    /// The package makes neither, so nothing here shows that the rule still matches: the next test does. A template
    /// Avalonia itself holds, as <c>FuncDataTemplate.Default</c>, is read and not made, and passes.
    /// </remarks>
    [Fact]
    public void BNAQ1010_no_flyout_and_no_data_template_is_made_but_of_a_class_of_the_package_s()
    {
        AssemblyRuleResult result = new ConfinedUseRule(FlyoutsAndTemplates).Analyze(AssemblyScanContext.Of(AvaloniaPackage));

        AssertNoFindings("BNAQ1010 over flyouts and data templates", result);
        Assert.True(result.Inspected > 0, "BNAQ1010 read no method body of the Avalonia package.");
        AssertNothingSkipped("BNAQ1010 over flyouts and data templates", result);
    }

    /// <summary>
    /// The rule of the sweep above, run over this assembly, reports each method of <see cref="FlyoutAndTemplateCanary"/> at
    /// its line, and both of its confinements are used there.
    /// </summary>
    [Fact]
    public void BNAQ1010_the_flyout_and_template_sweep_s_rule_reports_each_one_FlyoutAndTemplateCanary_makes()
    {
        AssertReportsEachUseIn(typeof(FlyoutAndTemplateCanary), FlyoutsAndTemplates);
    }

    /// <summary>
    /// No resource lookup that <c>plans/00007</c>'s decision 8 names is made in the Avalonia package but in
    /// <c>DialogColors.Brush</c>, read from its IL: no <c>DynamicResourceExtension</c> constructed anywhere
    /// else, and no <c>FindResource</c>, <c>TryFindResource</c>, <c>TryGetResource</c> or
    /// <c>GetResourceObservable</c> called.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <c>TryGetResource</c> is named twice: <c>IResourceNode</c>'s, through every type that implements it, a
    /// control, a style and the application among them, and <c>ResourceNodeExtensions</c>' extension of the
    /// same name. The positive control is the dynamic resource the helper itself constructs.
    /// </para>
    /// <para>
    /// ⚠ A dictionary read by its indexer or <c>TryGetValue</c> is no lookup decision 8 names, and passes
    /// unseen (measured 2026-11-30).
    /// </para>
    /// </remarks>
    [Fact]
    public void BNAQ1010_the_lookups_decision_8_names_are_called_only_in_DialogColors_Brush()
    {
        string[] helper = [$"{Palette}::{nameof(DialogColors.Brush)}"];
        ConfinedUseRule rule = new(
        [
            ConfinedUse.Constructing("Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension") with { AllowedInMethods = helper },
            ConfinedUse.Member("Avalonia.Controls.ResourceNodeExtensions", "FindResource") with { AllowedInMethods = helper },
            ConfinedUse.Member("Avalonia.Controls.ResourceNodeExtensions", "TryFindResource") with { AllowedInMethods = helper },
            ConfinedUse.Member("Avalonia.Controls.ResourceNodeExtensions", "TryGetResource") with { AllowedInMethods = helper },
            ConfinedUse.Member("Avalonia.Controls.ResourceNodeExtensions", "GetResourceObservable") with { AllowedInMethods = helper },
            ConfinedUse.Member("Avalonia.Controls.IResourceNode", "TryGetResource") with
            {
                IncludingSubtypes = true,
                AllowedInMethods = helper,
            },
        ]);
        AssemblyScanContext scan = AssemblyScanContext.Of(AvaloniaPackage);

        AssemblyRuleResult result = rule.Analyze(scan);
        ConfinedUseReading reading = rule.Read(scan);

        AssertNoFindings("BNAQ1010 over lookups", result);
        Assert.True(result.Inspected > 0, "BNAQ1010 read no method body of the Avalonia package.");
        AssertNothingSkipped("BNAQ1010 over lookups", result);
        AssertReads(reading,
            (UseKind.Construction, "Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension::.ctor", Palette));
    }

    /// <summary>
    /// Nothing in the Avalonia package but <c>AvaloniaThemeService</c> requests a theme, read from its IL
    /// (<c>plans/00006</c>, decision 9): no use of <c>RequestedThemeVariant</c> or of
    /// <c>RequestedThemeVariantProperty</c>, on <c>Application</c>, on <c>ThemeVariantScope</c>, or on
    /// <c>TopLevel</c> and every type that derives from it, a window among them, in any other type.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A window the package opens takes the application's theme in effect, and a popup the theme of the control it
    /// opens from (<c>plans/00006</c>, decision 7), so no control the package adds requests the theme of what it
    /// opens. A property is confined by its own name, which a read or a write of it matches; an accessor's name
    /// would land in <c>Skipped</c>. The field a <c>SetValue</c> is given is read, which its own name matches, and
    /// each of the three types declares a field of its own.
    /// </para>
    /// <para>
    /// The positive control is the service's own request, its set of the application's
    /// <c>RequestedThemeVariant</c>, which the reading lists as an allowed call. The package uses none of the
    /// other five members, so each has its positive control in
    /// <see cref="BNAQ1010_the_theme_sweep_s_rule_reports_each_member_it_confines_where_ThemeRequestCanary_uses_it"/>,
    /// which runs this rule over a use of each in the tests.
    /// </para>
    /// </remarks>
    [Fact]
    public void BNAQ1010_no_theme_is_requested_outside_AvaloniaThemeService()
    {
        ConfinedUseRule rule = ThemeRequestRule();
        AssemblyScanContext scan = AssemblyScanContext.Of(AvaloniaPackage);

        AssemblyRuleResult result = rule.Analyze(scan);
        ConfinedUseReading reading = rule.Read(scan);

        AssertNoFindings("BNAQ1010 over themes", result);
        Assert.True(result.Inspected > 0, "BNAQ1010 read no method body of the Avalonia package.");
        AssertNothingSkipped("BNAQ1010 over themes", result);
        AssertReads(reading, (UseKind.Call, "Avalonia.Application::RequestedThemeVariant", ThemeService));
    }

    /// <summary>
    /// The theme sweep's rule, run over this assembly, reports each of the six members it confines where
    /// <see cref="ThemeRequestCanary"/> uses it: one use of each, none of them allowed, and a finding for each.
    /// </summary>
    /// <remarks>
    /// The sweep's own positive control is the one member of the six the package uses, the application's property,
    /// which the service sets. Without a use of the other five, a rule that had stopped matching one of them, the
    /// field a <c>SetValue</c> is given among them, would read the package clean whether it requested a theme that
    /// way or not. This assembly requests themes in tests of its own too, which the rule reports as well, so only the
    /// canary's uses are counted.
    /// </remarks>
    [Fact]
    public void BNAQ1010_the_theme_sweep_s_rule_reports_each_member_it_confines_where_ThemeRequestCanary_uses_it()
    {
        ConfinedUseRule rule = ThemeRequestRule();
        AssemblyScanContext scan = AssemblyScanContext.Of(typeof(ThemeRequestCanary).Assembly);
        string canary = typeof(ThemeRequestCanary).FullName!;

        AssemblyRuleResult result = rule.Analyze(scan);
        ConfinedUseReading reading = rule.Read(scan);

        AssertNothingSkipped("BNAQ1010 over the canary", result);

        (UseKind Kind, string Member)[] expected =
        [
            (UseKind.Call, "Avalonia.Application::RequestedThemeVariant"),
            (UseKind.Read, "Avalonia.Application::RequestedThemeVariantProperty"),
            (UseKind.Call, "Avalonia.Controls.ThemeVariantScope::RequestedThemeVariant"),
            (UseKind.Read, "Avalonia.Controls.ThemeVariantScope::RequestedThemeVariantProperty"),
            (UseKind.Call, "Avalonia.Controls.TopLevel::RequestedThemeVariant"),
            (UseKind.Read, "Avalonia.Controls.TopLevel::RequestedThemeVariantProperty"),
        ];
        ConfinedUseMatch[] uses = [.. reading.Uses.Where(use => DeclaringType(use.Method) == canary)];
        Assert.True(
            uses.Length == expected.Length
                && expected.All(member => uses.Count(use => !use.Allowed && (use.Kind, use.Member) == member) == 1),
            "BNAQ1010 must read one use of each member the theme sweep confines in the canary, none of them allowed.\n\n"
            + "Expected:\n  " + string.Join("\n  ", expected) + "\n\nRead in the canary:\n  " + Describe(uses));

        string[] unreported = [.. uses
            .Where(use => use.Source is null || !result.Findings.Any(finding =>
                finding.Source == use.Source && finding.Subject.Contains(use.Member + " ", StringComparison.Ordinal)))
            .Select(use => $"{use.Kind} {use.Member} in {use.Method} at {use.Source}")];
        Assert.True(unreported.Length == 0,
            "BNAQ1010 must report each of the canary's uses at its line, and reports none for:\n  "
            + string.Join("\n  ", unreported));
    }

    /// <summary>
    /// Every key <c>DialogColors.Brush</c> is given is one of <c>DialogColors</c>' constants, and every
    /// constant is given to it somewhere (<c>plans/00007</c>, decision 8): BNAQ1011, from the mark on the
    /// helper's parameter, follows each key through locals and private methods to where it arises.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The positive controls: the reading lists the one marked parameter, naming every <c>const string</c>
    /// field <c>DialogColors</c> declares, and its calls give it each of them. ⚠ A literal equal to a key's
    /// value reads as that key, since a constant is compiled into each use, so a key spelt as a literal cannot
    /// be told apart here.
    /// </para>
    /// <para>
    /// That each key is declared for Light, Dark and Default is
    /// <c>DialogColorTests.The_dictionary_declares_every_key_for_Light_Dark_and_Default_and_nothing_else</c>'s
    /// to hold, from the dictionary itself: one table builds all three at run time, which the IL does not show
    /// key by key.
    /// </para>
    /// </remarks>
    [Fact]
    public void BNAQ1011_every_key_DialogColors_Brush_is_given_is_one_of_its_constants_and_every_constant_is_given()
    {
        HelperKeyRule rule = new();
        AssemblyScanContext scan = AssemblyScanContext.Of(AvaloniaPackage);

        AssemblyRuleResult result = rule.Analyze(scan);
        HelperKeyReading reading = rule.Read(scan);

        AssertNoFindings("BNAQ1011", result);
        Assert.True(result.Inspected > 0, "BNAQ1011 read no call to a marked parameter, as a misspelt attribute leaves.");
        AssertNothingSkipped("BNAQ1011", result);

        string[] constants = [.. typeof(DialogColors)
            .GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .Select(field => field.Name)
            .Order(StringComparer.Ordinal)];
        MarkedParameter marked = Assert.Single(reading.Parameters);
        Assert.Equal($"{Palette}::{nameof(DialogColors.Brush)}", marked.Method);
        Assert.Equal(Palette, marked.KeyClass);
        Assert.Equal(constants, marked.Fields.Order(StringComparer.Ordinal));

        string[] given = [.. reading.Calls
            .SelectMany(call => call.Values)
            .Where(value => value.Kind == KeyValueKind.Field)
            .Select(value => value.Text[(value.Text.LastIndexOf("::", StringComparison.Ordinal) + 2)..])
            .Distinct()
            .Order(StringComparer.Ordinal)];
        Assert.Equal(constants, given);
    }

    /// <summary>
    /// The theme sweep's rule (<c>plans/00006</c>, decision 9): <c>RequestedThemeVariant</c> and
    /// <c>RequestedThemeVariantProperty</c>, on <c>Application</c>, on <c>ThemeVariantScope</c>, and on
    /// <c>TopLevel</c> and every type that derives from it, each allowed in <c>AvaloniaThemeService</c> alone. One
    /// definition, which the sweep runs over the package and the canary's test over the tests.
    /// </summary>
    /// <summary>What the colour sweep confines, all of it to <c>DialogColors</c>.</summary>
    private static ConfinedUse[] Colours { get; } =
    [
        .. ((ConfinedUse[])
        [
            ConfinedUse.Constructing("Avalonia.Media.Color"),
            ConfinedUse.Constructing("Avalonia.Media.IBrush") with { IncludingSubtypes = true },
            ConfinedUse.AnyMemberOf("Avalonia.Media.Colors"),
            ConfinedUse.AnyMemberOf("Avalonia.Media.Brushes"),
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
            ConfinedUse.Member("Avalonia.Markup.Xaml.Converters.ColorToBrushConverter", "Convert"),
        ]).Select(confined => confined with { AllowedInTypes = [Palette] }),
    ];

    private static ConfinedUseRule ThemeRequestRule()
    {
        string[] service = [ThemeService];
        return new(
        [
            ConfinedUse.Member("Avalonia.Application", "RequestedThemeVariant") with { AllowedInTypes = service },
            ConfinedUse.Member("Avalonia.Application", "RequestedThemeVariantProperty") with { AllowedInTypes = service },
            ConfinedUse.Member("Avalonia.Controls.ThemeVariantScope", "RequestedThemeVariant") with { AllowedInTypes = service },
            ConfinedUse.Member("Avalonia.Controls.ThemeVariantScope", "RequestedThemeVariantProperty") with
            {
                AllowedInTypes = service,
            },
            ConfinedUse.Member("Avalonia.Controls.TopLevel", "RequestedThemeVariant") with
            {
                IncludingSubtypes = true,
                AllowedInTypes = service,
            },
            ConfinedUse.Member("Avalonia.Controls.TopLevel", "RequestedThemeVariantProperty") with
            {
                IncludingSubtypes = true,
                AllowedInTypes = service,
            },
        ]);
    }

    /// <summary>What the sweep over flyouts and data templates confines: each made of a class the package does not declare.</summary>
    private static ConfinedUse[] FlyoutsAndTemplates { get; } =
    [
        ConfinedUse.Constructing("Avalonia.Controls.Primitives.FlyoutBase") with { IncludingSubtypes = true, ExceptTypesTheScanDeclares = true },
        ConfinedUse.Constructing("Avalonia.Controls.Templates.IDataTemplate") with { IncludingSubtypes = true, ExceptTypesTheScanDeclares = true },
    ];

    /// <summary>
    /// Fails unless a rule of <paramref name="confined"/>, run over this assembly, reports each method of
    /// <paramref name="canary"/> at its line, and each of the confinements <paramref name="named"/> lets through, every one
    /// where it is not given, is used by one of them.
    /// </summary>
    private static void AssertReportsEachUseIn(Type canary, ConfinedUse[] confined, Func<ConfinedUse, bool>? named = null)
    {
        ConfinedUseRule rule = new(confined);
        AssemblyScanContext scan = AssemblyScanContext.Of(canary.Assembly);

        AssemblyRuleResult result = rule.Analyze(scan);
        ConfinedUseMatch[] uses = [.. rule.Read(scan).Uses.Where(use => DeclaringType(use.Method) == canary.FullName)];

        AssertNothingSkipped("BNAQ1010 over the canary", result);
        Assert.Equal(
            canary.GetMethods(BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly).Select(method => method.Name).Order(StringComparer.Ordinal),
            uses.Select(use => use.Method[(use.Method.LastIndexOf("::", StringComparison.Ordinal) + 2)..]).Order(StringComparer.Ordinal));
        Assert.All(uses, use =>
        {
            Assert.False(use.Allowed, $"{use.Member} is allowed in {use.Method}.");
            Assert.Contains(result.Findings, finding => finding.Source == use.Source && finding.Subject.Contains(use.Member, StringComparison.Ordinal));
        });
        Assert.Equal(
            confined.Where(named ?? (_ => true)).Select(one => one.ToString()).Order(StringComparer.Ordinal),
            uses.Select(use => use.Confinement.ToString()).Distinct().Order(StringComparer.Ordinal));
    }

    /// <summary>
    /// Fails when a rule could not load part of what it was given, naming each part in full: a clean
    /// result says nothing about what the rule never saw.
    /// </summary>
    private static void AssertNothingSkipped(string rule, AssemblyRuleResult result) =>
        Assert.True(
            result.Skipped.Count == 0,
            $"{rule} could not examine everything it was given, so its clean result is partial:\n  "
            + string.Join("\n  ", result.Skipped));

    /// <summary>Fails with each finding written out whole, its source line included.</summary>
    private static void AssertNoFindings(string rule, AssemblyRuleResult result) =>
        Assert.True(
            result.Findings.Count == 0,
            $"{rule} reported {result.Findings.Count}:\n  " + string.Join("\n  ", result.Findings));

    /// <summary>
    /// Fails unless <paramref name="reading"/> lists, as allowed, each use a sweep is known to meet: a kind of
    /// use of a member, inside a type. No findings and an inspected count cannot tell a clean package from a
    /// matcher that no longer matches.
    /// </summary>
    private static void AssertReads(ConfinedUseReading reading, params (UseKind Kind, string Member, string InType)[] expected)
    {
        (UseKind Kind, string Member, string InType)[] allowed = [.. reading.Uses
            .Where(use => use.Allowed)
            .Select(use => (use.Kind, use.Member, DeclaringType(use.Method)))];

        foreach ((UseKind Kind, string Member, string InType) use in expected)
        {
            Assert.True(allowed.Contains(use),
                $"BNAQ1010's reading lists no allowed {use.Kind} of {use.Member} in {use.InType}. It reads:\n  "
                + Describe(reading));
        }
    }

    /// <summary>Every use <paramref name="reading"/> lists, one to a line, with where it is.</summary>
    private static string Describe(ConfinedUseReading reading) => Describe(reading.Uses);

    /// <summary>Each of <paramref name="uses"/>, one to a line, with where it is.</summary>
    private static string Describe(IEnumerable<ConfinedUseMatch> uses) =>
        string.Join("\n  ", uses.Select(use =>
            $"{(use.Allowed ? "allowed" : "NOT allowed")} {use.Kind} {use.Member} in {use.Method} at {use.Source}"));

    /// <summary>The type of a method AssemblyQuality names as <c>Type::Method</c>.</summary>
    private static string DeclaringType(string method) =>
        method[..method.IndexOf("::", StringComparison.Ordinal)];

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
        .. Directory.GetFiles(Path.Combine(RepoRoot(), "src"), "AppServices*.csproj", SearchOption.AllDirectories)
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
