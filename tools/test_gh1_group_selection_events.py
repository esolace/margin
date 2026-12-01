"""Run through RhinoCode in an empty Margin-QA.3dm session; never on coursework.

Raises canvas mouse events in the test host without moving the physical mouse.
Checks that Margin's observers run after native selection, including title crossing.
"""
import json
import traceback
from pathlib import Path
from urllib.parse import unquote, urlparse
import System
import Rhino
SCRIPT = Path(unquote(urlparse(__file__).path) if __file__.startswith('file:') else __file__)
OUTPUT = SCRIPT.resolve().parents[1] / 'artifacts' / 'group-selection-events'

def verify_paste_drag_events(canvas, Groups, GroupStyle, check):
    """Drive the complete native canvas event path, never preselecting members."""
    import clr
    from Grasshopper.Kernel import GH_Document, GH_DocumentIO, GH_ClipboardType, IGH_DocumentObject
    from Grasshopper.Kernel.Parameters import Param_Curve
    from Grasshopper.Kernel.Special import GH_Group, GH_GroupBorder
    from System.Drawing import PointF, Size
    from System.Windows.Forms import Control, MouseButtons, MouseEventArgs
    from itertools import product
    flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic
    previous = canvas.Document

    def mouse(name, point):
        screen = canvas.Viewport.ProjectPoint(point)
        event = MouseEventArgs(MouseButtons.Left, 1, int(screen.X), int(screen.Y), 0)
        clr.GetClrType(Control).GetMethod(name, flags).Invoke(canvas, System.Array[System.Object]([event]))

    def frame_point(group):
        # Native ports have a larger hit region than their drawing. Find a frame
        # point which the native picker identifies as the group, not a wire grip.
        for member in group.ObjectsRecursive():
            b = member.Attributes.Bounds
            for gap in (8, 12, 16, 20, 24):
                for point in (PointF(b.Left-gap, b.Top+b.Height/2), PointF(b.Right+gap, b.Top+b.Height/2),
                              PointF(b.Left+b.Width/2, b.Bottom+gap), PointF(b.Left+b.Width/2, b.Top-gap)):
                    hit = group.OnPingDocument().RelevantObjectAtPoint(point)
                    if hit and System.Object.ReferenceEquals(hit.TopLevelObject, group):
                        return point
        raise AssertionError('Visible group has no selectable frame')

    try:
        for named, designed, cross, border in product((True, False), (True, False), (True, False),
                                                     (GH_GroupBorder.Box, GH_GroupBorder.Blob, GH_GroupBorder.Rectangles)):
            source = GH_Document(); destination = GH_Document() if cross else source
            copied = None
            label = '%s / named=%s / styled=%s / cross-file=%s' % (border, named, designed, cross)
            try:
                canvas.Document = source; Groups.Attach(source); Groups.Attach(destination)
                members = []
                for x in (220, 460):
                    member = Param_Curve(); member.CreateAttributes(); source.AddObject(member, False)
                    member.Attributes.Pivot = PointF(x, 350); member.Attributes.ExpireLayout(); member.Attributes.PerformLayout()
                    members.append(member)
                group = GH_Group(); group.NickName = 'Copy me' if named else ''; group.Border = border
                for member in members: group.AddObject(member.InstanceGuid)
                source.AddObject(group, False); Groups.Attach(source)
                snapshot = Groups.Snapshot(source); entry = snapshot.Items[0]
                Groups.BeginEdit(source, snapshot.Document, entry.Id, entry.Revision).Save(group.NickName, GroupStyle('#6937C4', 96, designed))
                source.DeselectAll(); point = frame_point(group)
                canvas.Viewport.Zoom = 1; canvas.Viewport.MidPoint = point; canvas.Viewport.ComputeProjection()
                mouse('OnMouseDown', point); mouse('OnMouseUp', point)
                check(source.SelectedCount == 3, label + ': one frame click selects the complete group')
                io = GH_DocumentIO(source)
                check(io.Copy(GH_ClipboardType.Local, True) and io.Paste(GH_ClipboardType.Local), label + ': native copy/paste succeeds')
                copied = io.Document
                check(copied.ObjectCount == 3, label + ': copy includes frame and both members')
                copied.TranslateObjects(Size(10, 10), False); copied.SelectAll(); copied.ExpireSolution(); copied.MutateAllIds()
                objects = list(copied.Objects); destination.DeselectAll(); destination.MergeDocument(copied)
                record_paste = next(m for m in destination.UndoUtil.GetType().GetMethods(flags | System.Reflection.BindingFlags.Public)
                                    if m.Name == 'RecordAddObjectEvent' and m.GetParameters()[1].ParameterType.IsGenericType)
                record_paste.Invoke(destination.UndoUtil, System.Array[System.Object](['Paste', System.Array[IGH_DocumentObject](objects)]))
                copied.Dispose(); copied = None; destination.NewSolution(False)
                pasted = next(o for o in objects if isinstance(o, GH_Group))
                children = [o for o in objects if isinstance(o, Param_Curve)]
                check(set(pasted.ObjectIDs) == {o.InstanceGuid for o in children}, label + ': membership points only to pasted members')
                canvas.Document = destination; destination.DeselectAll(); point = frame_point(pasted)
                canvas.Viewport.MidPoint = point; canvas.Viewport.ComputeProjection()
                before = [o.Attributes.Pivot for o in children]; originals = [o.Attributes.Pivot for o in members]
                mouse('OnMouseDown', point)
                mouse('OnMouseMove', PointF(point.X+90, point.Y+40)); mouse('OnMouseUp', PointF(point.X+90, point.Y+40))
                check(all(abs(o.Attributes.Pivot.X-p.X-90)<.1 and abs(o.Attributes.Pivot.Y-p.Y-40)<.1 for o,p in zip(children,before)),
                      label + ': complete native mouse sequence moves every pasted member once')
                check(originals == [o.Attributes.Pivot for o in members], label + ': originals stay in place')
                destination.UndoServer.PerformUndo()
                check(before == [o.Attributes.Pivot for o in children], label + ': one undo restores the entire copy')
                pasted_id = pasted.InstanceGuid; member_ids = list(pasted.ObjectIDs)
                destination.UndoServer.PerformUndo()
                check(all(destination.FindObject(o.InstanceGuid, True) is None for o in objects), label + ': paste undo removes the whole copy')
                destination.UndoServer.PerformRedo()
                restored = destination.FindObject(pasted_id, True)
                check(restored is not None and list(restored.ObjectIDs) == member_ids
                      and all(destination.FindObject(id_, True) is not None for id_ in member_ids), label + ': paste redo restores group membership')
            finally:
                canvas.ActiveInteraction = None; canvas.Document = previous
                if copied is not None: copied.Dispose()
                if destination is not source: destination.Dispose()
                source.Dispose()
    finally:
        canvas.ActiveInteraction = None; canvas.Document = previous

