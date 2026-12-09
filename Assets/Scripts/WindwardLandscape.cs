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
        var shelves=new Rect[2]; var ramps=new Rect[2];
        for(int i=0;i<2;i++)
        {
            float z=i==0?0:CliffTrail.UpperPass;
            shelves[i]=new Rect(4,z-5,9,2);
            ramps[i]=new Rect((i==0?4.5f:12.5f)-.75f,z-3.4f,1.5f,2.3f);
            Mark(shelves[i]); Mark(ramps[i]);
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
                shade=Color.Lerp(shade,Schist,Mathf.InverseLerp(.56f,.84f,f)*.68f);
                // Vegetation thins to pale scree at the high eyrie.
                return Color.Lerp(shade,Quartz,Mathf.InverseLerp(32,51,p.z)*(.38f+.3f*f));
            }
            m.Face(a,b,c,Tint(a),Tint(b),Tint(c)); m.Face(a,c,d,Tint(a),Tint(c),Tint(d));
            Edge(m,a,b,grid[i,j+1]); Edge(m,b,c,grid[i+1,j+2]);
            Edge(m,c,d,grid[i+2,j+1]); Edge(m,d,a,grid[i+1,j]);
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

    static void Edge(DioramaMesh m,Vector3 a,Vector3 b,Surface neighbor)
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
            float y=layer==1?-1.35f:layer==2?-1.72f:layer==3?-4.3f:-10;
            float warp=layer==4?1.3f:.23f*layer;
            return V(p.x+warp*Mathf.Sin(p.z*.61f+p.x*.25f),y+CliffTrail.Rise(p.z)*(1-layer*.25f)+(n-.5f)*.9f,
                p.z+warp*Mathf.Cos(p.x*.52f-p.z*.41f));
        }
        Vector3 prevA=a,prevB=b;
        for(int layer=1;layer<=4;layer++)
        {
            var nextA=Stratum(a,layer); var nextB=Stratum(b,layer);
            var tint=layer==1?Trail:layer==2?Quartz:layer==3?Schist:Coal;
            m.Face(prevA,nextB,prevB,tint); m.Face(prevA,nextA,nextB,tint);
            prevA=nextA;prevB=nextB;
        }
    }

    static void AddRange(DioramaMesh m)
    {
        var center=V(10,0,24);
        // Connected ridge rings leave the foreground lanes open at every camera angle.
        Vector3 Summit(int i,int ring)
        {
            float a=i*2*Mathf.PI/64;
            float noise=Mathf.PerlinNoise(13+3*Mathf.Cos(a),8+3*Mathf.Sin(a));
            float rough=.5f+.5f*Mathf.Sin(13*a+2.7f*ring);
            float radius=ring==0?35: ring==1?45:ring==2?60:75;
            float y=ring==0?-9:ring==1?-4+5*noise:ring==2?4+11*noise+rough*4:1+12*noise;
            return center+V((radius+noise*2)*Mathf.Cos(a),y,(radius+noise*2)*Mathf.Sin(a));
        }
        for(int i=0;i<64;i++)
        for(int ring=0;ring<3;ring++)
        {
            var a=Summit(i,ring);var b=Summit(i+1,ring);
            var c=Summit(i+1,ring+1);var d=Summit(i,ring+1);
            var baseColor=Color.Lerp(Ink("677E80"),Ink("7F8296"),Mathf.Clamp01((d.y+6)/18));
            Color Rock(Vector3 p)=>Color.Lerp(baseColor,Ink("E5EADE"),Mathf.InverseLerp(9,14,p.y));
            m.Face(a,b,c,Rock(a),Rock(b),Rock(c));m.Face(a,c,d,Rock(a),Rock(c),Rock(d));
        }
        m.Block(center+Vector3.down*11,V(160,.5f,160),Ink("839998"));
    }


    // The waterfall spills from the lip below the second nest into a glacial tarn.
    // Build water with the scenery material so the terrain grain stays on the rock.
    public static void Landmarks(DioramaMesh m)
    {
        var water=Ink("609DA3"); var crest=Ink("C3D9D0"); var deep=Ink("4D8C94");
        Vector3 inlet=V(25,-6.3f,12);
        for(int i=0;i<26;i++)
        {
            Vector3 Shore(int n)
            {
                float angle=n*Mathf.PI*2/26, radius=1+.13f*Mathf.Sin(3*angle)+.07f*Mathf.Cos(5*angle);
                return inlet+V(4.7f*radius*Mathf.Cos(angle),0,5.5f*radius*Mathf.Sin(angle));
            }
            Vector3 a=Shore(i),b=Shore(i+1);
            m.Face(inlet,b,a,deep,water,water);
            Vector3 Bank(Vector3 p)=>inlet+(p-inlet)*1.16f+Vector3.up*.72f;
            Vector3 Foot(Vector3 p)=>inlet+(p-inlet)*1.75f+Vector3.down*4.75f;
            var rimA=Bank(a); var rimB=Bank(b);
            m.Face(a,b,rimB,Quartz); m.Face(a,rimB,rimA,Quartz);
            m.Face(rimA,rimB,Foot(b),Schist); m.Face(rimA,Foot(b),Foot(a),Schist);
            if(i%3==0) m.Oval(a+V(0,.07f,0),V(.46f,.29f,.43f),Schist,i*17,7);
        }
        for(int i=0;i<5;i++)
        {
            float x=26.6f+i*.23f;
            Vector3 a=V(x,3.60f,19.52f), b=V(x,-.70f,18.95f), c=V(x+.22f,-6.28f,17.1f);
            m.Beam(a,b,.145f,i%2==0?water:crest,6);
            m.Beam(b,c,.19f,i%2==0?water:crest,6);
            m.Oval(c,V(.66f,.24f,.47f),crest,i*23,7);
        }
        // Frost-split needles bracket the first nest and silhouette the summit.
        foreach(var foot in new[]{CliffTrail.Stand(27.8f,1.8f),CliffTrail.Stand(26.5f,-2.2f),
            CliffTrail.Stand(1.2f,51.6f),CliffTrail.Stand(5.25f,54)})
        {
            bool summit=foot.z>40;
            float h=summit?3.2f:2.4f;
            m.Rings(foot+Vector3.up*h*.47f,V(.78f,h*.52f,.67f),
                new[]{-1f,-.4f,.25f,.81f,1f},new[]{1.25f,.91f,.70f,.51f,.08f},6,Schist,Quaternion.identity);
            var tip=foot+V(.04f,h*.9f,0);
            m.Oval(tip,V(.39f,.15f,.34f),summit?Ink("EBEFDD"):Quartz,11,6);
        }
    }

    static void PlantMargins(DioramaMesh m)
    {
        var sites=new[]{V(-2,0,-2.1f),V(18.9f,0,-2.3f),V(26.1f,0,-2.3f),CliffTrail.Stand(18.6f,8),CliffTrail.Stand(13.35f,12),
            CliffTrail.Stand(18.9f,18.2f),CliffTrail.Stand(26.2f,26.7f),CliffTrail.Stand(1.4f,21.1f),
            CliffTrail.Stand(1.5f,32),CliffTrail.Stand(5.3f,36),CliffTrail.Stand(1.4f,41)};
        for(int i=0;i<sites.Length;i++)
        {
            Vector3 foot=sites[i];
            float h=1.25f+.32f*(i%3);
            m.Beam(foot,foot+V(.16f,h,0),.105f,Ink("735946"),7);
            for(int j=0;j<8;j++)
            {
                float y=.35f+.10f*j;
                float angle=j*2.4f+i;
                var branch=V(Mathf.Cos(angle),.18f,Mathf.Sin(angle))*(1.12f-.078f*j);
                Vector3 root=foot+V(.06f,y*h,0),tip=root+branch;
                m.Beam(root,tip,.043f,Ink("755B48"),6);
                m.Oval(tip,V(.48f,.22f,.42f)*(1-.05f*j),j%2==0?Pine:Ink("56806C"),10,7);
            }
            for(int j=0;j<5;j++)
            {
                var stone=foot+V(.55f*Mathf.Cos(j*2.2f),.09f,.55f*Mathf.Sin(j*2.2f));
                m.Oval(stone,V(.32f,.2f,.26f),Schist,j*13,6);
                m.Beam(stone,stone+V(.08f,.29f,-.02f),.033f,Grass,5);
                m.Oval(stone+V(.09f,.30f,-.02f),V(.105f,.06f,.095f),Ink("C5A5C5"),0,6);
            }
        }
    }
}
