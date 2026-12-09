using UnityEngine;
using static DioramaMesh;

internal sealed class MangroveTrail : ExpeditionMap
{
    // Each creek cuts completely through the map. The same bounds guide movement and navigation.
    readonly struct Creek
    {
        public readonly float west, east, z, halfWidth;
        public Creek(float west,float east,float z,float halfWidth)
        {
            this.west=west; this.east=east; this.z=z; this.halfWidth=halfWidth;
        }
        public float Mid=>(west+east)*.5f;
        public bool Between(Vector3 p)=>p.x>west && p.x<east;
    }

    static readonly Creek RootCreek=new(4,8,2,1.33f), TurtleCreek=new(15,20,-3,1.15f),
        Ford=new(27,32,4,1.05f);
    static readonly Creek[] Creeks={RootCreek,TurtleCreek,Ford};
    const float WarningTime=1.4f, LungeTime=.9f, StrikePeriod=7;
    static readonly Color Bark = Ink("84533C"), Leaf = Ink("417D56");
    static readonly Color Gold = Ink("E1B75D"), Cream = Ink("FBE9AF");
    static readonly Vector3[] Sites = { V(11,0,4), V(23,0,-5), V(37,0,6) };
    readonly Transform turtle, croc, warning;
    readonly Transform[] reeds = new Transform[2];
    readonly MangroveWildlife wildlife;
    readonly MangroveBeaconGrove grove;
    readonly TrailSignal turtleSign, fordSign;
    float turtleClock = 8.5f, strikeClock;
    bool shellOpen, encounterStarted;

    public MangroveTrail(Material material, Transform root) : base(material,root)
    {
        turtleSign=TrailSignal.Create("Turtle crossing sign",material,root,V(TurtleCreek.Mid,0,TurtleCreek.z+1.5f));
        fordSign=TrailSignal.Create("Crocodile ford sign",material,root,V(Ford.Mid,0,Ford.z-1.45f));
        fordSign.Show(true);
        TrailSignal.Create("Dry root sign",material,root,V(RootCreek.Mid,0,RootCreek.z+1.4f)).Show(true);
        var map = new DioramaMesh();
        var water=new DioramaMesh();
        water.Block(V(18,-.91f,0),V(280,.4f,240),Ink("3D9A92"));
        water.Finish("Mangrove creek water",Resources.Load<Material>("CreekWater"),root);
        MangroveTerrain.Build(map);

        // Interlocking tree roots rise gently in the middle and run into the toes of both banks.
        for(int rootIndex=-3;rootIndex<=3;rootIndex++)
        {
            Vector3 last=Vector3.zero;
            for(int k=0;k<=8;k++)
            {
                float t=k/8f;
                float x=Mathf.Lerp(RootCreek.west-.4f,RootCreek.east+.4f,t);
                float z=RootCreek.z+rootIndex*.365f+.11f*Mathf.Sin(t*Mathf.PI*2+rootIndex)*Mathf.Sin(t*Mathf.PI);
                Vector3 node=V(x,RootHeight(x)-.195f,z);
                if(k>0) map.Beam(last,node,.228f,rootIndex%2==0?Bark:Ink("AA7951"),9);
                last=node;
            }
        }
        for(int i=0;i<7;i++)
        {
            float x=Ford.west+.42f+i*.68f,z=Ford.z+.54f*Mathf.Sin(i*2.5f);
            map.Oval(Ground(x,z)-Vector3.up*.04f,V(.39f,.12f,.25f+.08f*(i%2)),Ink("ADA17E"),0,9);
        }
        foreach(var creek in Creeks)
        {
            foreach(float edge in new[]{creek.west-.85f,creek.east+.85f})
            {
                Vector3 ground=Ground(edge,creek.z);
                map.Oval(ground+Vector3.up*.015f,V(.71f,.105f,.84f),Ink("C3B589"),0,10);
            }
        }
        foreach(float x in new[]{Ford.west-.62f,Ford.east+.48f})
        {
            Vector3 foot=Ground(x,Ford.z-1.3f);
            map.Beam(foot,foot+V(0,1.18f,0),.09f,Bark);
            map.Oval(foot+V(0,1.26f,0),V(.22f,.27f,.22f),Gold);
        }

        // Irregular groves frame the open creek mouths and leave the landings visible.
        foreach(Vector2 spot in new[]{new Vector2(-1.7f,-7.2f),new Vector2(.4f,-8.4f),
            new Vector2(10.9f,-6.9f),new Vector2(12.7f,-7.6f),new Vector2(9.5f,8.2f),
            new Vector2(22.2f,7.5f),new Vector2(24.7f,6.6f),new Vector2(35.5f,-7.3f),
            new Vector2(37.1f,-6.9f),new Vector2(34.6f,8.15f)})
            MangroveForest.Tree(map,Ground(spot.x,spot.y),Mathf.RoundToInt(spot.x*3+spot.y));
        Vector3 lanternTree=Ground(-1.8f,2.4f);
        MangroveForest.Tree(map,lanternTree,7);
        map.Beam(lanternTree+V(0,2,0),lanternTree+V(1.9f,2.8f,0),.16f,Bark);
        map.Beam(lanternTree+V(1.6f,2.65f,0),lanternTree+V(1.6f,2.2f,0),.04f,Bark);
        map.Oval(lanternTree+V(1.6f,1.96f,0),V(.3f,.38f,.3f),Cream);
        MangroveTerrain.Backdrop(map);
        MangroveUnderstory.Build(map);
        MangroveWildlife.BuildHabitats(map,Sites[1],Sites[2]);
        map.Finish("Mangrove banks and dry root crossing",Resources.Load<Material>("BiomeGround"),root);
        turtle=MangroveAnimals.Turtle(material,root);
        turtle.localPosition=V(TurtleCreek.Mid,.08f-.7f,TurtleCreek.z+4);
        croc=MangroveAnimals.Crocodile(material,root);
        croc.localPosition=V(Ford.west+1.25f,-.62f,Ford.z-3.5f);
        croc.localRotation=Quaternion.Euler(0,90,0);

        for(int i=0;i<reeds.Length;i++)
        {
            var reed=new DioramaMesh();
            for(int j=0;j<5;j++)
                reed.Beam(V(j*.11f,0,0),V(j*.13f,.8f+.12f*(j%3),.18f),.055f,Leaf);
            reeds[i]=reed.Finish("Crocodile reeds",material,root);
            reeds[i].localPosition=V(Ford.west+.9f,-.69f,Ford.z-1.25f+i*2.4f);
        }
        var lane=new DioramaMesh();
        for(int i=0;i<7;i++)
        {
            float along=-2.8f+i;
            Vector3 tip=V(0,Mathf.Max(-.71f,MangroveTerrain.Height(Ford.Mid+along,Ford.z))+.14f,along);
            lane.Beam(tip+V(-.46f,0,-.35f),tip,.06f,Cream);
            lane.Beam(tip+V(.46f,0,-.35f),tip,.06f,Cream);
        }
        warning=lane.Finish("Crocodile lunge markings",material,root);
        warning.localPosition=V(Ford.Mid,0,Ford.z);
        warning.localRotation=Quaternion.Euler(0,90,0);
        warning.gameObject.SetActive(false);
        wildlife=new MangroveWildlife(material,root,Sites[0],Sites[1]);
        grove=new MangroveBeaconGrove(material,root,Sites);
        ShowProgress(0);
    }

