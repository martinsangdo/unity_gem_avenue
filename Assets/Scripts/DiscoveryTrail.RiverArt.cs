using UnityEngine;
using static DioramaMesh;

internal sealed partial class DiscoveryTrail
{
    static readonly Color AspenBark=Ink("F3DEC0"), BarkEye=Ink("605346"), HoneyWood=Ink("E9B578");
    static readonly Color RootWood=Ink("75553F"), RootLight=Ink("AB8055"), ReedGreen=Ink("889B50");
    static readonly Color[] Autumn={Ink("E9BC4F"),Ink("E0A33E"),Ink("B6BC56"),Ink("EBD46B")};

    // A thin shaving curls up at both ends. Keep its belly touching the trail.
    void Shaving(Vector3 p,float length,float angle,Color tint)
    {
        var rotation=Quaternion.Euler(0,angle,0);
        scenery.Sculpt(6,6,(j,a)=>{
            float t=j*.4f-1;
            float w=Mathf.Sqrt(Mathf.Max(0,1-t*t));
            var local=V(length*.5f*t,.038f*t*t+.03f*w*Mathf.Sin(a),.067f*w*Mathf.Cos(a));
            return (p+rotation*local,Color.Lerp(tint,AspenBark,.39f*t*t));
        });
    }

    // Repeated rings taper into the pale sapwood exposed by the beaver.
    void ChiseledAspen(DioramaMesh m)
    {
        m.Rings(Vector3.zero,Vector3.one,new[]{0f,.43f,.64f,3.55f,4.65f},
            new[]{.065f,.31f,.31f,.22f,.13f},14,AspenBark);
        m.Rings(Vector3.zero,Vector3.one,new[]{-.01f,.04f,.16f,.38f,.43f},
            new[]{0,.12f,.21f,.316f,.31f},14,HoneyWood);
        for(int j=0;j<5;j++)
        {
            float y=.83f+j*.68f;
            m.Oval(V(-.10f+j%2*.18f,y,-.22f),V(.15f,.047f,.068f),BarkEye,j%2==0?14:-12,6);
        }
        for(int j=0;j<3;j++)
        {
            float side=j%2==0?1:-1;
            Vector3 tip=V(side*(.47f+j*.08f),3.9f+j*.36f,.15f-j*.16f);
            m.Beam(V(0,2.95f+j*.3f,0),tip,.105f,AspenBark,7);
            AspenCrown(m,tip+Vector3.up*.32f,.59f,.79f,j,Autumn[j]);
        }
    }
    void GnawedStump(Vector3 at,int index)
    {
        scenery.Rings(at,Vector3.one,new[]{-.09f,.13f,.28f,.53f},new[]{.46f,.40f,.34f,.08f},9,RootWood);
        scenery.Rings(at+Vector3.up*.28f,Vector3.one,new[]{0f,.13f,.35f},new[]{.36f,.25f,.03f},9,HoneyWood);
        for(int j=0;j<13;j++)
        {
            float a=j*2.4f+index,dist=.45f+(j%4)*.18f;
            Vector3 p=at+V(Mathf.Cos(a)*dist,.035f,Mathf.Sin(a)*dist);
            if(Edge(p)<-.13f) Shaving(p,.24f+j%2*.09f,a*57,j%2==0?HoneyWood:Ink("C88E50"));
        }
    }

