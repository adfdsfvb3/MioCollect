global using System;
global using System.IO;
global using System.Collections.Generic;
global using System.Linq;
using System.Globalization;
using System.Numerics;
using MioGame;

namespace MioCollect;

internal sealed record Item(string Id,string Group,string Name,string Hint,int Face,Vector2 Map,string Area)
{
    public bool Done;
}
internal sealed unsafe class Progress
{
    internal readonly Item[] All;
    internal readonly string[] Areas;
    internal readonly string Triangles;
    internal Item[] Missing=[], Scope=[];
    internal int Acquired, Page, Mode=1;
    internal bool Manual, Global;
    internal string Home="";
    internal const string World="全图";
    readonly List<(string prefix,string area)> prefixes=[];
    internal string Locate(string room){
        foreach(var (prefix,area) in prefixes)
            if(room.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))return area;
        return "";
    }
    internal string Area="", Filter="全部";
    internal readonly Dictionary<string,Item> ById;
    internal Progress() {
        static StreamReader FileData(string name)=>new(typeof(Progress).Assembly.GetManifestResourceStream(name)!);
        using var zones=FileData("regions.tsv");
        Areas=zones.ReadLine()!.Split('\t');
        using var mapping=FileData("zones.tsv");
        while(mapping.ReadLine() is string line){
            var split=line.Split('\t');
            if(split[0].Length==0 || !Areas.Contains(split[1]))throw new InvalidDataException("Room mapping");
            prefixes.Add((split[0],split[1]));
        }
        Triangles=zones.ReadLine()!;
        if(Triangles.Length!=4802 || Triangles.Any(c=>c<'A'||c-'A'>=Areas.Length))throw new InvalidDataException("Zone index");
        var places=new Dictionary<string,(string name,bool near)>();
        while(zones.ReadLine() is string line){
            var r=line.Split('\t');
            places.Add(r[0],(r[1],r[2]=="1"));
        }
        using var input=FileData("catalog.tsv");
        var items=new List<Item>();
        static float Parse(string s)=>float.Parse(s,CultureInfo.InvariantCulture);
        while(input.ReadLine() is string row) {
            var r=row.Split('\t');
            var zone=places[r[0]];
            int face=int.Parse(r[4]);
            string hint=face<0?"仅清单":zone.near && !r[3].Contains("附近")?r[3]+" · 分区估计":r[3];
            items.Add(new(r[0],r[1],r[2],hint,face,new(Parse(r[5]),Parse(r[6])),zone.name));
        }
        All=items.ToArray();
        ById=All.ToDictionary(i=>i.Id,StringComparer.OrdinalIgnoreCase);
        if(All.Length!=255 || !Areas.ToHashSet().SetEquals(All.Select(i=>i.Area)))throw new InvalidDataException("Region catalogue");
    }
    internal bool Read() {
        ref var entries=ref Globals.game.save.entries;
        var slots=(Hashmap_String_Save_entry.Slot*)entries.slots.data.data;
        uint count=entries.slots.count;
        if(slots==null || count==0 || count>131072 || entries.live_slots==0 || entries.live_slots>count)return false;
        foreach(var i in All)i.Done=false;
        for(int j=0;j<count;j++) {
            ref var s=ref slots[j];
            if(s.hash is 0 or uint.MaxValue || s.key.data.data==null || s.key.size==0 || s.key.size>128)continue;
            bool got=(s.value.flags & Save_entry.Flags.Acquired)!=0;
            if(!got && s.value.count<=0)continue;
            var key=System.Text.Encoding.UTF8.GetString((byte*)s.key.data.data,(int)s.key.size);
            if(ById.TryGetValue(key,out var i))i.Done|=i.Id.StartsWith("BOSS:",StringComparison.Ordinal)?s.value.count>0:got;
        }
        Update();
        return true;
    }
    internal void Reopen(){
        if(Mode==2)Mode=1;
        Global=false;Home="";Manual=false;Filter="全部";Page=0;
        Area="";Scope=[];Missing=[];Acquired=0;
    }
    internal void Follow(string area){
        if(area.Length==0)return;
        Home=area;
        if(!Manual && !Global && area!=Area)Select(area);
    }
    internal void Select(string name){
        Area=name;
        Scope=Global?All:All.Where(i=>i.Area==Area).ToArray();
        Filter="全部";Page=0;
        Update();
    }
    internal void Input(int pressed){
        if((pressed&64)!=0){
            if(Home.Length==0)return;
            Global=!Global;Manual=false;Mode=1;
            Select(Global?World:Home);
            return;
        }
        if((pressed&1)!=0){
            if(Manual){Manual=false;Mode=1;Select(Home);return;}
            else Mode=(Mode+2)%3;
            Page=0; Filter="全部";Update();return;
        }
        if((pressed&48)!=0){
            int current=Array.IndexOf(Areas,Global?Home:Area);
            Global=false;Manual=true;Mode=1;
            Select(Areas[(current+Areas.Length+((pressed&32)!=0?1:-1))%Areas.Length]);return;
        }
        if((pressed&2)!=0){
            Mode=1;
            var list=Scope.Where(i=>!i.Done).Select(i=>i.Group).Distinct().Prepend("全部").ToList();
            Filter=list[(list.IndexOf(Filter)+1)%list.Count];Page=0;Update();
        }
        if((pressed&12)!=0){
            Mode=1;
            Page=(Page+Pages+((pressed&8)!=0?1:-1))%Pages;
        }
    }
    internal void Update() {
        Acquired=Scope.Count(i=>i.Done);
        if(Filter!="全部" && !Scope.Any(i=>!i.Done && i.Group==Filter)){Filter="全部";Page=0;}
        Missing=Scope.Where(i=>!i.Done && (Filter=="全部" || i.Group==Filter))
                     .OrderBy(i=>Global?Array.IndexOf(Areas,i.Area):0)
                     .ThenBy(i=>i.Group,StringComparer.Ordinal).ToArray();
        Page=Math.Min(Page,Pages-1);
    }
    internal const int PageSize=8;
    internal int Pages=>Math.Max(1,(Missing.Length+PageSize-1)/PageSize);
}
