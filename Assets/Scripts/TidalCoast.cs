using UnityEngine;
using static DioramaMesh;

// One continuous surface supplies the beach silhouette, footing, dune colour and paths.
internal static class TidalCoast
{
    public const float WaterY=-.61f;
    const int West=-34,South=-29,Columns=111,Rows=59;
    static readonly float[,] heights=new float[Columns,Rows];
    static readonly Color Surf=Ink("9B9E83"), Wet=Ink("B7A47E"), Sand=Ink("E4CC9A"),
        Grass=Ink("96AA68"), Meadow=Ink("759862"), Heath=Ink("838F65"), Basalt=Ink("696E71");

    static TidalCoast()
    {
        for(int z=0;z<Rows;z++)
        for(int x=0;x<Columns;x++)
            heights[x,z]=Elevation(x+West,z+South);
    }

    static float Ramp(float a,float b,float value)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,value));
    static int Island(float x)=>Mathf.Clamp(Mathf.RoundToInt((x+15)/35),0,2);
    static float Center(int island)=>-15+35*island;
    static float Shore(float x,float z,int island)
    {
        float dx=x-Center(island);
        // Suppress tidal cuts at the two crossings, where the planks must meet both banks.
        float anchor=Ramp(1.75f,5,Mathf.Abs(Mathf.Abs(z)-10));
        float edge=14.55f+anchor*(1.45f*Mathf.Sin(z*.31f+island+Mathf.Sign(dx)*2)
            +.62f*Mathf.Cos(z*.77f-island));
        float end=23f+.9f*Mathf.Sin(dx*.47f+island*2)+1.25f*Mathf.Cos(dx*.26f+Mathf.Sign(z));
        // Rounded corners converge to broad, irregular sandy spits.
        float qx=Mathf.Abs(dx)-(edge-6), qz=Mathf.Abs(z)-(end-6);
        return 6-Mathf.Min(Mathf.Max(qx,qz),0)-Mathf.Sqrt(Mathf.Max(0,qx)*Mathf.Max(0,qx)+Mathf.Max(0,qz)*Mathf.Max(0,qz));
    }

    static float Elevation(float x,float z)
    {
        int island=Island(x);
        float d=Shore(x,z,island), dx=x-Center(island);
        float slope=Mathf.Lerp(-1.37f,.02f,Ramp(-1.5f,1.3f,d));
        // Flatten the bridge abutments and habitat floors. Dunes rise behind the routes.
        float nearBridge=(1-Ramp(1.8f,3.5f,Mathf.Abs(Mathf.Abs(z)-10)))*Ramp(10.4f,13.7f,Mathf.Abs(dx));
        slope=Mathf.Lerp(slope,Mathf.Lerp(-1.42f,0,Ramp(-.65f,.05f,d)),nearBridge);
        float dune=Ramp(9,16,Mathf.Abs(z))*(.68f+.40f*Mathf.Sin(dx*.36f+island)+.30f*Mathf.Cos(z*.39f+.18f*dx));
        float poolMask=island==1?Ramp(4.7f,8,new Vector2(dx,z-13.5f).magnitude):
            island==2?Ramp(4.8f,8,new Vector2(x-54,z+6.8f).magnitude):1;
        float siteMask=island==2?Ramp(4.6f,7,new Vector2(x-61,z-15).magnitude):1;
        return slope+Mathf.Max(0,dune)*Ramp(.7f,3.5f,d)*poolMask*siteMask*(1-nearBridge);
    }

    public static float Height(float x,float z)
    {
        float col=Mathf.Clamp(x-West,0,Columns-1), row=Mathf.Clamp(z-South,0,Rows-1);
        int i=Mathf.Min((int)col,Columns-2),j=Mathf.Min((int)row,Rows-2);
        float u=col-i,v=row-j;
        float a=heights[i,j],d=heights[i+1,j+1];
        return v>=u ? a+(heights[i,j+1]-a)*(v-u)+(d-a)*u : a+(heights[i+1,j]-a)*(u-v)+(d-a)*v;
    }

    static Color Shade(float x,float z)
    {
        int island=Island(x);
        float dx=x-Center(island),d=Shore(x,z,island);
        float pattern=Mathf.Sin(.43f*dx+.21f*z)+.5f*Mathf.Cos(.81f*z-.29f*dx);
        // Winding sandy tracks remain legible without stacking flat road polygons on the grass.
        float curve=Mathf.Sin(dx*.23f+island)*.86f*(1-Ramp(10,14,Mathf.Abs(dx)));
        float track=Mathf.Min(Mathf.Abs(z-curve),Mathf.Abs(Mathf.Abs(z-curve)-10));
        track=Mathf.Min(track,Mathf.Abs(Mathf.Abs(dx+.60f*Mathf.Sin(z*.29f))-8));
        if(island==0 && z>=8) track=Mathf.Min(track,ScenicTrail.Distance(2,x,z));
        Color field=Color.Lerp(island==0?Grass:island==1?Meadow:Heath,Sand,.13f+.08f*pattern);
        if(island==2 && z< -10) field=Color.Lerp(field,Basalt,.35f*Ramp(10,16,-z));
        Color land=Color.Lerp(Sand,field,Ramp(2.9f,6.8f,d+.9f*pattern)*Ramp(.95f,1.7f,track));
        return Color.Lerp(Color.Lerp(Surf,Wet,Ramp(-1,.2f,d)),land,Ramp(.05f,2.5f,d+.27f*pattern));
    }

    public static void Build(Material ground,Transform root)
    {
        var m=new DioramaMesh();
        var colors=new Color[Columns,Rows];
        for(int z=0;z<Rows;z++)
        for(int x=0;x<Columns;x++) colors[x,z]=Shade(West+x,South+z);
        for(int z=0;z<Rows-1;z++)
        for(int x=0;x<Columns-1;x++)
        {
            float px=West+x,pz=South+z;
            var a=V(px,heights[x,z],pz); var b=V(px+1,heights[x+1,z],pz);
            var c=V(px,heights[x,z+1],pz+1); var d=V(px+1,heights[x+1,z+1],pz+1);
            if(Mathf.Max(Mathf.Max(a.y,b.y),Mathf.Max(c.y,d.y))<WaterY-.2f) continue;
            m.SmoothFace(a,c,d,colors[x,z],colors[x,z+1],colors[x+1,z+1]);
            m.SmoothFace(a,d,b,colors[x,z],colors[x+1,z+1],colors[x+1,z]);
        }
        m.Finish("Sculpted dune beaches",ground,root);
    }

    public static void Beacon(DioramaMesh m,Vector3 foot,int island)
    {
        Color white=Ink("EFE2CA"), red=Ink("A95746"), rail=Ink("4C6869");
        float height=4.7f+island*.35f;
        var accent=island==0?Ink("DE6551"):island==1?Ink("239F97"):Ink("687DB0");
        // Join painted sections at their rims so the tower has no overlapping stripe faces.
        float[] bands={0,.32f,.45f,.61f,.75f,.81f};
        float[] radii={.99f,.815f,.772f,.71f,.668f,.624f};
        for(int row=0;row<bands.Length-1;row++)
        {
            Color paint=row%2==0?white:accent;
            Vector3 At(int i,int j)
            {
                float a=i*Mathf.PI/12;
                return foot+V(Mathf.Cos(a)*radii[j],bands[j]*height,Mathf.Sin(a)*radii[j]);
            }
            for(int i=0;i<24;i++)
            {
                var a=At(i,row);var b=At(i,row+1);
                var c=At(i+1,row+1);var d=At(i+1,row);
                m.Face(a,b,c,paint);m.Face(a,c,d,paint);
            }
        }
        m.Rings(foot,V(1,height,1),new[]{.81f,.84f,.89f},new[]{.64f,.96f,.92f},24,rail);
        m.Rings(foot,V(1,height,1),new[]{-.04f,.04f,.07f,.09f},new[]{1.08f,1.1f,1.07f,.98f},24,rail);
        var door=foot+V(-.93f,.56f,0);
        m.SoftBox(door,V(.21f,1.12f,.77f),rail,.09f);
        m.Oval(door+V(.047f,.52f,0),V(.15f,.38f,.386f),rail);
        m.Oval(door+V(-.11f,.37f,0),V(.069f,.162f,.162f),Ink("FFDA86"));
        m.Oval(door+V(-.12f,-.08f,.23f),Vector3.one*.07f,accent);
        Vector3 Post(int i)=>foot+V(Mathf.Cos(i*Mathf.PI/6),.898f*height,Mathf.Sin(i*Mathf.PI/6));
        m.Oval(foot+Vector3.up*(.88f*height),V(1.13f,.107f,1.13f),rail,0,24);
        for(int j=0;j<12;j++)
        {
            var top=Post(j)+Vector3.up*.32f;
            m.Beam(Post(j),top,.031f,rail,6);
            m.Beam(top,Post(j+1)+Vector3.up*.32f,.042f,accent,7);
        }
        // A glazed lantern gallery framed by dark mullions and a copper hood.
        float gallery=.89f*height;
        var lens=foot+Vector3.up*(gallery+.51f);
        m.Rings(lens,Vector3.one,new[]{-.52f,-.34f,-.21f,.23f,.36f,.49f},
            new[]{.39f,.5f,.534f,.534f,.5f,.39f},14,Ink("FFBF4B"));
        m.Disc(lens,V(.547f,.149f,.547f),Ink("FFF4B5"),16);
        for(int j=0;j<6;j++)
        {
            float a=j*Mathf.PI/3;
            Vector3 post=lens+V(Mathf.Sin(a)*.596f,0,Mathf.Cos(a)*.596f);
            m.Beam(post-Vector3.up*.54f,post+Vector3.up*.52f,.057f,rail,6);
        }
        var eaves=lens+Vector3.up*.49f;
        m.Disc(eaves,V(.87f,.06f,.87f),rail,20);
        m.Rings(eaves,Vector3.one,new[]{.04f,.12f,.21f,.32f,.48f,.61f},
            new[]{.93f,.94f,.74f,.53f,.33f,.12f},20,island==1?accent:red);
        var peak=eaves+Vector3.up*.68f;
        m.Oval(peak,Vector3.one*.164f,Ink("FFD474"),0,10);
        m.Beam(peak,peak+Vector3.up*.93f,.043f,rail,7);
        var flagTop=peak+Vector3.up*.91f;
        var tip=flagTop+V(.94f,-.13f,.18f);
        var lower=flagTop-Vector3.up*.49f;
        m.Face(flagTop,lower,tip,accent);
        m.Face(flagTop,tip,lower,accent);
        m.Beam(flagTop,tip,.027f,white,5);
        // Two land-facing windows use shallow glazed drums instead of round protrusions.
        for(int side=-1;side<=1;side+=2)
        {
            var outward=V(.56f*side,0,foot.z<0?.83f:-.83f);
            var center=foot+outward*.829f+Vector3.up*(height*.25f);
            m.Beam(center-outward*.11f,center+outward*.091f,.245f,rail,12);
            m.Beam(center+outward*.09f,center+outward*.11f,.183f,Ink("FFDE86"),12);
            m.Beam(center+outward*.119f-Vector3.up*.185f,center+outward*.119f+Vector3.up*.185f,.024f,rail,5);
        }
    }

    public static void Pool(DioramaMesh m,Vector3 center,float width,float depth)
    {
        const int n=40;
        var bank=new Vector3[n];var lip=new Vector3[n];var inside=new Vector3[n];
        for(int i=0;i<n;i++)
        {
            float a=i*2*Mathf.PI/n;
            float bend=1+.10f*Mathf.Sin(3*a+center.x)+.055f*Mathf.Cos(5*a);
            Vector3 offset=V(width*bend*Mathf.Cos(a),0,depth*bend*Mathf.Sin(a));
            bank[i]=center+offset*1.13f;bank[i].y=Height(bank[i].x,bank[i].z)+.045f;
            lip[i]=center+offset+Vector3.up*.14f;
            inside[i]=center+offset*.66f+Vector3.up*.12f;
        }
        Color sand=Ink("CAC297"), shallows=Ink("77B8A6"), deep=Ink("3E9297");
        for(int i=0;i<n;i++)
        {
            int j=(i+1)%n;
            m.SmoothFace(bank[i],lip[i],bank[j],sand,shallows,sand);
            m.SmoothFace(bank[j],lip[i],lip[j],sand,shallows,shallows);
            m.SmoothFace(lip[i],inside[i],lip[j],shallows,deep,shallows);
            m.SmoothFace(lip[j],inside[i],inside[j],shallows,deep,deep);
            m.SmoothFace(inside[i],center+Vector3.up*.12f,inside[j],deep);
            if(i%6!=0) continue;
            var pebble=bank[i];
            StorybookStone.Build(m,pebble,V(.4f,.19f,.31f),i%8==0?Ink("879285"):Ink("ACAA91"),i*7);
        }
    }

    public static void Stack(DioramaMesh m,Vector3 foot,float radius,float height,int seed)
    {
        const int sides=20;
        Vector3 Point(int i,int layer)
        {
            float a=(i%sides)*2*Mathf.PI/sides+.17f*seed;
            float band=layer==0?1.22f:layer==1?1:layer==2?.78f:.66f;
            float r=radius*band*(1+.16f*Mathf.Sin(3*a+seed));
            float h=layer==0?0:layer==1?.32f:layer==2?.69f:1f;
            return foot+V(Mathf.Cos(a)*r-.22f*layer,height*h+.14f*Mathf.Cos(a*2),Mathf.Sin(a)*r*.83f);
        }
        Color[] bands={Ink("536869"),Ink("758180"),Ink("92988A")};
        for(int i=0;i<sides;i++)
        {
            for(int layer=0;layer<3;layer++)
            {
                Vector3 a=Point(i,layer),b=Point(i+1,layer),c=Point(i,layer+1),d=Point(i+1,layer+1);
                m.SmoothFace(a,c,b,bands[layer]);m.SmoothFace(b,c,d,bands[layer]);
            }
            m.SmoothFace(Point(i,3),foot+V(-.6f,height+.16f,0),Point(i+1,3),Ink("90A85F"));
            if((i+seed)%6!=0) continue;
            var sprout=Vector3.Lerp(Point(i,3),foot+V(-.6f,height+.16f,0),.38f);
            m.Oval(sprout,V(.36f,.24f,.31f)*radius,Ink("3F8662"),i,7);
            m.Oval(sprout+V(.24f,.26f,.12f),V(.27f,.22f,.26f)*radius,Ink("90B95C"),i,6);
        }
    }

    public static void Palm(DioramaMesh m,Vector3 basePoint,int seed)
    {
        var random=new System.Random(seed);
        float Next()=>(float)random.NextDouble();
        float size=.82f+.48f*Next(), twist=Next()*6.28f;
        Vector3 Radial(float a)=>V(Mathf.Cos(a),0,Mathf.Sin(a));
        Vector3 lean=Radial(twist)*(.7f+Next())*size;
        Vector3 low=basePoint+Vector3.up*size;
        Vector3 middle=basePoint+Vector3.up*2.25f*size+lean*.26f;
        Vector3 crown=basePoint+Vector3.up*3.7f*size+lean;
        // Understory stays inside the palm's existing footprint.
        StorybookPlants.Rosette(m,basePoint-Vector3.up*.04f,twist,1.07f,Ink("266B5B"),Ink("B4CF54"));
        if(seed%3==0)
        {
            var flower=basePoint+V(.28f,.53f,-.19f);
            m.Beam(basePoint,flower,.035f,Meadow,5);
            StorybookPlants.Blossom(m,flower,.34f,twist,Ink("F08D87"));
        }
        MangroveForest.Stem(m,new[]{basePoint-Vector3.up*.23f,basePoint,low,middle,
            Vector3.Lerp(middle,crown,.47f)-lean*.05f,crown},
            new[]{.39f*size,.34f*size,.217f*size,.177f*size,.146f*size,.131f*size},Ink("A28051"),11);
        for(int ring=0;ring<4;ring++)
        {
            var center=Vector3.Lerp(low,middle,ring/4f);
            float r=(.242f-.011f*ring)*size;
            m.Oval(center,V(r,.084f,r),Ink("BF9057"),0,10);
        }
        for(int j=0;j<9;j++)
        {
            Vector3 dir=Radial(twist+j*.698f+Next()*.16f);
            Vector3 side=Vector3.Cross(dir,Vector3.up);
            float radius=size*(1.67f+Next()*.70f);
            Vector3 Rib(float t)=>crown+dir*(t*radius)+Vector3.up*size*((1.9f+.49f*Mathf.Sin(j*2.4f+twist))*t-2.80f*t*t);
            m.Beam(crown,Rib(.45f),.044f*size,Ink("779253"),5);
            m.Beam(Rib(.45f),Rib(.94f),.032f*size,Ink("779253"),5);
            Color dark=Color.Lerp(Ink("346D58"),Ink("508654"),Next()), light=Color.Lerp(dark,Ink("A2BA63"),.57f);
            // A rolled blade, with pairwise cuts in its margin and a curved midrib.
            // Offset the underside so its smooth normals never cancel the top.
            for(int s=-1;s<=1;s+=2)
            {
                var a=crown;
                var b=crown+side*(s*.042f*size);
                for(int k=1;k<=12;k++)
                {
                    float t=k/12f;
                    float arch=Mathf.Sin(t*Mathf.PI);
                    float width=(.058f+.414f*arch)*(k%2==0?.84f:1);
                    var c=Rib(t);
                    var d=c+(side*(s*width)+dir*(.16f*arch)-Vector3.up*(.18f*arch+.031f))*size;
                    var lip=Vector3.up*(.035f*size);
                    if(s>0)
                    {
                        m.SmoothFace(a,b,c,light,dark,light);m.SmoothFace(b,d,c,dark,dark,light);
                        m.SmoothFace(a-lip,c-lip,b,dark);m.SmoothFace(b,c-lip,d,dark);
                    }
                    else
                    {
                        m.SmoothFace(a,c,b,light,light,dark);m.SmoothFace(b,c,d,dark,light,dark);
                        m.SmoothFace(a-lip,b,c-lip,dark);m.SmoothFace(b,d,c-lip,dark);
                    }
                    a=c;b=d;
                }
            }
        }
        for(int j=0;j<3;j++) m.Oval(crown+Radial(j*2.1f)*.18f-Vector3.up*.13f,V(.192f,.245f,.192f)*size,Ink("92603D"),0,11);
    }

    // The fan widens away from the hinge, with raised alternating pastel ribs.
    public static void Scallop(DioramaMesh m,Vector3 foot,float size,float yaw,Color tint)
    {
        var forward=V(Mathf.Cos(yaw),0,Mathf.Sin(yaw));
        var side=Vector3.Cross(Vector3.up,forward);
        var rim=Color.Lerp(tint,Color.white,.5f);
        m.Sculpt(20,5,(row,a)=>{
            float r=row switch {1=>.78f,2=>1,3=>.72f,_=>0};
            float rib=Mathf.Cos(a*10);
            float z=r*Mathf.Sin(a);
            float x=r*Mathf.Cos(a)*(.82f+.35f*z);
            float h=row switch {0=>-.34f,1=>-.18f,2=>.17f,3=>.41f,_=>.51f};
            var shell=(side*x+forward*z)*(1+.065f*rib)+Vector3.up*(h+.064f*rib*r);
            return (foot+shell*size,Color.Lerp(tint,rim,r*(.5f+.5f*rib)));
        });
    }

    public static void DuneGrass(DioramaMesh m,Vector3 foot,float yaw,float size)
    {
        Color straw=Ink("B7B674"), stem=Ink("73864E");
        for(int i=0;i<8;i++)
        {
            float a=yaw+i*2.40f;
            Vector3 radial=V(Mathf.Sin(a),0,Mathf.Cos(a));
            var baseLeaf=foot+radial*.14f*size;
            var tip=baseLeaf+(radial*(.25f+.036f*i)+Vector3.up*(.4f+.09f*(i%3)))*size;
            StorybookPlants.Blade(m,baseLeaf-Vector3.up*.04f,tip,.067f*size,stem,straw);
        }
    }
}
