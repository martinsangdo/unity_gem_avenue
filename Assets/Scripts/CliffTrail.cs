using UnityEngine;
using static DioramaMesh;

// The cliff tops and movement share footprints. A gust sends the courier to a lower
// shelf with a ramp back to the trail. Only a collision with a charging ram costs an egg.
internal sealed class CliffTrail : ExpeditionMap
{
    static readonly Color Shale=Ink("697789"), Ochre=Ink("C29766"), Moss=Ink("A4B678"),
        Straw=Ink("E7C67F"), Cream=Ink("F6E7CB"), Dark=Ink("4E424B"), Rust=Ink("C86846");
    static readonly Rect[] Terraces={
        new Rect(-3,-3,8,6), new Rect(4,-1.5f,9,3), new Rect(12,-3,8,8),
        new Rect(19,-1.8f,9,4), new Rect(24,-2.8f,5,6),
        // The lookout reconnects above the first courtyard, before the ram bend.
        new Rect(17,3,2.5f,5), new Rect(17,6,11,2.5f), new Rect(25,2,3,6),
        // The saddle turns west into a pine cirque. A narrow flower cleft
        // reconnects its two arms before the ram, without bypassing the crossing.
        new Rect(13,4,6,3.5f),new Rect(6.5f,4.5f,10,3),new Rect(6.5f,6,3,6),
        new Rect(6.5f,10.5f,10,3),new Rect(11.15f,7.5f,1.7f,3),new Rect(13,10.5f,6,14.5f),
        new Rect(12,20,9,6), new Rect(20,21.5f,9,4),
        new Rect(25,19.5f,5,8), new Rect(5,21.5f,8,3), new Rect(1,20.5f,5,35)
    };
    internal const float UpperPass=23f;
    // Southwest ramp of each shelf; the opposite ramp sits eight metres east.
    internal static readonly Vector2[] Passes={new(4.5f,0),new(4.5f,UpperPass),new(19.5f,UpperPass)};
    // Positions are authored on a straight ridge strip and bent together with its mesh.
    internal static float Bend(float z)=>-9*Mathf.InverseLerp(33,40,z)+5*Mathf.InverseLerp(44,50,z);
    internal static float Rise(float z)=>3.6f*Mathf.InverseLerp(4,13,z)+4.5f*Mathf.InverseLerp(32,51,z);
    internal static Vector3 Stand(float x,float z)=>V(x+Bend(z),Rise(z),z);
    static readonly Vector3[] Eggs={Stand(26,0),Stand(27,23),Stand(3,53)};
    static readonly Vector3 Nest=V(1.5f,0,1.6f);
    readonly Transform[] grasses=new Transform[Passes.Length*4], chicks=new Transform[3], rams=new Transform[2],
        ramTracks=new Transform[2], pikas=new Transform[2];
    readonly Transform glider, basket;
    readonly Transform[] condorWings=new Transform[2], ramLegs=new Transform[8], pikaHeads=new Transform[2];
    readonly Transform[] windPines=new Transform[Passes.Length];
    bool visitedShelf, firstReturn;
    static readonly Vector3[] RamOrigins={Stand(13,15), Stand(1.4f,29)};
    static readonly float[] RamDistances={6,4};
    const float Cycle=7.8f, WindWarning=2f, GustStart=3.6f, GustEnd=4.9f;
    readonly TrailSignal[] windSigns=new TrailSignal[Passes.Length], ramSigns=new TrailSignal[2];
    float elapsed, slideTime;
    Vector3 slideStart, slideEnd;