    public void PlaceRiverFind(Transform item,int delivery)
    {
        int i=Find(delivery);
        if(i!=0) DisplayRiverFitting(item,i);
    }
    void DisplayRiverFitting(Transform item,int i)
    {
        float swing=i==1 ? Mathf.Sin(clock*2.05f)*4.5f : 0;
        item.localPosition=finds[i]+Vector3.up*(i==1?2.46f:1.84f);
        item.localRotation=Quaternion.Euler(i==1?-7:6,i==1?8:-13,swing+(i==1?-4:10));
        item.localScale=Vector3.one*(i==1?2.42f:2.62f);
    }
    void BuildRiverLandmarks()
    {
        // Two visibly different frames rise above the same height of bank plants.
        var bell=new DioramaMesh();
        Vector3 post=V(-1.43f,0,.38f),knee=V(-1.59f,1.35f,.41f),head=V(-.98f,3.92f,.28f);
        bell.Beam(post,knee,.27f,RootWood,7);bell.Beam(knee,head,.23f,RootWood,7);
        bell.Beam(head,V(.78f,3.78f,.12f),.19f,RootLight,7);
        bell.Beam(V(-1.32f,2.38f,.35f),V(.26f,3.76f,.15f),.12f,RootWood,7);
        for(int i=0;i<3;i++) bell.Beam(V(-1.16f+i*.105f,3.67f,.06f),V(-1.12f+i*.105f,4,.51f),.05f,Ink("D3B489"),6);
        bell.Beam(V(0,3.8f,.12f),V(0,3.45f,.02f),.065f,Ink("58463C"),6);
        var sign=V(-1.43f,1.65f,.05f);
        var tilt=Quaternion.Euler(0,0,-14);
        bell.SoftBox(sign,V(1.08f,.42f,.14f),Ink("61968F"),.068f,tilt);
        for(int side=-1;side<=1;side+=2)
            bell.Oval(sign+tilt*V(.419f*side,0,-.078f),Vector3.one*.052f,HoneyWood,0,9);
        // A little brass bell emblem survives after the real fitting is collected.
        bell.Rings(sign+V(0,0,-.09f),Vector3.one,new[]{-.074f,-.05f,.08f,.123f,.15f},
            new[]{.143f,.15f,.1f,.078f,0},14,Ink("FFDC87"),tilt);
        bell.Oval(sign+V(-.022f,-.1f,-.09f),Vector3.one*.045f,RootWood,0,9);
        bell.Finish("Crooked bell gantry",material,root).position=finds[1];
        var roots=new DioramaMesh();
        Vector3 ball=V(1.55f,.58f,.43f);
        roots.Oval(ball,V(.88f,.74f,.78f),Ink("634C3C"),12,9);
        Branch(roots,ball,V(.74f,1.25f,.53f),V(-.07f,2.95f,.42f),.3f);
        Branch(roots,V(.63f,1.55f,.53f),V(-.24f,2.18f,.38f),V(-1.48f,3.20f,.19f),.17f);
        Branch(roots,ball,V(1.64f,1.9f,.70f),V(2.23f,2.85f,.42f),.24f);
        Branch(roots,V(1.58f,1.66f,.61f),V(1.23f,2.47f,.59f),V(1.48f,3.45f,.51f),.15f);
        for(int j=0;j<5;j++)
        {
            float a=j*1.49f;
            Vector3 end=ball+V(Mathf.Cos(a)*1.20f,-.51f,Mathf.Sin(a)*.99f);
            Branch(roots,ball,Vector3.Lerp(ball,end,.55f)+Vector3.up*.18f,end,.19f);
        }
        roots.Finish("Upturned willow roots",material,root).position=finds[2];
    }
    static void Branch(DioramaMesh m,Vector3 a,Vector3 bend,Vector3 tip,float radius)
    {
        m.Beam(a,bend,radius,RootWood,7);
        m.Beam(bend,tip,radius*.65f,RootLight,7);
        m.Oval(bend,V(radius,radius,radius),RootLight,0,6);
    }

    static readonly Color DampSilt=Ink("A7936E"),BarGravel=Ink("C2B49B"),SedgeTurf=Ink("89964E"),DryTurf=Ink("A6AA65");
    Color RiverSoil(Vector3 p)
    {
        float patch=Mathf.PerlinNoise(13+p.x*.31f,6+p.z*.31f);
        float turf=Mathf.SmoothStep(0,1,(-Edge(p)-.37f+patch*.45f)/.8f);
        float westernBar=Mathf.Clamp01((p.z-9)*.5f)*Mathf.Clamp01(-p.x-4);
        Color fringe=Color.Lerp(DampSilt,BarGravel,westernBar*.85f+.15f*patch);
        return Color.Lerp(fringe,Color.Lerp(SedgeTurf,DryTurf,patch),turf);
    }

