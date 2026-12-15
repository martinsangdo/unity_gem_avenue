using UnityEngine;
using static DioramaMesh;

internal static class HarborLandscape
{
    static readonly Color Grass=Ink("88A853"), Clover=Ink("699551"), Straw=Ink("B4AC69"),
        Dust=Ink("F4D59C"), Path=Ink("DBBE87"), Sand=Ink("CAB380"), Wet=Ink("BFA679"), Foam=Ink("A5DDD2"), Bark=Ink("785542");

    // The orchard spur shares the flat meadow. Roll the beach down beyond its verge.
    static float Margin(float x,float z)
    {
        float dx=Mathf.Max(0,Mathf.Abs(x)-24),dz=Mathf.Max(0,Mathf.Abs(z)-11);
        float margin=Mathf.Sqrt(dx*dx+dz*dz);
        if(z>10 && margin>0) margin=Mathf.Min(margin,Mathf.Max(0,ScenicTrail.Distance(1,x,z)-2.1f));
        return margin;
    }

    static float ShoreWidth(float x,float z)=>3.7f+.72f*Mathf.Sin(x*.31f+z*.15f)
        +.48f*Mathf.Sin(z*.52f-x*.17f)+.24f*Mathf.Cos(x*.92f+z*.14f);

    public static float Height(float x,float z)
    {
        float margin=Margin(x,z);
        float shelf=ShoreWidth(x,z);
        // Keep the meadow flat, then ease the sand up and around each cove.
        float swell=Mathf.Sin(Mathf.Clamp01(margin/2.45f)*Mathf.PI);
        float dune=swell*swell*(.23f+.12f*Mathf.Sin(x*.65f-z*.27f));
        return dune-2.14f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(shelf-1.45f,shelf+2f,margin));
    }

    internal static float TrailDistance(float x,float z)
    {
        float Segment(float ax,float az,float bx,float bz)
        {
            float dx=bx-ax,dz=bz-az;
            float t=Mathf.Clamp01(((x-ax)*dx+(z-az)*dz)/(dx*dx+dz*dz));
            float u=x-ax-t*dx,v=z-az-t*dz;
            return Mathf.Sqrt(u*u+v*v);
        }
        float trail=Mathf.Min(Segment(-15,0,-3,8.1f),Segment(-3,8.1f,-1,8.1f));
        trail=Mathf.Min(trail,Segment(-1,8.1f,7.5f,-5.1f));
        trail=Mathf.Min(trail,Segment(7.5f,-5.1f,9.5f,-5.1f));
        trail=Mathf.Min(trail,Segment(9.5f,-5.1f,15,0));
        trail=Mathf.Min(trail,Segment(9.5f,-5.1f,22,-8));
        trail=Mathf.Min(trail,Segment(-1,8.1f,2,9));
        return Mathf.Min(trail,Segment(-15,0,-6,-9));
    }

    static Color Tint(float x,float z)
    {
        float patch=Mathf.PerlinNoise(x*.24f+37,z*.26f+41);
        Color turf=Color.Lerp(Clover,Grass,patch);
        turf=Color.Lerp(turf,Straw,.38f*Mathf.PerlinNoise(x*.5f+21,z*.32f+14));
        float track=TrailDistance(x,z);
        if(z>4) track=Mathf.Min(track,ScenicTrail.Distance(1,x,z));
        float trail=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.69f,1.13f,track+.37f*(patch-.5f)));
        // A darker grass verge and a light worn center make each turn readable from above.
        float verge=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.35f,2.65f,track+.5f*patch));
        turf=Color.Lerp(turf,Clover,verge*.78f);
        Color dust=Color.Lerp(Path,Dust,.55f*(1-Mathf.Clamp01(track)));
        turf=Color.Lerp(turf,dust,trail*.97f);
        float margin=Margin(x,z);
        float tideLine=margin-ShoreWidth(x,z);
        Color beach=Color.Lerp(Sand,Wet,Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.88f,.75f,tideLine)));
        beach=Color.Lerp(beach,Foam,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.58f,1.34f,tideLine)));
        return Color.Lerp(turf,beach,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.48f,2.38f,margin+.45f*patch)));
    }

    public static void Build(Material material,Transform parent,DioramaMesh scenery)
    {
        CoastalWater.Build(parent,true);
        var terrain=new DioramaMesh();
        const int cols=125,rows=97;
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
            terrain.SmoothFace(a,c,d,colors[i,j],colors[i,j+1],colors[i+1,j+1]);
            terrain.SmoothFace(a,d,b,colors[i,j],colors[i+1,j+1],colors[i+1,j]);
        }
        Material ground=Resources.Load<Material>("BiomeGround");
        terrain.Finish("Harbor meadow and tidal beach",ground?ground:material,parent);

        var random=new System.Random(474);
        float Range(float min,float max)=>min+(float)random.NextDouble()*(max-min);
        HarborOrchard.Build(parent);
        // Wind-pruned orchard trees grow in loose groups behind the raiding meadow.
        foreach(float x in new[]{-18.7f,-7.5f,8.1f,18.6f})
        {
            float z=Range(12.6f,13.8f);
            Vector3 foot=V(x,Height(x,z),z);
            float h=Range(2.2f,3.78f);
            Vector3 fork=foot+V(.24f,h*.62f,-.14f);
            var middle=Vector3.Lerp(foot,fork,.43f)+V(-.15f,0,.04f);
            MangroveForest.Stem(scenery,new[]{foot-Vector3.up*.22f,foot,middle,fork},
                new[]{.42f,.36f,.22f,.17f},Bark,12);
            for(int k=0;k<4;k++)
            {
                float ang=k*1.82f+x;
                Vector3 limb=V(Mathf.Cos(ang),0,Mathf.Sin(ang));
                Vector3 crown=fork+limb*.87f+V(.20f,h*.32f+Range(-.2f,.37f),-.1f);
                scenery.Beam(fork,crown,.105f,Bark,7);
                float spread=.88f+.15f*Mathf.Cos(ang);
                scenery.Oval(crown,V(spread,.65f,spread),k%2==0?Ink("248760"):Ink("54A846"),0,13);
                var crest=crown+limb*.23f+V(.1f,.37f+.28f*Mathf.Cos(ang),0);
                scenery.Oval(crest,V(.80f,.59f,.71f),Ink("83CA4D"),12,12);
                scenery.Oval(crest+V(.31f,.36f,.09f),V(.5f,.38f,.51f),Ink("B3DA58"),-16,11);
                var apple=crown+limb*spread-Vector3.up*.19f;
                // Berry shade beneath the apple, rosy shoulders and a dimple at the stem.
                var blush=k%2==0?Ink("FF7950"):Ink("FF9D51");
                var red=Ink("BE3540");
                scenery.Sculpt(12,8,(band,a)=>{
                    float r=band switch {1=>.114f,2=>.177f,3=>.21f,4=>.217f,5=>.178f,6=>.091f,_=>0};
                    float y=band switch {0=>-.182f,1=>-.174f,2=>-.106f,3=>.011f,4=>.081f,5=>.166f,6=>.193f,_=>.143f};
                    r*=1+.046f*Mathf.Cos(4*a);
                    return (apple+V(r*Mathf.Cos(a),y,r*Mathf.Sin(a)),Color.Lerp(red,blush,.45f+y*2.6f));
                });
                scenery.Beam(apple+Vector3.up*.14f,apple-limb*.084f+Vector3.up*.29f,.027f,Bark,6);
                scenery.Oval(apple+V(.056f,.098f,-.15f),V(.046f,.055f,.04f),Ink("FFBE81"),0,8);
                scenery.Oval(apple+V(.085f,.214f,0),V(.146f,.061f,.076f),Ink("238650"),25,9);
                scenery.Beam(foot+Vector3.up*.27f,foot+limb*.59f-Vector3.up*.1f,.112f,Bark);
                StorybookPlants.Blossom(scenery,crest+limb*.37f+Vector3.up*.53f,.24f,ang,Ink("FFD6C4"));
                Vector3 bush=foot+limb*.75f;
                bush.y=Height(bush.x,bush.z);
                scenery.Oval(bush,V(.69f,.41f,.61f),k%2==0?Ink("32965E"):Ink("7CC64C"),k*5,11);
                StorybookPlants.Rosette(scenery,bush,ang,.83f,Clover,Ink("C2CF66"),6);
            }
        }
        // Small chips along worn edges give the path scale without resembling trail markers.
        var stone=Ink("BD985F");
        for(int i=0;i<600;i++)
        {
            float x=22*Mathf.Sin(i*2.23f),z=10*Mathf.Sin(i*.97f);
            if(Mathf.Abs(TrailDistance(x,z)-.85f)>.17f || ScenicTrail.Distance(1,x,z)<1.6f) continue;
            var edge=V(x,0,z);
            scenery.Point(edge,V(.105f,.041f,.068f),stone,0,6);
            scenery.Point(edge+V(.14f,0,.09f),V(.06f,.032f,.05f),Dust,0,5);
        }
        // Low clusters on grassy shoulders leave the path and the nest approaches clear.
        for(int i=0;i<85;i+=3)
        {
            float x=21*Mathf.Sin(i*2.4f),z=10*Mathf.Sin(i*1.13f);
            if(TrailDistance(x,z)<1.65f || Mathf.Abs(x+15)<4.2f && Mathf.Abs(z)<8 || x<-18 && z<-7) continue;
            var tuft=V(x,Height(x,z)-.025f,z);
            StorybookPlants.Rosette(scenery,tuft,i,.5f,Clover,Ink("B9CE59"),6);
            for(int j=0;j<3;j++)
            {
                var top=tuft+V(.26f*Mathf.Sin(i+2*j),.25f+.065f*j,.24f*Mathf.Cos(i+2*j));
                scenery.Beam(tuft,top,.021f,Clover,4);
                StorybookPlants.Blossom(scenery,top,.145f,i+j,Ink(i%3==0?"F5A28D":"FFF2BD"));
            }
        }
        for(int i=0;i<160;i++)
        {
            float x=Range(-28,28),z=Range(-16,16);
            if(Margin(x,z)<.3f || Margin(x,z)>ShoreWidth(x,z)+.45f) continue;
            Vector3 basePoint=V(x,Height(x,z)-.03f,z);
            if(i%4==0)
            {
                StorybookStone.Build(scenery,basePoint,V(Range(.35f,.71f),Range(.13f,.30f),Range(.28f,.65f)),Ink("898F7C"),0);
                continue;
            }
            for(int k=0;k<5;k++)
            {
                float dir=k*2.4f+i;
                Vector3 side=V(Mathf.Cos(dir),0,Mathf.Sin(dir));
                Vector3 tip=basePoint+side*Range(.13f,.36f)+Vector3.up*Range(.32f,.75f);
                StorybookPlants.Blade(scenery,basePoint,tip,.061f,Ink("72864C"),Ink("BECB79"));
            }
        }
        // Shell clusters follow the outer tideline, clear of all movement.
        for(int i=0;i<26;i++)
        {
            float x=22*Mathf.Sin(i*2.4f),side=i%2==0?1:-1;
            float z=side*(10.65f+ShoreWidth(x,side*14));
            if(ScenicTrail.Distance(1,x,z)<2) continue;
            for(int j=0;j<3;j++)
            {
                float px=x+.38f*j,pz=z+.21f*Mathf.Sin(i+j);
                var foot=V(px,Height(px,pz)+.012f,pz);
                float width=.19f+.09f*Mathf.Cos(i+j);
                TidalCoast.Scallop(scenery,foot,width,i+j*1.7f,j==1?Ink("E99B7B"):Ink("FFF1CD"));
            }
        }
        CoastalBend.Orchard.Plant(scenery,1);
        CoastalBend.Bluff.Plant(scenery,1);
        CoastalHorizon.Build(scenery,CoastalHorizon.Habitat.Orchard);
    }
}
