"""Disposable native title workflow; accepts the exact candidate assembly.

The caller isolates settings/startup hooks. Never replaces the working canvas.
"""
def verify_gh1(assembly, output):
    import clr, System
    from pathlib import Path
    from Grasshopper.Kernel import GH_Document, GH_DocumentIO, GH_DocumentObject
    from Grasshopper.Kernel.Special import GH_Group
    from Grasshopper.Kernel.Parameters import Param_Curve
    from Eto.Forms import Control
    from System.Drawing import PointF
    flags=System.Reflection.BindingFlags
    groups=assembly.GetType('Margin.Native.Groups',True)
    attach=groups.GetMethod('Attach',System.Array[System.Type]([clr.GetClrType(GH_Document)]))
    style_method=groups.GetMethod('Style')
    factory=assembly.GetType('Margin.Native.GroupEditor',True).GetMethod('CreateDialog',flags.Static|flags.NonPublic)
    rename=clr.GetClrType(GH_DocumentObject).GetMethod('Menu_NickNameChanged',flags.Instance|flags.NonPublic)
    docs=[];dialogs=[];checks=[]
    def check(value,name):
        checks.append({'name':name,'passed':bool(value)})
        assert value,name
    def args(*values):return System.Array[System.Object](values)
    def style(g):return style_method.Invoke(None,args(g))
    def edit(g):
        dialog=factory.Invoke(None,args(g));dialogs.append(dialog);return dialog
    def field(dialog,id):return dialog.FindChild(clr.GetClrType(Control),id)
    def native_name(g,name):rename.Invoke(g,args(None,name))
    def title(g):return g.Attributes.GetType().GetProperty('TitleRegion',flags.Instance|flags.NonPublic).GetValue(g.Attributes)
    def save_name(g,name,visible=True):
        dialog=edit(g);field(dialog,'group-name').Text=name
        field(dialog,'group-show-title').Checked=visible
        dialog.DefaultButton.PerformClick()
    try:
        d=GH_Document();docs.append(d);attach.Invoke(None,args(d))
        child=Param_Curve();child.CreateAttributes();child.Attributes.Pivot=PointF(300,300);d.AddObject(child,False)
        g=GH_Group();g.NickName='Group';g.AddObject(child.InstanceGuid);d.AddObject(g,False)
        snapshot=groups.GetMethod('Snapshot',System.Array[System.Type]([clr.GetClrType(GH_Document)])).Invoke(None,args(d))
        entry=next(e for e in snapshot.Items if e.Id==str(g.InstanceGuid))
        start=next(m for m in groups.GetMethods() if m.Name=='BeginEdit' and len(m.GetParameters())==4)
        editor=start.Invoke(None,args(d,snapshot.Document,entry.Id,entry.Revision))
        initial=assembly.GetType('Margin.Native.GroupStyle',True).GetMethod('Parse').Invoke(None,args('{"Fill":"#253E56","Opacity":85,"Designed":true}'))
        editor.Save('Group',initial,False)
        save_name(g,'Group');full=g.Attributes.Bounds
        check(not title(g).IsEmpty,'default Group title has a clickable heading')
        dialog=edit(g)
        check(field(dialog,'group-name').Text=='Group','default title is editable text')
        field(dialog,'group-name').Text='';dialog.DefaultButton.PerformClick()
        compact=g.Attributes.Bounds
        check(not g.NickName and title(g).IsEmpty and compact.Top>full.Top,'deleting Group removes title and header space')
        check(style(g).Appearance.ShowTitle,'blank text does not turn off the title preference')
        native_name(g,'Native name')
        check(g.NickName=='Native name' and not title(g).IsEmpty,'native menu can name a cleared group')
        d.UndoServer.PerformUndo();check(not g.NickName and title(g).IsEmpty,'native undo restores a blank heading')
        d.UndoServer.PerformRedo();check(g.NickName=='Native name' and not title(g).IsEmpty,'native redo restores a named heading')
        save_name(g,'Native name',False)
        check(not style(g).Appearance.ShowTitle and title(g).IsEmpty,'explicit hide preserves the name')
        native_name(g,'Renamed')
        check(style(g).Appearance.ShowTitle and not title(g).IsEmpty,'native menu rename reveals an explicitly hidden title')
        d.UndoServer.PerformUndo();check(g.NickName=='Native name' and not style(g).Appearance.ShowTitle and title(g).IsEmpty,'native undo restores deliberate hiding')
        d.UndoServer.PerformRedo();check(g.NickName=='Renamed' and not title(g).IsEmpty,'native redo reveals the renamed title')
        path=str(Path(output)/'title-roundtrip.gh');Path(output).mkdir(parents=True,exist_ok=True)
        check(GH_DocumentIO(d).SaveQuiet(path),'renamed title saves')
        io=GH_DocumentIO();check(io.Open(path),'renamed title reopens');docs.append(io.Document);attach.Invoke(None,args(io.Document))
        restored=io.Document.FindObject(g.InstanceGuid,True)
        check(restored.NickName=='Renamed' and not title(restored).IsEmpty,'revealed native name survives save and reopen')
        save_name(g,'',False)
        dialog=edit(g);field(dialog,'group-name').Text='Truss'
        check(field(dialog,'group-show-title').Checked==True,'typing in Margin editor enables a hidden title')
        dialog.DefaultButton.PerformClick();check(g.NickName=='Truss' and not title(g).IsEmpty,'Margin editor saves and displays the typed name')
        dialog=edit(g);field(dialog,'group-name').Text='';dialog.DefaultButton.PerformClick()
        check(title(g).IsEmpty and g.Attributes.Bounds==compact,'clearing the name again leaves no placeholder or reserved space')
        check(GH_DocumentIO(d).SaveQuiet(path),'blank title saves')
        io=GH_DocumentIO();check(io.Open(path),'blank title reopens');docs.append(io.Document);attach.Invoke(None,args(io.Document))
        restored=io.Document.FindObject(g.InstanceGuid,True)
        check(not restored.NickName and title(restored).IsEmpty,'blank title stays blank after save and reopen')
        return {'passed':True,'checks':checks,'assembly':assembly.Location,'mvid':str(assembly.ManifestModule.ModuleVersionId)}
    finally:
        for dialog in reversed(dialogs):dialog.Dispose()
        for d in reversed(docs):d.Dispose()


