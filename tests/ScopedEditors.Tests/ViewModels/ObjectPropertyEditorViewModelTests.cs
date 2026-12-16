using System.Collections.ObjectModel;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.ViewModels;

public class ObjectPropertyEditorViewModelTests
{
    private static FakeEditorSchema ParentSchema(string path = "settings.nested")
    {
        return new FakeEditorSchema(path, EditorValueType.Object);
    }

    private static BooleanPropertyEditorViewModel MakeBoolChild(string path = "settings.nested.flag")
    {
        return new BooleanPropertyEditorViewModel(new FakeEditorSchema(path, EditorValueType.Boolean),
            FakeEditorScope.User);
    }

    private static StringPropertyEditorViewModel MakeStringChild(string path = "settings.nested.label")
    {
        return new StringPropertyEditorViewModel(new FakeEditorSchema(path), FakeEditorScope.User);
    }

    // ── Construction ──────────────────────────────────────────────────────────

    [Fact]
    public void Children_AreExposed_FromConstructor()
    {
        BooleanPropertyEditorViewModel boolChild = MakeBoolChild();
        ObjectPropertyEditorViewModel vm = new(ParentSchema(), FakeEditorScope.User,
            [boolChild]);

        Assert.Single(vm.Children);
        Assert.Same(boolChild, vm.Children[0]);
    }

    [Fact]
    public void IsExpanded_DefaultsToTrue()
    {
        ObjectPropertyEditorViewModel vm = new(ParentSchema(), FakeEditorScope.User, []);
        Assert.True(vm.IsExpanded);
    }

    // ── SettingsCountText ─────────────────────────────────────────────────────

    [Fact]
    public void SettingsCountText_CountsEveryChild_WhateverMarksItCarries()
    {
        PropertyEditorViewModel[] children =
        [
            MakeStringChild(),
            Marked(new FakeEditorSchema("settings.nested.new") { IsNew = true }),
            Marked(new FakeEditorSchema("settings.nested.locked") { IsReadOnly = true }),
            Marked(new FakeEditorSchema("settings.nested.undocumented") { IsUndocumented = true }),
            Marked(new FakeEditorSchema("settings.nested.deprecated") { IsDeprecated = true }),
        ];

        Assert.Equal("5 settings", new ObjectPropertyEditorViewModel(ParentSchema(), FakeEditorScope.User, children).SettingsCountText);

        static StringPropertyEditorViewModel Marked(FakeEditorSchema schema) => new(schema, FakeEditorScope.User);
    }

