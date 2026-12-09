using UnityEngine;
using static DioramaMesh;

internal sealed class MangroveTrail : ExpeditionMap
{
    const float WestEdge = 5f, EastEdge = 10f, RootZ = 8f, FordZ = -5f, ShellWidth = 1.15f;
    static readonly Color Bark = Ink("84533C"), Leaf = Ink("417D56"), Moss = Ink("82AA54");
    static readonly Color Shell = Ink("45694F"), Gold = Ink("E1B75D"), Cream = Ink("FBE9AF");
    static readonly Vector3[] Sites = { V(14,0,3), V(17,0,-6), V(18,0,8) };
    readonly Transform turtle, croc, warning;
    readonly Transform[] reeds = new Transform[2];
    readonly Transform[] wildlife = new Transform[Sites.Length];
    readonly TrailSignal turtleSign, fordSign;
    float turtleClock = 8.5f, strikeClock;
    bool shellOpen;

    public MangroveTrail(Material material, Transform root) : base(material,root)
    {
        turtleSign=TrailSignal.Create("Turtle crossing sign",material,root,V(7.5f,0,1.5f));
        fordSign=TrailSignal.Create("Crocodile ford sign",material,root,V(7.5f,0,FordZ-1.3f));
        fordSign.Show(true);
        TrailSignal.Create("Dry root sign",material,root,V(7.5f,0,RootZ+1.4f)).Show(true);
        var map = new DioramaMesh();
        map.Block(V(8,-.91f,0),V(72,.4f,54),Ink("3D9A92"));
        Bank(map,-4,WestEdge);
        Bank(map,EastEdge,21);
        // A broad, dry mangrove root gives the player a permanent alternative crossing.
        map.Block(V(7.5f,-.14f,RootZ),V(5.4f,.28f,2.8f),Bark);
        for(int i=0;i<5;i++)
            map.Beam(V(4.8f,-.08f,RootZ-1.05f+i*.52f),V(10.2f,-.08f,RootZ-1.02f+i*.52f),.15f,Ink("BC9368"));
        map.Block(V(7.5f,-.14f,FordZ),V(5.2f,.16f,2.2f),Ink("8AC6A7"));
        for(int i=0;i<5;i++)
            map.Oval(V(5.5f+i,-.07f,FordZ+((i%2)-.5f)*.6f),V(.39f,.09f,.3f),Ink("B4B698"));
        for(int i=0;i<2;i++)
        {
            float x=i==0 ? WestEdge-.5f : EastEdge+.5f;
            map.Beam(V(x,0,FordZ-1.3f),V(x,1.18f,FordZ-1.3f),.09f,Bark);
            map.Oval(V(x,1.26f,FordZ-1.3f),V(.22f,.27f,.22f),Gold);
        }
        for(int i=0;i<6;i++)
        {
            float x = i%2==0 ? -3.8f : 20.8f;
            Tree(map,V(x,0,-9.8f+(i/2)*9.8f),i);
        }
        // The lantern tree marks the delivery bank from all three crossings.
        Vector3 lanternTree=V(-1.8f,0,2.4f);
        Tree(map,lanternTree,7);
        map.Beam(lanternTree+V(0,2,0),lanternTree+V(1.9f,2.8f,0),.16f,Bark);
        map.Beam(lanternTree+V(1.6f,2.65f,0),lanternTree+V(1.6f,2.2f,0),.04f,Bark);
        map.Oval(lanternTree+V(1.6f,1.96f,0),V(.3f,.38f,.3f),Cream);
        for(int i=0;i<6;i++)
            map.Block(V(0,.03f,-1.25f+i*.5f),V(3.2f,.06f,.45f),Ink("B88052"));
        foreach(var site in Sites)
        {
            map.Disc(site+Vector3.up*.04f,V(.95f,.05f,.95f),Gold);
            map.Disc(site+Vector3.up*.10f,V(.7f,.04f,.7f),Bark);
        }
        map.Finish("Mangrove banks and dry root crossing",material,root);

        var animal = new DioramaMesh();
        animal.Oval(V(0,-.29f,0),V(3.15f,.38f,1.85f),Shell);
        animal.Block(V(0,-.09f,0),V(5.15f,.18f,2.4f),Moss);
        for(int i=-2;i<=2;i++)
            animal.Block(V(i*.9f,.012f,0),V(.76f,.035f,1.65f),Shell);
        animal.Oval(V(0,-.06f,-1.96f),V(.71f,.42f,.76f),Moss);
        foreach(int side in new[]{-1,1})
        {
            animal.Oval(V(side*.38f,.2f,-2.34f),V(.14f,.14f,.13f),Cream);
            animal.Oval(V(side*.39f,.23f,-2.44f),V(.08f,.09f,.07f),Shell);
            foreach(int end in new[]{-1,1})
                animal.Oval(V(side*2,-.36f,end*1.44f),V(.6f,.19f,.7f),Leaf);
        }
        turtle = animal.Finish("Giant river turtle",material,root);
        turtle.localPosition=V(7.5f,-.7f,4f);

        var reptile = new DioramaMesh();
        reptile.Oval(V(0,.16f,0),V(.55f,.31f,1.3f),Leaf);
        reptile.Block(V(0,.22f,.98f),V(.82f,.36f,1.23f),Moss);
        reptile.Beam(V(0,.2f,-.7f),V(.31f,.11f,-2.1f),.19f,Leaf);
        foreach(int side in new[]{-1,1})
            reptile.Oval(V(side*.24f,.45f,.68f),V(.13f,.14f,.13f),Gold);
        croc=reptile.Finish("Mud crocodile",material,root);
        croc.localPosition=V(7.5f,0,FordZ-4);

        for(int i=0;i<reeds.Length;i++)
        {
            var reed=new DioramaMesh();
            for(int j=0;j<5;j++)
                reed.Beam(V(j*.11f,0,0),V(j*.13f,.8f+.12f*(j%3),.18f),.055f,Leaf);
            reeds[i]=reed.Finish("Crocodile reeds",material,root);
            reeds[i].localPosition=V(6.6f+i*1.45f,0,FordZ-3.2f);
        }
        var lane=new DioramaMesh();
        for(int i=0;i<7;i++)
        {
            Vector3 tip=V(0,.07f,-2.8f+i);
            lane.Beam(tip+V(-.46f,0,-.35f),tip,.06f,Cream);
            lane.Beam(tip+V(.46f,0,-.35f),tip,.06f,Cream);
        }
        warning=lane.Finish("Crocodile lunge markings",material,root);
        warning.localPosition=V(7.5f,0,FordZ);
        warning.gameObject.SetActive(false);
        var bird=new DioramaMesh();
        bird.Beam(Vector3.zero,V(0,1.15f,0),.09f,Bark);
        bird.Oval(V(0,1.4f,0),V(.23f,.32f,.23f),Ink("398C9F"));
        bird.Oval(V(0,1.67f,.05f),V(.23f,.23f,.24f),Ink("4383A8"));
        bird.Beam(V(0,1.67f,.18f),V(0,1.66f,.51f),.06f,Gold);
        wildlife[0]=bird.Finish("Kingfisher perch",material,root);
        var otter=new DioramaMesh();
        otter.Oval(V(0,.34f,0),V(.34f,.4f,.64f),Bark);
        otter.Oval(V(0,.65f,.39f),V(.34f,.34f,.32f),Bark);
        otter.Oval(V(0,.56f,.65f),V(.22f,.13f,.15f),Cream);
        otter.Beam(V(0,.22f,-.36f),V(.23f,.1f,-1.08f),.12f,Bark);
        foreach(int side in new[]{-1,1})
            otter.Oval(V(side*.2f,.73f,.63f),V(.05f,.05f,.05f),Shell);
        wildlife[1]=otter.Finish("River otter",material,root);
        var baby=new DioramaMesh();
        baby.Oval(V(0,.2f,0),V(.43f,.24f,.5f),Shell);
        baby.Oval(V(0,.21f,.48f),V(.2f,.18f,.22f),Moss);
        foreach(int side in new[]{-1,1})
            foreach(int end in new[]{-1,1})
                baby.Oval(V(side*.37f,.08f,end*.24f),V(.18f,.08f,.12f),Moss);
        wildlife[2]=baby.Finish("River turtle hatchling",material,root);
        for(int i=0;i<wildlife.Length;i++)
            wildlife[i].localPosition=V(-1.5f+i*1.5f,0,1.65f);
        ShowProgress(0);
    }

