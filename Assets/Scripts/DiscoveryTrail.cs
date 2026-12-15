using System.Collections.Generic;
using UnityEngine;
using static DioramaMesh;

// Each path's footprint drives both the bank silhouette and movement limits.
internal sealed partial class DiscoveryTrail : ExpeditionMap
{
    readonly int level;
    readonly Material material;
    readonly Transform root;
    readonly DioramaMesh scenery=new();
    readonly List<Path> paths=new();
    readonly Vector3[] finds=new Vector3[3];
    readonly Transform[] installed=new Transform[3];
    readonly struct Path
    {
        readonly Vector2 a,b;
        readonly float radius;
        public readonly bool shortcut;
        public Path(Vector3 start,Vector3 end,float width,bool shortcut=false)
        {
            a=new Vector2(start.x,start.z); b=new Vector2(end.x,end.z); radius=width;this.shortcut=shortcut;
        }
        public float Distance(Vector3 p)
        {
            Vector2 v=new Vector2(p.x,p.z)-a, line=b-a;
            float t=Mathf.Clamp01(Vector2.Dot(v,line)/Mathf.Max(.0001f,line.sqrMagnitude));
            return (v-line*t).magnitude-radius;
        }
    }

    static readonly string[][] Names={
        new[]{"Paddle","Brass bell","Lifebuoy"},
        new[]{"Mammoth tooth","Spiral shell","Leaf imprint"},
        new[]{"Crystal drum","Stone flute","Silver chime"}
    };
    int stage,chosen=1;
    bool carrying;
    float movementFrame=1f/60;
    float clock;
    public int PartsMask {get; private set;}

    public DiscoveryTrail(int level,Material material,Transform root,int beaverParts) : base(material,root)
    {
        this.level=level;
        this.material=material;
        this.root=root;
        PartsMask=beaverParts&7;
        if(level==6) BuildRiver();
        else if(level==7) BuildSnow();
        else BuildCave();
        // These loops add junctions to both the walkable surface and the arrow graph.
        Pathway(1.58f,ScenicTrail.Points(level));
        BuildGround();
        BuildHabitat();
        BuildGuidePaths();
        scenery.Finish("Banks and landmarks",material,root);
        for(int i=0;i<3;i++) installed[i]=Item(i,level==6?boat:root);
    }

    Transform visitor;
    BeaverPose greeting;
    PenguinPose greetingPenguin;
    MothPose greetingMoths;
    public void CreateVisitor(Transform parent)
    {
        var animal=level==6?Beaver(out greeting):level==7?Penguin(out greetingPenguin):CreateMoths(out greetingMoths);
        visitor=animal;
        animal.name="Meadow visitor";
        animal.SetParent(parent,false);
        animal.localPosition=Vector3.zero;
    }

    static Vector3 P(float x,float z)=>new Vector3(x,0,z);
    Vector3 Ground(Vector3 p)
    {
        p.y=level==7 ? Mathf.Max(0,p.z)*.19f : 0;
        return p;
    }