    static Vector3 Ground(float x,float z)=>V(x,MangroveTerrain.Height(x,z),z);
    static float RootHeight(float x)=>.06f+.19f*Mathf.Sin(Mathf.InverseLerp(RootCreek.west,RootCreek.east,x)*Mathf.PI);

    public override bool IsChaseSheltered(Vector3 position,int stage)
    {
        bool AtLanding(Creek creek)=>position.x>=creek.west-2 && position.x<=creek.east+2 &&
            Mathf.Abs(position.z-creek.z)<=creek.halfWidth+1.4f;
        return AtLanding(TurtleCreek) || stage==2 && AtLanding(Ford);
    }

    public override Vector3 Pickup(int stage)=>Sites[Mathf.Clamp(stage,0,Sites.Length-1)];
    public override Vector3 Goal(int stage)=>Vector3.zero;
    public override void ShowProgress(int count)
    {
        wildlife.ShowProgress(count);
        grove.ShowProgress(count);
    }

    public static Vector3 Waypoint(Vector3 from,Vector3 target)
    {
        bool eastbound=target.x>from.x;
        for(int i=0;i<Creeks.Length;i++)
        {
            Creek creek=Creeks[eastbound?i:Creeks.Length-1-i];
            if(eastbound ? from.x>=creek.east || target.x<=creek.west :
                           from.x<=creek.west || target.x>=creek.east) continue;
            float entry=eastbound?creek.west-.55f:creek.east+.55f;
            float exit=eastbound?creek.east+.55f:creek.west-.55f;
            if(!creek.Between(from) && Mathf.Abs(from.z-creek.z)>creek.halfWidth*.6f)
                return V(entry,0,creek.z);
            return V(exit,0,creek.z);
        }
        return target;
    }

    bool Walkable(Vector3 p)
    {
        if(encounterStarted && strikeClock<WarningTime && TouchesCrocodile(p)) return false;
        foreach(var creek in Creeks)
            if(creek.Between(p) && Mathf.Abs(p.z-creek.z)<=creek.halfWidth)
                return creek.west!=TurtleCreek.west || shellOpen;
        return MangroveTerrain.OnBank(p.x,p.z);
    }

