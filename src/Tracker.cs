global using System;
global using System.IO;
global using System.Collections.Generic;
global using System.Linq;
using System.Globalization;
using System.Numerics;
using MioGame;

namespace MioCollect;

internal sealed record Item(string Id, string Group, string Name, string Hint, int Face, Vector2 Map, Vector2 World)
{
    public string Area = "";
    public bool Done;
    public static Item[] Load()
    {
        using var input = new StreamReader(typeof(Item).Assembly.GetManifestResourceStream("catalog.tsv")!);
        var items = new List<Item>();
        float Parse(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        while(input.ReadLine() is string line) {
            var r = line.Split('\t');
            items.Add(new(r[0],r[1],r[2],r[3],int.Parse(r[4]),new(Parse(r[5]),Parse(r[6])),new(Parse(r[7]),Parse(r[8]))));
        }
        var gates=items.Where(i=>i.Group=="网络点").ToArray();
        foreach(var i in items) {
            if(i.World==Vector2.Zero) {i.Area=i.Id=="TRINKET:HUD"?"初始物品":"地堡";continue;}
            i.Area=gates.MinBy(g=>Distance(g.World,i.World))!.Name;
        }
        return items.ToArray();
    }
    static float Distance(Vector2 a,Vector2 b) {
        var d=a-b;
        d.X=MathF.IEEERemainder(d.X,4366.54f);
        return d.LengthSquared();
    }
}

internal sealed unsafe class Progress
{
    internal readonly Item[] All=Item.Load();
    internal Item[] Missing=[], Scope=[];
    internal int Acquired, Page, Mode;
    internal string Filter="全部";
    internal string[] Groups;
    internal readonly Dictionary<string,Item> ById;
    internal Progress() {
        Groups=["全部",..All.Select(i=>i.Group).Distinct()];
        ById=All.ToDictionary(i=>i.Id);
    }
    internal bool Read() {
        ref var entries=ref Globals.game.save.entries;
        var slots=(Hashmap_String_Save_entry.Slot*)entries.slots.data.data;
        uint count=entries.slots.count;
        if(slots==null || count==0 || count>131072 || entries.live_slots>count)return false;
        foreach(var i in All)i.Done=false;
        for(int j=0;j<count;j++) {
            ref var s=ref slots[j];
            if(s.hash is 0 or uint.MaxValue || s.key.data.data==null || s.key.size==0 || s.key.size>128)continue;
            bool got=(s.value.flags & Save_entry.Flags.Acquired)!=0;
            if(!got && s.value.count<=0)continue;
            var key=System.Text.Encoding.UTF8.GetString((byte*)s.key.data.data,(int)s.key.size);
            if(ById.TryGetValue(key,out var i))i.Done=key.StartsWith("BOSS:",StringComparison.Ordinal)?s.value.count>0:got;
        }
        Acquired=All.Count(i=>i.Done);
        Update();
        return true;
    }
    internal void Cycle() {
        var list=Groups.Where(g=>g=="全部" || All.Any(i=>i.Group==g && !i.Done)).ToList();
        Filter=list[(list.IndexOf(Filter)+1)%list.Count];
        Page=0;
        Update();
    }
    internal void Update() {
        Scope=All.Where(i=>Filter=="全部" || i.Group==Filter).ToArray();
        Missing=Scope.Where(i=>!i.Done).OrderBy(i=>i.Area,StringComparer.Ordinal).ThenBy(i=>i.Group,StringComparer.Ordinal).ToArray();
        Page%=Pages;
    }
    internal const int PageSize=8;
    internal int Pages=>Math.Max(1,(Missing.Length+PageSize-1)/PageSize);
}