    void Pathway(float width,params Vector3[] points)
    {
        foreach(Vector3 point in points) if(!junctions.Contains(point)) junctions.Add(point);
        for(int i=1;i<points.Length;i++) paths.Add(new Path(points[i-1],points[i],width));
    }
    // Narrow spurs are walkable, but leave their ends off the main guide
    // graph. Discovering a gap between the stones cuts a corner on the return.
    void CutThrough(Vector3 a,Vector3 b)
    {
        paths.Add(new Path(a,b,1.08f,true));
        var side=Vector3.Cross(Vector3.up,(b-a).normalized);
        for(int i=0;i<2;i++)
        {
            Vector3 foot=Ground(Vector3.Lerp(a,b,i==0?.24f:.76f)+side*(i==0?.92f:-.92f));
            var color=Ink(level==6?"ADB958":level==7?"8FC5DF":"907AA4");
            scenery.Oval(foot,V(.69f,.85f,.7f),color,0,14);
            scenery.Oval(foot+V(.23f,.54f,.02f),V(.45f,.53f,.4f),color,0,12);
            if(level==7) scenery.Oval(foot+V(.23f,1,.02f),V(.42f,.16f,.39f),Color.white);
            else StorybookPlants.Blossom(scenery,foot+V(.18f,1.06f,0),.32f,i,Ink("FFEAA6"));
        }
    }
    float Edge(Vector3 p,bool includeCuts=true)
    {
        float edge=float.MaxValue;
        foreach(var path in paths)
            if(includeCuts || !path.shortcut) edge=Mathf.Min(edge,path.Distance(p));
        return edge;
    }
    bool OnFoot(Vector3 p,bool includeCuts=true)
    {
        if(level==6 && p.x<-5 && p.x>-12 && p.z>12.1f && p.z<13.25f)
            return BellBridge(p);
        if(level==8 && !upperOpen && p.x>7.4f && p.z>15.1f) return false;
        return Edge(p,includeCuts)<=0 || level==6 && LogCrossing(p);
    }
    Vector3 Walk(Vector3 from,Vector3 delta)
    {
        Vector3 p=from+delta;
        if(OnFoot(p)) return Ground(p);
        p=from+P(delta.x,0);
        if(OnFoot(p)) from=p;
        p=from+P(0,delta.z);
        return Ground(OnFoot(p)?p:from);
    }

