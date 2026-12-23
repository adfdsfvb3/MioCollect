// Rendering interface adapted from NativeMapTeleport (MIT). No gameplay actions.
using System.Numerics;
using System.Runtime.InteropServices;
using MioGame;
using MioModdingApi;
using MioModLoader;
using PolyHook2.Managed;

namespace MioCollect;

public sealed unsafe partial class CollectionMap : Mod
{
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void DrawMap(nint matrix,nint vp,nint ui,byte travel,float fade);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void DrawPair(nint self,nint other);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void MapUpdate(nint self,nint node,ulong info);
    private ManagedFunctionDetour<MapUpdate> updateHook=null!;
    private MapUpdate update=null!;
    private int held;
    private bool wasOpen,hasSave;
    private int errors;
    private ManagedFunctionDetour<DrawMap> mapHook=null!;
    private ManagedFunctionDetour<DrawPair> viewportHook=null!,immHook=null!;
    private DrawMap drawMap=null!;
    private DrawPair drawImm=null!,setRaster=null!;
    private PixelRect raster,mapRaster;
    private nint viewport,target;
    private Matrix4x4 map,ui;
    private uint frame,lastInput;
    private bool ready,drawing,logged,failed;
    private float alpha;
    private Progress tracker=null!;
    private KeybindOption visibility=null!,cycle=null!,next=null!,previous=null!,up=null!,down=null!;
    private ToggleOption active=null!,followMap=null!,pairEnabled=null!;
    private KeybindOption scope=null!;
    readonly ControlsState controls=new();
    private uint sampled=uint.MaxValue;
    private Vector2 mouseOrigin,mouseSize;
    private bool clicking;
    private Vector2 Pointer(){
        var p=Globals.input.mouse.pos;
        var pos=(new Vector2(p.x,p.y)-mouseOrigin)/mouseSize;
        return new(pos.X*1920,(1-pos.Y)*1080);
    }
    private void Sample(){
        if(sampled==Globals.game.frame)return;
        sampled=Globals.game.frame;
        ref var input=ref Globals.input.game;
        ref var pad=ref input.pad;
        ref var mouse=ref Globals.input.mouse;
        bool key=false,button=false,click=mouse.scroll.x!=0 || mouse.scroll.y!=0;
        for(int i=1;i<512;i++)if(input.kb.keys.keys.data[i].pressed){key=true;break;}
        for(int i=1;i<(int)Gamepad_button.Btn_leftx;i++)button|=pad.buttons.data[i].pressed;
        for(int i=1;i<(int)Mouse_button.Mouse_button_count;i++)click|=mouse.buttons.data[i].pressed;
        static float Norm(Vec_float_2 v)=>v.x*v.x+v.y*v.y;
        var old=controls.Current;
        controls.Detect(pad.connected,button,Math.Max(Norm(pad.left_joy_dir),Norm(pad.right_joy_dir)),
                        key,click,new(mouse.pos.x,mouse.pos.y));
        if(wasOpen && old!=controls.Current)Log("Hints "+controls.Current);
    }
    private string logFile="";
    private void Log(string message) {
        try { System.IO.File.AppendAllText(logFile,message+"\n"); } catch {}
    }
    public override void Initialize() {
        try {
            Directory.CreateDirectory(GetModConfigPath());
            logFile=Path.Combine(GetModConfigPath(),"status.log");
            System.IO.File.WriteAllText(logFile,"MioCollect 0.3.2\n");
            var check=RuntimeCompatibility.CheckEmbedded(typeof(CollectionMap).Assembly,Environment.ProcessPath,[
                RuntimeCompatibility.LoadedDependency.Capture("mio-mod-loader/MioBinds.dll",typeof(Game).Assembly),
                RuntimeCompatibility.LoadedDependency.Capture("mio-mod-loader/MioModLoader.dll",typeof(Mod).Assembly),
                RuntimeCompatibility.LoadedDependency.Capture("mio-mod-loader/PolyHook2.NET.dll",typeof(ManagedFunctionDetourFactory).Assembly),
                RuntimeCompatibility.LoadedDependency.Capture("mods/MioModdingApi/MioModdingApi.dll",typeof(ModMenu).Assembly)]);
            Log(check.Reason);
            if(!check.Supported)return;
            tracker=new();
            var page=ModMenu.RegisterMod(this,"全收集地图","同时按下两个扳机查看全图。左右摇杆可以像按钮一样向下按。");
            active=page.RegisterToggle("enabled","启用收集地图",true);
            followMap=page.RegisterToggle("followMap","改为跟随地图中心（默认跟随角色）",false);
            pairEnabled=page.RegisterToggle("triggerPair","同时按下 LT + RT 切换本区和全图",true);
            scope=page.RegisterKeybind("scope","本区 / 全图收集度",Key.Key_F3,Gamepad_button.Btn_none);
            visibility=page.RegisterKeybind("display","清单 / 简洁 / 隐藏 · 返回跟随",Key.Key_F6,Gamepad_button.Btn_leftstick);
            cycle=page.RegisterKeybind("filter","切换缺项类别 · 手柄长按切换全图",Key.Key_F7,Gamepad_button.Btn_rightstick);
            previous=page.RegisterKeybind("prev","清单上一页",Key.Key_F8,Gamepad_button.Btn_dpleft);
            next=page.RegisterKeybind("next","清单下一页",Key.Key_F9,Gamepad_button.Btn_dpright);
            up=page.RegisterKeybind("areaPrev","上个区域",Key.Key_F4,Gamepad_button.Btn_dpup);
            down=page.RegisterKeybind("areaNext","下个区域",Key.Key_F5,Gamepad_button.Btn_dpdown);
            drawMap=MapPass; drawImm=ImmPass; setRaster=ViewportPass; update=Update;
            var m=NativeMod.NativeModule.MemoryAddress;
            viewportHook=ManagedFunctionDetourFactory.CreateDetour(m+0xc890f0,setRaster,false);
            immHook=ManagedFunctionDetourFactory.CreateDetour(m+0x6759c0,drawImm,false);
            mapHook=ManagedFunctionDetourFactory.CreateDetour(m+0xa2dcd0,drawMap,false);
            updateHook=ManagedFunctionDetourFactory.CreateDetour(m+0x181670,update,false);
            if(!viewportHook.Hook() || !immHook.Hook() || !mapHook.Hook() || !updateHook.Hook())throw new InvalidOperationException("Map hooks unavailable");
            Log("Ready. Catalog "+tracker.All.Length);
        } catch(Exception ex){Fail(ex);}
    }
    private void Fail(Exception ex){failed=true;Log(ex.ToString());}
    private void Recover(Exception ex) {
        ready=false;held=0;controls.ResetMap();clicking=false;
        if(errors++<4)Log("Overlay recovered: "+ex);
    }
    private void Update(nint self,nint node,ulong packed) {
        bool consume=false,consumeClick=false,consumeZoom=false;
        try {
            var info=*(Ui_update_info*)&packed;
            if(!failed && self==(nint)Globals.game.map.d){
                if(!Open()){held=0;wasOpen=false;controls.ResetMap();clicking=false;}
                else if(info.handle_inputs && wasOpen) {
                    static bool Down(KeybindOption k)=>k.WasPressed || k.IsDown;
                    Sample();
                    ref var gameInput=ref Globals.input.game;
                    var left=gameInput.mouse.buttons.data[(int)Mouse_button.Mouse_left];
                    var hit=mouseSize.X>0 && mouseSize.Y>0?ControlsState.Hit(Pointer(),tracker.Mode==2):0;
                    if(left.pressed)clicking=hit!=0 && !controls.PadHints;
                    consumeClick=clicking;
                    int clicked=clicking && left.pressed?hit:0;
                    if(!left.down)clicking=false;
                    static bool Trigger(Input_btn b)=>b.down || b.pressed || b.value>=.55f;
                    bool pair=pairEnabled.Value && gameInput.pad.connected;
                    bool chord=controls.TriggerPair(
                        pair && Trigger(gameInput.pad.buttons.data[(int)Gamepad_button.Btn_lefttrigger]),
                        pair && Trigger(gameInput.pad.buttons.data[(int)Gamepad_button.Btn_righttrigger]));
                    consumeZoom=controls.BlockingZoom;
                    bool useHold=scope.Button==Gamepad_button.Btn_none && gameInput.pad.connected &&
                        cycle.Button>Gamepad_button.Btn_none && cycle.Button<Gamepad_button.Btn_count;
                    var btn=useHold?gameInput.pad.buttons.data[(int)cycle.Button]:default;
                    if(!useHold)controls.Cancel();
                    int gesture=controls.Gesture(btn.pressed,btn.down,Environment.TickCount64);
                    int input=(Down(visibility)?1:0)|(Down(cycle) && !(btn.down||btn.pressed)?2:0)|(Down(previous)?4:0)|
                              (Down(next)?8:0)|(Down(up)?16:0)|(Down(down)?32:0)|(Down(scope)?64:0);
                    int pressed=chord?64:clicked!=0?clicked:gesture!=0?gesture:input & ~held;
                    if(clicked!=0 || (pressed&~2)!=0)controls.Cancel();
                    held=input;
                    consume=(input&60)!=0;
                    if(pressed!=0){
                        tracker.Input(pressed);
                        Log($"Panel {tracker.Mode}, {tracker.Area}, {tracker.Filter}, page {tracker.Page+1}, device={controls.Current}, key={pressed}, pair={chord}");
                    }
                }
            }
        }catch(Exception ex){Recover(ex);}
        if(!consume && !consumeClick && !consumeZoom){updateHook.Trampoline!(self,node,packed);return;}
        // D-pad shortcuts should not pan the map out from under the selection.
        // Only mask our bound directions for this map callback. Leave the stick alone.
        ref var pad=ref Globals.input.game.pad;
        var old=pad.buttons;
        ref var mouseLeft=ref Globals.input.game.mouse.buttons.data[(int)Mouse_button.Mouse_left];
        var oldLeft=mouseLeft;
        try {
            if(consumeZoom){
                pad.buttons.data[(int)Gamepad_button.Btn_lefttrigger]=default;
                pad.buttons.data[(int)Gamepad_button.Btn_righttrigger]=default;
            }
            if(consumeClick)mouseLeft=default;
            if(consume)for(int i=(int)Gamepad_button.Btn_dpdown;i<=(int)Gamepad_button.Btn_dpup;i++){
                var button=(Gamepad_button)i;
                if(button==previous.Button || button==next.Button || button==up.Button || button==down.Button)
                    pad.buttons.data[i]=default;
            }
            updateHook.Trampoline!(self,node,packed);
        }finally{if(consume || consumeZoom)pad.buttons=old;if(consumeClick)mouseLeft=oldLeft;}
    }
    private bool Open() {
        if(failed || !active.Value)return false;
        ref var game=ref Globals.game;
        if(game.current_menu!=Game.Kind_menu.Tab_menu || game.next_menu!=Game.Kind_menu.None || game.map.n==null)return false;
        var bg=game.map.d;
        return bg!=null && bg->mode==Map_background.Map_mode.Mode_map && bg->status==Ui_element.Status.Shown && !bg->marker_edit_mode && bg->fade>.1f;
    }
    private void ViewportPass(nint self,nint rect) {
        if(!failed && tracker!=null && active.Value){try{Sample();}catch(Exception ex){Recover(ex);}}
        if(rect!=0){int* p=(int*)rect;raster=new(p[0],p[1],p[2],p[3]);}
        viewportHook.Trampoline!(self,rect);
    }
    private static nint Target() {
        var list=Globals.gfx.current_rts;
        if(list.count==0 || list.count>16 || list.data.data==null)return 0;
        return (nint)((Gfx_RT_info*)list.data.data)[0].tex;
    }
    private static Matrix4x4 Matrix(Mat_float_4_4 m)=>Matrix4x4.Transpose(*(Matrix4x4*)&m);
    private void MapPass(nint matrix,nint vp,nint uiMatrix,byte travel,float fade) {
        ready=false;
        bool capture=false;
        try {
            if(travel==0 && fade>.1f && matrix!=0 && uiMatrix!=0 && vp!=0 && Open()){
                viewport=vp;target=Target();
                map=Matrix(*(Mat_float_4_4*)matrix);
                ui=Matrix(*(Mat_float_4_4*)uiMatrix);
                capture=target!=0;
                alpha=fade;
            }
        }catch(Exception ex){Recover(ex);}
        mapHook.Trampoline!(matrix,vp,uiMatrix,travel,fade);
        if(!capture || !raster.IsValid)return;
        try {
            uint now=Globals.game.frame;
            bool entering=!wasOpen || unchecked(now-frame)>2;
            if(entering){tracker.Reopen();controls.ResetMap();clicking=false;held=0;wasOpen=true;hasSave=false;centerArea="";}
            frame=now; mapRaster=raster;
            var room=Globals.game.current_zone_id;
            string id=room.size is >0 and <=128 && room.data.data!=null?
                System.Text.Encoding.UTF8.GetString((byte*)room.data.data,(int)room.size):"";
            string region=followMap.Value?"":tracker.Locate(id);
            usingCenter=region=="";
            if(usingCenter)TrackCenter();
            else tracker.Follow(region);
            if(entering || !hasSave || unchecked(now-lastInput)>=15){
                lastInput=now;hasSave=tracker.Read();
            }
            if(entering)Log($"Map {tracker.Area} {tracker.Acquired}/{tracker.Scope.Length}, zone={id}, center={usingCenter}, device={controls.Current}");
            ready=hasSave && tracker.Scope.Length!=0;
        }catch(Exception ex){Recover(ex);}
    }
    private void ImmPass(nint self,nint vp) {
        Imm* appended=null;
        uint lines=0,texts=0;
        try {
            fixed(Imm* imm=&Globals.game.imm)
            if(ready && vp==viewport && self==(nint)imm && !drawing && frame==Globals.game.frame && raster.IsValid && Open() && Target()==target) {
                ready=false;drawing=true;
                appended=imm;lines=imm->world_lines.count;texts=imm->world_texts.count;
                var screen=(Viewport*)vp;
                var parent=screen->parent_window;
                mouseOrigin=new(screen->pos.x,screen->pos.y);
                mouseSize=new(screen->region_dim.x,screen->region_dim.y);
                if(parent.item!=null && parent.item->gen==parent.gen && (Globals.gui.disabled || Globals.gui.game)){
                    var window=parent.item->data.dim;
                    mouseOrigin=new((window.x-screen->region_dim.x)/2,(window.y-screen->region_dim.y)/2);
                }
                Render(imm,screen);
                if(!logged)Log($"Rendered lines={imm->world_lines.count-lines} texts={imm->world_texts.count-texts}");
                logged=true;
            }
        }catch(Exception ex){Recover(ex);}
        try {immHook.Trampoline!(self,vp);}
        finally {
            if(appended!=null) {
                appended->world_lines.count=lines;
                try{appended->world_texts.resize(texts);}catch(Exception ex){Recover(ex);}
                drawing=false;
            }
        }
    }
}
