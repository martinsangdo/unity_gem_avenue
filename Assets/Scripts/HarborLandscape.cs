using UnityEngine;
using static DioramaMesh;

internal static class HarborLandscape
{
    static readonly Color Grass=Ink("88A853"), Clover=Ink("699551"), Straw=Ink("B4AC69"),
        Path=Ink("DBBE87"), Sand=Ink("CAB380"), Wet=Ink("A19478"), Bark=Ink("785542");

    // Relief starts outside the courier's rectangular movement limit. The entire raid stays at y=0.
    static float Margin(float x,float z)
    {
        float dx=Mathf.Max(0,Mathf.Abs(x)-24),dz=Mathf.Max(0,Mathf.Abs(z)-11);
        return Mathf.Sqrt(dx*dx+dz*dz);
    }

    static float ShoreWidth(float x,float z)=>3.7f+.72f*Mathf.Sin(x*.31f+z*.15f)
        +.48f*Mathf.Sin(z*.52f-x*.17f)+.24f*Mathf.Cos(x*.92f+z*.14f);

    public static float Height(float x,float z)
    {
        float margin=Margin(x,z);
        float shelf=ShoreWidth(x,z);
        float dune=Mathf.Sin(Mathf.Clamp01(margin/2.45f)*Mathf.PI)*(.18f+.09f*Mathf.Sin(x*.65f-z*.27f));
        return dune-2.14f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(shelf-1.45f,shelf+2f,margin));
    }

    static float TrailDistance(float x,float z)
    {
        float side=Mathf.Abs(Mathf.Abs(z)-(4+3*Mathf.Cos(x*Mathf.PI/32)));
        float ends=Mathf.Max(0,Mathf.Abs(x)-16);
        float loop=Mathf.Sqrt(ends*ends+side*side);
        // The broad central track links the hatchery and first nest. Worn forks reach the side nests.
        float main=Mathf.Max(Mathf.Abs(z+.17f*Mathf.Sin(.43f*x))-.30f,Mathf.Abs(x)-15);
        float join=Mathf.Max(Mathf.Abs(Mathf.Abs(x)-15.9f),Mathf.Abs(z)-4);
        float southFork=Mathf.Max(Mathf.Abs(z+7.8f+.23f*Mathf.Sin(x)),Mathf.Abs(x-18.2f)-4);
        float northFork=Mathf.Max(Mathf.Abs(x-2.1f),Mathf.Abs(z-7.9f)-1.35f);
        float coralFork=Mathf.Max(Mathf.Abs(x+5.9f),Mathf.Abs(z+8)-1.32f);
        return Mathf.Min(Mathf.Min(loop,main),Mathf.Min(join,Mathf.Min(southFork,Mathf.Min(northFork,coralFork))));
    }

    static Color Tint(float x,float z)
    {
        float patch=Mathf.PerlinNoise(x*.24f+37,z*.26f+41);
        Color turf=Color.Lerp(Clover,Grass,patch);
        turf=Color.Lerp(turf,Straw,.38f*Mathf.PerlinNoise(x*.5f+21,z*.32f+14));
        float trail=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.48f,1.35f,TrailDistance(x,z)+.26f*(patch-.5f)));
        turf=Color.Lerp(turf,Path,trail*.94f);
        float margin=Margin(x,z);
        Color beach=Color.Lerp(Sand,Wet,Mathf.InverseLerp(ShoreWidth(x,z)-1,ShoreWidth(x,z)+.75f,margin));
        return Color.Lerp(turf,beach,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.48f,2.38f,margin+.45f*patch)));
    }

    public static void Build(Material material,Transform parent,DioramaMesh scenery)
    {
        var ocean=new DioramaMesh();
        ocean.Block(V(0,-1.85f,0),V(280,.3f,240),Ink("5DAAAF"));
        ocean.Finish("Harbor water",material,parent);
        var terrain=new DioramaMesh();
        const int cols=125,rows=73;
        var vertices=new Vector3[cols,rows];
        var colors=new Color[cols,rows];
        for(int j=0;j<rows;j++)
        for(int i=0;i<cols;i++)
        {
            float x=(i-62)*.5f,z=(j-36)*.5f;
            vertices[i,j]=V(x,Height(x,z),z);
            colors[i,j]=Tint(x,z);
        }
        for(int j=0;j<rows-1;j++)
        for(int i=0;i<cols-1;i++)
        {
            Vector3 a=vertices[i,j],b=vertices[i+1,j],c=vertices[i,j+1],d=vertices[i+1,j+1];
            if(Mathf.Max(Mathf.Max(a.y,b.y),Mathf.Max(c.y,d.y))< -1.73f) continue;
            terrain.Face(a,c,d,colors[i,j],colors[i,j+1],colors[i+1,j+1]);
            terrain.Face(a,d,b,colors[i,j],colors[i+1,j+1],colors[i+1,j]);
        }
        Material ground=Resources.Load<Material>("BiomeGround");
        terrain.Finish("Harbor meadow and tidal beach",ground?ground:material,parent);

        var random=new System.Random(474);
        float Range(float min,float max)=>min+(float)random.NextDouble()*(max-min);
        // Wind-pruned orchard trees grow in loose groups behind the raiding meadow.
        foreach(float x in new[]{-21f,-18.7f,-10f,-7.5f,4.5f,8.1f,18.6f,21.8f})
        {
            float z=Range(12.6f,13.8f);
            Vector3 foot=V(x,Height(x,z),z);
            float h=Range(2.1f,3.15f);
            Vector3 fork=foot+V(.24f,h*.62f,-.14f);
            scenery.Beam(foot-Vector3.up*.16f,fork,.21f,Bark,8);
            for(int k=0;k<4;k++)
            {
                float ang=k*1.82f+x;
                Vector3 limb=V(Mathf.Cos(ang),0,Mathf.Sin(ang));
                Vector3 crown=fork+limb*.87f+V(.20f,h*.32f+Range(-.2f,.37f),-.1f);
                scenery.Beam(fork,crown,.105f,Bark,7);
                scenery.Oval(crown,V(1.12f,.72f,.94f),k%2==0?Ink("618946"):Ink("71974B"),0,9);
                scenery.Oval(crown+limb*.83f-Vector3.up*.29f,V(.13f,.15f,.13f),Ink("DFA34A"),0,8);
            }
        }
        for(int i=0;i<160;i++)
        {
            float x=Range(-28,28),z=Range(-16,16);
            if(Margin(x,z)<.3f || Margin(x,z)>ShoreWidth(x,z)+.45f) continue;
            Vector3 basePoint=V(x,Height(x,z)-.03f,z);
            if(i%4==0)
            {
                scenery.Oval(basePoint,V(Range(.35f,.71f),Range(.13f,.30f),Range(.28f,.65f)),Ink("898F7C"),0,8);
                continue;
            }
            for(int k=0;k<5;k++)
            {
                float dir=k*2.4f+i;
                Vector3 side=V(Mathf.Cos(dir),0,Mathf.Sin(dir));
                Vector3 tangent=V(-side.z,0,side.x);
                Vector3 tip=basePoint+side*Range(.13f,.36f)+Vector3.up*Range(.32f,.75f);
                Vector3 a=basePoint-tangent*.055f,b=basePoint+tangent*.055f;
                scenery.Face(a,b,tip,Ink("72864C"));scenery.Face(b,a,tip,Ink("839849"));
            }
        }
        for(int i=0;i<9;i++)
        {
            float angle=i*.71f+.2f, dist=Range(45,64);
            Vector3 at=V(Mathf.Cos(angle)*dist,-2f,Mathf.Sin(angle)*dist);
            scenery.Oval(at,V(Range(4.6f,9.4f),Range(2.1f,4.2f),Range(3.5f,6.1f)),Ink("849F88"),0,11);
        }
    }
}