    // March a triangular grid against the corridor edges. Boundary intersections
    // are shared by adjacent triangles, including the rim's vertical skirt.
    void BuildGround()
    {
        Color soil=Ink(level==6?"7E9858":level==7?"C1DBEC":"C8AAA9");
        Color rim=Ink(level==6?"967659":level==7?"799CB8":"736577");
        var ground=new DioramaMesh();
        Vector3[] input=new Vector3[3],polygon=new Vector3[4],cut=new Vector3[2];
        float[] d=new float[3];
        float SurfaceEdge(Vector3 p)
        {
            float distance=Edge(p);
            if(level==6 && p.x<-5 && p.x>-12)
                distance=Mathf.Max(distance,.61f-Mathf.Abs(p.z-12.68f));
            return distance;
        }

        // Start the roll exactly at the walking limit. Sample both gradients at
        // each shared cut so adjacent triangles meet even around tight bends.
        Vector3 Outward(Vector3 p)
        {
            const float step=.06f;
            return P(SurfaceEdge(p+P(step,0))-SurfaceEdge(p-P(step,0)),
                SurfaceEdge(p+P(0,step))-SurfaceEdge(p-P(0,step))).normalized;
        }
        // A cool edge separates the walking surface from the basin below.
        Color shoulder=Ink(level==7?"92BCD6":"977F9F");
        Color Top(Vector3 p)=>level==6 ? RiverSoil(p) :
            Color.Lerp(shoulder,soil,Mathf.SmoothStep(0,1,-SurfaceEdge(p)/.8f));
        void Triangle(Vector3 a,float da,Vector3 b,float db,Vector3 c,float dc)
        {
            input[0]=a;input[1]=b;input[2]=c;d[0]=da;d[1]=db;d[2]=dc;
            int count=0,cuts=0;
            for(int i=0;i<3;i++)
            {
                int j=(i+1)%3;
                if(d[i]<=0) polygon[count++]=input[i];
                if((d[i]<=0)==(d[j]<=0)) continue;
                // Always interpolate from inside to outside for a watertight edge.
                int start=d[i]<=0?i:j,end=start==i?j:i;
                Vector3 point=Vector3.Lerp(input[start],input[end],d[start]/(d[start]-d[end]));
                polygon[count++]=point;
                cut[cuts++]=point;
            }
            for(int i=2;i<count;i++)
                ground.SmoothFace(polygon[0],polygon[i-1],polygon[i],Top(polygon[0]),Top(polygon[i-1]),Top(polygon[i]));
            if(cuts!=2 || (cut[0]-cut[1]).sqrMagnitude<.000001f) return;
            Vector3 left=cut[0],right=cut[1];
            Vector3 n=Outward((left+right)*.5f);
            if(Vector3.Dot(Vector3.Cross(Vector3.down,right-left),n)<0)
                (left,right)=(right,left);
            var outL=Outward(left);var outR=Outward(right);
            var lastL=left;var lastR=right;
            Color lastColor=Top((left+right)*.5f);
            float radius=level==6?.14f:.22f;
            for(int j=1;j<=5;j++)
            {
                float angle=Mathf.Min(j,4)*Mathf.PI/8;
                float reach=radius*Mathf.Sin(angle);
                var drop=Vector3.down*(radius*(1-Mathf.Cos(angle)));
                var l=left+outL*reach+drop;var r=right+outR*reach+drop;
                if(j==5) l.y=r.y=-1.5f;
                Color color=Color.Lerp(lastColor,rim,j*.24f);
                ground.SmoothFace(lastL,l,lastR,lastColor,color,lastColor);
                ground.SmoothFace(lastR,l,r,lastColor,color,color);
                lastL=l;lastR=r;lastColor=color;
            }
        }
        const float tile=.5f;
        for(float x=-23;x<23;x+=tile)
        for(float z=-7;z<(level==7?36:30);z+=tile)
        {
            Vector3 a=Ground(P(x,z)),b=Ground(P(x,z+tile)),c=Ground(P(x+tile,z+tile)),e=Ground(P(x+tile,z));
            float da=SurfaceEdge(a),db=SurfaceEdge(b),dc=SurfaceEdge(c),de=SurfaceEdge(e);
            Triangle(a,da,b,db,c,dc);Triangle(a,da,c,dc,e,de);
        }
        ground.Finish("Playable terrain",Resources.Load<Material>("BiomeGround") ?? material,root);
        if(level==6)
        {
            var water=new DioramaMesh();
            water.Block(V(0,-.66f,9),V(440,.6f,440),Ink("539BA9"));
            water.Finish("Flooded aspen grove",Resources.Load<Material>("AspenWater") ?? material,root);
        }
        else BuildLowerBanks();
    }
    void BuildLowerBanks()
    {
        bool snow=level==7;
        var landscape=new DioramaMesh();
        Color low=Ink(snow?"91B6D0":"413961"),high=Ink(snow?"C5DBEC":"696198");
        (Vector3 point,Color color) Sample(int x,int z)
        {
            Vector3 p=P(x,z);
            float distance=Mathf.Max(0,Edge(p));
            float noise=Mathf.PerlinNoise(2+x*.11f,3+z*.11f);
            float foot=snow?Ground(p).y-.42f:-.36f;
            float basin=-1.38f+noise*.8f;
            float shoulder=Mathf.SmoothStep(0,1,Mathf.InverseLerp(5,21,distance));
            basin+=shoulder*noise*noise*(snow?6:4);
            p.y=Mathf.Lerp(foot,basin,Mathf.SmoothStep(0,1,distance/(snow?5:3)));
            return (p,Color.Lerp(low,high,Mathf.Clamp01(noise+.25f/(1+distance))));
        }
        const int step=2;
        for(int z=-58;z<78;z+=step)
        for(int x=-68;x<68;x+=step)
        {
            var a=Sample(x,z);var b=Sample(x,z+step);
            var c=Sample(x+step,z+step);var d=Sample(x+step,z);
            landscape.SmoothFace(a.point,b.point,c.point,a.color,b.color,c.color);
            landscape.SmoothFace(a.point,c.point,d.point,a.color,c.color,d.color);
        }
        // Anchor groves to actual grid vertices, outside the playable rim.
        var random=new System.Random(snow?378:859);
        for(int i=0;i<42;i++)
        {
            float angle=i*2.4f;
            float radius=17+random.Next(15);
            int x=2*Mathf.RoundToInt(Mathf.Cos(angle)*radius*.56f);
            int z=10+2*Mathf.RoundToInt(Mathf.Sin(angle)*radius*.5f);
            if(Edge(P(x,z))<7 || Mathf.Abs(x)<7 && z<0) continue;
            var foot=Sample(x,z).point;
            float size=.72f+(float)random.NextDouble()*.52f;
            if(snow)
            {
                StorybookStone.Build(scenery,foot,V(3.3f,.76f,2.6f)*size,high);
                for(int k=0;k<3;k++)
                {
                    int tx=x+(k-1)*2,tz=z+2*random.Next(-1,2);
                    SnowFir(Sample(tx,tz).point,(1.4f+3.1f*(float)random.NextDouble())*size,i+k);
                }
            }
            else MoonGarden(foot,size,i);
        }
        landscape.Finish(snow?"Snowdrifts":"Cave gravel",Resources.Load<Material>("BiomeGround") ?? material,root)
            .GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        scenery.Disc(V(0,-1.53f,12),V(150,.12f,150),low,64);
    }
    int Find(int s)=> level==6 && s>0 ? ((PartsMask&2)!=0?2:(PartsMask&4)!=0?1:chosen) : Mathf.Clamp(s,0,2);
    public int CargoIndex(int s)=>Find(s);
    public string CargoName(int s)=>Names[level-6][Find(s)];
    public Transform BuildParcel(int s)=>Item(Find(s),root);
    public override Vector3 Pickup(int s)=>Ground(finds[Find(s)]);
    public override Vector3 Goal(int s)=>Vector3.zero;
    public override bool IsChaseSheltered(Vector3 position,int s)=>true;
    public bool SelectFind(Vector3 pos,int s)
    {
        if(level!=6 || s!=1 || PartsMask!=1) return false;
        int next=pos.x<-1?1:pos.x>1?2:chosen;
        if(next==chosen) return false;
        chosen=next;
        return true;
    }
    public void Bank(int s)
    {
        if(level==6) {PartsMask|=1<<Find(s);celebrate=s==2;}
    }
    public override void ShowProgress(int count)
    {
        stage=count;
        carrying=false;
        for(int i=0;i<3;i++)
        {
            bool visible=level==6 ? (PartsMask&(1<<i))!=0 : i<count;
            installed[i].gameObject.SetActive(visible);
            installed[i].localPosition=level==6?V((i-1)*.75f,.74f,i==0?.42f:-.45f):V((i-1)*1.65f,.70f,-1.7f);
            if(level==6 && i==0) installed[i].localRotation=Quaternion.Euler(20,0,-50);
        }
        if(level==6) RefreshFittings();
        if(level==7) reveal.gameObject.SetActive(count==3);
        if(level==8) RefreshStage();
    }
    public void ResetTrip()
    {
        carrying=false; slide=false;
        if(level==6) {aboard=false; boat.localPosition=mooring;}
    }
    public override Vector3 Move(Vector3 from,Vector3 delta)
    {
        if(level==6) return RiverMove(from,delta);
        if(level==7) return SnowMove(from,delta);
        return Walk(from,delta);
    }
    public override bool Tick(float dt,Vector3 pos,int s,bool hasCargo)
    {
        clock+=dt;movementFrame=dt;stage=s;carrying=hasCargo;
        if(visitor && visitor.gameObject.activeInHierarchy)
        {
            if(level==6) greeting.Animate(clock,0,0,0);
            else if(level==7) greetingPenguin.Animate(clock,0,0);
            else
            {
                greetingMoths.Animate(clock);
                visitor.localPosition=Vector3.up*(.147f*Mathf.Sin(clock*3));
                visitor.localRotation=Quaternion.Euler(0,clock*27,0);
            }
        }
        if(level==6) return RiverTick(dt,pos);
        if(level==7) return SnowTick(dt,pos);
        return CaveTick(dt,pos);
    }
    public override string Hint(int s,bool hasCargo)
    {
        if(level==6) return s==3?"Sail with the beaver":hasCargo?"Bring the fitting to the striped canopy":s==0?"Follow the wood chips":"Steer to a landing";
        if(level==7) return s==3?"Explore the fossil exhibit":hasCargo?"Steer downhill to the blue arch":"Follow the fossil clues uphill";
        return s==3?"Play the orchestra":hasCargo?"Play the instrument and return to the stage":"Follow the passage to the instrument";
    }
}