    [Fact]
    public void SettingsCountText_IsRaised_AsAListThatTellsOfItsChangesChanges()
    {
        ObservableCollection<PropertyEditorViewModel> children = [MakeStringChild()];
        ObjectPropertyEditorViewModel vm = new(ParentSchema(), FakeEditorScope.User, children);
        List<string> raised = [];
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(vm.SettingsCountText))
            {
                raised.Add(vm.SettingsCountText);
            }
        };

        children.Add(MakeBoolChild());
        children.Add(MakeBoolChild("settings.nested.other"));
        children.RemoveAt(0);

        Assert.Equal(["2 settings", "3 settings", "2 settings"], raised);
    }

    // ── ToValue ───────────────────────────────────────────────────────────────

    [Fact]
    public void ToValue_ReturnsNull_WhenAllChildrenReturnNull()
    {
        BooleanPropertyEditorViewModel boolChild = MakeBoolChild(); // Value not set → ToValue() = null
        ObjectPropertyEditorViewModel vm = new(ParentSchema(), FakeEditorScope.User,
            [boolChild]);

        Assert.Null(vm.ToValue());
    }

    [Fact]
    public void ToValue_ReturnsDict_WithSetChildren()
    {
        BooleanPropertyEditorViewModel boolChild = MakeBoolChild();
        StringPropertyEditorViewModel stringChild = MakeStringChild();

        boolChild.Value = true;
        stringChild.Value = "hello";

        ObjectPropertyEditorViewModel vm = new(ParentSchema(), FakeEditorScope.User,
            [boolChild, stringChild]);

        IReadOnlyDictionary<string, object?>? result = vm.ToValue() as IReadOnlyDictionary<string, object?>;
        Assert.NotNull(result);
        Assert.Equal(2, result.Count);
        Assert.True((bool?)result["flag"]);
        Assert.Equal("hello", result["label"]);
    }

    [Fact]
    public void ToValue_OmitsChildrenWithNullValue()
    {
        BooleanPropertyEditorViewModel boolChild = MakeBoolChild(); // null → omitted
        StringPropertyEditorViewModel stringChild = MakeStringChild();
        stringChild.Value = "set";

        ObjectPropertyEditorViewModel vm = new(ParentSchema(), FakeEditorScope.User,
            [boolChild, stringChild]);

        IReadOnlyDictionary<string, object?>? result = vm.ToValue() as IReadOnlyDictionary<string, object?>;
        Assert.NotNull(result);
        Assert.Single(result);
        Assert.True(result.ContainsKey("label"));
    }

    // ── LoadFromValue ─────────────────────────────────────────────────────────

    [Fact]
    public void LoadFromValue_WithWorkspace_LoadsChildren()
    {
        FakeEditorWorkspace ws = new FakeEditorWorkspace()
                                 .Seed("settings.nested.flag", FakeEditorScope.User, true)
                                 .Seed("settings.nested.label", FakeEditorScope.User, "loaded");

        BooleanPropertyEditorViewModel boolChild = MakeBoolChild();
        StringPropertyEditorViewModel stringChild = MakeStringChild();

        ObjectPropertyEditorViewModel vm = new(ParentSchema(), FakeEditorScope.User,
            [boolChild, stringChild], ws);

        FakeEditorValue parentValue = new FakeEditorValue("settings.nested")
            .With(FakeEditorScope.User, new Dictionary<string, object?> { ["flag"] = true });

        vm.LoadFromValue(parentValue, FakeEditorScope.User);

        Assert.True(boolChild.Value);
        Assert.Equal("loaded", stringChild.Value);
    }

    [Fact]
    public void LoadFromValue_IsModified_WhenValueDefinedAtScope()
    {
        FakeEditorWorkspace ws = new();
        ObjectPropertyEditorViewModel vm = new(ParentSchema(), FakeEditorScope.User,
            [], ws);

        FakeEditorValue value = new FakeEditorValue("settings.nested")
            .With(FakeEditorScope.User, new Dictionary<string, object?>());

        vm.LoadFromValue(value, FakeEditorScope.User);
        Assert.True(vm.IsModified);
    }

    [Fact]
    public void LoadFromValue_IsNotModified_WhenValueNotDefinedAtScope()
    {
        FakeEditorWorkspace ws = new();
        ObjectPropertyEditorViewModel vm = new(ParentSchema(), FakeEditorScope.User,
            [], ws);

        FakeEditorValue value = new("settings.nested"); // not defined at any scope

        vm.LoadFromValue(value, FakeEditorScope.User);
        Assert.False(vm.IsModified);
    }

    // ── Reset ─────────────────────────────────────────────────────────────────

    [Fact]
    public void ResetToInherited_ClearsAllChildren()
    {
        BooleanPropertyEditorViewModel boolChild = MakeBoolChild();
        StringPropertyEditorViewModel stringChild = MakeStringChild();
        boolChild.Value = true;
        stringChild.Value = "text";

        ObjectPropertyEditorViewModel vm = new(ParentSchema(), FakeEditorScope.User,
            [boolChild, stringChild]);

        vm.ResetToInheritedCommand.Execute(null);

        Assert.Null(boolChild.Value);
        Assert.Null(stringChild.Value);
    }

    // ── End-to-end: non-Claude consumer ──────────────────────────────────────
    // This is the hard acceptance test from the plan: a non-JSON, non-Claude
    // consumer can drive the library without touching AgentForge.Core or
    // System.Text.Json.

    // ── Child-change propagation (B.3 coverage gap #6) ───────────────────────
    //
    // The parent's OnChildPropertyChanged must propagate IsModified upward
    // *and* force-fire the PropertyChanged event even when the parent's flag
    // doesn't actually change (e.g. a second child mutation while the parent
    // is already IsModified). Without the force-fire, hosting group editors
    // miss subsequent edits — the precise bug commented in lines 102-108 of
    // the source.

    [Fact]
    public void ChildPropertyChanged_Bubbles_FirstModification_RaisesIsModified()
    {
        BooleanPropertyEditorViewModel boolChild = MakeBoolChild();
        ObjectPropertyEditorViewModel vm = new(ParentSchema(), FakeEditorScope.User,
            [boolChild]);

        int raisedCount = 0;
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(vm.IsModified))
            {
                raisedCount++;
            }
        };

        Assert.False(vm.IsModified);
        boolChild.IsModified = true;

        // Parent's IsModified flipped false → true; PropertyChanged fired once.
        Assert.True(vm.IsModified);
        Assert.Equal(1, raisedCount);
    }

    [Fact]
    public void ChildPropertyChanged_Bubbles_SecondModification_ForceFires()
    {
        // Two children. First is already modified. Mutate the second.  The
        // parent's IsModified stays true, but PropertyChanged MUST still fire
        // so the hosting group editor re-invokes ToValue() and writes the
        // updated object.  This is the force-fire contract documented inline.
        BooleanPropertyEditorViewModel firstChild = MakeBoolChild();
        StringPropertyEditorViewModel secondChild = MakeStringChild();

        ObjectPropertyEditorViewModel vm = new(ParentSchema(), FakeEditorScope.User,
            [firstChild, secondChild]);

        firstChild.IsModified = true; // parent now IsModified=true
        Assert.True(vm.IsModified);

        int raisedAfter = 0;
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(vm.IsModified))
            {
                raisedAfter++;
            }
        };

        secondChild.IsModified = true; // parent stays true

        Assert.True(vm.IsModified);
        MessageAssert.Equal(1, raisedAfter, "Force-fire required: hosting group editor must re-read ToValue() "
            + "even when the parent's IsModified flag didn't change.");
    }

    [Fact]
    public void ChildPropertyChanged_Ignores_NonIsModifiedNotifications()
    {
        // Other property changes on a child (e.g. Value) should NOT trigger
        // the parent's IsModified update path.  Only IsModified bubbles.
        StringPropertyEditorViewModel stringChild = MakeStringChild();
        ObjectPropertyEditorViewModel vm = new(ParentSchema(), FakeEditorScope.User,
            [stringChild]);

        int raised = 0;
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(vm.IsModified))
            {
                raised++;
            }
        };

        stringChild.Value = "anything"; // raises Value PropertyChanged, not IsModified

        // Setting Value does fire IsModified=true on the child internally,
        // which IS forwarded — but the test verifies that raised==1 (the
        // single bubble), not that we get extra noise from the Value event.
        Assert.True(stringChild.IsModified);
        MessageAssert.Equal(1, raised, "The IsModified bubble fires once; non-IsModified property changes "
            + "don't add additional events.");
    }

    [Fact]
    public void ChildPropertyChanged_LastChildClearsModified_FiresFalse()
    {
        // Parent is IsModified=true via firstChild.  Clearing firstChild's
        // IsModified should bring the parent back to false.
        BooleanPropertyEditorViewModel firstChild = MakeBoolChild();
        ObjectPropertyEditorViewModel vm = new(ParentSchema(), FakeEditorScope.User,
            [firstChild]);

        firstChild.IsModified = true;
        Assert.True(vm.IsModified);

        int raisedAfter = 0;
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(vm.IsModified))
            {
                raisedAfter++;
            }
        };

        firstChild.IsModified = false;

        Assert.False(vm.IsModified);
        MessageAssert.Equal(1, raisedAfter, "Clearing the last modified child fires IsModified=false on the parent.");
    }

    // ── LoadFromValue without workspace ─────────────────────────────────────
    //
    // The else-branch on line 70 of the source — when _workspace is null —
    // is reachable through the test-only construction overload (no workspace
    // arg). Children retain whatever values they had before LoadFromValue
    // was called; the parent only updates EditingScope / EffectiveScope /
    // IsOverridden / IsModified.

    [Fact]
    public void LoadFromValue_WithoutWorkspace_LeavesChildValuesUntouched()
    {
        BooleanPropertyEditorViewModel boolChild = MakeBoolChild();
        boolChild.Value = true;

        ObjectPropertyEditorViewModel vm = new(ParentSchema(), FakeEditorScope.User,
            [boolChild]); // no workspace

        FakeEditorValue parentValue = new FakeEditorValue("settings.nested")
            .With(FakeEditorScope.User, new Dictionary<string, object?> { ["flag"] = false });

        vm.LoadFromValue(parentValue, FakeEditorScope.User);

        // Child value untouched — load only flows through children when
        // _workspace is non-null.
        Assert.True(boolChild.Value);
    }

    [Fact]
    public void LoadFromValue_PropagatesEffectiveScopeAndIsOverridden()
    {
        // FakeEditorValue computes EffectiveScope/IsOverridden from its
        // seeded entries — IsOverridden is true when more than one scope
        // has a value, EffectiveScope is the highest-priority one.  Seed
        // both Project and User so both flags surface.
        ObjectPropertyEditorViewModel vm = new(ParentSchema(), FakeEditorScope.User,
            []);

        FakeEditorValue value = new FakeEditorValue("settings.nested")
                                .With(FakeEditorScope.User, new Dictionary<string, object?>())
                                .With(FakeEditorScope.Project, new Dictionary<string, object?>());

        vm.LoadFromValue(value, FakeEditorScope.User);

        Assert.NotNull(vm.EffectiveScope);
        Assert.True(vm.IsOverridden, "Two scopes have values → IsOverridden=true should propagate.");
    }

    [Fact]
    public void NonClaudeConsumer_CanDriveLibrary_EndToEnd()
    {
        // Arrange: a fake workspace with pre-seeded values
        FakeEditorWorkspace ws = new([FakeEditorScope.User, FakeEditorScope.Project]);
        ws.TrackEvents();

        ws.Seed("app.enabled", FakeEditorScope.Project, true);
        ws.Seed("app.label", FakeEditorScope.User, "user-label");

        BooleanPropertyEditorViewModel enabledChild = new(
            new FakeEditorSchema("app.enabled", EditorValueType.Boolean), FakeEditorScope.User);
        StringPropertyEditorViewModel labelChild = new(
            new FakeEditorSchema("app.label"), FakeEditorScope.User);

        FakeEditorSchema parentSchema = new("app", EditorValueType.Object);
        ObjectPropertyEditorViewModel vm = new(parentSchema, FakeEditorScope.User,
            [enabledChild, labelChild], ws);

        // Act: load
        vm.LoadFromValue(ws.GetValue("app"), FakeEditorScope.User);

        // Assert: children loaded correctly
        Assert.Null(enabledChild.Value); // User has no value; Project has it
        Assert.Equal("user-label", labelChild.Value);

        // Act: write through workspace
        ws.SetValue("app.enabled", true, FakeEditorScope.User);

        // Assert: event was raised
        Assert.Equal(1, ws.TrackedEventCount);

        // Act: re-load child after workspace mutation
        enabledChild.LoadFromValue(ws.GetValue("app.enabled"), FakeEditorScope.User);
        Assert.True(enabledChild.Value);

        // Act: reset child
        enabledChild.ResetToInheritedCommand.Execute(null);
        Assert.Null(enabledChild.Value);
        Assert.False(enabledChild.IsModified);
    }

    // ── F12: keys this editor does not model must survive a save ─────────────
    //
    // ⛔ The mirror of F9, in the LIBRARY's object editor rather than the app's.
    // ToValue() rebuilds the object from schema-derived Children, and the hosting
    // group editor writes that result as a WHOLE-OBJECT replacement at the
    // editor's path (AgentForge.Avalonia.Shell SettingsGroupEditorViewModel ->
    // WriteEditorValue -> SetValue). A key with no child therefore reaches the
    // writer as a key the user deleted.
    //
    // ⚠ Only two of the five below actually REPRODUCE the defect — the
    // "preserves" and "round-trip" cases. The other three guard the opposite
    // error (carrying too much) and pass with the fix absent, so they must never
    // be counted as evidence that the defect was caught.

    private static ObjectPropertyEditorViewModel WithUnmodelled(
        out BooleanPropertyEditorViewModel modelledChild,
        IEditorScope? unmodelledAtScope = null)
    {
        modelledChild = MakeBoolChild();
        FakeEditorWorkspace ws = new FakeEditorWorkspace()
            .Seed("settings.nested.flag", FakeEditorScope.User, true);

        ObjectPropertyEditorViewModel vm = new(ParentSchema(), FakeEditorScope.User,
            [modelledChild], ws);

        FakeEditorValue parentValue = new FakeEditorValue("settings.nested")
            .With(unmodelledAtScope ?? FakeEditorScope.User, new Dictionary<string, object?>
            {
                ["flag"] = true,
                ["HTTPS_PROXY"] = "http://proxy.internal:8080",
                ["INTERNAL_TOOL_PATH"] = "/opt/acme/bin",
            });

        vm.LoadFromValue(parentValue, FakeEditorScope.User);
        return vm;
    }

    [Fact]
    public void ToValue_PreservesKeysNoChildModels_AtEditingScope()
    {
        ObjectPropertyEditorViewModel vm = WithUnmodelled(out BooleanPropertyEditorViewModel flag);

        // Premise: the fixture really did produce the state this test names — one
        // modelled child and two keys nothing models. A setup that quietly failed
        // to create the unmodelled keys would make the claim below vacuous.
        MessageAssert.Equal(1, vm.Children.Count, "premise: exactly one modelled child");

        flag.Value = false; // the single user edit that used to delete the rest

        IReadOnlyDictionary<string, object?>? result =
            vm.ToValue() as IReadOnlyDictionary<string, object?>;

        Assert.NotNull(result);
        Assert.False((bool?)result["flag"], "the edit itself must still land");
        Assert.Equal("http://proxy.internal:8080", result["HTTPS_PROXY"]);
        Assert.Equal("/opt/acme/bin", result["INTERNAL_TOOL_PATH"]);
    }

    [Fact]
    public void ToValue_RoundTripsUnmodelledKeys_WithNoEditAtAll()
    {
        // The round-trip contract on its own: load then save must reproduce what
        // it was given. No edit, so nothing can be blamed on the edit.
        ObjectPropertyEditorViewModel vm = WithUnmodelled(out _);

        IReadOnlyDictionary<string, object?>? result =
            vm.ToValue() as IReadOnlyDictionary<string, object?>;

        Assert.NotNull(result);
        MessageAssert.Equal(3, result.Count, "load-then-save dropped keys the editor chose not to render");
    }

    [Fact]
    public void ToValue_DoesNotCarryUnmodelledKeys_FromAnotherScope()
    {
        // ⚠ Guards the OPPOSITE error and passes without the fix. Carrying a lower
        // scope's keys would promote an inherited value into an explicit override
        // at the editing scope, which nobody asked for.
        ObjectPropertyEditorViewModel vm =
            WithUnmodelled(out BooleanPropertyEditorViewModel flag, FakeEditorScope.Project);

        flag.Value = true;

        IReadOnlyDictionary<string, object?>? result =
            vm.ToValue() as IReadOnlyDictionary<string, object?>;

        Assert.NotNull(result);
        Assert.False(result.ContainsKey("HTTPS_PROXY"), "a key defined only at PROJECT must not be re-emitted at USER");
    }

    [Fact]
    public void ResetToInherited_DropsPreservedKeys()
    {
        // ⚠ Also passes without the fix. Reset means "remove this property at this
        // scope"; a property the user believes they cleared must not survive it.
        ObjectPropertyEditorViewModel vm = WithUnmodelled(out _);

        vm.ResetToInheritedCommand.Execute(null);

        MessageAssert.Null(vm.ToValue(), "reset left an object alive on keys the user cannot see");
    }

    [Fact]
    public void ToValue_ChildValueWins_OverAPreservedKeyOfTheSameName()
    {
        // ⚠ Also passes without the fix. Defends against a re-emit that overwrites
        // the child's own answer with the stale load-time one.
        BooleanPropertyEditorViewModel flag = MakeBoolChild();
        ObjectPropertyEditorViewModel vm = new(ParentSchema(), FakeEditorScope.User, [flag]);

        vm.LoadFromValue(
            new FakeEditorValue("settings.nested").With(FakeEditorScope.User,
                new Dictionary<string, object?> { ["flag"] = true }),
            FakeEditorScope.User);

        flag.Value = false;

        IReadOnlyDictionary<string, object?>? result =
            vm.ToValue() as IReadOnlyDictionary<string, object?>;

        Assert.NotNull(result);
        Assert.Single(result);
        Assert.False((bool?)result["flag"], "the child's current value must win");
    }
}