    bool TouchesCrocodile(Vector3 pos)
    {
        Vector3 offset=pos-croc.localPosition;
        // The east-facing snout extends farther than the body. Include the runner's radius.
        return Ford.Between(pos) && offset.x> -1.48f && offset.x<1.84f && Mathf.Abs(offset.z)<=1.06f;
    }

    public override Vector3 Move(Vector3 from,Vector3 delta)
    {
        // Sample the route so a long frame cannot step over the whole channel.
        int steps=Mathf.Max(1,Mathf.CeilToInt(delta.magnitude/.45f));
        Vector3 step=delta/steps;
        for(int i=0;i<steps;i++)
        {
            Vector3 x=from+V(step.x,0,0);
            if(Walkable(x)) from=x;
            Vector3 z=from+V(0,0,step.z);
            if(Walkable(z)) from=z;
        }
        from.y=MangroveTerrain.Height(from.x,from.z);
        if(RootCreek.Between(from) && Mathf.Abs(from.z-RootCreek.z)<=RootCreek.halfWidth)
            from.y=RootHeight(from.x);
        if(TurtleCreek.Between(from) && Mathf.Abs(from.z-TurtleCreek.z)<=TurtleCreek.halfWidth)
        {
            float u=(from.x-TurtleCreek.Mid)/3.18f,v=(from.z-TurtleCreek.z)/2.07f;
            from.y=.08f-.32f+.38f*(1-u*u-v*v)+.03f;
        }
        return from;
    }

    public override bool Tick(float dt,Vector3 pos,int stage,bool carrying)
    {
        wildlife.Tick(dt,pos,stage,carrying);
        grove.Tick(dt,pos);
        bool aboard=TurtleCreek.Between(pos) && Mathf.Abs(pos.z-TurtleCreek.z)<=TurtleCreek.halfWidth;
        if(!aboard) turtleClock=Mathf.Repeat(turtleClock+dt,11f);
        shellOpen=turtleClock<6f || aboard;
        turtleSign.Show(shellOpen);
        float dive=shellOpen?0:Mathf.Sin((turtleClock-6f)*Mathf.PI/5f);
        turtle.localPosition=V(TurtleCreek.Mid,.08f-.7f*dive,TurtleCreek.z+4f*dive);

        // Start the first warning at the landing so time spent fetching the egg cannot skip it.
        if(!carrying || stage!=2 || pos.x<=Ford.west) encounterStarted=false;
        else if(pos.x<=Ford.east+2.5f && Mathf.Abs(pos.z-Ford.z)<=3) encounterStarted=true;
        strikeClock=encounterStarted?Mathf.Repeat(strikeClock+dt,StrikePeriod):0;
        bool winding=encounterStarted && strikeClock<WarningTime;
        bool lunging=encounterStarted && !winding && strikeClock<WarningTime+LungeTime;
        fordSign.Show(!winding && !lunging);
        warning.gameObject.SetActive(winding || lunging);
        for(int i=0;i<reeds.Length;i++)
        {
            float lean=winding ? 24f+8f*Mathf.Sin(strikeClock*14) : 0;
            reeds[i].localRotation=Quaternion.Euler(0,0,i==0?lean:-lean);
        }
        float strikeX=Ford.west+1.25f;
        float across=Mathf.Clamp01((strikeClock-WarningTime)/LungeTime);
        Vector3 coiled=V(strikeX,-.58f,Ford.z);
        Vector3 farEnd=V(Ford.east-1.25f,-.58f,Ford.z);
        Vector3 reedBed=coiled+V(0,0,-3.5f);
        if(!encounterStarted) croc.localPosition=reedBed;
        else if(winding) croc.localPosition=Vector3.Lerp(reedBed,coiled,Mathf.Clamp01(strikeClock/.4f));
        else if(lunging) croc.localPosition=Vector3.Lerp(coiled,farEnd,across);
        else croc.localPosition=Vector3.Lerp(farEnd,reedBed,Mathf.Clamp01((strikeClock-WarningTime-LungeTime)/1.7f));
        return lunging && TouchesCrocodile(pos);
    }

    public override string Hint(int stage,bool carrying)
    {
        if(carrying && stage==2) return "Wait for footprints at the reeds. Bring the egg home.";
        if(carrying) return "Follow the arrow back to the lantern tree.";
        return stage switch
        {
            0=>"Cross the dry root. Find the kingfisher feather.",
            1=>"Wait for the turtle. Cross its shell to find the otter shell.",
            _=>"Wade through the reeds to find the turtle egg."
        };
    }
}