    public CliffTrail(Material material, Transform root) : base(material,root)
    {
        var land=new DioramaMesh();
        WindwardLandscape.Build(land,Terraces);
        land.Finish("Windward alpine strata",Resources.Load<Material>("BiomeGround"),root);
        land=new DioramaMesh();
        WindwardLandscape.Landmarks(land,root);
        for(int i=0;i<Passes.Length;i++)
        {
            float left=Passes[i].x,z=Passes[i].y;
            windSigns[i]=TrailSignal.Create("Wind crossing sign",material,root,Stand(left+4.2f,z-1.55f));
            windSigns[i].Show(true);
            var pine=new DioramaMesh();
            pine.Beam(Vector3.zero,V(0,1.6f,0),.09f,Dark);
            for(int tier=0;tier<3;tier++)
                StorybookRidge.FirTier(pine,V(0,.8f+tier*.42f,0),V(.62f-.13f*tier,.54f,.48f-.10f*tier),Ink("516D57"),-8,12);
            windPines[i]=pine.Finish("Wind-shaped pine",material,root);
            windPines[i].localPosition=Stand(left+8.2f,z+1.4f);
            for(int end=0;end<2;end++)
            {
                float x=left+8*end;
                // Timber steps trace both entrances to the sheltered shelf.
                for(int step=0;step<6;step++)
                {
                    Vector3 tread=Stand(x,z-1.65f-step*.38f);
                    tread.y=GroundHeight(tread)+.04f;
                    land.SoftBox(tread,V(1.05f,.08f,.19f),step%2==0?Ochre:Color.Lerp(Ochre,Straw,.24f),.038f);
                    for(int side=-1;side<=1;side+=2)
                        land.Oval(tread+V(side*.41f,.043f,0),V(.046f,.023f,.046f),Dark,0,8);
                }
            }
            for(int j=0;j<4;j++)
            {
                var tuft=new DioramaMesh();
                for(int blade=0;blade<4;blade++)
                {
                    var foot=V((blade-1.5f)*.13f,0,0);
                    var tip=V((blade-1.5f)*.23f,.57f+.09f*(blade%3),-.13f);
                    StorybookPlants.Blade(tuft,foot,tip,.085f,Ochre,Straw);
                    tuft.Oval(tip,V(.054f,.119f,.055f),Straw,(1.5f-blade)*14,9);
                }
                tuft.Beam(V(0,0,0),V(0,1.4f,0),.055f,Dark);
                tuft.Oval(V(0,1.43f,0),Vector3.one*.081f,Straw);
                // Keep the fabric on the moving wind indicator so it still
                // shows the gust direction even with the sound turned off.
                tuft.Sculpt(10,9,(row,a)=>{
                    float t=row/8f;
                    float edge=row==0 || row==8?0:1-.68f*t;
                    var p=V(.054f*Mathf.Sin(t*5)+.041f*edge*Mathf.Cos(a),
                        1.25f+.166f*edge*Mathf.Sin(a)+.028f*Mathf.Sin(t*7),-.54f*t);
                    return (p,row==2?Straw:Rust);
                });
                var grass=tuft.Finish("Wind grass and pennant",material,root);
                grass.localPosition=Stand(left+1+j*2,z+1.3f);
                grasses[i*4+j]=grass;
            }
        }
        for(int i=0;i<3;i++)
        {
            land.Oval(Eggs[i]+V(0,.03f,0),V(1.18f,.095f,.96f),Ochre,0,24);
            for(int j=0;j<7;j++)
            {
                float a=j*2*Mathf.PI/7;
                // Each strand dips under the adjacent straw before curling up.
                for(int band=0;band<2;band++)
                {
                    float offset=band*.45f;
                    land.Sculpt(8,10,(row,b)=>{
                        float t=row/9f,angle=a+offset+(t-.5f)*1.29f;
                        float width=row==0 || row==9?0:.123f*Mathf.Sin(t*Mathf.PI);
                        float r=1-.12f*band+width*Mathf.Cos(b);
                        var p=V(.99f*r*Mathf.Cos(angle),.116f+.065f*band-width*Mathf.Sin(b)
                            +.045f*Mathf.Sin(t*6),.83f*r*Mathf.Sin(angle));
                        return (Eggs[i]+p,Color.Lerp(Ochre,Straw,.28f+.48f*band-.18f*Mathf.Sin(b)));
                    });
                }
            }
        }
        // A brass telescope marks home from the lower saddle.
        Vector3 scope=V(-1.6f,0,1.8f);
        // A small domed observatory with round windows and brass lens rings.
        land.Rings(scope,Vector3.one,new[]{-.13f,.10f,.22f,1f,1.17f},
            new[]{.78f,.84f,.76f,.69f,.63f},24,Cream);
        land.Oval(scope+Vector3.up*1.16f,V(.91f,.55f,.91f),Ink("2D989D"),0,24);
        land.Oval(scope+Vector3.up*1.01f,V(.93f,.12f,.93f),Ink("24717E"),0,24);
        land.DomeTiles(scope+Vector3.up*1.1f,.92f,.64f,Ink("30A9AA"),Cream);
        land.Disc(scope+Vector3.up*.16f,V(.87f,.073f,.87f),Ochre,28);
        for(int j=0;j<6;j++)
        {
            var radial=V(Mathf.Cos(j*Mathf.PI/3),0,Mathf.Sin(j*Mathf.PI/3));
            var sill=scope+radial*.7f+Vector3.up*.62f;
            land.Beam(sill-radial*.1f,sill+radial*.085f,.23f,Rust,16);
            land.Beam(sill,sill+radial*.1f,.16f,Ink("345469"),16);
            land.Oval(sill+radial*.1f+V(0,.071f,0),Vector3.one*.053f,Cream,0,10);
        }
        ObservatoryOptics(land,scope);
        land.Oval(Nest+V(0,.08f,0),V(1.2f,.15f,.94f),Straw,0,22);
        // Shelter stones sit outside the walkable lane, framing safe waiting points.
        foreach(var rock in new[]{V(4.5f,0,2.7f),V(13,0,-2.7f),Stand(4,21.1f),Stand(1.1f,26)})
            StorybookStone.Build(land,rock+Vector3.up*.61f,V(.73f,1.04f,.57f),Shale,-12);
        // The ram pivots right on the trail boundary. Embed a shelf in
        // the cliff face under the outside hooves, below the walking plane.
        for(int i=0;i<RamOrigins.Length;i++)
        for(int end=0;end<2;end++)
        {
            var pivot=RamOrigins[i]+Vector3.right*(end*RamDistances[i]);
            var ledge=pivot+Vector3.right*((end*2-1)*(i==0?.19f:.28f));
            land.Rings(ledge,Vector3.one,new[]{-1.8f,-1.04f,-.46f,-.17f,-.052f,-.016f},
                new[]{.28f,.65f,.87f,.9f,.82f,.69f},18,Shale);
        }
        land.Finish("Windward switchbacks and observatory",material,root);

        for(int i=0;i<rams.Length;i++)
        {
            ramSigns[i]=TrailSignal.Create("Ram crossing sign",material,root,RamOrigins[i]+V(RamDistances[i]+.3f,0,0));
            ramSigns[i].gameObject.SetActive(false);
            rams[i]=BuildRam(material,root,i);
            var warning=new DioramaMesh();
            for(int j=0;j<7;j++)
                warning.Block(V(RamDistances[i]*j/6f,.055f,0),V(.37f,.055f,.62f),Rust);
            ramTracks[i]=warning.Finish("Ram hoof marks",material,root);
            ramTracks[i].localPosition=RamOrigins[i];
            rams[i].gameObject.SetActive(false);
            ramTracks[i].gameObject.SetActive(false);

            var pika=new DioramaMesh();
            pika.Oval(V(0,.25f,0),V(.32f,.26f,.22f),Ochre);
            pika.Oval(V(.113f,.25f,0),V(.23f,.21f,.20f),Cream);
            var face=new DioramaMesh();
            face.Oval(Vector3.zero,V(.228f,.215f,.208f),Ochre);
            face.Oval(V(.18f,-.04f,0),V(.098f,.085f,.128f),Cream);
            face.Oval(V(.26f,.003f,0),V(.04f,.036f,.05f),Dark);
            for(int side=-1;side<=1;side+=2)
            {
                pika.Oval(V(.20f,.10f,side*.125f),V(.143f,.079f,.079f),Ochre,-12);
                face.Oval(V(-.07f,.183f,side*.128f),V(.108f,.128f,.074f),Cream);
                face.Oval(V(-.019f,.199f,side*.157f),V(.068f,.08f,.054f),Ink("F6997C"));
                AnimalArt.Eye(face,V(.144f,.04f,side*.15f),V(.63f,0,side),.053f);
                face.Oval(V(.121f,-.049f,side*.17f),V(.058f,.026f,.023f),Ink("F48776"));
            }
            pikas[i]=pika.Finish("Lookout pika",material,root);
            pikaHeads[i]=face.Finish("Listening ears",material,pikas[i]);
            pikaHeads[i].localPosition=V(.213f,.454f,0);
        }
        var flight=new DioramaMesh();
        flight.Oval(V(0,0,0),V(.30f,.28f,.72f),Dark);
        flight.Oval(V(0,.16f,.46f),V(.27f,.20f,.25f),Cream);
        flight.Oval(V(0,.21f,.67f),V(.22f,.208f,.257f),Ink("D97A61"));
        flight.Beam(V(0,.22f,.84f),V(0,.17f,1f),.07f,Ochre,7);
        flight.Beam(V(0,.17f,1f),V(0,.09f,1.03f),.035f,Ochre,6);
        flight.Oval(V(0,-.05f,-.70f),V(.29f,.065f,.38f),Dark);
        for(int side=-1;side<=1;side+=2)
        {
            AnimalArt.Eye(flight,V(side*.166f,.249f,.814f),V(side,0,.87f),.054f);
            flight.Oval(V(side*.21f,.12f,.46f),V(.114f,.133f,.178f),Cream,side*18);
            var wing=new DioramaMesh();
            wing.Oval(V(side*.75f,.08f,0),V(.82f,.095f,.38f),Dark,side*8);
            wing.Oval(V(side*.86f,.135f,.095f),V(.64f,.09f,.21f),Cream,side*8);
            for(int feather=0;feather<5;feather++)
            {
                Vector3 joint=V(side*1.20f,.15f,.16f-feather*.08f);
                Vector3 tip=V(side*(2.14f-feather*.12f),.20f+feather*.012f,.18f-feather*.20f);
                var quill=Quaternion.FromToRotation(Vector3.up,(tip-joint).normalized);
                wing.Rings((tip+joint)*.5f,V(.10f,(tip-joint).magnitude*.5f,.11f),
                    new[]{-1f,-.63f,0f,.76f,1f},new[]{0f,.86f,1f,.74f,0f},10,feather%2==0?Dark:Ink("444454"),quill);
            }
            condorWings[(side+1)/2]=wing.Finish("Condor primaries",material,root);
        }
        glider=flight.Finish("Soaring condor",material,root);
        foreach(var wing in condorWings) wing.SetParent(glider,false);
        var woven=new DioramaMesh();
        woven.Disc(V(0,.22f,0),V(.42f,.19f,.3f),Ochre,9);
        woven.Disc(V(0,.39f,0),V(.46f,.04f,.34f),Straw,9);
        woven.Disc(V(0,.437f,0),V(.35f,.013f,.25f),Dark,9);
        basket=woven.Finish("Empty wind basket",material,root);
        for(int i=0;i<chicks.Length;i++)
        {
            var chick=new DioramaMesh();
            chick.Oval(V(0,.25f,0),V(.28f,.3f,.23f),Cream);
            chick.Oval(V(0,.54f,.11f),V(.246f,.227f,.221f),Ink("8E96AD"));
            chick.Oval(V(0,.5f,.29f),V(.09f,.07f,.13f),Ochre);
            for(int s=-1;s<=1;s+=2)
            {
                AnimalArt.Eye(chick,V(s*.132f,.581f,.291f),V(s*.55f,0,1),.051f);
                chick.Oval(V(s*.199f,.49f,.234f),V(.044f,.023f,.03f),Ink("FC9E80"));
                chick.Oval(V(s*.24f,.258f,-.029f),V(.091f,.17f,.143f),Shale,s*21);
                chick.Oval(V(s*.041f,.751f,.087f),V(.043f,.092f,.048f),Cream,-s*28);
            }
            chicks[i]=chick.Finish("Rescued condor chick",material,root);
            chicks[i].localPosition=Nest+V((i-1)*.62f,.15f,(i%2)*.34f);
        }
        ShowProgress(0);
    }

