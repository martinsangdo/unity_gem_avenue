using System.Collections.Generic;
using UnityEngine;
using static DioramaMesh;

// A single stitched surface for the joined terraces, two lower shelves and their ramps.
internal static class WindwardLandscape
{
    static readonly Color Grass=Ink("9CA469"), Lichen=Ink("C4B777"), Trail=Ink("B29976"),
        Schist=Ink("6A707B"), Coal=Ink("454D60"), Quartz=Ink("B7AB9F"), Pine=Ink("365A50");

    enum Surface { Air, Meadow, Shelf, Ramp }

    public static void Build(DioramaMesh m,Rect[] terraces)
    {
        var xs=new SortedSet<float>(); var zs=new SortedSet<float>();
        void Mark(Rect r)
        {
            xs.Add(r.xMin); xs.Add(r.xMax); zs.Add(r.yMin); zs.Add(r.yMax);
        }
        foreach(var r in terraces) Mark(r);
        var shelves=new Rect[CliffTrail.Passes.Length]; var ramps=new Rect[shelves.Length*2];
        for(int i=0;i<shelves.Length;i++)
        {
            float left=CliffTrail.Passes[i].x,z=CliffTrail.Passes[i].y;
            shelves[i]=new Rect(left-.5f,z-5,9,2);
            ramps[i*2]=new Rect(left-.75f,z-3.4f,1.5f,2.3f);
            ramps[i*2+1]=new Rect(left+7.25f,z-3.4f,1.5f,2.3f);
            Mark(shelves[i]); Mark(ramps[i*2]); Mark(ramps[i*2+1]);
            zs.Add(z-1.5f);
        }
        for(int x=-3;x<=30;x++) xs.Add(x);
        for(int z=-5;z<=56;z++) zs.Add(z);
        var xAxis=new List<float>(xs); var zAxis=new List<float>(zs);
        int width=xAxis.Count-1, depth=zAxis.Count-1;
        var grid=new Surface[width+2,depth+2];
        for(int i=0;i<width;i++)
        for(int j=0;j<depth;j++)
        {
            var p=new Vector2((xAxis[i]+xAxis[i+1])*.5f,(zAxis[j]+zAxis[j+1])*.5f);
            var surface=Surface.Air;
            foreach(Rect r in shelves) if(r.Contains(p)) surface=Surface.Shelf;
            foreach(Rect r in ramps) if(r.Contains(p)) surface=Surface.Ramp;
            foreach(Rect r in terraces) if(r.Contains(p)) surface=Surface.Meadow;
            grid[i+1,j+1]=surface;
        }

        // Adjacent edges use the same outward at their shared corner. The roll
        // starts at the exact walkable perimeter and only projects over open air.
        Vector3 Outward(int x,int z)
        {
            int SW=grid[x,z]==Surface.Air?0:1,SE=grid[x+1,z]==Surface.Air?0:1;
            int NW=grid[x,z+1]==Surface.Air?0:1,NE=grid[x+1,z+1]==Surface.Air?0:1;
            return V(SW+NW-SE-NE,0,SW+SE-NW-NE).normalized;
        }
        for(int i=0;i<width;i++)
        for(int j=0;j<depth;j++)
        {
            Surface s=grid[i+1,j+1];
            if(s==Surface.Air) continue;
            Vector3 Corner(int x,int z)=>V(xAxis[x]+CliffTrail.Bend(zAxis[z]),Height(s,zAxis[z]),zAxis[z]);
            var a=Corner(i,j); var b=Corner(i,j+1); var c=Corner(i+1,j+1); var d=Corner(i+1,j);
            Color Tint(Vector3 p)
            {
                float f=Mathf.PerlinNoise(p.x*.27f+17f,p.z*.23f+8f);
                Color shade=s==Surface.Meadow?Color.Lerp(Grass,Lichen,f):Color.Lerp(Trail,Quartz,f);
                shade=Color.Lerp(shade,Schist,Mathf.InverseLerp(.56f,.84f,f)*(s==Surface.Meadow?.68f:.32f));
                // Vegetation thins to pale scree at the high eyrie.
                return Color.Lerp(shade,Quartz,Mathf.InverseLerp(32,51,p.z)*(.38f+.3f*f));
            }
            m.SmoothFace(a,b,c,Tint(a),Tint(b),Tint(c)); m.SmoothFace(a,c,d,Tint(a),Tint(c),Tint(d));
            var na=Outward(i,j);var nb=Outward(i,j+1);
            var nc=Outward(i+1,j+1);var nd=Outward(i+1,j);
            Edge(m,a,b,grid[i,j+1],na,nb); Edge(m,b,c,grid[i+1,j+2],nb,nc);
            Edge(m,c,d,grid[i+2,j+1],nc,nd); Edge(m,d,a,grid[i+1,j],nd,na);
        }
        AddRange(m);
        PlantMargins(m);
    }

