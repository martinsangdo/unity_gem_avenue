using UnityEngine;
using static DioramaMesh;

internal static class CalderaLandscape
{
    static readonly Color Basalt=Ink("504655"), Tuff=Ink("997866"), Scoria=Ink("885549"),
        Ash=Ink("A89C99"), Lichen=Ink("838773"), Hot=Ink("E28B50");

    public const float HalfWidth=3.9f, West=-3, East=110;
    // x, shelf elevation, and trail centre z. Flat courtyards hold the timed encounters.
    static readonly Vector3[] Profile={
        V(-3,0,0),V(30,0,0),V(38,1.8f,7),V(44,4.5f,13),V(48,4.5f,13),
        V(56,0,0),V(76,0,0),V(83,2,-9),V(90,5.2f,-15),V(95,5.2f,-15),
        V(102,3,-6),V(110,3,-6)
    };

    public static Vector3 TrailAt(float x)
    {
        for(int i=1;i<Profile.Length;i++)
        {
            Vector3 end=Profile[i];
            if(x>end.x) continue;
            Vector3 start=Profile[i-1];
            float t=Mathf.SmoothStep(0,1,Mathf.InverseLerp(start.x,end.x,x));
            return V(x,Mathf.Lerp(start.y,end.y,t),Mathf.Lerp(start.z,end.z,t));
        }
        return V(x,Profile[Profile.Length-1].y,Profile[Profile.Length-1].z);
    }

    static float Relief(float x,float z)
    {
        Vector3 trail=TrailAt(x);
        float margin=Mathf.Max(Mathf.Max(West-x,x-East),Mathf.Abs(z-trail.z)-HalfWidth);
        float rough=Mathf.PerlinNoise(x*.16f+18,z*.16f+3);
        float descent=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.4f,5.4f,margin));
        float bowl=Mathf.Lerp(trail.y,-4.8f+rough*1.1f,descent);
        float radial=new Vector2((x-53)/77,z/39).magnitude;
        float ridge=Mathf.Clamp01(1-Mathf.Abs(radial-1.03f)/.24f);
        float rimNoise=Mathf.PerlinNoise(x*.086f+30,z*.105f+29);
        return bowl+ridge*ridge*(4+rimNoise*8)*descent;
    }

    // Match the mesh triangle under the courier, including shoulders at sharp bends.
    public static float Height(float x,float z)
    {
        const float spacing=1.5f;
        float x0=Mathf.Floor(x/spacing)*spacing,x1=x0+spacing;
        float u=(x-x0)/spacing;
        float center0=TrailAt(x0).z,center1=TrailAt(x1).z;
        float offset=z-Mathf.Lerp(center0,center1,u);
        float row=Mathf.Floor(offset/spacing)*spacing;
        float v=(offset-row)/spacing;
        float z0=center0+row,z1=center1+row;
        float a=Relief(x0,z0),d=Relief(x1,z1+spacing);
        return u<v ? a*(1-v)+Relief(x0,z0+spacing)*(v-u)+d*u
                   : a*(1-u)+Relief(x1,z1)*(u-v)+d*v;
    }

    static Color Tint(float x,float z,float y)
    {
        float grain=Mathf.PerlinNoise(x*.25f+12,z*.24f+8);
        float broad=Mathf.PerlinNoise(x*.084f+51,z*.11f+37);
        Color ash=Color.Lerp(Ash,Tuff,.16f+grain*.5f);
        float edge=Mathf.Abs(z-TrailAt(x).z)-3.5f;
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
        const int columns=119,rows=77;
        var points=new Vector3[columns,rows];
        var tints=new Color[columns,rows];
        // Align rows to the trail so its shoulders curve continuously around the crater.
        for(int j=0;j<rows;j++)
        for(int i=0;i<columns;i++)
        {
            float x=-36+i*1.5f,z=TrailAt(x).z+(j-38)*1.5f;
            float y=Relief(x,z);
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
            new Vector2(32,-8),new Vector2(40,18),new Vector2(48,22),new Vector2(60,-9),
            new Vector2(72,10),new Vector2(84,-20),new Vector2(93,-24),new Vector2(102,3)})
        {
            for(int k=0;k<10;k++)
            {
                float x=center.x+Range(-2.5f,2.5f),z=center.y+Range(-1.4f,1.4f);
                float h=Range(.6f,2.2f),r=Range(.35f,.77f);
                Color rock=Color.Lerp(Basalt,Scoria,Range(.15f,.48f));
                scenery.Disc(V(x,Height(x,z)+h*.40f-.20f,z),V(r,h*.60f,r*.85f),rock,6);
            }
        }
        // Broken walls of a drained lava tube follow the inside of the first bend.
        for(int i=0;i<13;i++)
        {
            float x=31+i*2f,z=TrailAt(x).z-5.5f;
            float h=1.4f+1.8f*Mathf.Sin(Mathf.PI*i/12)+Range(-.35f,.35f);
            Vector3 baseAt=V(x,Height(x,z)-.65f,z);
            scenery.Rings(baseAt,V(1.9f,h,1.4f),new[]{0f,.48f,.94f,1f},
                new[]{1f,.85f,.74f,.52f},7,Color.Lerp(Basalt,Scoria,i%3*.13f));
        }
        // A breached cinder cone and its dark throat sit below the last rim overlook.
        Vector3 crater=V(91,Height(91,2)-.55f,2);
        for(int i=0;i<24;i++)
        {
            float a=i*2*Mathf.PI/24,b=(i+1)*2*Mathf.PI/24;
            Vector3 Lip(float angle,float radius,float height)
            {
                float breach=Mathf.Clamp01((Mathf.Cos(angle+.8f)-.58f)*2.5f);
                return crater+V(Mathf.Cos(angle)*radius,height*(1-.72f*breach),Mathf.Sin(angle)*radius*.78f);
            }
            var oa=Lip(a,8.6f,0);var ob=Lip(b,8.6f,0);
            var la=Lip(a,4.8f,4.8f);var lb=Lip(b,4.8f,4.8f);
            var ia=Lip(a,2.3f,.8f);var ib=Lip(b,2.3f,.8f);
            Color flank=Color.Lerp(Scoria,Tuff,.18f+.12f*Mathf.Sin(3*a));
            scenery.Face(oa,la,ob,flank);scenery.Face(ob,la,lb,flank);
            scenery.Face(la,ia,lb,Basalt);scenery.Face(lb,ia,ib,Basalt);
            scenery.Face(ia,crater+Vector3.up*.75f,ib,Scoria);
        }
        // Low pioneer plants gather on cooler banks. Their pale leaves contrast with the cinders.
        for(int i=0;i<64;i++)
        {
            float x=Range(-3,109),z=TrailAt(x).z+(i%2==0?-1:1)*Range(5.3f,7.9f);
            if(z>0 && (Mathf.Abs(x-25)<3 || Mathf.Abs(x-68.5f)<3)) continue;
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