    static void ObservatoryOptics(DioramaMesh m,Vector3 scope)
    {
        // The approach looks east. Angle the barrel across that view so the
        // wide objective and narrow eyepiece have separate silhouettes.
        var teal=Ink("215664");
        var brass=Ink("E8A74D");
        var pivot=scope+V(0,2.28f,0);
        var axis=V(.94f,1.07f,-1.52f);
        var across=Vector3.Cross(Vector3.up,axis).normalized;
        Vector3 Tube(float t)=>pivot+axis*t;
        m.Disc(scope+V(0,1.68f,0),V(.42f,.09f,.42f),teal,16);
        m.Disc(scope+V(0,1.79f,0),V(.36f,.055f,.36f),brass,16);
        m.Beam(Tube(-.52f),Tube(-.32f),.143f,teal,12);
        m.Beam(Tube(-.54f),Tube(-.49f),.18f,Straw,12);
        m.Beam(Tube(-.34f),Tube(.32f),.226f,brass,16);
        m.Beam(Tube(.14f),Tube(.55f),.32f,teal,18);
        m.Beam(Tube(.12f),Tube(.18f),.351f,Straw,18);
        m.Beam(Tube(.49f),Tube(.60f),.396f,brass,20);
        m.Beam(Tube(.595f),Tube(.619f),.357f,Dark,20);
        m.Beam(Tube(.614f),Tube(.63f),.308f,Ink("56B9D6"),20);
        var up=Vector3.Cross(axis.normalized,across);
        m.Oval(Tube(.632f)+up*.138f,Vector3.one*.09f,Cream,0,9);
        for(int side=-1;side<=1;side+=2)
        {
            var dir=across*side;
            m.Beam(scope+dir*.24f+Vector3.up*1.77f,pivot+dir*.306f,.083f,teal,8);
            m.Beam(pivot+dir*.14f,pivot+dir*.39f,.18f,Dark,12);
            m.Beam(pivot+dir*.38f,pivot+dir*.425f,.135f,Straw,12);
        }
        // Carved uprights separate the portholes and brace a projecting cornice.
        for(int i=0;i<6;i++)
        {
            float a=(i+.5f)*Mathf.PI/3;
            var outwards=V(Mathf.Cos(a),0,Mathf.Sin(a));
            var foot=scope+outwards*.775f+Vector3.up*.19f;
            var cap=scope+outwards*.747f+Vector3.up*.87f;
            m.Beam(foot,cap,.068f,teal,8);
            m.Beam(cap-Vector3.up*.16f,cap+outwards*.155f+Vector3.up*.09f,.06f,Ochre,6);
        }
        m.Disc(scope+Vector3.up*.94f,V(.945f,.048f,.945f),brass,24);
    }

