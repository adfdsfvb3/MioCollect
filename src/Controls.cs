using System.Numerics;

namespace MioCollect;

internal enum Device { Keyboard, Mouse, Pad }

internal sealed class ControlsState {
    internal Device Current { get; private set; }
    internal bool PadHints=>Current==Device.Pad;
    internal const long HoldMs=480;
    long? started;
    bool fired,stickEngaged;
    Vector2? mouseOrigin;
    internal void Detect(bool connected,bool padPressed,float stickSquared,bool keyPressed,
                         bool clickedOrScrolled,Vector2 mouse){
        bool moved=mouseOrigin.HasValue && Vector2.DistanceSquared(mouseOrigin.Value,mouse)>=9;
        if(mouseOrigin==null || moved || clickedOrScrolled)mouseOrigin=mouse;
        bool stick=connected && stickSquared>(stickEngaged?.04f:.09f);
        if(!connected && Current==Device.Pad)Current=Device.Keyboard;
        if(clickedOrScrolled)Current=Device.Mouse;
        else if(keyPressed)Current=Device.Keyboard;
        else if(moved)Current=Device.Mouse;
        else if(connected && (padPressed || (stick && !stickEngaged)))Current=Device.Pad;
        stickEngaged=stick;
    }
    // A chord stays latched until BOTH triggers are released, including staggered releases.
    internal bool BlockingZoom { get; private set; }
    internal bool TriggerPair(bool left,bool right){
        if(!left && !right)BlockingZoom=false;
        if(BlockingZoom || !left || !right)return false;
        Current=Device.Pad;
        BlockingZoom=true;
        return true;
    }
    internal void ResetMap(){
        Cancel();
        BlockingZoom=false;
    }
    internal void Cancel(){started=null;fired=false;}
    internal int Gesture(bool pressed,bool down,long now){
        if(pressed && !started.HasValue){started=now;fired=false;}
        if(!started.HasValue)return 0;
        bool longPress=now-started.Value>=HoldMs;
        int action=fired?0:longPress?64:down?0:2;
        if(longPress)fired=true;
        if(!down)Cancel();
        return action;
    }
    internal static readonly int[] MouseActions=[64,16,32,1,2,4,8];
    internal static float ButtonX(int i)=>960+(i-3)*166;
    internal static int Hit(Vector2 p,bool hidden){
        if(!float.IsFinite(p.X+p.Y) || MathF.Abs(p.Y-85)>41)return 0;
        if(hidden)return MathF.Abs(p.X-960)<=158?1:0;
        for(int i=0;i<MouseActions.Length;i++)
            if(MathF.Abs(p.X-ButtonX(i))<=75)return MouseActions[i];
        return 0;
    }
}
