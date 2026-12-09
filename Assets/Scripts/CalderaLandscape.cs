using UnityEngine;
using static DioramaMesh;

internal static class CalderaLandscape
{
    static readonly Color Basalt=Ink("504655"), Tuff=Ink("997866"), Scoria=Ink("885549"),
        Ash=Ink("A89C99"), Lichen=Ink("838773"), Hot=Ink("E28B50");

    // All reachable ground, the waiting stones and both tortoise footfalls share one level bench.
    public static float Height(float x,float z)
    {
        float dx=Mathf.Max(-3-x,x-51),dz=Mathf.Abs(z)-4.75f;
        float margin=Mathf.Max(dx,dz);
        if(margin<=0) return 0;
        float rough=Mathf.PerlinNoise(x*.16f+18,z*.16f+3);
        float lip=1.1f+rough*2.7f;
        float descent=Mathf.SmoothStep(0,1,Mathf.InverseLerp(lip-.5f,lip+3.3f,margin));
        float bowl=-3.8f*descent+rough*.80f*descent;
        // The far ring rises out of the basin, interrupted by two older collapsed saddles.
        float radial=new Vector2((x-22)/52,z/29).magnitude;
        float ridge=Mathf.Clamp01(1-Mathf.Abs(radial-1.09f)/.30f);
        float rimNoise=Mathf.PerlinNoise(x*.086f+30,z*.105f+29);
        float saddle=Mathf.SmoothStep(.22f,1,Mathf.Clamp01(Mathf.Abs(x+z*.62f-16)/13));
        return bowl+ridge*ridge*saddle*(5.6f+rimNoise*7.9f)+rough*ridge;
    }

    static Color Tint(float x,float z,float y)
    {
        float grain=Mathf.PerlinNoise(x*.25f+12,z*.24f+8);
        float broad=Mathf.PerlinNoise(x*.084f+51,z*.11f+37);
        Color ash=Color.Lerp(Ash,Tuff,.16f+grain*.5f);
        float edge=Mathf.Abs(z)-3.5f;
        Color outer=Color.Lerp(Scoria,Basalt,broad*.68f+grain*.32f);
        Color surface=Color.Lerp(ash,outer,Mathf.SmoothStep(0,1,Mathf.InverseLerp(-1,3.8f,edge+grain)));
        // Old lava threads remain down in the basin. Warning orange is reserved on the active trail.
        float flow=Mathf.Abs(Mathf.Abs(z)-(13+1.45f*Mathf.Sin(.19f*x)+1.15f*Mathf.Sin(.39f*x+.7f)));
        if(y< -1.8f) surface=Color.Lerp(surface,Hot,.78f*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.30f,1.7f,flow))));
        if(y>1) surface=Color.Lerp(surface,Ash,.26f+.23f*grain);
        return surface;
    }

    public static void Build(Material material,Transform root,DioramaMesh scenery)
    {
        var mesh=new DioramaMesh();
        const int columns=91,rows=67;
        var points=new Vector3[columns,rows];
        var tints=new Color[columns,rows];
        // Shift the z grid so both edges of the playable bench are sampled inside the flat margin.
        for(int j=0;j<rows;j++)
        for(int i=0;i<columns;i++)
        {
            float x=-45+i*1.5f,z=(j-33)*1.5f;
            float y=Height(x,z);
            points[i,j]=V(x,y,z); tints[i,j]=Tint(x,z,y);
        }
        for(int j=0;j<rows-1;j++)
        for(int i=0;i<columns-1;i++)
        {
            var a=points[i,j]; var b=points[i+1,j]; var c=points[i,j+1]; var d=points[i+1,j+1];
            mesh.Face(a,c,d,tints[i,j],tints[i,j+1],tints[i+1,j+1]);
            mesh.Face(a,d,b,tints[i,j],tints[i+1,j+1],tints[i+1,j]);
        }
        Material ground=Resources.Load<Material>("BiomeGround");
        mesh.Finish("Caldera rim and ash bench",ground?ground:material,root);

        var random=new System.Random(1061);
        float Range(float lo,float hi)=>Mathf.Lerp(lo,hi,(float)random.NextDouble());
        // Clumps of fractured cooling columns frame the three courtyards, away from the active lane.
        foreach(var center in new[]{new Vector2(2,8),new Vector2(12,-10),new Vector2(19,10),
            new Vector2(31,-9),new Vector2(44,10),new Vector2(51,-11)})
        {
            for(int k=0;k<10;k++)
            {
                float x=center.x+Range(-2.5f,2.5f),z=center.y+Range(-1.4f,1.4f);
                float h=Range(.6f,2.2f),r=Range(.35f,.77f);
                Color rock=Color.Lerp(Basalt,Scoria,Range(.15f,.48f));
                scenery.Disc(V(x,Height(x,z)+h*.40f-.20f,z),V(r,h*.60f,r*.85f),rock,6);
            }
        }
        // Low pioneer plants gather on cooler banks. Their pale leaves contrast with the cinders.
        for(int i=0;i<38;i++)
        {
            float x=Range(-3,52),z=(i%2==0?-1:1)*Range(5.3f,7.9f);
            if(z>0 && (Mathf.Abs(x-25)<3 || Mathf.Abs(x-40.5f)<3)) continue;
            Vector3 at=V(x,Height(x,z)-.12f,z);
            for(int k=0;k<6;k++)
            {
                float angle=k*2.4f+x;
                Vector3 radial=V(Mathf.Cos(angle),0,Mathf.Sin(angle));
                scenery.Beam(at,at+radial*.25f+Vector3.up*.27f,.06f,Lichen,5);
                scenery.Oval(at+radial*.28f+Vector3.up*.29f,V(.12f,.21f,.12f),Lichen,16,7);
            }
        }
    }
}
