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
        Color field=Color.Lerp(island==0?Grass:island==1?Meadow:Heath,Sand,.13f+.08f*pattern);
        if(island==2 && z< -10) field=Color.Lerp(field,Basalt,.35f*Ramp(10,16,-z));
        Color land=Color.Lerp(Sand,field,Ramp(2.9f,6.8f,d+.9f*pattern)*Ramp(.65f,2.1f,track));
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
            m.Face(a,c,d,colors[x,z],colors[x,z+1],colors[x+1,z+1]);
            m.Face(a,d,b,colors[x,z],colors[x+1,z+1],colors[x+1,z]);
        }
        m.Finish("Sculpted dune beaches",ground,root);
    }

    public static void Beacon(DioramaMesh m,Vector3 foot,int island)
    {
        Color white=Ink("EFE2CA"), red=Ink("A95746"), rail=Ink("4C6869");
        float height=4.7f+island*.35f;
        m.Rings(foot,V(.99f,height,.99f),new[]{0f,.22f,.5f,.81f},new[]{1f,.84f,.71f,.63f},12,white);
        m.Rings(foot,V(.99f,height,.99f),new[]{.81f,.84f,.89f},new[]{.64f,.85f,.82f},12,red);
        for(int j=0;j<6;j++)
        {
            float a=j*Mathf.PI/3;
            Vector3 post=V(Mathf.Sin(a)*.56f,0,Mathf.Cos(a)*.56f);
            m.Beam(foot+post+Vector3.up*.89f*height,foot+post+Vector3.up*height,.052f,rail,6);
        }
        m.Oval(foot+Vector3.up*.945f*height,V(.32f,.29f,.32f),Ink("F6CD77"),0,10);
        m.Point(foot+Vector3.up*(height+.22f),V(.83f,.25f,.83f),island==1?rail:red,0,12);
    }

    public static void Pool(DioramaMesh m,Vector3 center,float width,float depth)
    {
        const int n=24;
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
            m.Face(bank[i],lip[i],bank[j],sand,shallows,sand);
            m.Face(bank[j],lip[i],lip[j],sand,shallows,shallows);
            m.Face(lip[i],inside[i],lip[j],shallows,deep,shallows);
            m.Face(lip[j],inside[i],inside[j],shallows,deep,deep);
            m.Face(inside[i],center+Vector3.up*.12f,inside[j],deep);
            if(i%4!=0) continue;
            var pebble=bank[i];
            m.Oval(pebble,V(.4f,.19f,.31f),i%8==0?Ink("879285"):Ink("ACAA91"),i*7,8);
        }
    }

    public static void Stack(DioramaMesh m,Vector3 foot,float radius,float height,int seed)
    {
        const int sides=9;
        Vector3 Point(int i,int layer)
        {
            float a=i*2*Mathf.PI/sides+.17f*seed;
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
                m.Face(a,c,b,bands[layer]);m.Face(b,c,d,bands[layer]);
            }
            m.Face(Point(i,3),foot+V(-.6f,height+.16f,0),Point(i+1,3),Ink("969F80"));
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
        m.Beam(basePoint-Vector3.up*.23f,low,.255f*size,Ink("827250"),8);
        m.Beam(low,middle,.205f*size,Ink("9A8460"),8);
        m.Beam(middle,crown,.155f*size,Ink("A08C65"),8);
        for(int j=0;j<9;j++)
        {
            Vector3 dir=Radial(twist+j*.698f+Next()*.16f);
            Vector3 side=Vector3.Cross(dir,Vector3.up);
            float radius=size*(1.54f+Next()*.60f);
            Vector3 Rib(float t)=>crown+dir*(t*radius)+Vector3.up*size*(1.9f*t-2.80f*t*t);
            m.Beam(crown,Rib(.45f),.044f*size,Ink("779253"),5);
            m.Beam(Rib(.45f),Rib(.94f),.032f*size,Ink("779253"),5);
            Color dark=Color.Lerp(Ink("346D58"),Ink("508654"),Next()), light=Color.Lerp(dark,Ink("A2BA63"),.57f);
            for(int k=0;k<6;k++)
            {
                float t=.09f+k*.145f;
                Vector3 near=Rib(t),far=Rib(t+.135f);
                for(int s=-1;s<=1;s+=2)
                {
                    float width=(.23f+.28f*Mathf.Sin(t*3.14f))*size;
                    var tip=far+dir*.21f+side*s*width-Vector3.up*.21f*size;
                    // Both sides of thin fronds are visible from a low orbit camera.
                    m.Face(near,tip,far,light);
                    m.Face(near,far,tip,dark);
                }
            }
        }
        for(int j=0;j<3;j++) m.Oval(crown+Radial(j*2.1f)*.18f-Vector3.up*.13f,V(.15f,.19f,.15f)*size,Ink("826748"),0,7);
    }

    public static void DuneGrass(DioramaMesh m,Vector3 foot,float yaw,float size)
    {
        Color straw=Ink("B7B674"), stem=Ink("73864E");
        for(int i=0;i<8;i++)
        {
            float a=yaw+i*2.40f;
            Vector3 radial=V(Mathf.Sin(a),0,Mathf.Cos(a)), across=Vector3.Cross(radial,Vector3.up);
            var baseLeaf=foot+radial*.14f*size;
            var tip=baseLeaf+(radial*(.25f+.036f*i)+Vector3.up*(.4f+.09f*(i%3)))*size;
            var l=baseLeaf+across*.063f*size;var r=baseLeaf-across*.063f*size;
            m.Face(l,r,tip,stem,stem,straw);m.Face(r,l,tip,stem,stem,straw);
        }
    }
}