    static float Height(Surface type,float z)
    {
        float rise=CliffTrail.Rise(z);
        if(type==Surface.Meadow) return rise;
        if(type==Surface.Ramp)
        {
            float baseZ=z>8?CliffTrail.UpperPass:0;
            return rise-.65f*(1-Mathf.InverseLerp(baseZ-3.4f,baseZ-1.5f,z));
        }
        return rise-.65f;
    }

    static void Edge(DioramaMesh m,Vector3 a,Vector3 b,Surface neighbor,Vector3 na,Vector3 nb)
    {
        if(neighbor!=Surface.Air)
        {
            var lowA=V(a.x,Height(neighbor,a.z),a.z); var lowB=V(b.x,Height(neighbor,b.z),b.z);
            if(lowA.y<a.y-.001f || lowB.y<b.y-.001f)
            {
                m.Face(a,lowB,b,Schist); m.Face(a,lowA,lowB,Schist);
            }
            return;
        }
        Vector3 Stratum(Vector3 p,int layer)
        {
            float n=Mathf.PerlinNoise(p.x*.18f+8,p.z*.26f+31);
            float y=layer==1?-1.35f:layer==2?-1.72f:layer==3?-4.3f:-11.2f;
            float warp=layer==4?1.3f:.23f*layer;
            return V(p.x+warp*Mathf.Sin(p.z*.61f+p.x*.25f),y+CliffTrail.Rise(p.z)*(1-layer*.25f)+(n-.5f)*.9f,
                p.z+warp*Mathf.Cos(p.x*.52f-p.z*.41f));
        }
        Vector3 prevA=a,prevB=b;
        void Band(Vector3 nextA,Vector3 nextB,Color tint)
        {
            m.SmoothFace(prevA,nextB,prevB,tint);
            m.SmoothFace(prevA,nextA,nextB,tint);
            prevA=nextA;prevB=nextB;
        }
        Band(a+na*.115f-Vector3.up*.034f,b+nb*.115f-Vector3.up*.034f,Lichen);
        Band(a+na*.172f-Vector3.up*.102f,b+nb*.172f-Vector3.up*.102f,Trail);
        Band(a+na*.19f-Vector3.up*.21f,b+nb*.19f-Vector3.up*.21f,Trail);
        // Keep the playable lip unchanged. Wind erosion leaves rounded ribs
        // and pale shelves on the exposed faces below the walking surface.
        float span=(a-b).magnitude;
        if(span>.84f && Vector3.Dot(na,nb)>.55f)
        {
            var outward=(na+nb).normalized;
            var middle=(a+b)*.5f;
            float phase=middle.x*.98f+middle.z*1.87f;
            float height=1.82f+.72f*Mathf.Sin(phase);
            var brow=middle+outward*.13f-Vector3.up*(height+.21f);
            StorybookStone.Build(m,brow,V(.84f,height,.83f),Color.Lerp(Schist,Trail,.39f+.19f*Mathf.Sin(phase)),3);
            if(Mathf.Cos(phase)>.28f)
            {
                var ledge=middle+outward*.55f-Vector3.up*(1.27f+.15f*Mathf.Sin(phase));
                StorybookStone.Build(m,ledge,V(.81f,.35f,.76f),Quartz);
                StorybookPlants.Crown(m,ledge+Vector3.up*.26f,V(.63f,.22f,.62f),Pine,Grass,phase);
            }
        }
        for(int layer=1;layer<=4;layer++)
            Band(Stratum(a,layer),Stratum(b,layer),layer==1?Trail:layer==2?Quartz:layer==3?Schist:Coal);
    }