    Transform BuildRam(Material material,Transform root,int index)
    {
        var m=new DioramaMesh();
        var wool=Ink("D2A673"); var muzzle=Ink("FFE4BF"); var horn=Ink("744438");
        m.Oval(V(-.07f,.71f,0),V(.77f,.42f,.36f),wool);
        m.Oval(V(.38f,.76f,0),V(.41f,.47f,.37f),Ink("887562"));
        m.Oval(V(-.53f,.76f,0),V(.33f,.34f,.32f),Cream);
        m.Oval(V(.64f,.98f,0),V(.365f,.368f,.28f),wool,-12);
        for(int curl=-2;curl<=2;curl++)
        {
            m.Oval(V(.785f,1.29f-.014f*curl*curl,curl*.088f),V(.122f,.105f,.104f),Cream);
            m.Oval(V(curl*.207f,.999f-.018f*curl*curl,0),V(.25f,.186f,.33f),Cream);
        }
        m.Oval(V(.89f,.89f,0),V(.28f,.185f,.17f),muzzle,-12);
        m.Oval(V(1.10f,.89f,0),V(.083f,.075f,.138f),Dark);
        m.Oval(V(-.79f,.74f,0),V(.13f,.16f,.12f),Cream,15);
        for(int side=-1;side<=1;side+=2)
        {
            AnimalArt.Eye(m,V(.877f,1.069f,side*.207f),V(.65f,0,side),.069f);
            m.Oval(V(.887f,.961f,side*.199f),V(.062f,.033f,.03f),Ink("FA9476"));
            m.Oval(V(.48f,1.105f,side*.27f),V(.13f,.078f,.14f),muzzle);
            // A dark shoulder cape with a scalloped fleece edge frames the horns.
            for(int tuft=0;tuft<4;tuft++)
            {
                var shoulder=V(.14f+tuft*.113f,.87f-.044f*tuft,side*.326f);
                m.Oval(shoulder,V(.118f,.179f,.09f),Ink("72504B"),0,8);
                m.Oval(shoulder+V(-.056f,.116f,side*.013f),V(.136f,.146f,.104f),Cream,0,8);
            }
            m.Oval(V(.966f,1.021f,side*.116f),V(.068f,.057f,.052f),muzzle,0,8);
            // Continuous tapered spiral with warm bands around the curl.
            m.Sculpt(12,32,(row,a)=>{
                float t=row/31f,b=(.33f+t*1.62f)*Mathf.PI;
                float radius=.27f-.10f*t;
                var radial=V(Mathf.Cos(b),Mathf.Sin(b),0);
                var center=V(.55f,1.12f,side*(.21f+.16f*t))+radius*radial;
                float girth=row==0 || row==31?0:(.158f-.127f*t)*(1+.047f*Mathf.Sin(12*Mathf.PI*t));
                var pt=center+girth*(radial*Mathf.Cos(a)+Vector3.forward*Mathf.Sin(a));
                return (pt,Color.Lerp(horn,Straw,.49f+.34f*Mathf.Cos(12*Mathf.PI*t)));
            });
            for(int leg=-1;leg<=1;leg+=2)
            {
                var limb=new DioramaMesh();
                limb.Oval(V(-.025f,-.10f,0),V(.137f,.205f,.122f),wool,-12);
                limb.Beam(V(-.05f,-.24f,0),V(0,-.47f,0),.075f,muzzle,12);
                limb.Oval(V(.04f,-.485f,0),V(.122f,.07f,.092f),Dark);
                int k=(side+1)+(leg+1)/2;
                var joint=limb.Finish("Ram hoof",material,root);
                joint.localPosition=V(leg*.48f,.55f,side*.24f);
                ramLegs[index*4+k]=joint;
            }
        }
        var ram=m.Finish("Windward ram",material,root);
        for(int k=0;k<4;k++) ramLegs[index*4+k].SetParent(ram,false);
        return ram;
    }

