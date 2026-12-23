using MioCollect;

static class Checks
{
    static void Require(bool ok,string message){
        if(!ok)throw new InvalidOperationException(message);
    }
    static void Main(){
        var t=new Progress();
        Require(t.ById.Count==255 && t.Areas.Distinct().Count()==19 && t.All.Count(i=>i.Face>=0)==252,"catalog");
        int total=0;
        foreach(var area in t.Areas){
            t.Follow(area);
            Require(t.Area==area && t.Filter=="全部" && t.Page==0 && t.Acquired==0,"switch");
            total+=t.Scope.Length;
            Require(t.Missing.Length==t.Scope.Length && t.Missing.All(i=>i.Area==area),"scope");
            t.Input(4);
            Require(t.Page==t.Pages-1,"previous");
            t.Input(8);
            Require(t.Page==0,"next");
            t.Input(2);
            Require(t.Filter!="全部" && t.Missing.Length>0 && t.Missing.All(i=>i.Group==t.Filter),"filter");
            foreach(var item in t.Missing)item.Done=true;
            t.Update();
            Require(t.Filter=="全部" && t.Missing.All(i=>!i.Done) && t.Acquired+t.Missing.Length==t.Scope.Length,"after pickup");
            foreach(var item in t.Scope)item.Done=true;
            t.Update();
            t.Input(2);t.Input(8);
            Require(t.Missing.Length==0 && t.Page==0 && t.Acquired==t.Scope.Length,"complete");
            t.Input(1);Require(t.Mode==0,"compact");
            t.Input(1);Require(t.Mode==2,"hide");
            t.Input(1);Require(t.Mode==1,"restore");
            t.Input(1);t.Input(1);t.Reopen();t.Follow(area);
            Require(t.Mode==1 && !t.Manual && t.Missing.Length==0,"reopen");
        }
        Require(total==255,"region partition");
        t.Input(32);t.Follow(t.Areas[2]);
        Require(t.Manual && t.Area==t.Areas[0],"manual wrap");
        t.Input(16);
        Require(t.Area==t.Areas[^1],"previous area");
        t.Input(1);t.Follow(t.Areas[2]);
        Require(!t.Manual && t.Area==t.Areas[2] && t.Mode==1,"return to center");
        Console.WriteLine("PASS: 19 regions, 255 entries, 252 positions, filters, paging, complete areas, hide/restore, follow");
    }
}