    static void AddRange(DioramaMesh m)
    {
        StorybookRidge.Build(m,false);
        // The low moraine sits below the playable cliffs, including the lower pass.
        var center=V(10,0,24);
        m.Disc(center+Vector3.down*10.92f,V(80,.3f,80),Ink("589396"),64);
        for(int i=0;i<54;i++)
        {
            float a=i*2.4f, radius=38+5*Mathf.Sin(7*a);
            if(Mathf.Sin(5*a+.2f)<-.43f) continue;
            var p=center+V(radius*Mathf.Cos(a),-11.8f,radius*Mathf.Sin(a));
            float h=2.3f+5.2f*Mathf.PerlinNoise(8+p.x*.14f,3+p.z*.14f);
            StorybookStone.Build(m,p+Vector3.up*(h*.21f),V(4.7f,h*.79f,4),Schist);
            var shoulder=p+V(2.7f*Mathf.Cos(a),-.4f,2.7f*Mathf.Sin(a));
            StorybookStone.Build(m,shoulder,V(3,h*.69f,2.6f),Color.Lerp(Schist,Quartz,.24f),6);
            var shelf=p+Vector3.up*h;
            StorybookStone.Build(m,shelf-Vector3.up*.19f,V(2.3f,.46f,1.88f),Ink("648379"));
            for(int j=-1;j<=1;j++)
            {
                var basePoint=shelf+V(j*1.04f,0,.39f*Mathf.Sin(i+j));
                float size=1.3f+.82f*Mathf.Cos(i+j*3);
                for(int tier=0;tier<3;tier++)
                {
                    float r=size*(.42f-tier*.089f);
                    StorybookRidge.FirTier(m,basePoint+V(tier*.083f,size*(.28f+.25f*tier),0),
                        V(r,.36f*size,r),tier==2?Ink("568371"):Pine,-8);
                }
            }
        }
    }


    // The waterfall spills from the lip below the second nest into a glacial tarn.
    public static void Landmarks(DioramaMesh m,Transform root)
    {
        var water=Ink("609DA3"); var crest=Ink("C3D9D0"); var deep=Ink("4D8C94");
        var stream=new DioramaMesh();
        Vector3 inlet=V(25,-6.3f,12);
        for(int i=0;i<26;i++)
        {
            Vector3 Shore(int n)
            {
                float angle=n*Mathf.PI*2/26, radius=1+.13f*Mathf.Sin(3*angle)+.07f*Mathf.Cos(5*angle);
                return inlet+V(4.7f*radius*Mathf.Cos(angle),0,5.5f*radius*Mathf.Sin(angle));
            }
            Vector3 a=Shore(i),b=Shore(i+1);
            stream.Face(inlet,b,a,deep,water,water);
            Vector3 Bank(Vector3 p)=>inlet+(p-inlet)*1.16f+Vector3.up*.72f;
            Vector3 Foot(Vector3 p)=>inlet+(p-inlet)*1.75f+Vector3.down*4.75f;
            var rimA=Bank(a); var rimB=Bank(b);
            m.SmoothFace(a,b,rimB,Quartz); m.SmoothFace(a,rimB,rimA,Quartz);
            m.SmoothFace(rimA,rimB,Foot(b),Schist); m.SmoothFace(rimA,Foot(b),Foot(a),Schist);
            if(i%3==0) StorybookStone.Build(m,a+V(0,.07f,0),V(.46f,.29f,.43f),Schist,i*17);
        }
        // Keep the lip fixed. Falling bands and spray share a single water draw.
        water.a=0;crest.a=0;
        var spray=Ink("DCF4F0");
        spray.a=.5f;
        for(int i=0;i<7;i++)
        {
            float x=26.43f+i*.235f;
            Vector3 Jet(float t)=>V(x+.2f*t*t,3.59f-9.85f*t*t,19.54f-2.55f*t);
            for(int j=0;j<10;j++)
            {
                float t=j*.1f;
                var start=Jet(t);var end=Jet(t+.1f);
                stream.Beam(start,end,.161f,i%3==1?crest:water,8);
                stream.Oval(start,Vector3.one*.16f,i%3==1?crest:water,0,8);
            }
            var splash=Jet(1);
            stream.Oval(splash,V(.59f,.36f,.52f),spray,i*23,10);
            stream.Oval(splash+V(.12f,.17f,-.39f),V(.46f,.22f,.39f),spray,0,9);
        }
        stream.Finish("Falls and glacial tarn",Resources.Load<Material>("FreshWater"),root);
        // Shoulder outcrops mask the cleft until the child rounds the lip.
        foreach(float z in new[]{7.31f,10.69f})
        {
            for(int side=-1;side<=1;side+=2)
            {
                var bank=CliffTrail.Stand(12+side*1.62f,z);
                StorybookStone.Build(m,bank+V(0,.44f,0),V(.78f,.94f,.69f),Schist,side*9);
                m.Oval(bank+V(0,1.08f,0),V(.64f,.41f,.56f),Pine,side*12);
                var bud=CliffTrail.Stand(12+side*.66f,z)+V(0,.19f,0);
                m.Oval(bud-V(0,.15f,0),V(.29f,.18f,.24f),Grass);
                StorybookPlants.Blossom(m,bud,.26f,z,Ink("F6B2D7"));
            }
        }
        for(int j=0;j<4;j++)
        {
            var p=CliffTrail.Stand(7.02f,6.5f+1.68f*j);
            m.Beam(p-Vector3.up*.2f,p+Vector3.up*1.9f,.11f,Ink("855640"));
            for(int tier=0;tier<3;tier++)
                StorybookRidge.FirTier(m,p+V(0,.87f+.56f*tier,0),
                    V(.94f-.15f*tier,.81f,.77f-.11f*tier),tier==2?Grass:Pine,-9,12);
        }
        // Frost-split needles bracket the first nest and silhouette the summit.
        foreach(var foot in new[]{CliffTrail.Stand(27.8f,1.8f),CliffTrail.Stand(26.5f,-2.2f),
            CliffTrail.Stand(1.2f,51.6f),CliffTrail.Stand(5.25f,54)})
        {
            bool summit=foot.z>40;
            float h=summit?3.2f:2.4f;
            m.Rings(foot+Vector3.up*h*.47f,V(.78f,h*.52f,.67f),
                new[]{-1f,-.4f,.25f,.81f,.95f,1f},new[]{1.25f,.91f,.70f,.51f,.34f,.08f},14,Schist,Quaternion.identity);
            var tip=foot+V(.04f,h*.9f,0);
            StorybookStone.Build(m,tip,V(.42f,.13f*h,.39f),summit?Ink("EBEFDD"):Quartz,11);
            StorybookStone.Build(m,foot+V(-.36f,.17f*h,.27f),V(.56f,h*.48f,.48f),Schist,12);
        }
    }

