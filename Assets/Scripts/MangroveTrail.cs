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
    readonly Transform turtle, croc, warning, tailFin;
    readonly Transform[] paddles=new Transform[5];
    float animalClock;
    readonly Transform[] reeds = new Transform[2];
    readonly MangroveWildlife wildlife;
    readonly MangroveBeaconGrove grove;
    readonly TrailSignal turtleSign, fordSign;
    const float DockPause=3.4f, SwimTime=3f, ShellRadius=1.32f;
    static readonly int ShellWake=Shader.PropertyToID("_ShellWake");
    float turtleClock, rideDelta, strikeClock;
    bool rider;
    readonly TrailSignal returnTurtleSign;
    bool encounterStarted;

    public MangroveTrail(Material material, Transform root) : base(material,root)
    {
        turtleSign=TrailSignal.Create("Turtle crossing sign",material,root,V(TurtleCreek.west-.6f,0,TurtleCreek.z+1.5f));
        returnTurtleSign=TrailSignal.Create("Return turtle crossing",material,root,V(TurtleCreek.east+.6f,0,TurtleCreek.z+1.5f));
        fordSign=TrailSignal.Create("Crocodile ford sign",material,root,V(Ford.Mid,0,Ford.z-1.45f));
        fordSign.Show(true);
        TrailSignal.Create("Dry root sign",material,root,V(RootCreek.Mid,0,RootCreek.z+1.4f)).Show(true);
        var map = new DioramaMesh();
        var water=new DioramaMesh();
        water.Block(V(18,-.91f,0),V(620,.4f,620),Ink("3D9A92"));
        water.Finish("Mangrove creek water",Resources.Load<Material>("CreekWater"),root);
        MangroveTerrain.Build(map);
        CoastalBend.Roots.Plant(map,3);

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
                if(k>0)
                {
                    Color wood=rootIndex%2==0?Bark:Ink("AA7951");
                    map.Beam(last,node,.228f,wood,12);
                    map.Oval(node,Vector3.one*.229f,wood,0,9);
                }
                last=node;
            }
        }
        for(int i=0;i<7;i++)
        {
            float x=Ford.west+.42f+i*.68f,z=Ford.z+.54f*Mathf.Sin(i*2.5f);
            StorybookStone.Build(map,Ground(x,z)-Vector3.up*.04f,V(.39f,.12f,.25f+.08f*(i%2)),Ink("ADA17E"),0);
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
            new Vector2(10.9f,-6.9f),new Vector2(12.7f,-7.6f),new Vector2(11.5f,8.2f),
            new Vector2(22.2f,7.5f),new Vector2(24.7f,6.6f),new Vector2(35.5f,-7.3f),
            new Vector2(37.1f,-6.9f),new Vector2(34.6f,8.15f)})
            MangroveForest.Tree(map,Ground(spot.x,spot.y),Mathf.RoundToInt(spot.x*3+spot.y));
        Vector3 lanternTree=Ground(-1.8f,4.15f);
        MangroveForest.Tree(map,lanternTree,7);
        map.Beam(lanternTree+V(0,2,0),lanternTree+V(1.9f,2.8f,0),.16f,Bark);
        map.Beam(lanternTree+V(1.6f,2.65f,0),lanternTree+V(1.6f,2.2f,0),.04f,Bark);
        map.Oval(lanternTree+V(1.6f,1.96f,0),V(.3f,.38f,.3f),Cream);
        // A bowed leaf roof sits above the three saved lanterns at the arrival dock.
        // Keep the face open for the returning courier and the crossing signs.
        for(int rib=-5;rib<=5;rib++)
        {
            float offset=rib*.41f;
            var center=V(1.8f,3.75f-.062f*offset*offset,-2.52f+offset);
            map.Oval(center,V(.69f,.21f,.30f),rib%2==0?Leaf:Ink("62A85F"),0,12);
            if(rib%2==0)
                map.Oval(center+V(.13f,.14f,0),V(.39f,.14f,.19f),Ink("9BD663"),0,9);
        }
        foreach(float z in new[]{-4.45f,-.66f})
        {
            // Lash the curved leaf roof to forked timber posts and a carved lotus finial.
            var knob=V(1.8f,3.64f,z);
            for(int side=-1;side<=1;side+=2)
                map.Beam(knob+V(0,-1.03f,0),knob+V(side*.52f,-.16f,0),.077f,Bark);
            for(int knot=0;knot<3;knot++)
                map.Disc(knob+V(0,-.75f+knot*.076f,0),V(.197f,.035f,.197f),Cream,10);
            StorybookPlants.Blossom(map,knob+Vector3.up*.055f,.43f,z,Ink("FFAE8E"));
            map.Oval(knob,V(.19f,.23f,.19f),Gold);
            map.Oval(knob+V(0,-.38f,0),V(.22f,.19f,.22f),Bark);
        }
        MangroveTerrain.Backdrop(map);
        MangroveUnderstory.Build(map);
        MangroveWildlife.BuildHabitats(map,Sites[1],Sites[2]);
        map.Finish("Mangrove banks and dry root crossing",Resources.Load<Material>("BiomeGround"),root);
        Shader.SetGlobalVector(ShellWake,Vector4.zero);
        turtle=MangroveAnimals.Turtle(material,root,paddles);
        turtle.localScale=V(.48f,1,.65f);
        turtle.localPosition=V(TurtleCreek.west+1,.08f,TurtleCreek.z);
        croc=MangroveAnimals.Crocodile(material,root,out tailFin);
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
        return CoastalBend.Roots.Guide(from,CreekTurn(from,target));
    }

    static Vector3 CreekTurn(Vector3 from,Vector3 target)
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
                return creek.west!=TurtleCreek.west || OnShell(p);
        return !CoastalBend.Roots.Blocks(p) && MangroveTerrain.OnBank(p.x,p.z);
    }

    bool OnShell(Vector3 p)
    {
        float u=(p.x-turtle.localPosition.x)/ShellRadius;
        float v=(p.z-TurtleCreek.z)/1.14f;
        return u*u+v*v<=1;
    }

    bool TouchesCrocodile(Vector3 pos)
    {
        Vector3 offset=pos-croc.localPosition;
        // The east-facing snout extends farther than the body. Include the runner's radius.
        return Ford.Between(pos) && offset.x> -1.48f && offset.x<1.84f && Mathf.Abs(offset.z)<=1.06f;
    }

    public override Vector3 Move(Vector3 from,Vector3 delta)
    {
        if(rider && TurtleCreek.Between(from))
            from.x=Mathf.Clamp(from.x+rideDelta,TurtleCreek.west,TurtleCreek.east);
        rideDelta=0;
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
            float u=(from.x-turtle.localPosition.x)/(3.18f*.48f),v=(from.z-TurtleCreek.z)/(2.07f*.65f);
            from.y=.08f-.32f+.38f*(1-u*u-v*v)+.03f;
        }
        return from;
    }

    public override bool Tick(float dt,Vector3 pos,int stage,bool carrying)
    {
        wildlife.Tick(dt,pos,stage,carrying);
        grove.Tick(dt,pos);
        rider=TurtleCreek.Between(pos) && OnShell(pos);
        float leg=DockPause+SwimTime;
        turtleClock=Mathf.Repeat(turtleClock+dt,2*leg);
        bool eastbound=turtleClock<leg;
        float progress=Mathf.SmoothStep(0,1,Mathf.InverseLerp(DockPause,leg,turtleClock%leg));
        float nextX=Mathf.Lerp(TurtleCreek.west+1,TurtleCreek.east-1,eastbound?progress:1-progress);
        rideDelta=nextX-turtle.localPosition.x;
        turtle.localPosition=V(nextX,.08f,TurtleCreek.z);
        // Move the limbs beneath the rideable shell, leaving the deck and
        // both crossing times exactly aligned with the navigation surface.
        animalClock+=dt;
        float effort=Mathf.Sin(Mathf.PI*progress);
        Shader.SetGlobalVector(ShellWake,new Vector4(nextX,TurtleCreek.z,effort,0));
        for(int i=0;i<4;i++)
        {
            float phase=animalClock*5+(i==1 || i==2?Mathf.PI:0);
            float side=i<2?-1:1;
            paddles[i].localRotation=Quaternion.Euler(0,side*(5+23*effort)*Mathf.Sin(phase),
                side*(-5+(4+10*effort)*Mathf.Cos(phase)));
        }
        var neck=Quaternion.Euler(3*Mathf.Sin(animalClock*2),(eastbound?1:-1)*effort*15,0);
        var neckBase=V(0,-.33f,1.46f);
        paddles[4].localRotation=neck;
        paddles[4].localPosition=neckBase-neck*neckBase;
        turtleSign.Show(nextX<=TurtleCreek.west+1.08f);
        returnTurtleSign.Show(nextX>=TurtleCreek.east-1.08f);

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
        var tailBase=V(.04f,.19f,-.9f);
        float bend=lunging?21*Mathf.Sin(across*2*Mathf.PI):winding?-15:7*Mathf.Sin(animalClock*3);
        tailFin.localRotation=Quaternion.Slerp(tailFin.localRotation,Quaternion.Euler(0,bend,0),1-Mathf.Exp(-17*dt));
        tailFin.localPosition=tailBase-tailFin.localRotation*tailBase;
        return lunging && TouchesCrocodile(pos);
    }

    public override string Hint(int stage,bool carrying)
    {
        if(carrying && stage==2) return "Wait for footprints at the reeds. Bring the egg home.";
        if(carrying) return "Follow the arrow back to the lantern tree.";
        return stage switch
        {
            0=>"Cross the dry root. Find the kingfisher feather.",
            1=>"Step onto the turtle. Ride to the shell skiff.",
            _=>"Wade through the reeds to find the turtle egg."
        };
    }
}
