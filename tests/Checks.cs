using MioCollect;

static class Checks
{
    static void Require(bool ok,string message){
        if(!ok)throw new InvalidOperationException(message);
    }
    static void Main(){
        var t=new Progress();
        Require(t.ById.Count==255 && t.Areas.Distinct().Count()==19 && t.All.Count(i=>i.Face>=0)==252,"catalog");
        Require(t.Locate("st_tube_factory_C1")=="制造厂" && t.Locate("ST_TUBE_TEST")=="储藏库" &&
                t.Locate("unknown")=="","room precedence");
        t.Follow("制造厂");
        t.Input(64);
        Require(t.Global && t.Missing.Length==255 && t.Pages==32 && !t.Manual,"world");
        t.Input(8);t.Follow("安港");
        Require(t.Area=="全图" && t.Page==1 && t.Home=="安港","world stable");
        t.Input(2);Require(t.Missing.All(i=>i.Group==t.Filter),"world filter");
        t.Input(64);
        Require(!t.Global && t.Area=="安港" && t.Page==0 && t.Filter=="全部","home");
        t.Input(64);t.Input(32);
        Require(!t.Global && t.Manual && t.Area=="钟塔","manual from world");
        t.Input(64);t.Reopen();
        Require(!t.Global && !t.Manual,"reopen regional");
        var c=new ControlsState();
        void Detect(bool button=false,bool key=false,int x=0,float stick=0,bool connected=true)=>
            c.Detect(connected,button,stick,key,false,new(x,0));
        Detect(key:true);Detect(x:1);
        Require(c.Current==Device.Keyboard,"idle pad and mouse jitter");
        Detect(x:14);Detect(x:14,stick:.005f);
        Require(c.Current==Device.Mouse && !c.PadHints,"mouse keeps F keys");
        Detect(x:14,button:true);
        Require(c.Current==Device.Pad && c.PadHints,"pad press");
        Detect(x:14,key:true);Require(c.Current==Device.Keyboard,"keyboard");
        Detect(x:14,stick:.5f);Require(c.Current==Device.Pad,"stick");
        Detect(x:14,connected:false);Require(c.Current==Device.Keyboard,"disconnect");
        Require(c.Gesture(true,true,0)==0 && c.Gesture(false,false,190)==2,"tap");
        Require(c.Gesture(true,true,300)==0 && c.Gesture(false,true,800)==64 &&
            c.Gesture(false,true,900)==0 && c.Gesture(false,false,910)==0,"hold once");
        Require(!c.TriggerPair(true,false) && !c.BlockingZoom,"LT alone zooms");
        Require(c.TriggerPair(true,true) && c.PadHints && c.BlockingZoom,"chord");
        Require(!c.TriggerPair(true,true) && !c.TriggerPair(false,true) && c.BlockingZoom,"hold and stagger");
        Require(!c.TriggerPair(true,true) && !c.TriggerPair(false,false) && !c.BlockingZoom,"must release both");
        Require(!c.TriggerPair(false,true) && !c.BlockingZoom && c.TriggerPair(true,true),"RT first");
        c.ResetMap();
        Require(!c.BlockingZoom && c.TriggerPair(true,true),"simultaneous triggers");
        c.ResetMap();
        Require(ControlsState.Hit(new(462,104),false)==64 && ControlsState.Hit(new(794,68),false)==32 &&
                ControlsState.Hit(new(960,104),false)==1 && ControlsState.Hit(new(960,83),true)==1 &&
                ControlsState.Hit(new(960,540),false)==0,"click bounds");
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
        t.Input(64);Require(t.Acquired==255 && t.Missing.Length==0,"world clear");t.Input(64);
        t.Input(32);t.Follow(t.Areas[2]);
        Require(t.Manual && t.Area==t.Areas[0],"manual wrap");
        t.Input(16);
        Require(t.Area==t.Areas[^1],"previous area");
        t.Input(1);t.Follow(t.Areas[2]);
        Require(!t.Manual && t.Area==t.Areas[2] && t.Mode==1,"return to center");
        Console.WriteLine("PASS: LT+RT, input devices, mouse targets, long press, world, room tracking, 19 regions, 255 entries, 252 positions, filters, paging, complete areas, hide/restore, follow");
    }
}