    static float RiverHorizon(float x,float z)
    {
        float edge=Mathf.Max(Mathf.Max(x-19,-x-23),Mathf.Max(z-22,-z-16));
        float noise=Mathf.PerlinNoise(x*.11f+13,z*.11f+16);
        return Mathf.Lerp(-1.2f,.40f+noise*1.9f,Mathf.SmoothStep(0,1,(edge+3*noise)/5));
    }
    void BuildFloodplain()
    {
        var banks=new DioramaMesh();
        Vector3 vertex(int x,int z)=>V(x,RiverHorizon(x,z),z);
        Color tint(Vector3 p)=>Color.Lerp(Ink("B39B71"),Ink("87934D"),Mathf.Clamp01(p.y+.05f));
        for(int x=-66;x<66;x+=2)
        for(int z=-58;z<74;z+=2)
        {
            Vector3 a=vertex(x,z),b=vertex(x,z+2),c=vertex(x+2,z+2),d=vertex(x+2,z);
            if(Mathf.Max(Mathf.Max(a.y,b.y),Mathf.Max(c.y,d.y))<-.37f) continue;
            banks.SmoothFace(a,b,c,tint(a),tint(b),tint(c));banks.SmoothFace(a,c,d,tint(a),tint(c),tint(d));
        }
        banks.Finish("Wooded outer floodplain",Resources.Load<Material>("BiomeGround") ?? material,root);
        var forest=new DioramaMesh();
        Vector3[] stands={
            P(-32,12),P(-36,2),P(-28,23),P(-23,31),P(-16,33),P(-10,38),
            P(-5,28),P(1,33),P(7,35),P(14,39),P(21,37),P(29,27),P(27,9),
            P(27,-5),P(-28,-10),P(-13,-20),P(6,-24),P(19,-21)
        };
        for(int cluster=0;cluster<stands.Length;cluster++)
        for(int j=0;j<6;j++)
        {
            float a=cluster*1.73f+j*2.4f,r=Mathf.Sqrt(j)*1.55f;
            float x=stands[cluster].x+Mathf.Cos(a)*r,z=stands[cluster].z+Mathf.Sin(a)*r*.79f;
            float y=RiverHorizon(x,z);
            if(y<-.07f) continue;
            Vector3 p=V(x,y-.40f,z);
            int seed=cluster*7+j;
            float h=3.1f+.66f*(seed%6);
            // The reverse camera sits just beyond either landing. Only low
            // willow growth belongs in that near sightline.
            float gap=Mathf.Min((P(x,z)-finds[1]).magnitude,(P(x,z)-finds[2]).magnitude);
            if(gap<18) h=Mathf.Min(h,2.1f+(gap-10)*.085f);
            if(seed%5==0) Spruce(forest,p,h*.92f,seed);
            else Aspen(forest,p,h,seed);
        }
        FloodplainRidges(forest);
        forest.Finish("Floodplain aspen stands",material,root);
        BuildLodge();
        ShorePlants();
    }
    // Overlapping, gently leaning lobes keep the pale trunk visible below the crown.
    static void AspenCrown(DioramaMesh m,Vector3 center,float width,float height,int seed,Color leaves)
    {
        float lean=14*Mathf.Sin(seed*2.4f);
        // Sculpt broad lobes into one crown, with a warm upper face.
        var tilt=Quaternion.Euler(0,0,lean);
        var shadow=Color.Lerp(leaves,RootWood,.26f);
        var sun=Color.Lerp(leaves,Ink("FFF4AF"),.31f);
        m.Sculpt(16,9,(row,a)=>{
            float t=row*Mathf.PI/8;
            float scallop=.115f*Mathf.Cos(4*a+seed+t)+.067f*Mathf.Sin(3*a-seed);
            float r=width*Mathf.Sin(t)*(1+scallop-.1f*Mathf.Cos(t*3));
            float y=-height*Mathf.Cos(t)+scallop*height*Mathf.Sin(2*t);
            return (center+tilt*V(r*Mathf.Cos(a),y,.94f*r*Mathf.Sin(a)),Color.Lerp(shadow,sun,row/8f));
        });
    }