    public override bool IsChaseSheltered(Vector3 position,int stage)
    {
        // Wind can put the courier on the lower shelf. Give them room to climb back.
        if(position.y<Rise(position.z)-.05f || position.x>=3 && position.x<=14 &&
            (Mathf.Abs(position.z)<=2.4f || Mathf.Abs(position.z-UpperPass)<=2.4f)) return true;
        for(int i=0;i<stage && i<RamOrigins.Length;i++)
        {
            var offset=position-RamOrigins[i];
            if(offset.x>=-1.5f && offset.x<=RamDistances[i]+1.5f && Mathf.Abs(offset.z)<=2) return true;
        }
        return false;
    }

    // Ordered branches from the observatory. Match the nearest trail segment, then
    // point toward the next junction in either direction, including around ridge bends.
    static readonly Vector3[] Junctions={Stand(0,0),Stand(16,0),Eggs[0],
        Stand(16,6),Stand(8,6),Stand(8,12),Stand(16,12),Stand(16,UpperPass),
        Eggs[1],Stand(3,UpperPass),Stand(3,33),Stand(3,40),Stand(3,44),Stand(3,50),Eggs[2]};
    static readonly int[] Parents={-1,0,1,1,3,4,5,6,7,7,9,10,11,12,13};
    static int NearestSegment(Vector3 p)
    {
        float nearest=float.PositiveInfinity;
        int segment=1;
        for(int i=1;i<Junctions.Length;i++)
        {
            Vector3 start=Junctions[Parents[i]], span=Junctions[i]-start, offset=p-start;
            span.y=offset.y=0;
            float u=Mathf.Clamp01(Vector3.Dot(offset,span)/span.sqrMagnitude);
            float d=(offset-u*span).sqrMagnitude;
            if(d<nearest) { nearest=d; segment=i; }
        }
        return segment;
    }