    static void Bank(DioramaMesh map,float left,float right)
    {
        float mid=(left+right)*.5f;
        map.Block(V(mid,-.45f,0),V(right-left,.8f,20),Bark);
        map.Block(V(mid,-.07f,0),V(right-left,.14f,20),Ink("A4B465"));
    }

    static void Tree(DioramaMesh map,Vector3 foot,int seed)
    {
        Vector3 crown=foot+V(0,2.9f,0);
        map.Beam(foot,crown,.28f,Bark);
        for(int i=0;i<4;i++)
        {
            var rotation=Quaternion.Euler(0,seed*27+i*90,0);
            map.Beam(foot+Vector3.up,foot+rotation*V(1.3f,-.24f,.3f),.13f,Bark);
            map.Oval(crown+rotation*V(.75f,0,0),V(1.23f,.79f,1.13f),i%2==0?Leaf:Moss);
        }
    }

    public override Vector3 Pickup(int stage)=>Sites[Mathf.Clamp(stage,0,Sites.Length-1)];
    public override Vector3 Goal(int stage)=>Vector3.zero;
    public override void ShowProgress(int count)
    {
        for(int i=0;i<wildlife.Length;i++) wildlife[i].gameObject.SetActive(i<count);
    }

    bool Walkable(Vector3 p)
    {
        if(p.x < -4 || p.x > 21 || Mathf.Abs(p.z)>10) return false;
        return p.x<=WestEdge || p.x>=EastEdge || Mathf.Abs(p.z-RootZ)<=1.33f ||
               Mathf.Abs(p.z-FordZ)<=1.05f ||
               (shellOpen && Mathf.Abs(p.z)<=ShellWidth);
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
        return from;
    }