    static void PlantMargins(DioramaMesh m)
    {
        var sites=new[]{V(-2,0,-2.1f),V(18.9f,0,-2.3f),V(26.1f,0,-2.3f),CliffTrail.Stand(18.6f,9.65f),CliffTrail.Stand(13.35f,12),
            CliffTrail.Stand(18.9f,18.2f),CliffTrail.Stand(26.2f,26.7f),CliffTrail.Stand(1.4f,21.1f),
            CliffTrail.Stand(1.5f,32),CliffTrail.Stand(5.3f,36),CliffTrail.Stand(1.4f,41)};
        for(int i=0;i<sites.Length;i++)
        {
            Vector3 foot=sites[i];
            float h=1.39f+.41f*(i%3);
            m.Beam(foot,foot+V(.16f,h,0),.105f,Ink("735946"),7);
            for(int j=0;j<8;j++)
            {
                float y=.35f+.10f*j;
                float angle=j*2.4f+i;
                var branch=V(Mathf.Cos(angle),.18f,Mathf.Sin(angle))*(1.12f-.078f*j)*(1+.15f*Mathf.Sin(i));
                Vector3 root=foot+V(.16f*y,y*h,0),tip=root+branch+V(.39f*y,0,0);
                m.Beam(root,tip,.043f,Ink("755B48"),6);
                StorybookPlants.Crown(m,tip,V(.76f,.29f,.52f)*(1-.05f*j),Pine,Ink("689878"),angle);
                m.Oval(tip+V(.23f,.16f,0),V(.49f,.183f,.37f)*(1-.05f*j),Ink("78A77A"),12,10);
            }
            for(int j=0;j<5;j++)
            {
                var stone=foot+V(.55f*Mathf.Cos(j*2.2f),.09f,.55f*Mathf.Sin(j*2.2f));
                StorybookStone.Build(m,stone,V(.32f,.2f,.26f),Schist,j*13);
                m.Beam(stone,stone+V(.08f,.29f,-.02f),.033f,Grass,5);
                m.Oval(stone+V(0,.12f,0),V(.29f,.15f,.25f),Ink("789554"),0,6);
                StorybookPlants.Blossom(m,stone+V(.08f,.29f,-.02f),.18f,j,Ink("E9BADB"));
            }
        }
    }
}