    public Vector3 Guide(Vector3 p,Vector3 target)
    {
        if(firstReturn && !visitedShelf && p.x>11 && target.x<p.x)
        {
            if(p.x>12.9f || p.z>1.2f) return Stand(12.5f,0);
            return Stand(12.5f,-4);
        }
        return Waypoint(p,target);
    }

    public static Vector3 Waypoint(Vector3 p,Vector3 target)
    {
        if(p.y<Rise(p.z)-.05f)
        {
            float saddle=p.z>8?UpperPass:0;
            float left=p.x>=18.8f?19.5f:4.5f;
            float ramp=target.x>left+4?left+8:left;
            return Stand(ramp,Mathf.Abs(p.x-ramp)>.48f?saddle-4:saddle);
        }
        if(p.x>=11.12f && p.x<=12.88f && p.z>7.25f && p.z<10.75f)
            return Stand(12,target.z>p.z?12:6);
        int from=NearestSegment(p), to=NearestSegment(target);
        if(from==to) return target;
        int next=to;
        while(Parents[next]>0 && Parents[next]!=from) next=Parents[next];
        int corner=Parents[next]==from?from:Parents[from];
        Vector3 delta=Junctions[corner]-p; delta.y=0;
        if(delta.sqrMagnitude>.16f) return Junctions[corner];
        // At a shared endpoint pick the next segment explicitly, so ties never stall the arrow.
        int branch=to;
        while(Parents[branch]>=0 && Parents[branch]!=corner) branch=Parents[branch];
        if(Parents[branch]==corner) return branch==to?target:Junctions[branch];
        return Parents[corner]>=0?Junctions[Parents[corner]]:target;
    }

