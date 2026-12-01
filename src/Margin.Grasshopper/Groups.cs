using Margin.Core;
using System.Text.Json;
#if MARGIN_GH2
using Grasshopper2.Doc;
using Grasshopper2.SpecialObjects;
using Grasshopper2.UI;
using Grasshopper2.UI.Canvas;
using Grasshopper2.Undo;
using Grasshopper2.Undo.Actions;
using Eto.Drawing;
#else
using Grasshopper;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Special;
using Grasshopper.GUI.Canvas;
using System.Drawing;
using System.Drawing.Drawing2D;
#endif

namespace Margin.Native;

public sealed record GroupSnapshot(string? Document, string Host, GroupEntry[] Items)
{ public GroupStyle Defaults => Groups.Defaults; }

// Native groups remain native groups: no replacement objects or changes to membership.
public static class Groups
{
    const string Key = "Margin.GroupStyle";
#if MARGIN_GH2
    static readonly List<WeakReference<Document>> documents = new();
#else
    static readonly List<WeakReference<GH_Document>> documents = new();
#endif
    static DateTime nextScan;
#if MARGIN_GH2
    static readonly GroupAppearanceSession appearance = new(Margin.GH2.Runtime.PreferencesPath);
#else
    static readonly GroupAppearanceSession appearance = new(Runtime.PreferencesPath);
#endif
    static string? error;
    public static GroupStyle Defaults => appearance.Defaults;
    public static void SaveDefaults(GroupStyle style) => appearance.SaveDefaults(style);
    public static string? LastError { get => error ?? appearance.LastError; private set => error = value; }
#if MARGIN_GH2
    static Document? Active => Editor.Instance?.Canvas?.Document;
    static IEnumerable<GroupObject> Items(Document d) => d.Objects.Forwards.OfType<GroupObject>();
    static string Identity(Document d) => d.Identity.ToString();
    static string Read(GroupObject g) => g.CustomValues.Get(Key, "");
    public static GroupStyle Style(GroupObject g) => (GroupStyle.Parse(Read(g)) ?? new(Grasshopper2.Eto.Drawing.OpenColor.Create(g.GroupColour, 6).ToHex(false), 65, false)).ResolveTitle(g.UserName ?? "");
    static GroupEntry Entry(GroupObject g) => new(g.InstanceId.ToString(), g.UserName ?? "", g.ContentIds.Count(), g.Selected, Style(g), (g.UserName ?? "") + "|" + g.GroupColour + "|" + Read(g));
    public static GroupSnapshot Snapshot() => Active is { } d ? Snapshot(d) : new(null, "Grasshopper 2", []);
    public static GroupSnapshot Snapshot(Document d) => new(Identity(d), "Grasshopper 2", Items(d).Select(Entry).ToArray());
#else
    static GH_Document? Active => Instances.ActiveCanvas?.Document;
    static IEnumerable<GH_Group> Items(GH_Document d) => d.Objects.OfType<GH_Group>();
    static string Identity(GH_Document d) => d.DocumentID.ToString();
    static string StyleKey(GH_Group g) => Key + "." + g.InstanceGuid.ToString("N");
    static string Read(GH_Group g)
    {
        var portable = GroupMetadata.Read(g);
        return GroupAppearanceSession.Read(portable, g.OnPingDocument()?.ValueTable.GetValue(StyleKey(g), "") ?? "");
    }
    public static GroupStyle Style(GH_Group g)
    {
        // Uncoloured native groups inherit the canvas default; Empty is not transparent black.
        var colour = g.Colour.IsEmpty ? GH_Skin.group_back : g.Colour;
        var saved = GroupStyle.Parse(Read(g)) ?? new GroupStyle("#000000", 85);
        return (saved with { Fill = $"#{colour.R:X2}{colour.G:X2}{colour.B:X2}", Opacity = Math.Round(colour.A / 255d * 100, 1) }).ResolveTitle(g.NickName ?? "");
    }
    internal static string TitleColour(GH_Group g, GroupAppearance appearance, string fill, double opacity, string canvas) =>
        GroupAppearancePolicy.Resolve(appearance, fill, opacity, canvas, externalTitle: g.Border != GH_GroupBorder.Box).Text;
    static GroupEntry Entry(GH_Group g) => new(g.InstanceGuid.ToString(), g.NickName ?? "", g.ObjectIDs.Count, g.Attributes?.Selected ?? false, Style(g), (g.NickName ?? "") + "|" + g.Colour.ToArgb() + "|" + g.Border + "|" + Read(g)) { Outline = g.Border.ToString() };
    public static GroupSnapshot Snapshot() => Active is { } d ? Snapshot(d) : new(null, "Grasshopper", []);
    public static GroupSnapshot Snapshot(GH_Document d) => new(Identity(d), "Grasshopper", Items(d).Select(Entry).ToArray());
#endif
    public static GroupEditSession BeginEdit(string document, string id, string revision)
    {
        var d = Active ?? throw Localization.InvalidOperation("ui.open_a_grasshopper_definition_first");
        return new(Entry(FindForEdit(d, document, id, revision)),
            (currentRevision, name, style) => ApplyEdit(Active ?? throw Localization.InvalidOperation("ui.open_a_grasshopper_definition_first"),
                document, id, currentRevision, name, style), SaveDefaults);
    }
#if MARGIN_GH2
    public static GroupEditSession BeginEdit(Document d, string document, string id, string revision)
#else
    public static GroupEditSession BeginEdit(GH_Document d, string document, string id, string revision)
#endif
        => new(Entry(FindForEdit(d, document, id, revision)),
            (currentRevision, name, style) => ApplyEdit(d, document, id, currentRevision, name, style), SaveDefaults);

#if MARGIN_GH2
    static GroupObject FindForEdit(Document d, string document, string id, string revision)
#else
    static GH_Group FindForEdit(GH_Document d, string document, string id, string revision)
#endif
    {
        if (Identity(d) != document) throw Localization.InvalidOperation("ui.the_active_definition_changed_reload_the_group_before_editing");
        var group = Items(d).FirstOrDefault(g => Entry(g).Id == id)
            ?? throw Localization.InvalidOperation("ui.that_group_was_removed_select_another_group");
        if (Entry(group).Revision != revision) throw Localization.InvalidOperation("ui.this_group_changed_in_grasshopper_reload_it_before_applying_your_edit");
        return group;
    }
    public static void Apply(string document, string id, string revision, string name, GroupStyle style)
    {
        var d = Active ?? throw Localization.InvalidOperation("ui.open_a_grasshopper_definition_first");
        ApplyEdit(d, document, id, revision, name, style);
    }
#if MARGIN_GH2
    public static void Apply(Document d, string document, string id, string revision, string name, GroupStyle style)
#else
    public static void Apply(GH_Document d, string document, string id, string revision, string name, GroupStyle style)
#endif
        => ApplyEdit(d, document, id, revision, name, style);

#if MARGIN_GH2
    static GroupEntry ApplyEdit(Document d, string document, string id, string revision, string name, GroupStyle style)
#else
    static GroupEntry ApplyEdit(GH_Document d, string document, string id, string revision, string name, GroupStyle style)
#endif
    {
        style = style.Validate(); name = name.Trim();
        if (name.Length > 120 || name.Any(char.IsControl)) throw Localization.InvalidData("ui.use_a_single_line_group_name_of_up_to_120_characters");
        var g = FindForEdit(d, document, id, revision);
        var old = Entry(g);
        style = style.WithTitlePreference(name);
#if MARGIN_GH2
        if (old.Name == name && old.Style == style.ResolveTitle(name)) return old;
#else
        // GH1 stores alpha in a byte; compare against the value it can represent.
        var alpha = (int)Math.Round(style.Opacity * 2.55);
        var displayedStyle = style with { Opacity = Math.Round(alpha / 255d * 100, 1) };
        if (old.Name == name && old.Style == displayedStyle.ResolveTitle(name)) return old;
#endif
#if MARGIN_GH2
        var actions = new Grasshopper2.Undo.Action[] { new RenameAction(g), new CustomValueAction(g, Key, Effects.ExpireLayout), new PropertyAction(g, nameof(GroupObject.GroupColour), Effects.ExpireLayout, false) };
        g.AddUndoRecord(new Record(new VerbNoun("Edit", "group"), actions));
        g.UserName = name;
        SetStyle(g, style, updateColour: old.Style.Fill != style.Fill);
#else
        var next = old.Style.Fill == style.Fill && old.Style.Opacity == displayedStyle.Opacity ? g.Colour
            : Color.FromArgb(alpha, Convert.ToInt32(style.Fill[1..3],16), Convert.ToInt32(style.Fill[3..5],16), Convert.ToInt32(style.Fill[5..7],16));
        g.RecordUndoEvent("Margin: edit group", new EditGroupAction(g, name, next, JsonSerializer.Serialize(style)));
        Set(g, name, next, JsonSerializer.Serialize(style));
#endif
        Attach(d);
        Refresh();
        return Entry(g);
    }
#if !MARGIN_GH2
    static void Set(GH_Group g, string name, Color colour, string value)
    {
        g.NickName = name; g.Colour = colour;
        var d = g.OnPingDocument();
        GroupMetadata.Write(g, value);
        d?.ValueTable.SetValue(StyleKey(g), value);
        g.ExpireCaches(); g.Attributes?.ExpireLayout(); d?.Modified();
    }
    sealed class EditGroupAction : Grasshopper.Kernel.Undo.GH_UndoAction
    {
        readonly Guid id; readonly string beforeName, afterName, beforeStyle, afterStyle; readonly Color beforeColour, afterColour;
        public EditGroupAction(GH_Group g, string name, Color colour, string style)
        { id = g.InstanceGuid; beforeName = g.NickName; afterName = name; beforeColour = g.Colour; afterColour = colour; beforeStyle = Groups.Read(g); afterStyle = style; }
        public override bool ExpiresDisplay => true;
        public override bool ExpiresSolution => false;
        protected override void Internal_Undo(GH_Document d) { if (Items(d).FirstOrDefault(g => g.InstanceGuid == id) is { } g) Set(g, beforeName, beforeColour, beforeStyle); }
        protected override void Internal_Redo(GH_Document d) { if (Items(d).FirstOrDefault(g => g.InstanceGuid == id) is { } g) Set(g, afterName, afterColour, afterStyle); }
    }
#endif
    public static void Start() => appearance.Start(StartWatching, StopWatching);
    static void StartWatching()
    {
        error = null;
        nextScan = default;
#if MARGIN_GH2
        WatchCanvas(Editor.Instance?.Canvas);
#else
        Instances.CanvasCreated += WatchCanvas;
        if (Instances.ActiveCanvas is { } canvas) WatchCanvas(canvas);
#endif
        Rhino.RhinoApp.Idle += Scan;
    }
    static void Scan(object? sender, EventArgs e)
    {
        if (DateTime.UtcNow < nextScan) return;
        nextScan = DateTime.UtcNow.AddMilliseconds(400);
        try { if (Active is { } d) Attach(d); }
        catch (Exception ex) { LastError = ex.Message; Rhino.RhinoApp.Idle -= Scan; }
    }
#if MARGIN_GH2
    static Canvas? watchedCanvas;
    internal static void WatchCanvas(Canvas? canvas)
    {
        if (ReferenceEquals(watchedCanvas, canvas)) return;
        if (watchedCanvas is not null) watchedCanvas.DocumentChanged -= ChangedDocument;
        watchedCanvas = canvas;
        if (canvas is null) return;
        canvas.DocumentChanged += ChangedDocument;
        if (canvas.Document is { } d) Attach(d);
    }
    static void ChangedDocument(object? sender, EventArgs e)
    {
        if (watchedCanvas?.Document is { } d) Attach(d);
    }
    static void SetStyle(GroupObject g, GroupStyle style, bool updateColour = true)
    {
        if (updateColour) g.GroupColour = Grasshopper2.Eto.Drawing.OpenColor.MatchFamily(Color.Parse(style.Fill));
        g.CustomValues.Set(Key, JsonSerializer.Serialize(style));
        g.Attributes.InvalidateLayout();
        g.OnLayoutChanged();
    }
    // Record.AssociatedIds excludes CreateObjectAction. Bind GH2's typed indexer to
    // read the actual new instance ID without depending on object order or selection.
    [System.Runtime.CompilerServices.UnsafeAccessor(System.Runtime.CompilerServices.UnsafeAccessorKind.Method, Name = "get_Item")]
    static extern Grasshopper2.Undo.Action RecordAction(Record record, int index);
    static void Created(object? sender, UndoNodeEventArgs e)
    {
        // The SDK emits invariant Create/Group record tokens; these are not menu labels.
        // GH2 GroupSelection records this action after inserting the group. Paste has a
        // separate record, and reopening or moving through undo history creates no node.
        var record = e.Node.Record;
        if (!appearance.HasSavedDefaults || record.Count != 1 ||
            record.Name.Verbs is not ["Create"] || record.Name.Nouns is not ["Group"]) return;
        try
        {
            if (RecordAction(record, 0) is not CreateObjectAction action ||
                e.History.Document.Objects.FindGroup(action.InstanceId) is not { } group) return;
            InstallAttributes(group);
            Initialize(e.History.Document, group, GroupInitialization.CreatedGroup);
            Refresh();
        }
        catch (Exception ex) { LastError = ex.Message; Rhino.RhinoApp.WriteLine("Margin group defaults: " + ex.Message); }
    }
    static void InstallAttributes(GroupObject g)
    {
        if (g.Attributes?.GetType() == typeof(GroupAttributes)) g.OverrideAttributes(new StyledGroup(g));
    }
    public static GroupObject Create() => Create(Active ?? throw Localization.InvalidOperation("ui.open_a_grasshopper_definition_first"));
    public static GroupObject Create(Document d)
    {
        Attach(d);
        var group = d.Methods.GroupSelection(null, null, null)
            ?? throw Localization.InvalidOperation("ui.select_components_on_the_canvas_first");
        if (appearance.HasSavedDefaults && GroupStyle.Parse(Read(group)) != Defaults.WithTitlePreference(group.UserName ?? ""))
            throw Localization.InvalidOperation("ui.the_selection_was_grouped_but_its_saved_appearance_could_not_be_applied");
        Refresh();
        return group;
    }
    static void Initialize(Document d, GroupObject g, GroupInitialization initialization)
    {
        var portable = Read(g);
        var result = appearance.Initialize(d, g.InstanceId.ToString(), portable, "", () => Style(g), initialization, g.UserName ?? "");
        if (result.AppliedStyle is { } style) SetStyle(g, style);
        else if (portable != result.Metadata) g.CustomValues.Set(Key, result.Metadata);
    }
    public static void Attach(Document d)
    {
        Start();
        var first = appearance.Attach(d);
        documents.RemoveAll(w => !w.TryGetTarget(out _));
        if (!documents.Any(w => w.TryGetTarget(out var target) && ReferenceEquals(target, d)))
        {
            documents.Add(new(d));
            d.Undo.NodeAdded += Created;
        }
        foreach (var g in Items(d))
        {
            Initialize(d, g, first ? GroupInitialization.OpenedDocument : GroupInitialization.Observed);
            InstallAttributes(g);
        }
    }
    static void Refresh() => Editor.Instance?.Canvas?.Invalidate();
#else
    static GH_Canvas? watchedCanvas;
    static PointF? windowSelection;
    static void WatchCanvas(GH_Canvas canvas)
    {
        if (ReferenceEquals(watchedCanvas, canvas)) return;
        UnwatchCanvas();
        watchedCanvas = canvas;
        canvas.DocumentChanged += ChangedDocument;
        // Native canvas handlers are registered in its constructor, so these run
        // after native picking/rectangle selection has established the frame state.
        canvas.MouseDown += CanvasMouseDown;
        canvas.MouseUp += CanvasMouseUp;
        canvas.KeyDown += CanvasKeyDown;
        if (canvas.Document is { } d) Attach(d);
    }
    static void UnwatchCanvas()
    {
        if (watchedCanvas is not null)
        {
            watchedCanvas.DocumentChanged -= ChangedDocument;
            watchedCanvas.MouseDown -= CanvasMouseDown;
            watchedCanvas.MouseUp -= CanvasMouseUp;
            watchedCanvas.KeyDown -= CanvasKeyDown;
        }
        windowSelection = null;
        watchedCanvas = null;
    }
    static void SelectContents(GH_Group group)
    {
        foreach (var member in group.ObjectsRecursive())
            member.Attributes.Selected = group.Attributes.Selected;
    }
    static void CanvasMouseDown(object? sender, System.Windows.Forms.MouseEventArgs e)
    {
        windowSelection = null;
        if (sender is not GH_Canvas canvas || canvas.Document is not { } document ||
            e.Button != System.Windows.Forms.MouseButtons.Left) return;
        if (canvas.ActiveInteraction is Grasshopper.GUI.Canvas.Interaction.GH_WindowSelectInteraction)
        {
            windowSelection = canvas.Viewport.UnprojectPoint(e.Location);
            return;
        }
        if (canvas.ActiveInteraction is not null and not Grasshopper.GUI.Canvas.Interaction.GH_DragInteraction) return;
        var hit = document.RelevantObjectAtPoint(canvas.Viewport.UnprojectPoint(e.Location));
        if (hit?.TopLevelObject is GH_Group group && group.Attributes is StyledGroup)
        {
            SelectContents(group);
            // Native MouseDown already captured a drag selection. Rebuild it
            // after propagation, particularly when Ctrl-click removed a group.
            canvas.ActiveInteraction = null;
            if (document.SelectedCount > 0)
                canvas.ActiveInteraction = new Grasshopper.GUI.Canvas.Interaction.GH_DragInteraction(canvas,
                    new Grasshopper.GUI.GH_CanvasMouseEvent(canvas.Viewport, e));
            canvas.Invalidate();
        }
    }
    static void CanvasMouseUp(object? sender, System.Windows.Forms.MouseEventArgs e)
    {
        var before = windowSelection;
        windowSelection = null;
        if (before is null || sender is not GH_Canvas canvas || canvas.Document is not { } document ||
            e.Button != System.Windows.Forms.MouseButtons.Left) return;
        var start = before.Value;
        var end = canvas.Viewport.UnprojectPoint(e.Location);
        var rectangle = RectangleF.FromLTRB(Math.Min(start.X, end.X), Math.Min(start.Y, end.Y),
            Math.Max(start.X, end.X), Math.Max(start.Y, end.Y));
        var pick = end.X < start.X ? GH_PickBox.Crossing : GH_PickBox.Window;
        // Only propagate frames hit by this rectangle. An untouched selected
        // frame must not reselect a member deliberately removed with Ctrl.
        foreach (var group in Items(document).Where(g => g.Attributes.IsPickRegion(rectangle, pick))) SelectContents(group);
        canvas.Invalidate();
    }
    static void CanvasKeyDown(object? sender, System.Windows.Forms.KeyEventArgs e)
    {
        if (e.KeyCode == System.Windows.Forms.Keys.Escape) windowSelection = null;
    }
    static void ChangedDocument(GH_Canvas canvas, GH_CanvasDocumentChangedEventArgs e)
    { windowSelection = null; if (e.NewDocument is { } d) Attach(d); }
    static void Added(object sender, GH_DocObjectEventArgs e)
    {
        try
        {
            foreach (var g in e.Objects.OfType<GH_Group>())
            {
                // Native Group assigns the canvas default before adding the object.
                var arrival = g.Colour.IsEmpty || g.Colour.ToArgb() == GH_Skin.group_back.ToArgb()
                    ? GroupInitialization.AddedWithDefaultColour : GroupInitialization.Observed;
                Initialize(e.Document, g, arrival);
            }
            Attach(e.Document);
        }
        catch (Exception ex) { LastError = ex.Message; Rhino.RhinoApp.WriteLine("Margin group defaults: " + ex.Message); }
    }
    public static GH_Group Create()
    {
        var d = Active ?? throw Localization.InvalidOperation("ui.open_a_grasshopper_definition_first");
        return Create(d);
    }
    public static GH_Group Create(GH_Document d)
    {
        var selected = d.Objects.Where(o => o.Attributes?.Selected == true).ToArray();
        if (selected.Length == 0) throw Localization.InvalidOperation("ui.select_components_on_the_canvas_first");
        Attach(d);
        var group = new GH_Group { NickName = "" };
        foreach (var o in selected) group.AddObject(o.InstanceGuid);
        d.AddObject(group, false);
        d.UndoUtil.RecordAddObjectEvent("Group selection", group);
        group.Attributes.Selected = true;
        SelectContents(group);
        d.Modified(); Refresh();
        return group;
    }
    static void Initialize(GH_Document d, GH_Group g, GroupInitialization initialization)
    {
        var portable = GroupMetadata.Read(g);
        var legacy = d.ValueTable.GetValue(StyleKey(g), "");
        var result = appearance.Initialize(d, g.InstanceGuid.ToString(), portable, legacy, () => Style(g), initialization, g.NickName ?? "");
        if (result.AppliedStyle is { } style)
        {
            var colour = Color.FromArgb((int)Math.Round(style.Opacity * 2.55), ColorTranslator.FromHtml(style.Fill));
            Set(g, g.NickName, colour, result.Metadata);
        }
        else if (portable != result.Metadata) GroupMetadata.Write(g, result.Metadata);
    }
    public static void Attach(GH_Document d)
    {
        Start();
        var first = appearance.Attach(d);
        documents.RemoveAll(w => !w.TryGetTarget(out _));
        if (!documents.Any(w => w.TryGetTarget(out var target) && ReferenceEquals(target, d)))
        { documents.Add(new(d)); d.ObjectsAdded += Added; }
        var replaced = false;
        foreach (var g in Items(d))
        {
            Initialize(d, g, first ? GroupInitialization.OpenedDocument : GroupInitialization.Observed);
            if (g.Attributes?.GetType() == typeof(GH_GroupAttributes))
            {
                g.Attributes = new StyledGroup(g) { Selected = g.Attributes.Selected };
                replaced = true;
            }
        }
        // Paste can build the document's pick/selection table before ObjectsAdded.
        // Replacing attributes must invalidate that table as well as the drawing.
        if (replaced) d.DestroyAttributeCache();
    }
    static void Refresh() => Instances.ActiveCanvas?.Invalidate();
#endif
    public static void Stop() => appearance.Stop();
    static void StopWatching()
    {
        Rhino.RhinoApp.Idle -= Scan;
#if MARGIN_GH2
        WatchCanvas(null);
        foreach (var weak in documents) if (weak.TryGetTarget(out var doc)) doc.Undo.NodeAdded -= Created;
#else
        Instances.CanvasCreated -= WatchCanvas;
        UnwatchCanvas();
        foreach (var weak in documents) if (weak.TryGetTarget(out var doc)) doc.ObjectsAdded -= Added;
#endif
        // Attributes are harmless when detached; restore the active document immediately.
        foreach (var weak in documents) if (weak.TryGetTarget(out var d)) foreach (var g in Items(d)) if (g.Attributes is StyledGroup)
        {
#if MARGIN_GH2
            g.OverrideAttributes(new GroupAttributes(g));
#else
            g.Attributes = new GH_GroupAttributes(g) { Selected = g.Attributes.Selected };
            d.DestroyAttributeCache();
#endif
        }
        documents.Clear();
        Refresh();
    }
}