    public override bool Tick(float dt,Vector3 pos,int stage,bool carrying)
    {
        bool aboard=pos.x>WestEdge && pos.x<EastEdge && Mathf.Abs(pos.z)<=ShellWidth;
        if(!aboard) turtleClock=Mathf.Repeat(turtleClock+dt,11f);
        shellOpen=turtleClock<6f || aboard;
        turtleSign.Show(shellOpen && (aboard || turtleClock<5.4f));
        float dive=shellOpen?0:Mathf.Sin((turtleClock-6f)*Mathf.PI/5f);
        turtle.localPosition=V(7.5f,-.7f*dive,4f*dive);
        bool active=stage>=1 && carrying;
        strikeClock=active?Mathf.Repeat(strikeClock+dt,7f):0;
        fordSign.Show(!active || strikeClock>=3f);
        warning.gameObject.SetActive(active && strikeClock<2f);
        for(int i=0;i<reeds.Length;i++)
        {
            float lean=active && strikeClock<2 ? 24f+8f*Mathf.Sin(strikeClock*14) : 0;
            reeds[i].localRotation=Quaternion.Euler(0,0,i==0?lean:-lean);
        }
        float travel=strikeClock<2?0:strikeClock<3?strikeClock-2:1-Mathf.Clamp01((strikeClock-3)/3f);
        croc.localPosition=V(7.5f,0,FordZ+Mathf.Lerp(-4,4,travel));
        return active && strikeClock>=2 && strikeClock<3 &&
               Mathf.Abs(pos.x-7.5f)<.9f && Mathf.Abs(pos.z-croc.localPosition.z)<1.3f;
    }

    public override string Hint(int stage,bool carrying)
    {
        if(carrying && stage>=1) return "Dodge the crocodile's marked lane and return to the dock.";
        return carrying ? "Cross the turtle or take the high root back to the dock." :
                          "Cross the resting turtle, wade the pale ford, or take the high root.";
    }
}