    public override Vector3 Pickup(int stage)=>Eggs[Mathf.Clamp(stage,0,2)];
    public override Vector3 Goal(int stage)=>Nest;
    public override void ShowProgress(int count)
    {
        for(int i=0;i<chicks.Length;i++) chicks[i].gameObject.SetActive(i<count);
    }

    public override string Hint(int stage,bool carrying)
    {
        if(stage>=3) return "Three chicks are home! Return to the ferry.";
        if(carrying && stage==0) return "Follow the wooden steps down. Take the shelf to the telescope.";
        if(carrying) return "Bring the egg to the telescope nest. Wait for the flags to settle.";
        if(stage==0) return "Find the first egg over the windy bridge. Watch the flags!";
        if(stage==1) return "Turn at the pines. Wait for the ram to run past.";
        return "Cross the second bridge. Rest by the rocks before the last ram.";
    }

    static bool In(Rect rect,Vector3 p)=>rect.Contains(new Vector2(p.x,p.z));
    static bool Walkable(Vector3 p)
    {
        p.x-=Bend(p.z);
        foreach(Rect terrace in Terraces) if(In(terrace,p)) return true;
        foreach(Vector2 pass in Passes)
        {
            float left=pass.x,z=pass.y;
            if(In(new Rect(left-.5f,z-5,9,2),p) || In(new Rect(left-.75f,z-3.4f,1.5f,2.3f),p) ||
                In(new Rect(left+7.25f,z-3.4f,1.5f,2.3f),p)) return true;
        }
        return false;
    }

    static float GroundHeight(Vector3 p)
    {
        p.x-=Bend(p.z);
        foreach(Rect terrace in Terraces) if(In(terrace,p)) return Rise(p.z);
        float z=p.z>8?UpperPass:0;
        return Rise(p.z)-.65f*(1-Mathf.InverseLerp(z-3.4f,z-1.5f,p.z));
    }

    public override Vector3 Move(Vector3 from,Vector3 delta)
    {
        if(slideTime>0) return Vector3.Lerp(slideStart,slideEnd,1-slideTime/.48f);
        int steps=Mathf.Max(1,Mathf.CeilToInt(delta.magnitude/.32f));
        Vector3 step=delta/steps;
        for(int i=0;i<steps;i++)
        {
            var x=from+V(step.x,0,0);
            if(Walkable(x)) from=x;
            var z=from+V(0,0,step.z);
            if(Walkable(z)) from=z;
        }
        from.y=GroundHeight(from);
        return from;
    }

