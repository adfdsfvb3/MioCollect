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
    void Pin(Imm* imm,Vector2 p,Item i,bool focus,Matrix4x4 inv) {
        var color=focus?Gold:Color(i);
        float scale=Math.Clamp(raster.Height/1080,.8f,2.5f);
        float radius=(focus?12:7)*scale;
        Vector2 a=new(radius,0),b=new(0,radius);
        for(int j=0;j<2;j++) {
            float w=(j==0?5:2.6f)*scale;
            Vector3 c=j==0?new(.04f,.07f,.1f):color;
            Line(imm,p-a,p-b,c,w,inv);Line(imm,p-b,p+a,c,w,inv);
            Line(imm,p+a,p+b,c,w,inv);Line(imm,p+b,p-a,c,w,inv);
        }
        if(!i.Hint.Contains("附近"))Line(imm,p-a*.24f,p+a*.24f,color,3*scale,inv);
    }
    void Render(Imm* imm,Viewport* vp) {
        if(!Matrix4x4.Invert(Matrix(vp->camera.viewproj),out var inverse))return;
        inverse=Matrix4x4.Transpose(inverse);
        var t=tracker;
        Vector2 center=mapRaster.NdcToPixel(Vector2.Zero);
        var pins=new List<(Item item,Vector2 p)>();
        foreach(var i in t.Missing)if(Project(i,out var p))pins.Add((i,p));
        var near=pins.MinBy(v=>Vector2.DistanceSquared(v.p,center));
        bool close=near.item!=null && Vector2.Distance(near.p,center)<raster.Height*.085f;
        var page=t.Missing.Skip(t.Page*Progress.PageSize).Take(Progress.PageSize).ToArray();
        var marked=new HashSet<(int,int)>();
        foreach(var pin in pins.OrderByDescending(pin=>t.Mode==1 && page.Contains(pin.item))){
            if(!marked.Add(((int)pin.p.X,(int)pin.p.Y)))continue;
            Pin(imm,pin.p,pin.item,(close && pin.item==near.item) || (t.Mode==1 && page.Contains(pin.item)),inverse);
        }
        var focus=t.All.Where(i=>i.Group=="网络点" && Project(i,out _)).MinBy(i=>{
            Project(i,out var p);return Vector2.DistanceSquared(p,center);});
        int remain=t.All.Length-t.Acquired;
        Label(imm,960,953,$"  收集  {t.Acquired} / {t.All.Length}    {100.0*t.Acquired/t.All.Length:0.0}%    还缺 {remain}  ",27,Gold,true);
        if(focus!=null) {
            int total=t.All.Count(i=>i.Area==focus.Area);
            int left=t.All.Count(i=>i.Area==focus.Area && !i.Done);
            Label(imm,960,915,$"  {focus.Area}周边   {total-left}/{total}    {t.Filter}  本屏缺 {pins.Count}  ",22,Mint,true);
        } else Label(imm,960,915,$"  {t.Filter}    缺 {t.Missing.Length}    ·    本屏 {pins.Count}  ",22,Mint,true);
        if(t.Mode==1) {
            Label(imm,74,824,$"  {t.Filter}   缺 {t.Missing.Length}    {t.Page+1} / {t.Pages}  ",24,Gold);
            for(int k=0;k<page.Length;k++){
                var i=page[k];float y=772-75*k;
                Label(imm,74,y,$"  {i.Group}   {i.Name}  ",22,Color(i));
                Label(imm,74,y-30,$"  {i.Area}   {(i.Face<0?"仅清单":i.Hint)}  ",18,White);
            }
        }
        if(close){
            var item=near.item!;
            int others=pins.Count(p=>Vector2.Distance(p.p,near.p)<8)-1;
            string extra=others==0?"":$"   同处另有 {others} 项";
            Label(imm,960,172,$"  {item.Group}    {item.Name}    ·    {item.Hint}{extra}  ",25,White,true);
        } else if(pins.Count>0) {
            var occupied=new List<Vector2>();
            foreach(var pin in pins.OrderBy(v=>Vector2.DistanceSquared(v.p,center))) {
                var a=MapCoordinates.ImmAnchor(pin.p,raster);
                if(a.Y<185 || a.Y>850 || a.X<(t.Mode==1?565:180) || a.X>1700 ||
                   occupied.Any(v=>Math.Abs(a.X-v.X)<272 && Math.Abs(a.Y-v.Y)<60))continue;
                occupied.Add(a);
                Label(imm,a.X,a.Y+28," "+pin.item.Name+" ",19,Color(pin.item),true);
                if(occupied.Count==4)break;
            }
        }
        Label(imm,960,117,"  F6  清单 / 隐藏     F7  类别     F8 / F9  翻页     移至中央查看详情  ",20,White,true);
    }
}