    static void Aspen(DioramaMesh m,Vector3 p,float h,int seed)
    {
        float lean=Mathf.Sin(seed*2.4f)*h*.09f;
        Vector3 top=p+V(lean,h,0);
        m.Beam(p,top,h*.034f,AspenBark,7);
        for(int j=1;j<=3;j++)
        {
            Vector3 collar=Vector3.Lerp(p,top,j*.19f)+Vector3.back*(h*.022f);
            m.Oval(collar,V(h*.033f,.047f,h*.02f),BarkEye,j*12,6);
        }
        for(int j=0;j<3;j++)
        {
            float side=j%2==0?-1:1;
            Vector3 end=top+V(side*(.09f+j*.017f)*h,(j-1)*.11f*h,.065f*h*Mathf.Sin(seed+j));
            m.Beam(Vector3.Lerp(p,top,.45f+.09f*j),end,h*.019f,AspenBark,6);
            float spread=h*(.18f+.035f*Mathf.Sin(seed*1.4f+j));
            Color leaves=Autumn[(seed+j)%4];
            AspenCrown(m,end,spread*1.08f,h*(.24f+.017f*j),seed+j,leaves);
            if(j==2 || j==seed%2)
                AspenCrown(m,end+V(side*.111f,.14f,.067f)*h,.123f*h,.16f*h,seed+4+j,
                    Color.Lerp(leaves,Ink("FFF0A3"),.52f));
        }
    }
    static void Spruce(DioramaMesh m,Vector3 p,float h,int seed)
    {
        m.Beam(p,p+Vector3.up*h*.75f,h*.044f,RootWood,6);
        for(int j=0;j<3;j++)
        {
            float r=h*(.24f-j*.041f);
            Vector3 tier=p+V(.09f*j,h*(.42f+.19f*j),.07f*Mathf.Sin(seed+j));
            var needles=Ink(j%2==0?"486961":"6E8C64");
            StorybookRidge.FirTier(m,tier,V(r,h*(.28f-j*.022f),r*.9f),needles,0,10);
            for(int k=0;k<4;k++)
            {
                float a=seed+j*1.6f+k*1.57f;
                var bough=tier+V(r*.72f*Mathf.Cos(a),-h*.104f,r*.72f*Mathf.Sin(a));
                m.Oval(bough,V(.57f*r,.24f*r,.44f*r),Color.Lerp(needles,SedgeTurf,.21f),11,5);
            }
        }
    }
    static void FloodplainRidges(DioramaMesh m)
    {
        // Soft foothills close the floodplain on every camera heading. Their
        // broad ridges sit behind the smaller golden aspen silhouettes.
        const int steps=88;
        for(int layer=0;layer<2;layer++)
        {
            Vector3 Crest(int i,bool top)
            {
                float a=(i%steps)*2*Mathf.PI/steps;
                float hill=.5f+.25f*Mathf.Sin(a*5+.4f*layer)+.19f*Mathf.Cos(a*9-layer)+.08f*Mathf.Sin(a*15+.9f);
                float r=(top?75+layer*16:54+layer*13)+5*Mathf.Sin(a*6+layer);
                float height=top ? 3.6f+layer*2.1f+hill*(8+layer*3) : -.7f;
                return V(r*Mathf.Cos(a),height,8+r*Mathf.Sin(a));
            }
            Color toe=Ink(layer==0?"87916E":"939F8F"),ridge=Ink(layer==0?"829581":"A0AFA7");
            for(int j=0;j<steps;j++)
            {
                Vector3 a=Crest(j,false),b=Crest(j+1,false),c=Crest(j+1,true),d=Crest(j,true);
                float shoulder=.49f+.17f*Mathf.Sin(j*1.79f);
                float next=.49f+.17f*Mathf.Sin(((j+1)%steps)*1.79f);
                var u=Vector3.Lerp(a,d,shoulder)+Vector3.up*1.45f;
                var v=Vector3.Lerp(b,c,next)+Vector3.up*1.45f;
                var grove=Color.Lerp(toe,Ink("3A635E"),.3f+.27f*Mathf.Sin(j*.66f));
                m.SmoothFace(a,b,v,toe,toe,grove);m.SmoothFace(a,v,u,toe,grove,grove);
                m.SmoothFace(u,v,c,grove,grove,ridge);m.SmoothFace(u,c,d,grove,ridge,ridge);
                if(layer!=0) continue;
                for(int k=0;k<4;k++)
                {
                    float t=(k+.24f)/4;
                    var edge=Vector3.Lerp(u,v,t);
                    float h=1.76f+.83f*Mathf.Sin(j*5+k)+.72f*Mathf.Sin(j*.71f);
                    if(j%5==1) continue;
                    // Distant stands share a dark skirt and a sunlit needle tier.
                    float size=1.8f+h;
                    StorybookRidge.FirTier(m,edge+Vector3.up*(size*.25f),V(.32f,.48f,.32f)*size,grove,-5);
                    StorybookRidge.FirTier(m,edge+Vector3.up*(size*.63f),V(.23f,.36f,.23f)*size,
                        Color.Lerp(grove,SedgeTurf,.28f),-5);
                }
            }
        }
    }
    void BuildLodge()
    {
        var lodge=new DioramaMesh();
        Vector3 mound=V(-2.2f,-.34f,19.55f);
        lodge.Oval(mound,V(2.73f,1.24f,1.74f),Ink("675941"),-4,18);
        for(int j=0;j<42;j++)
        {
            float a=j*2.4f,r=.91f+(j%3)*.08f;
            Vector3 foot=mound+V(3.13f*r*Mathf.Cos(a),.16f,2.13f*r*Mathf.Sin(a));
            Vector3 end=mound+V(.94f*Mathf.Cos(a+1.35f),1.71f+j%4*.13f,.74f*Mathf.Sin(a+1.35f));
            lodge.Beam(foot,end,.13f+j%3*.033f,j%4==0?AspenBark:j%3==0?HoneyWood:RootLight,7);
            if(j%3==0) lodge.Beam(Vector3.Lerp(foot,end,.40f),Vector3.Lerp(foot,end,.76f)+P(.42f,0),.063f,RootLight,5);
        }
        // Wet mud seals the lodge roof. A scatter of crossed branches breaks its edge.
        lodge.Oval(mound+V(0,1.64f,0),V(1.36f,.47f,1.03f),Ink("94754E"),6,16);
        for(int j=0;j<10;j++)
        {
            var end=V(1.35f*Mathf.Cos(j*1.36f),0,.94f*Mathf.Sin(j*1.36f));
            lodge.Beam(mound-end+V(0,1.84f,0),mound+end+V(0,2.03f,0),.086f,
                j%2==0?HoneyWood:RootWood,6);
        }
        for(int j=0;j<9;j++)
        {
            Vector3 a=mound+V(2.0f+j*.16f,.08f+.04f*(j%3),-.99f+j*.18f);
            lodge.Beam(a,a+V(.71f,.1f,1.68f),.11f,j%3==0?AspenBark:RootLight,6);
        }
        lodge.Finish("Beaver lodge and food cache",material,root);
        // A polished mud chute connects the bank to the pool, beside the high path.
        var mud=new DioramaMesh();
        for(int i=0;i<7;i++)
        {
            float t=i/7f,u=(i+1)/7f;
            Vector3 line(float v,float side)=>V(12.0f+1.88f*v+side*(.33f+.16f*v),.045f-.35f*Mathf.Max(0,v-.45f)/.55f,13.6f-.72f*v+.17f*Mathf.Sin(v*2.9f));
            Vector3 a=line(t,-1),b=line(t,1),c=line(u,1),d=line(u,-1);
            mud.Face(a,c,d,Ink("906F54"));mud.Face(a,b,c,Ink("A0815F"));
        }
        mud.Finish("Beaver mud slide",material,root);
    }
    void ShorePlants()
    {
        var shore=new DioramaMesh();
        // Gravel lies at exposed bar noses; bulrushes occupy wet, quieter margins.
        Vector3[] bars={P(-11.8f,15.4f),P(-7,10.7f),P(11.5f,15.5f),P(13.4f,12.5f),P(-14.9f,4),P(-5,-1.3f)};
        for(int i=0;i<bars.Length;i++)
        for(int j=0;j<22;j++)
        {
            float a=j*2.40f+i;
            float r=.25f+Mathf.Sqrt(j)*.41f;
            Vector3 spot=bars[i]+P(Mathf.Cos(a)*r*1.25f,Mathf.Sin(a)*r*.77f);
            float edge=Edge(spot);
            if(spot.z>12.02f && spot.z<13.26f && spot.x<-5) continue;
            float y=edge<0?.02f:-.33f;
            float size=.14f+(j%5)*.085f;
            Color stone=j%4==0?Ink("B9A38B"):j%3==0?Ink("9A9F92"):Ink("BDB7A0");
            shore.Oval(spot+Vector3.up*y,V(size*1.4f,size*.59f,size*.92f),stone,j*13,7);
        }
        Vector3[] reedBeds={P(-16.6f,4.8f),P(-11.5f,7.35f),P(-5.5f,15.7f),P(-12.4f,17.2f),P(14.1f,14.5f),P(7.15f,16.4f),P(2.95f,.24f),P(-9.2f,-1.76f)};
        for(int bed=0;bed<reedBeds.Length;bed++)
        {
            for(int j=0;j<14;j++)
            {
                float a=j*2.40f+bed;
                Vector3 p=reedBeds[bed]+P(Mathf.Sin(a)*(.3f+j*.082f),Mathf.Cos(a)*(.18f+j*.058f));
                p.y=Edge(p)>0?-.40f:.012f;
                float h=.52f+(j%5)*.17f;
                Vector3 tip=p+V(.12f*Mathf.Cos(a),h,.14f*Mathf.Sin(a));
                shore.Beam(p,tip,.035f,ReedGreen,5);
                if(j==4 || j==9)
                    StorybookPlants.Rosette(shore,p,a,.97f,Ink("467A60"),Ink("B1C76D"));
                if(j%3==0) shore.Oval(tip,V(.077f,.19f,.077f),Ink("765236"),-6,6);
                StorybookPlants.Blade(shore,p,p+V(.18f,h*.69f,-.10f),.064f,Ink("64793C"),Ink("BDCB62"));
                StorybookPlants.Blade(shore,p,p+V(-.20f,h*.55f,.11f),.06f,Ink("526B39"),Ink("9DBE6B"));
            }
        }
        for(int i=0;i<3;i++)
        {
            Vector3 center=i==0?P(-13,9.35f):i==1?P(13.3f,8.35f):P(3.5f,17.15f);
            for(int j=0;j<7;j++)
            {
                float a=j*2.4f+i;
                Vector3 p=center+V(Mathf.Sin(a)*j*.25f,-.321f,Mathf.Cos(a)*j*.16f);
                float r=.3f+(j%3)*.105f;
                for(int k=0;k<9;k++)
                {
                    float v=a+k*.62f,w=v+.62f;
                    shore.Face(p,p+P(Mathf.Cos(w)*r,Mathf.Sin(w)*r),p+P(Mathf.Cos(v)*r,Mathf.Sin(v)*r),Ink(j%2==0?"76995E":"96AC74"));
                }
                if(j==1 || j==5)
                {
                    for(int k=0;k<5;k++) shore.Oval(p+V(.09f*Mathf.Sin(k*1.26f),.095f,.09f*Mathf.Cos(k*1.26f)),V(.085f,.105f,.085f),Ink("EBD7B0"),0,6);
                    shore.Oval(p+Vector3.up*.16f,V(.065f,.05f,.065f),HoneyWood,0,6);
                }
            }
        }
        shore.Finish("Cattail beds, gravel bars and pond lilies",material,root);
    }
    Transform mallard,duckling,heron,wake;
    readonly Transform[] heronWings=new Transform[2],duckHeads=new Transform[2];
    readonly Vector3 duckPool=V(4.45f,-.33f,9.4f),heronBank=V(-11.6f,.04f,15.65f);
    float flush=-10,lastFlight=-25,paddling;
    Vector3 previousBoat;
    void BuildPondLife()
    {
        Transform Duck(string name,bool young)
        {
            var m=new DioramaMesh();
            Color plumage=young?Ink("FFCD53"):Ink("A86840");
            m.Oval(V(0,.174f,0),V(.384f,.26f,.584f),plumage);
            m.Oval(V(0,.193f,.265f),V(.331f,.207f,.344f),Ink("FFE4AB"));
            var face=new DioramaMesh();
            face.Oval(V(0,.125f,.095f),V(.268f,.254f,.252f),young?Ink("FFE383"):Ink("D69758"));
            face.Oval(V(0,.075f,.35f),V(.144f,.06f,.17f),Ink("FF923C"));
            face.Oval(V(0,.033f,.342f),V(.127f,.034f,.157f),Ink("CF6837"));
            for(int s=-1;s<=1;s+=2)
            {
                face.Oval(V(s*.173f,.113f,.223f),V(.086f,.08f,.1f),Ink("FFE4AB"));
                AnimalArt.Eye(face,V(s*.18f,.155f,.279f),V(s*.68f,0,1),.054f);
                m.Oval(V(s*.26f,.26f,-.07f),V(.16f,.145f,.38f),Ink(young?"E8A346":"794936"),s*10);
                if(!young)
                {
                    face.Oval(V(s*.21f,.194f,.073f),V(.055f,.041f,.153f),Ink("754636"),0,9);
                    m.Oval(V(s*.335f,.34f,-.135f),V(.092f,.069f,.21f),Ink("FFEED4"),0,10);
                    m.Oval(V(s*.344f,.356f,-.14f),V(.09f,.068f,.164f),Ink("387CA0"),0,10);
                }
                m.Oval(V(s*.083f,.259f,-.493f),V(.119f,.078f,.221f),plumage,s*17,9);
            }
            var duck=m.Finish(name,material,root);
            var head=face.Finish("Dabbling head",material,duck);
            head.localPosition=V(0,.342f,.224f);
            duckHeads[young?1:0]=head;
            if(young) duck.localScale=Vector3.one*.62f;
            return duck;
        }
        mallard=Duck("Mallard hen",false);duckling=Duck("Following duckling",true);
        var bird=new DioramaMesh();
        Color feather=Ink("688FB2"), pale=Ink("FFF0CB");
        bird.Oval(V(0,.84f,0),V(.28f,.29f,.48f),feather);
        bird.Oval(V(0,.932f,.2f),V(.221f,.259f,.269f),pale);
        bird.Profile(pale,14,(.95f,.175f,.175f,.19f),(1.14f,.142f,.14f,.081f),
            (1.25f,.125f,.117f,.091f),(1.42f,.101f,.113f,.23f),(1.55f,.095f,.125f,.34f));
        bird.Oval(V(0,1.56f,.36f),V(.19f,.173f,.235f),Ink("EBF3F4"));
        bird.Oval(V(0,1.655f,.195f),V(.12f,.074f,.271f),Ink("374C6D"));
        bird.Oval(V(0,1.531f,.67f),V(.079f,.061f,.244f),Ink("FFB33D"));
        for(int s=-1;s<=1;s+=2)
        {
            bird.Beam(V(s*.11f,.69f,0),V(s*.13f,.07f,-.08f),.036f,Ink("95663D"));
            bird.Oval(V(s*.13f,.057f,.003f),V(.078f,.048f,.141f),Ink("C98C46"));
            AnimalArt.Eye(bird,V(s*.137f,1.58f,.493f),V(s*.75f,0,1),.049f);
        }
        heron=bird.Finish("Great blue heron",material,root);
        for(int i=0;i<2;i++)
        {
            int s=2*i-1;
            var wing=new DioramaMesh();
            wing.Oval(V(s*.342f,0,0),V(.442f,.087f,.267f),feather,s*8);
            for(int j=0;j<4;j++)
                wing.Oval(V(s*(.869f-.107f*j),.013f,.125f-.117f*j),V(.352f,.058f,.135f),
                    Color.Lerp(Ink("364F78"),feather,.18f*j),-s*8);
            heronWings[i]=wing.Finish("Heron wings",material,heron);
            heronWings[i].localPosition=V(s*.21f,.937f,-.027f);
        }
        var foam=new DioramaMesh();
        // Curl two tapering foam crests behind each paddle, following the existing wake pulse.
        Color froth=Ink("E3FFF1"),wash=Ink("80CBCD");
        for(int side=-1;side<=1;side+=2)
        for(int band=0;band<2;band++)
        {
            Vector3 Crest(float t,float offset)
            {
                float spread=1.18f+.81f*t+.14f*Mathf.Sin(t*Mathf.PI)-.34f*band;
                return V(side*(spread+offset),.004f*band,-.18f-2.51f*t-band*.66f);
            }
            Vector3 last=Crest(0,0),outer=last;
            for(int j=1;j<=12;j++)
            {
                float t=j/12f;
                var a=Crest(t,0);
                var b=Crest(t,(.16f-.06f*band)*Mathf.Sin(t*Mathf.PI));
                var color=Color.Lerp(froth,wash,t);
                if(j>1) foam.SmoothFace(last,side>0?outer:a,side>0?a:outer,color);
                if(j<12) foam.SmoothFace(outer,side>0?b:a,side>0?a:b,color);
                if(j%3==1) foam.Oval(Crest(t,.19f+.043f*Mathf.Sin(j)),V(.047f,.022f,.092f),froth,0,7);
                last=a;outer=b;
            }
        }
        wake=foam.Finish("Ferry paddle wake",material,root);
        previousBoat=boat.position;TickPondLife(0,Vector3.zero);
    }
    void TickPondLife(float dt,Vector3 pos)
    {
        Vector3 drift=boat.position-previousBoat;previousBoat=boat.position;drift.y=0;
        float speed=dt>0?drift.magnitude/dt:0;
        bool moving=(aboard || parade>0) && speed>.08f;
        paddling=Mathf.MoveTowards(paddling,moving?1:0,dt*(moving?3:2));
        wake.gameObject.SetActive(paddling>.01f);
        if(paddling>.01f)
        {
            if(drift.sqrMagnitude>.000001f) wake.rotation=Quaternion.LookRotation(drift);
            wake.position=V(boat.position.x,-.306f,boat.position.z);
            float pulse=.96f+.035f*Mathf.Sin(clock*8);
            wake.localScale=V(pulse*paddling,1,paddling*(1.2f+.12f*Mathf.Sin(clock*6)));
        }
        if((PartsMask&1)!=0)
        {
            Transform paddle=installed[0];
            if(paddle) paddle.localRotation=Quaternion.Euler(20+paddling*28*Mathf.Sin(clock*6),0,-50+paddling*13*Mathf.Cos(clock*6));
        }
        Vector3 flock=duckPool+V(Mathf.Sin(clock*.47f)*1.15f,0,Mathf.Sin(clock*.28f)*.48f);
        Vector3 away=flock-boat.position;away.y=0;
        float proximity=Mathf.Clamp01(1-away.magnitude/5);
        flock+=away.normalized*(proximity*2.15f);
        Vector3 heading=V(Mathf.Cos(clock*.47f)*.54f,0,Mathf.Cos(clock*.28f)*.14f)+away.normalized*proximity;
        if(heading.sqrMagnitude>.00001f)
            mallard.rotation=Quaternion.RotateTowards(mallard.rotation,Quaternion.LookRotation(heading),dt>0?145*dt:180);
        for(int i=0;i<2;i++)
        {
            // The duckling copies the hen, lifting its bill when the ferry approaches.
            float dip=Mathf.Max(0,Mathf.Sin(clock*1.24f-i*.75f));
            float dabble=dip*dip*dip*dip*(1-proximity);
            duckHeads[i].localPosition=V(0,.342f-.143f*dabble,.224f+.04f*dabble);
            duckHeads[i].localRotation=Quaternion.Euler(79*dabble-15*proximity,
                12*Mathf.Sin(clock*2+i),i*13*Mathf.Sin(clock*3)*(1-dabble));
        }
        mallard.position=flock+Vector3.up*(.045f*Mathf.Sin(clock*3));
        duckling.position=flock-mallard.forward*.96f+mallard.right*.33f+Vector3.up*(.035f*Mathf.Sin(clock*3-.6f));
        duckling.rotation=Quaternion.RotateTowards(duckling.rotation,mallard.rotation,dt>0?131*dt:180);
        if(flush<0 && clock-lastFlight>12 && (pos-heronBank).sqrMagnitude<20)
        {flush=0;lastFlight=clock;}
        if(flush>=0) flush+=dt;
        float t=flush<0?0:Mathf.Clamp01(flush/4.2f);
        Vector3 arc=V(Mathf.Sin(t*2*Mathf.PI)*2.7f,Mathf.Sin(t*Mathf.PI)*2.8f,Mathf.Sin(t*Mathf.PI)*3.05f);
        heron.position=heronBank+arc;
        float spread=Mathf.SmoothStep(0,1,t*9)*Mathf.SmoothStep(0,1,(1-t)*9);
        var tangent=V(5.4f*Mathf.Cos(2*Mathf.PI*t),0,3.05f*Mathf.Cos(Mathf.PI*t));
        var rest=Quaternion.Euler(0,118+7*Mathf.Sin(clock*.71f),0);
        float bank=19*Mathf.Sin(2*Mathf.PI*t);
        heron.rotation=Quaternion.Slerp(rest,Quaternion.LookRotation(tangent)*Quaternion.Euler(0,0,bank),spread);
        for(int i=0;i<2;i++)
        {
            float side=2*i-1;
            float fold=1-spread;
            heronWings[i].localRotation=Quaternion.Euler(0,side*78*fold,side*(41*Mathf.Sin(9*flush)*spread-11*fold));
            heronWings[i].localScale=V(1-.53f*fold,1,1-.25f*fold);
        }
        if(t>=1) flush=-1;
    }
}