def run():
    report = {'checks': []}
    try:
        hosts = list(Rhino.RhinoDoc.OpenDocuments())
        assert hosts and all((d.Path and d.Path.endswith('Margin-QA.3dm') and (d.Objects.Count == 0) for d in hosts)), 'Use an empty Margin-QA.3dm test session'
        import clr
        import Grasshopper
        from Grasshopper.Kernel import GH_Document, GH_DocumentIO, GH_ClipboardType
        from Grasshopper.Kernel.Parameters import Param_Curve
        from System.Drawing import PointF, Size
        from System.Windows.Forms import Control, MouseButtons, MouseEventArgs
        from Margin.Native import Groups, GroupStyle
        canvas = Grasshopper.Instances.ActiveCanvas
        previous = canvas.Document
        d = GH_Document()
        checks = report['checks']

        def check(ok, name):
            checks.append({'name': name, 'passed': bool(ok)})
            assert ok, name

        def mouse(name, p):
            q = canvas.Viewport.ProjectPoint(p)
            args = MouseEventArgs(MouseButtons.Left, 1, int(q.X), int(q.Y), 0)
            clr.GetClrType(Control).GetMethod(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(canvas, System.Array[System.Object]([args]))
        try:
            canvas.Document = d
            canvas.Size = Size(1000, 800)
            canvas.Viewport.Zoom = 1
            canvas.Viewport.MidPoint = PointF(350, 300)
            canvas.Viewport.ComputeProjection()
            members = []
            for x in (200, 450):
                m = Param_Curve()
                m.CreateAttributes()
                m.Attributes.Pivot = PointF(x, 280)
                d.AddObject(m, False)
                m.Attributes.PerformLayout()
                m.Attributes.Selected = True
                members.append(m)
            g = Groups.Create(d)
            check(d.SelectedCount == 3, 'Studio group creation selects frame and contents for immediate copy')
            snap = Groups.Snapshot(d)
            entry = snap.Items[0]
            Groups.BeginEdit(d, snap.Document, entry.Id, entry.Revision).Save('Events', GroupStyle('#6937C4', 96, True))
            d.DeselectAll()
            b = g.Attributes.Bounds
            p = PointF(b.X + 35, b.Y + 20)
            canvas.Viewport.MidPoint = p
            canvas.Viewport.ComputeProjection()
            mouse('OnMouseDown', p)
            check(canvas.ActiveInteraction is not None, 'native interaction exists')
            check(g.Attributes.Selected, 'native group selected')
            mouse('OnMouseUp', p)
            check(d.SelectedCount == 3, 'registered mouse events select frame and contents after native handlers')
            io = GH_DocumentIO(d)
            check(io.Copy(GH_ClipboardType.Local, True) and io.Paste(GH_ClipboardType.Local) and (io.Document.ObjectCount == 3), 'native Copy after real canvas event includes contents')
            io.Document.Dispose()
            d.DeselectAll()
            start = PointF(b.Right + 10, b.Top + 5)
            end = PointF(b.Left - 10, b.Top + 30)
            mouse('OnMouseDown', start)
            mouse('OnMouseMove', end)
            mouse('OnMouseUp', end)
            check(d.SelectedCount == 3, 'registered rectangle events expand title-only crossing selection')
            verify_paste_drag_events(canvas, Groups, GroupStyle, check)
            report['passed'] = True
        finally:
            canvas.ActiveInteraction = None
            canvas.Document = previous
            d.Dispose()
    except Exception:
        report['passed'] = False
        report['error'] = traceback.format_exc()
    finally:
        OUTPUT.mkdir(parents=True, exist_ok=True)
        (OUTPUT / 'result.json').write_text(json.dumps(report, indent=2))
Rhino.RhinoApp.InvokeOnUiThread(System.Action(run))
