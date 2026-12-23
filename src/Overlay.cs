// Native Imm drawing adapted from NativeMapTeleport (MIT).
using System.Numerics;
using MioGame;
using MioModdingApi;

namespace MioCollect;

public sealed unsafe partial class CollectionMap
{
    const float Width=4366.54004f;
    static readonly Vector3 Gold=new(1,.81f,.38f), Mint=new(.52f,1,.90f), White=new(.94f,.97f,1);
    static Vector3 Color(Item i)=>i.Group switch {
        "护符" or "扩容" =>new(.56f,.84f,1),
        "核心" or "蜡烛" or "序列号" or "钥匙"=>Gold,
        "首领" or "镀层" or "遗产"=>new(1,.54f,.48f),
        "网络点" or "监管者" or "能力"=>Mint,
        _=>new(.89f,.71f,1)
    };
    void Label(Imm* imm,float x,float y,string value,float size,Vector3 color,bool center=false) {
        Imm_txt_params style=new() {
            font=Font.ZHS_NotoSansSC_Light,font_size=size,text_align=center?H_alignment.Center:H_alignment.Left,
            max_width=1680,anchor_alignment=(center?Anchor_flags.H_center:Anchor_flags.Left)|Anchor_flags.V_center,
            lang=Language.ZH_S,color=new(){x=color.X,y=color.Y,z=color.Z},alpha=alpha,
            outline_width=0,outline_color=default,bg_color=new(){x=.006f,y=.012f,z=.019f,w=.93f}
        };
        Vec_float_2 p=new(){x=x,y=y};
        var text=(delegate* unmanaged[Cdecl]<Imm*,ulong,MioGame.String*,Imm_txt_params*,void>)
            (nuint)(NativeMod.NativeModule.MemoryAddress+0x679810);
        text(imm,*(ulong*)&p,StringAllocator.GetMioString(value),&style);
    }
    bool Project(Item i,out Vector2 best) {
        best=default;
        if(i.Face<0)return false;
        var pt=i.Map;
        ref var md=ref Globals.map_data;
        if(md.faces.data.data!=null && md.faces.count==1241 && (uint)i.Face<md.faces.count &&
            (((Face*)md.faces.data.data)[i.Face].flags & 0x100)!=0)
            pt.X+=(3-Globals.game.save.halyn_align.configuration_discrete)%3*(Width/3);
        if(MathF.Abs(map.M11)<1e-7f)return false;
        float origin=MathF.Round((-map.M14/map.M11-pt.X)/Width);
        float dist=float.MaxValue;
        for(int k=-1;k<=1;k++){
            if(!MapCoordinates.TryProject(map,ui,new(pt.X+(origin+k)*Width,pt.Y,0),out var ndc))continue;
            var p=mapRaster.NdcToPixel(ndc);
            if(!raster.Contains(p) || ndc.LengthSquared()>=dist)continue;
            best=p;dist=ndc.LengthSquared();
        }
        return dist<float.MaxValue;
    }
    Vec_float_4 World(Vector2 pixel,Matrix4x4 inverse) {
        var q=Vector4.Transform(new Vector4(raster.PixelToNdc(pixel),.5f,1),inverse);
        q/=q.W;
        return new(){x=q.X,y=q.Y,z=q.Z,w=1};
    }
    void Line(Imm* imm,Vector2 a,Vector2 b,Vector3 c,float thickness,Matrix4x4 inverse) {
        var s=World(a,inverse);var e=World(b,inverse);
        if(!float.IsFinite(s.x+s.y+s.z+e.x+e.y+e.z))return;
        imm->world_lines.push(new Imm_line {start=s,end=e,width_pixel=thickness,
            color=new(){x=c.X,y=c.Y,z=c.Z,w=alpha}});
    }
    void Pin(Imm* imm,Vector2 p,Item i,bool focus,int number,Matrix4x4 inv) {
        var color=focus?Gold:Vector3.Lerp(Color(i),White,.12f);
        float scale=Math.Clamp(raster.Height/1080,.8f,2.5f);
        float radius=(focus?20:12)*scale;
        Vector2 a=new(radius,0),b=new(0,radius);
        for(int j=0;j<2;j++) {
            float w=(j==0?5:2.6f)*scale;
            Vector3 c=j==0?new(.04f,.07f,.1f):color;
            Line(imm,p-a,p-b,c,w,inv);Line(imm,p-b,p+a,c,w,inv);
            Line(imm,p+a,p+b,c,w,inv);Line(imm,p+b,p-a,c,w,inv);
        }
        if(number>0){
            var pos=MapCoordinates.ImmAnchor(p,raster);
            Label(imm,pos.X,pos.Y,number.ToString(),17,Gold,true);
            return;
        }
        Line(imm,p-a*.27f,p+a*.27f,color,4*scale,inv);
        if(focus)Line(imm,p-b*.27f,p+b*.27f,color,3*scale,inv);
    }
    static string Shortcut(KeybindOption opt,bool controller) {
        string key=opt.Key switch {
            Key.Key_pg_up=>"PgUp",Key.Key_pg_down=>"PgDn",Key.Key_dummy=>"",
            _=>opt.Key.ToString().Replace("Key_","")};
        string pad=opt.Button switch {
            Gamepad_button.Btn_leftstick=>"按下左摇杆",Gamepad_button.Btn_rightstick=>"按下右摇杆",
            Gamepad_button.Btn_dpup=>"十字上",Gamepad_button.Btn_dpdown=>"十字下",
            Gamepad_button.Btn_dpleft=>"十字左",Gamepad_button.Btn_dpright=>"十字右",
            Gamepad_button.Btn_none=>"",_=>opt.Button.ToString().Replace("Btn_","").ToUpperInvariant()};
        if(key=="" && opt.MouseButton!=Mouse_button.Mouse_none)key=opt.MouseButton switch {
            Mouse_button.Mouse_left=>"鼠标左键",Mouse_button.Mouse_right=>"鼠标右键",
            Mouse_button.Mouse_middle=>"鼠标中键",Mouse_button.Mouse_forward=>"鼠标前进",
            Mouse_button.Mouse_back=>"鼠标后退",_=>"鼠标"};
        if(key=="" && pad=="")return "未绑定";
        return (controller && pad!="") || key==""?pad:key;
    }
    void Controls(Imm* imm,Matrix4x4 inv){
        string display=tracker.Manual?"恢复跟随":tracker.Mode==1?"简洁模式":"隐藏清单";
        string toggle=tracker.Global?"返回本区":"全图收集度";
        bool pad=controls.PadHints;
        if(!pad){
            // Keep identical shortcuts and hit areas when alternating between mouse and keyboard.
            int hover=ControlsState.Hit(Pointer(),false);
            foreach(int action in ControlsState.MouseActions){
                var (binding,caption)=action switch {
                    64=>(scope,toggle),16=>(up,"上个区域"),32=>(down,"下个区域"),
                    1=>(visibility,display),2=>(cycle,"切换类别"),
                    4=>(previous,"上一页"),8=>(next,"下一页"),
                    _=>throw new InvalidOperationException("Missing shortcut")
                };
                float x=ControlsState.ButtonX(Array.IndexOf(ControlsState.MouseActions,action));
                bool over=hover==action && controls.Current==Device.Mouse;
                string key=binding.Key==MioGame.Key.Key_dummy && binding.MouseButton==Mouse_button.Mouse_none?
                    "左键":Shortcut(binding,false);
                Label(imm,x,104,$"   {key}   ",22,over?Mint:Gold,true);
                Label(imm,x,68,$"  {caption}  ",20,over?Mint:White,true);
            }
            if(controls.Current==Device.Mouse)
                Label(imm,1580,85,"  左键点击  ",18,White,true);
            return;
        }
        void Key(float x,string button,string action) {
            Label(imm,x,105,$"  {button}  ",22,Gold,true);
            Label(imm,x,68,$"  {action}  ",20,White,true);
        }
        void Pair(float x,KeybindOption a,KeybindOption b,bool vertical,string action){
            bool standard=pad && (vertical?
                a.Button==Gamepad_button.Btn_dpup && b.Button==Gamepad_button.Btn_dpdown:
                a.Button==Gamepad_button.Btn_dpleft && b.Button==Gamepad_button.Btn_dpright);
            if(!standard){
                Key(x,Shortcut(a,pad)+" / "+Shortcut(b,pad),action);
                return;
            }
            // The game's Chinese font has no direction arrows. Draw the D-pad in pixels.
            var p=raster.NdcToPixel(new((x-88)/960-1,105f/540-1));
            float scale=raster.Height/1080;
            Vector2 h=new(15*scale,0),v=new(0,15*scale);
            var axis=vertical?v:h;
            var off=vertical?h:v;
            Line(imm,p-h,p+h,new(.02f,.04f,.06f),15*scale,inv);
            Line(imm,p-v,p+v,new(.02f,.04f,.06f),15*scale,inv);
            Line(imm,p-off,p+off,new(.48f,.52f,.58f),9*scale,inv);
            Line(imm,p-axis,p+axis,Gold,10*scale,inv);
            Key(x,vertical?"十字键 上下":"十字键 左右",action);
        }
        Key(455,Shortcut(visibility,pad),display);
        Key(705,Shortcut(cycle,pad),"切换缺项类别");
        string scopeKey=pairEnabled.Value?"LT + RT 同按":scope.Button==Gamepad_button.Btn_none && cycle.Button!=Gamepad_button.Btn_none?
            "长按 "+(cycle.Button==Gamepad_button.Btn_rightstick?"右摇杆":cycle.Button==Gamepad_button.Btn_leftstick?"左摇杆":Shortcut(cycle,true)):
            Shortcut(scope,pad);
        Key(960,scopeKey,toggle);
        Pair(1215,up,down,true,"切换区域");
        Pair(1465,previous,next,false,"清单翻页");

    }
    void Render(Imm* imm,Viewport* vp) {
        if(tracker.Mode==2) {
            var key=Shortcut(visibility,controls.PadHints);
            if(!controls.PadHints)key=visibility.Key==MioGame.Key.Key_dummy?"左键点击":key+" 或左键点击";
            Label(imm,960,82,$"  {key}    恢复收集清单  ",21,Gold,true);
            return;
        }
        if(!Matrix4x4.Invert(Matrix(vp->camera.viewproj),out var inverse))return;
        inverse=Matrix4x4.Transpose(inverse);
        var t=tracker;
        Vector2 center=mapRaster.NdcToPixel(Vector2.Zero);
        var pins=new List<(Item item,Vector2 p)>();
        foreach(var i in t.Missing)if(!i.Done && Project(i,out var p))pins.Add((i,p));
        if(controls.Current==Device.Mouse){
            var pos=Pointer();
            center=raster.NdcToPixel(new(pos.X/960-1,pos.Y/540-1));
        }
        var near=pins.Count==0?default:pins.MinBy(v=>Vector2.DistanceSquared(v.p,center));
        bool close=near.item!=null && Vector2.Distance(near.p,center)<raster.Height*(controls.Current==Device.Mouse?.027f:.085f);
        var page=t.Missing.Skip(t.Page*Progress.PageSize).Take(Progress.PageSize).ToArray();
        var marked=new HashSet<(int,int)>();
        foreach(var pin in pins.OrderByDescending(pin=>t.Mode==1 && page.Contains(pin.item))){
            if(!marked.Add(((int)pin.p.X,(int)pin.p.Y)))continue;
            int index=t.Mode==1?Array.FindIndex(page,i=>i.Face==pin.item.Face && i.Map==pin.item.Map)+1:0;
            Pin(imm,pin.p,pin.item,(close && pin.item==near.item) || index>0,index,inverse);
        }
        int totalHere=t.Scope.Length,remain=totalHere-t.Acquired;
        string follow=t.Global?$"全图总计    所在区域 {t.Home}":t.Manual?"手动选区":usingCenter?"跟随地图":"跟随角色";
        string summary=remain==0?"已收齐":$"还缺 {remain}";
        Label(imm,960,950,$"  {t.Area}    {t.Acquired} / {totalHere}    {100.0*t.Acquired/totalHere:0.#}%    {summary}  ",28,remain==0?Mint:Gold,true);
        string detail=t.Filter=="全部"?"全部类别":$"{t.Filter}缺 {t.Missing.Length}";
        string view=remain==0?"没有缺项":pins.Count>0?$"本屏缺 {pins.Count}":"本屏无缺项标记";
        Label(imm,960,909,$"  {follow}    {detail}    {view}  ",20,Mint,true);
        if(t.Mode==1 && remain>0) {
            Label(imm,64,830,$"  {t.Area}  ·  {t.Filter}缺 {t.Missing.Length}    {t.Page+1} / {t.Pages}  ",23,Gold);
            for(int k=0;k<page.Length;k++){
                var i=page[k];float y=772-75*k;
                int id=i.Face<0?k+1:Array.FindIndex(page,w=>w.Face==i.Face && w.Map==i.Map)+1;
                string name=i.Name.StartsWith(i.Group,StringComparison.Ordinal)?i.Name:i.Group+"   "+i.Name;
                Label(imm,64,y,$"  {id}    {name}  ",22,Color(i));
                string where=i.Face<0?"仅清单":pins.Any(v=>v.item==i)?"本屏":"屏外";
                string location=t.Global?i.Area+"  ·  ":"";
                Label(imm,64,y-30,$"  {location}{where}{(i.Face<0?"":"  ·  "+i.Hint)}  ",17,White);
            }
        }
        if(close){
            var item=near.item!;
            int others=pins.Count(p=>Vector2.Distance(p.p,near.p)<8)-1;
            string extra=others==0?"":$"   同处另有 {others} 项";
            Label(imm,960,181,$"  {item.Area}    {item.Group}    {item.Name}    ·    {item.Hint}{extra}  ",25,White,true);
        } else if(pins.Count>0) {
            var occupied=new List<Vector2>();
            foreach(var pin in pins.OrderBy(v=>Vector2.DistanceSquared(v.p,center))) {
                var a=MapCoordinates.ImmAnchor(pin.p,raster);
                if(t.Mode==1 && !page.Contains(pin.item))continue;
                if(a.Y<185 || a.Y>850 || a.X<(t.Mode==1?565:180) || a.X>1810 ||
                   occupied.Any(v=>Math.Abs(a.X-v.X)<272 && Math.Abs(a.Y-v.Y)<60))continue;
                occupied.Add(a);
                Label(imm,Math.Min(a.X,1750),a.Y+35," "+pin.item.Name+" ",19,Color(pin.item),true);
                if(occupied.Count==4)break;
            }
        }
        Controls(imm,inverse);
    }
}
