// Native mesh layout and transformation adapted from NativeMapTeleport (MIT).
using MioGame;
using System.Numerics;

namespace MioCollect;

public sealed unsafe partial class CollectionMap {
    readonly record struct Tri(Vector2 A,Vector2 B,Vector2 C,int Face,string Area);
    Tri[] triangulation=[];
    Vector2 lastCenter=new(float.NaN,float.NaN);
    int lastShift=-1;
    string centerArea="";
    static float Cross(Vector2 a,Vector2 b)=>a.X*b.Y-a.Y*b.X;
    static float Segment(Vector2 p,Vector2 a,Vector2 b){
        var d=b-a;
        return Vector2.DistanceSquared(p,a+d*Math.Clamp(Vector2.Dot(p-a,d)/Math.Max(d.LengthSquared(),1e-6f),0,1));
    }
    static float Distance(Vector2 p,in Tri t) {
        float a=Cross(t.B-t.A,p-t.A),b=Cross(t.C-t.B,p-t.B),c=Cross(t.A-t.C,p-t.C);
        if((a>=0 && b>=0 && c>=0)||(a<=0 && b<=0 && c<=0))return 0;
        return Math.Min(Segment(p,t.A,t.B),Math.Min(Segment(p,t.B,t.C),Segment(p,t.C,t.A)));
    }
    void LoadMesh(){
        ref var md=ref Globals.map_data;
        var node=md.mesh_node.n;
        if(node==null || node->data.mem==null)return;
        var mesh=(Mapmesh_node*)node->data.mem;
        if(mesh->triangle_face_index.count!=tracker.Triangles.Length ||
           mesh->triangle_vertex_indices.count!=3*mesh->triangle_face_index.count ||
           mesh->vertex_position.count!=4549 || mesh->vertex_position.data.data==null ||
           mesh->triangle_face_index.data.data==null || mesh->triangle_vertex_indices.data.data==null)return;
        var points=new Vector2[mesh->vertex_position.count];
        for(int j=0;j<points.Length;j++){
            var p=NativeMath.TransformPoint(in node->world_transform,((Vec_float_3*)mesh->vertex_position.data.data)[j]);
            points[j]=new(p.x,p.y);
        }
        var list=new List<Tri>();
        int* vi=(int*)mesh->triangle_vertex_indices.data.data;
        for(int j=0;j<tracker.Triangles.Length;j++){
            int face=((int*)mesh->triangle_face_index.data.data)[j];
            int a=vi[3*j],b=vi[3*j+1],c=vi[3*j+2];
            if((uint)face>=1241 || (uint)a>=points.Length || (uint)b>=points.Length || (uint)c>=points.Length)continue;
            if(Math.Abs(Cross(points[b]-points[a],points[c]-points[a]))<.001f)continue;
            list.Add(new(points[a],points[b],points[c],face,tracker.Areas[tracker.Triangles[j]-'A']));
        }
        triangulation=list.ToArray();
    }
    void TrackCenter(){
        if(tracker.Manual)return;
        if(triangulation.Length==0)LoadMesh();
        // Invert the two screen coordinates of the actual map draw, including its UI pass.
        var m=ui*map;
        float det=m.M11*m.M22-m.M12*m.M21;
        if(!float.IsFinite(det) || Math.Abs(det)<1e-12f)return;
        Vector2 p=new((m.M12*m.M24-m.M14*m.M22)/det,(m.M14*m.M21-m.M11*m.M24)/det);
        if(!float.IsFinite(p.X+p.Y))return;
        int shift=(int)((3-Globals.game.save.halyn_align.configuration_discrete)%3);
        if(lastShift==shift && Vector2.DistanceSquared(p,lastCenter)<1 && centerArea.Length>0) {
            tracker.Follow(centerArea);return;
        }
        lastCenter=p;lastShift=shift;
        ref var md=ref Globals.map_data;
        bool valid=md.faces.count==1241 && md.faces.data.data!=null;
        float best=float.PositiveInfinity;
        string found="";
        foreach(ref readonly var t in triangulation.AsSpan()) {
            float dx=valid && (((Face*)md.faces.data.data)[t.Face].flags&0x100)!=0 ? shift*(Width/3):0;
            var q=p;q.X-=dx+Width*MathF.Round((p.X-dx-t.A.X)/Width);
            float d=Distance(q,in t);
            if(d>=best)continue;
            best=d;found=t.Area;
            if(d==0)break;
        }
        if(found.Length==0) {
            found=tracker.All.Where(i=>i.Face>=0).MinBy(i=>{
                var d=p-i.Map;d.X=MathF.IEEERemainder(d.X,Width);return d.LengthSquared();})!.Area;
        }
        // Keep the last region while crossing empty space between distant rooms.
        if(best<10000 || centerArea.Length==0)centerArea=found;
        tracker.Follow(centerArea);
    }
}