    public override bool Tick(float dt,Vector3 pos,int stage,bool carrying)
    {
        firstReturn=stage==0 && carrying;
        elapsed+=dt;
        float phase=elapsed%Cycle;
        if(pos.y<Rise(pos.z)-.5f) visitedShelf=true;
        bool windActive=stage>0 || visitedShelf;
        bool gust=windActive && phase>=GustStart && phase<GustEnd;
        foreach(var sign in windSigns) sign.Show(!windActive || phase<WindWarning || phase>=GustEnd);
        if(slideTime>0)
        {
            // Keep the last interpolation step alive for Move, even on a slow frame.
            if(slideTime<=.001f) slideTime=0;
            else slideTime=Mathf.Max(.001f,slideTime-dt);
        }
        foreach(Vector2 pass in Passes)
        {
            if(slideTime>0 || !gust || pos.x<=pass.x+1 || pos.x>=pass.x+7.5f || Mathf.Abs(pos.z-pass.y)>=1.5f) continue;
            slideTime=.48f;
            slideStart=pos;
            float shelfZ=pos.z>8?UpperPass-4:-4;
            slideEnd=V(pos.x,Rise(shelfZ)-.65f,shelfZ);
        }
        float bend=gust?64:windActive && phase>=WindWarning && phase<GustStart?Mathf.Lerp(6,48,(phase-WindWarning)/(GustStart-WindWarning)):6;
        foreach(var pine in windPines) pine.localRotation=Quaternion.Euler(-bend*.35f,0,0);
        for(int i=0;i<grasses.Length;i++) grasses[i].localRotation=Quaternion.Euler(-bend,0,0);
        float sweep=Mathf.Clamp01((phase-GustStart)/.9f);
        basket.localPosition=V(8.6f,.05f+.28f*Mathf.Sin(sweep*Mathf.PI),1-sweep*5);
        basket.gameObject.SetActive(windActive && phase<GustEnd+.7f);
        glider.localPosition=V(10+Mathf.Cos(elapsed*.2f)*7,4.8f,9+Mathf.Sin(elapsed*.2f)*5);
        glider.localRotation=Quaternion.Euler(0,-elapsed*.2f*Mathf.Rad2Deg,10+bend*.6f);
        // Coast on the updraft between short pairs of wingbeats.
        float flap=Mathf.Pow(Mathf.Max(0,Mathf.Cos(elapsed*1.6f)),2)*Mathf.Sin(elapsed*8);
        for(int i=0;i<2;i++)
            condorWings[i].localRotation=Quaternion.Euler(4*flap,0,(i*2-1)*(5+22*flap));
        for(int i=0;i<chicks.Length;i++)
        {
            float t=elapsed*2.6f+i*2.11f;
            float beg=Mathf.Pow(Mathf.Max(0,Mathf.Sin(t)),4);
            chicks[i].localRotation=Quaternion.Euler(-12*beg,18*Mathf.Sin(t*.56f),4*Mathf.Cos(t));
            chicks[i].localScale=V(1,1+.11f*beg,1);
        }
        for(int i=0;i<pikas.Length;i++)
        {
            float peek=Mathf.Clamp01((Mathf.Sin(elapsed*1.2f+i*2)+.4f)*2);
            float listen=elapsed*2.3f+i*2.2f;
            pikaHeads[i].localRotation=Quaternion.Euler(6*Mathf.Sin(listen),26*Mathf.Sin(.71f*listen),5*Mathf.Sin(3*listen));
            pikas[i].localPosition=(i==0?V(4.3f,.02f,2.3f):Stand(3.4f,26)+Vector3.up*.02f)+V(.4f*peek,-.43f*(1-peek),0);
        }
        bool hit=false;
        for(int i=0;i<rams.Length;i++)
        {
            bool active=stage>=i+1 && stage<3;
            if(rams[i].gameObject.activeSelf!=active) rams[i].gameObject.SetActive(active);
            float t=(elapsed+i*1.4f)%6;
            bool paw=t>=1.6f && t<3.1f, charge=t>=3.1f && t<3.95f;
            ramTracks[i].gameObject.SetActive(active && (paw || charge));
            if(ramSigns[i].gameObject.activeSelf!=active) ramSigns[i].gameObject.SetActive(active);
            ramSigns[i].Show(!paw && !charge);
            if(!active) continue;
            float run=charge?(t-3.1f)/.85f:t<3.1f?0:1-Mathf.InverseLerp(4.65f,5.95f,t);
            Vector3 origin=RamOrigins[i], target=origin+Vector3.right*(RamDistances[i]*run);
            // Turn during recovery, keeping the exact charge line and timing.
            float yaw=180*Mathf.SmoothStep(0,1,Mathf.InverseLerp(4.06f,4.65f,t))
                +180*Mathf.SmoothStep(0,1,Mathf.InverseLerp(5.76f,6f,t));
            float crouch=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.6f,1.88f,t))*
                (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.1f,3.31f,t)));
            float stride=Mathf.Sin(2*Mathf.PI*run*(charge?4:3));
            // Dip with each scrape, then spring into the existing charge.
            float scrape=paw?Mathf.Sin((t-1.6f)*Mathf.PI*4):0;
            float tilt=(-10-3*scrape)*crouch;
            rams[i].localScale=V(1+.045f*crouch,1,1+.04f*crouch);
            rams[i].localPosition=target;
            rams[i].localRotation=Quaternion.Euler(0,yaw,tilt);
            for(int k=0;k<4;k++)
            {
                int front=(k%2)*2-1, side=k<2?-1:1;
                float step=stride*front*side;
                if(paw && k==1) step=scrape;
                var joint=ramLegs[i*4+k];
                joint.localPosition=V(front*.48f,.55f-front*tilt*.0085f+.073f*Mathf.Max(0,step),side*.24f);
                joint.localRotation=Quaternion.Euler(0,0,-tilt+step*(charge?36:25));
            }
            if(charge && carrying && (target-pos).sqrMagnitude<1.05f) hit=true;
        }
        return hit;
    }
}
