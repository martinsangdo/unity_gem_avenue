using UnityEngine;
using static DioramaMesh;

internal static class CalderaLandscape
{
    static readonly Color Basalt=Ink("504655"), Tuff=Ink("997866"), Scoria=Ink("885549"),
        Ash=Ink("A89C99"), Lichen=Ink("838773"), Hot=Ink("E28B50");

    public const float HalfWidth=3.9f, West=-3, East=110;
    // x, shelf elevation, and trail centre z. Flat courtyards hold the timed encounters.
    static readonly Vector3[] Profile={
        V(-3,0,0),V(30,0,0),V(39,1.8f,7),V(45,4.5f,22),V(48,4.5f,22),
        V(56,0,0),V(76,0,0),V(83,2,-9),V(90,5.2f,-24),V(94,5.2f,-24),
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

    // Two lava-tube floors cut inside the winding ash trail. Both ends join its height.
    internal static bool Shortcut(float x,out float z,out float y)
    {
        bool upper=x>=76;
        float start=upper?76:24, end=upper?103:56;
        float t=Mathf.InverseLerp(start,end,x);
        float bow=Mathf.Min(Mathf.InverseLerp(0,.18f,t),Mathf.InverseLerp(1,.82f,t));
        z=(upper?-6*t:0)+(upper?4.2f:-5.4f)*bow;
        y=upper?3*Mathf.SmoothStep(0,1,t):0;
        return x>=start && x<=end;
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
        // Lower only the distant rim. The playable shelf keeps its original relief.
        float rimHeight=Mathf.Lerp(4+rimNoise*8,2.4f+rimNoise*3.1f,Mathf.InverseLerp(8,15,margin));
        float elevation=bowl+ridge*ridge*rimHeight*descent;
        if(Shortcut(x,out float lane,out float floor))
        {
            float shoulder=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.65f,3.45f,Mathf.Abs(z-lane)));
            elevation=Mathf.Lerp(floor,elevation,shoulder);
        }
        if(x>8 && x<22 && z<0)
        {
            float shelf=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.9f,3.8f,ScenicTrail.Distance(5,x,z)));
            elevation=Mathf.Lerp(elevation,.85f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(4,8,-z)),shelf);
        }
        return elevation;
    }

    // Narrower cross sections keep the two flat tunnels continuous under the
    // steep switchbacks. The outer terrain retains its lower sampling density.
    const float GridStep=1.5f;
    static float WidthAt(float x)=>x>=30 && x<57 || x>=75 && x<103.5f ? GridStep*.25f : GridStep;

    // Match the mesh triangle under the courier, including shoulders at sharp bends.
    public static float Height(float x,float z)
    {
        const float spacing=GridStep;
        float width=WidthAt(x);
        float x0=Mathf.Floor(x/width)*width,x1=x0+width;
        float u=(x-x0)/width;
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
        if(Shortcut(x,out float lane,out _) && Mathf.Abs(z-lane)<1.55f)
            return Color.Lerp(Lichen,Ash,.4f+.4f*grain);
        if(x>9 && x<21 && z<0)
            edge=Mathf.Min(edge,ScenicTrail.Distance(5,x,z)-1.2f);
        float crest=Mathf.SmoothStep(0,1,Mathf.InverseLerp(13,21,Mathf.Abs(z)));
        ash=Color.Lerp(ash,z>0?Ink("A5BCA1"):Ink("CFA0A1"),crest*.74f);
        Color outer=Color.Lerp(Scoria,Basalt,broad*.68f+grain*.32f);
        Color surface=Color.Lerp(ash,outer,Mathf.SmoothStep(0,1,Mathf.InverseLerp(-1,3.8f,edge+grain)));
        // Old lava threads remain down in the basin. Warning orange is reserved on the active trail.
        float flow=Mathf.Abs(Mathf.Abs(z)-(13+1.45f*Mathf.Sin(.19f*x)+1.15f*Mathf.Sin(.39f*x+.7f)));
        if(y< -1.8f) surface=Color.Lerp(surface,Hot,.78f*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.30f,1.7f,flow))));
        if(y>1) surface=Color.Lerp(surface,Ash,.26f+.23f*grain);
        return surface;
    }

    // Mushroom-shaped cooling caps grow out of the ash. The extra skirt
    // buries the downhill edge in the bank even at sharp bends.
    static readonly float[] ColumnY={-.75f,-.42f,.09f,.35f,.42f,.47f,.72f,.87f,.958f,.99f,1};
    static readonly float[] ColumnR={0,1.07f,1,.91f,.87f,.93f,.89f,.79f,.61f,.34f,0};

    static void BasaltColumn(DioramaMesh m,Vector3 foot,Vector3 scale,Color rock)
    {
        float phase=foot.x*.87f+foot.z*1.32f;
        float lean=.19f*Mathf.Sin(phase);
        m.Sculpt(15,ColumnY.Length,(j,a)=>{
            float h=ColumnY[j],r=ColumnR[j];
            float fold=Mathf.Sin(3*a+phase)+.42f*Mathf.Cos(5*a+phase);
            float width=r*(1+.083f*fold);
            float y=h+r*(.074f*Mathf.Cos(a+phase)+.035f*fold);
            var p=V(width*Mathf.Cos(a)+h*lean,y,width*Mathf.Sin(a));
            var tint=Color.Lerp(rock,Tuff,j==4?.59f:Mathf.Clamp01(h-.55f)+.075f*fold);
            return (foot+Vector3.Scale(scale,p),tint);
        });
    }

    public static void Build(Material material,Transform root,DioramaMesh scenery)
    {
        var mesh=new DioramaMesh();
        const int rows=101;
        var samples=new System.Collections.Generic.List<float>();
        for(float x=-57;x<=162;x+=WidthAt(x)) samples.Add(x);
        int columns=samples.Count;
        var points=new Vector3[columns,rows];
        var tints=new Color[columns,rows];
        // Align rows to the trail so its shoulders curve continuously around the crater.
        for(int j=0;j<rows;j++)
        for(int i=0;i<columns;i++)
        {
            float x=samples[i],z=TrailAt(x).z+(j-50)*GridStep;
            float y=Relief(x,z);
            points[i,j]=V(x,y,z); tints[i,j]=Tint(x,z,y);
        }
        for(int j=0;j<rows-1;j++)
        for(int i=0;i<columns-1;i++)
        {
            var a=points[i,j]; var b=points[i+1,j]; var c=points[i,j+1]; var d=points[i+1,j+1];
            mesh.SmoothFace(a,c,d,tints[i,j],tints[i,j+1],tints[i+1,j+1]);
            mesh.SmoothFace(a,d,b,tints[i,j],tints[i+1,j+1],tints[i+1,j]);
        }
        Material ground=Resources.Load<Material>("BiomeGround");
        mesh.Finish("Caldera rim and ash bench",ground?ground:material,root);

        StorybookRidge.Build(scenery,true);
        // These eroded basalt shelves stand outside both shortcut corridors.
        for(int i=0;i<33;i++)
        {
            float a=i*2*Mathf.PI/33;
            var radial=V(Mathf.Cos(a),0,Mathf.Sin(a));
            var along=Vector3.Cross(Vector3.up,radial);
            if(i%5==1 || Mathf.Abs(radial.z)<.23f) continue;
            var p=V(53+77*radial.x,0,38*radial.z);
            for(int j=-2;j<=2;j++)
            {
                var column=p+along*(j*1.91f)+radial*(1.58f*Mathf.Sin(i*7+j));
                float h=5.5f+1.48f*Mathf.Cos(i*1.41f)+1.3f*Mathf.Sin(4*i+j);
                column.y=-5.9f;
                float width=1.4f+.57f*Mathf.Cos(i+j);
                BasaltColumn(scenery,column,V(width,h,width),Color.Lerp(Basalt,Scoria,.38f+.23f*Mathf.Sin(i+j)));
            }
        }

        var random=new System.Random(1061);
        float Range(float lo,float hi)=>Mathf.Lerp(lo,hi,(float)random.NextDouble());
        // Clumps of fractured cooling columns frame the three courtyards, away from the active lane.
        foreach(var center in new[]{new Vector2(2,8),new Vector2(12,-10),new Vector2(19,10),
            new Vector2(32,-8),new Vector2(40,18),new Vector2(48,29),new Vector2(60,-9),
            new Vector2(72,10),new Vector2(84,-20),new Vector2(93,-31),new Vector2(102,3)})
        {
            for(int k=0;k<10;k++)
            {
                float x=center.x+Range(-2.5f,2.5f),z=center.y+Range(-1.4f,1.4f);
                float h=Range(.6f,2.2f),r=Range(.35f,.77f);
                Color rock=Color.Lerp(Basalt,Scoria,Range(.15f,.48f));
                if(ScenicTrail.Distance(5,x,z)<2.2f || Mathf.Abs(z-TrailAt(x).z)<HalfWidth+1) continue;
                if(Shortcut(x,out float tunnel,out _) && Mathf.Abs(z-tunnel)<2.7f) continue;
                var foot=V(x,Height(x,z)-.18f,z);
                BasaltColumn(scenery,foot,V(r,h,r*.85f),rock);
                if(k%3==1)
                    StorybookStone.Build(scenery,foot+V(r*.73f,.1f,0),V(r*.64f,h*.42f,r*.59f),rock,11);
            }
        }
        // Broken walls conceal both short ash tubes behind the high turns.
        // Place each column beside the trail, never on the shortcut floor.
        for(int bend=0;bend<2;bend++)
        for(int i=0;i<19;i++)
        {
            float x=(bend==0?32:77)+i*1.19f;
            float z=TrailAt(x).z+(bend==0?-1:1)*6.15f;
            if(Shortcut(x,out float lane,out _) && Mathf.Abs(z-lane)<3.7f) continue;
            float h=2.05f+2.75f*Mathf.Sin(Mathf.PI*i/18)+Range(-.35f,.35f);
            Vector3 baseAt=V(x,Height(x,z)-.65f,z);
            BasaltColumn(scenery,baseAt,V(.79f,h,1.15f),Color.Lerp(Basalt,Scoria,i%3*.13f));
        }
        // Keep the crater on the far bank so the second tube stays open.
        Vector3 crater=V(91,Height(91,12)-.55f,12);
        // The cinder cone rolls over a rounded lip into a shaded throat.
        const int segments=48;
        Vector3 Lip(int i,float radius,float height)
        {
            float a=(i%segments)*2*Mathf.PI/segments;
            float breach=Mathf.Clamp01((Mathf.Cos(a+.8f)-.58f)*2.5f);
            float flute=.06f*Mathf.Sin(a*5)+.034f*Mathf.Sin(a*9);
            radius*=1+flute;
            return crater+V(Mathf.Cos(a)*radius,height*(1-.72f*breach+flute),Mathf.Sin(a)*radius*.78f);
        }
        for(int i=0;i<segments;i++)
        {
            var a=Lip(i,8.6f,-.65f);var b=Lip(i+1,8.6f,-.65f);
            void Band(float radius,float h,Color tint)
            {
                var c=Lip(i,radius,h);var d=Lip(i+1,radius,h);
                scenery.SmoothFace(a,c,b,tint);
                scenery.SmoothFace(b,c,d,tint);
                a=c;b=d;
            }
            Band(6.2f,2.9f,Scoria);Band(5.34f,4.34f,Color.Lerp(Scoria,Tuff,.28f));
            Band(4.89f,4.73f,Tuff);Band(4.42f,4.74f,Tuff);
            Band(3.98f,4.48f,Basalt);Band(2.3f,.8f,Basalt);
            scenery.Face(a,crater+Vector3.up*.75f,b,Scoria);
        }
        // Low pioneer plants gather on cooler banks. Their pale leaves contrast with the cinders.
        for(int i=0;i<64;i++)
        {
            float x=Range(-3,109),z=TrailAt(x).z+(i%2==0?-1:1)*Range(5.3f,7.9f);
            if(z>0 && (Mathf.Abs(x-25)<3 || Mathf.Abs(x-68.5f)<3)) continue;
            if(Shortcut(x,out float pathZ,out _) && Mathf.Abs(z-pathZ)<2.6f) continue;
            Vector3 at=V(x,Height(x,z)-.08f,z);
            float size=.79f+.23f*Mathf.Sin(x*2);
            StorybookPlants.Rosette(scenery,at,x,size,Ink("4E6869"),Ink("BBDAC8"),14);
            if(i%4!=0) continue;
            var stem=at+V(.09f,1.15f*size,0);
            scenery.Beam(at,stem,.041f,Lichen,5);
            for(int k=0;k<4;k++)
                StorybookPlants.Blossom(scenery,stem-Vector3.up*(.11f*k),.12f+.048f*k,k,Ink("CA9EBA"));
        }
    }
}