def verify_gh2(assembly, output):
    import clr, System
    from pathlib import Path
    from Grasshopper2.Doc import Document, DocumentIO, FileContents, IDocumentObject
    from Grasshopper2.Parameters.Standard import NumberParameter
    from Grasshopper2.UI.Skinning import Shape
    from Grasshopper2.Undo import VerbNoun
    from Grasshopper2.Undo.Actions import RenameAction
    from Eto.Drawing import PointF
    from Eto.Forms import Control
    flags=System.Reflection.BindingFlags
    groups=assembly.GetType('Margin.Native.Groups',True)
    factory=assembly.GetType('Margin.Native.GroupEditor',True).GetMethod('CreateDialog',flags.Static|flags.NonPublic)
    docs=[];dialogs=[];checks=[]
    def check(value,name):
        checks.append({'name':name,'passed':bool(value)})
        assert value,name
    def args(*values):return System.Array[System.Object](values)
    def call(name,*values):
        method=next(m for m in groups.GetMethods() if m.Name==name and len(m.GetParameters())==len(values))
        return method.Invoke(None,args(*values))
    def edit(g):
        dialog=factory.Invoke(None,args(g));dialogs.append(dialog);return dialog
    def field(dialog,id):return dialog.FindChild(clr.GetClrType(Control),id)
    def height(g):
        for child in g.Content:child.Attributes.Layout(Shape.Default)
        g.Attributes.Layout(Shape.Default)
        return g.Attributes.Bounds.Height
    def save_name(g,name,visible=True):
        dialog=edit(g);field(dialog,'group-name').Text=name;field(dialog,'group-show-title').Checked=visible
        dialog.DefaultButton.PerformClick()
    def native_name(g,name):
        g.Document.Undo.Do(VerbNoun('Rename','Group'),RenameAction(g))
        g.UserName=name;g.ExpireDisplay()
    try:
        d=Document.NewInertDocument();docs.append(d);call('Attach',d)
        member=NumberParameter();d.Objects.Add(member,PointF(300,300))
        g=d.Methods.GroupObjects(System.Array[IDocumentObject]([member]),'Group',None,None)
        call('Attach',d)
        snapshot=call('Snapshot',d);entry=next(e for e in snapshot.Items if e.Id==str(g.InstanceId))
        initial=assembly.GetType('Margin.Native.GroupStyle',True).GetMethod('Parse').Invoke(None,args('{"Fill":"#253E56","Opacity":85,"Designed":true}'))
        call('BeginEdit',d,snapshot.Document,entry.Id,entry.Revision).Save('Group',initial,False)
        full=height(g)
        dialog=edit(g);check(field(dialog,'group-name').Text=='Group','GH2 default title is editable text')
        field(dialog,'group-name').Text='';dialog.DefaultButton.PerformClick();compact=height(g)
        check(not g.UserName and compact<full and call('Style',g).Appearance.ShowTitle,'GH2 clearing Group removes its header while keeping the title option')
        native_name(g,'Native name');check(height(g)==full,'GH2 native rename reveals a cleared title')
        d.Undo.Undo();check(not g.UserName and height(g)==compact,'GH2 native undo restores blank heading')
        d.Undo.Redo();check(g.UserName=='Native name' and height(g)==full,'GH2 native redo restores title')
        save_name(g,'Native name',False);check(height(g)==compact,'GH2 explicitly hidden named title has no header')
        native_name(g,'Renamed');check(call('Style',g).Appearance.ShowTitle and height(g)==full,'GH2 native rename reveals a hidden title')
        d.Undo.Undo();check(g.UserName=='Native name' and not call('Style',g).Appearance.ShowTitle and height(g)==compact,'GH2 undo restores deliberately hidden name')
        d.Undo.Redo();check(g.UserName=='Renamed' and height(g)==full,'GH2 redo reveals new name')
        save_name(g,'',False);dialog=edit(g);field(dialog,'group-name').Text='Truss'
        check(field(dialog,'group-show-title').Checked,'GH2 typing in Margin editor enables a hidden title')
        dialog.DefaultButton.PerformClick();check(g.UserName=='Truss' and height(g)==full,'GH2 Margin editor saves visible name')
        dialog=edit(g);field(dialog,'group-name').Text='';dialog.DefaultButton.PerformClick()
        check(not g.UserName and height(g)==compact,'GH2 clearing editor name leaves no placeholder or header')
        Path(output).mkdir(parents=True,exist_ok=True);path=str(Path(output)/'title-roundtrip.ghz')
        check(DocumentIO(d,False,False,False,False).Save(path,FileContents.All),'GH2 blank title saves')
        reader=DocumentIO(None,False,False,False,False)
        check(reader.Open(path),'GH2 blank title reopens');docs.append(reader.Document);call('Attach',reader.Document)
        restored=reader.Document.Objects.FindGroup(g.InstanceId)
        check(restored is not None and not restored.UserName and height(restored)==compact,'GH2 blank title keeps compact layout after reopening')
        return {'passed':True,'checks':checks,'assembly':assembly.Location,'mvid':str(assembly.ManifestModule.ModuleVersionId)}
    finally:
        for dialog in reversed(dialogs):dialog.Dispose()
        for doc in reversed(docs):doc.Close()
