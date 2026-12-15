using System.Collections.Generic;
using UnityEngine;
using static DioramaMesh;

// The same footprints draw the roads, bridges and barriers and govern movement.
internal sealed class TidalIslands
{
    static readonly float[] Centers={-15,20,55};
    static readonly float[] Channels={2.5f,37.5f};
    public static readonly Vector3 Dock=V(-25,0,-9);
    static readonly Color Sand=Ink("F6D186"), Grass=Ink("85C77C"), Stone=Ink("8397A4"),
        Wood=Ink("946347"), Teal=Ink("379F9C"), White=Ink("FFF2D8"), Red=Ink("E56A4F");
    readonly TrailSignal[] tideSigns=new TrailSignal[2];
    readonly List<Rect> barriers=new();
    readonly Transform[] gates=new Transform[2], shortcuts=new Transform[2], animals=new Transform[23];
    readonly Vector3[] habitats=new Vector3[23];
    readonly Transform[][] joints=new Transform[23][];
    static readonly Vector3 TurtlePool=V(20,0,13.5f), OtterPool=V(54,0,-6.8f);
    float clock, attackStart;
    static readonly int TideFill=Shader.PropertyToID("_TideFill");
    int attacker=-1;
    Vector3 attackOrigin, attackGoal;
    readonly Transform warning;
    bool attackSpent;
    public Transform ActiveAttacker => attacker>=0 && !attackSpent ? animals[attacker] : null;

    public void ResetEncounter()
    {
        attacker=-1;
        attackSpent=false;
        warning.gameObject.SetActive(false);
    }

    // Telegraph a fixed landing point so moving after the warning is a reliable dodge.
    public bool HitByWildlife(int treasure,Vector3 player)
    {
        if(treasure<2) { ResetEncounter(); return false; }
        if(attackSpent) return false;
        bool gull=treasure==3;
        if(attacker<0)
        {
            attacker=gull?0:2;
            attackStart=clock;
            attackGoal=player;
            attackOrigin=player+V(3,gull?4:0,1);
            warning.position=player+Vector3.up*.10f;
            warning.gameObject.SetActive(true);
        }
        float elapsed=clock-attackStart;
        float t=Mathf.Clamp01((elapsed-2f)/.7f);
        var actor=animals[attacker];
        actor.position=Vector3.Lerp(attackOrigin,attackGoal,t);
        Vector3 heading=attackGoal-attackOrigin;
        heading.y=0;
        actor.forward=gull?heading:Vector3.Cross(heading,Vector3.up);
        if(t<1) return false;
        warning.gameObject.SetActive(false);
        attackSpent=true;
        return Vector3.Distance(player,attackGoal)<.85f;
    }
    public bool LowTide => clock%24<14;
    public int SecondsToChange => Mathf.CeilToInt(LowTide?14-clock%24:24-clock%24);
    static Rect Footprint(float x,float z,float width,float depth)=>new Rect(x-width/2,z-depth/2,width,depth);
    static bool Within(Rect rect,Vector3 point)=>rect.Contains(new Vector2(point.x,point.z));

    public static void Ferry(Material mat,Transform parent,Vector3 landing)
    {
        var m=new DioramaMesh();
        for(int j=-3;j<=3;j++)
            m.SoftBox(V(j*.48f,.04f,0),V(.476f,.18f,2.5f),j%2==0?Wood:Ink("AA7053"),.08f);
        // Broad stern, tapered bow and a rolled gunwale with a cream waterline.
        m.Sculpt(32,8,(row,a)=>
        {
            float radius=row switch {1=>.75f,2=>.89f,3=>.98f,4=>1,5=>.98f,6=>.88f,_=>0};
            float y=row switch {0=>-.15f,1=>-.08f,2=>.12f,3=>.38f,4=>.51f,5=>.58f,_=>.64f};
            float fore=Mathf.Sin(a);
            var p=V(Mathf.Cos(a)*(1.79f+.23f*fore)*radius,y,-1.96f+fore*1.97f*radius);
            return (p,row<3?Teal:row==3?Ink("176E7A"):White);
        });
        for(int i=-1;i<=1;i+=2)
        {
            m.Disc(V(i*1.3f,1.16f,-2.4f),V(.092f,.64f,.092f),Wood,12);
            for(int j=-2;j<=2;j++)
            {
                float z=j*.49f;
                var foot=V(i*(1.65f+.11f*z-.24f*z*z),.47f,-1.96f+z);
                m.Beam(foot,foot+Vector3.up*.43f,.061f,Wood);
                if(j<2)
                {
                    float next=z+.49f;
                    m.Beam(foot+Vector3.up*.43f,V(i*(1.65f+.11f*next-.24f*next*next),.9f,-1.96f+next),.087f,Red);
                }
            }
            // Round fenders break up the silhouette and mark the docked side.
            for(int j=0;j<3;j++)
                m.Oval(V(i*1.76f,.29f,-1.05f-.81f*j),V(.16f,.24f,.24f),White,0,10);
        }
        for(int k=-3;k<=3;k++)
        {
            var cloth=k%2==0?Red:White;
            m.SoftBox(V(k*.446f,2.044f-.023f*k*k,-2.4f),V(.482f,.21f,1.72f),cloth,.099f,
                Quaternion.Euler(0,0,-5.85f*k));
            for(int side=-1;side<=1;side+=2)
                m.Oval(V(k*.446f,1.91f-.023f*k*k,-2.4f+side*.79f),V(.24f,.18f,.094f),cloth,-5.85f*k,10);
        }
        m.Disc(V(0,2.48f,-2.5f),V(.055f,.5f,.055f),Wood,10);
        SuneggArt.Canvas(m,V(0,2.57f,-2.5f),Vector3.up*.32f,Vector3.right*.63f,Teal,White);
        m.Oval(V(0,3,-2.5f),Vector3.one*.107f,Sand);
        m.Finish("Harbor ferry",mat,parent).position=landing;
    }

    public TidalIslands(Material mat,Transform root)
    {
        var m=new DioramaMesh();
        Shader.SetGlobalFloat(TideFill,0);
        CoastalWater.Build(root,false);
        TidalCoast.Build(Resources.Load<Material>("BiomeGround"),root);
        for(int i=0;i<Centers.Length;i++)
        {
            float x=Centers[i];
            for(int k=0;k<9;k++)
            {
                float tx=x-12+k*3, tz=k%2==0?20:-20;
                var foot=V(tx,TidalCoast.Height(tx,tz),tz);
                if(foot.y<TidalCoast.WaterY+.04f) continue;
                TidalCoast.Palm(m,foot,73+i*173+k*19);
                barriers.Add(Footprint(tx,tz,1,1));
            }
            for(int k=0;k<8;k++)
            {
                float bx=x+(k%4-1.5f)*4.1f, bz=(k<4?-1:1)*(4.5f+k%2);
                if(i==0 && (Mathf.Abs(bx+15)<6 || bx>-10)) continue; // Keep both reef approaches open.
                bool crate=k%3==0;
                if(!crate) {
                    StorybookStone.Build(m,V(bx,.33f,bz),V(1,.81f,.76f),Stone,k%3*9-8);
                    StorybookStone.Build(m,V(bx-.62f,.19f,bz-.29f),V(.49f,.37f,.52f),Ink("93ACA8"),-8);
                    StorybookPlants.Rosette(m,V(bx-.57f,.42f,bz-.34f),k,.54f,Ink("318575"),Ink("A4D774"),7);
                    for(int j=0;j<3;j++)
                        m.Oval(V(bx-.28f+j*.17f,.92f+.07f*j,bz-.32f),V(.12f,.067f,.14f),Ink("BDD2BD"),9,9);
                    StorybookStone.Build(m,V(bx+.45f,.20f,bz+.37f),V(.53f,.41f,.43f),Ink("A3AD9E"),13);
                } else {
                    m.SoftBox(V(bx,.48f,bz),V(1.7f,.96f,1.4f),Wood,.17f);
                    m.SoftBox(V(bx,.99f,bz),V(1.73f,.34f,1.43f),Sand,.15f);
                    for(int side=-1;side<=1;side+=2)
                    {
                        var handle=V(bx+side*.87f,.58f,bz);
                        m.SoftBox(handle,V(.13f,.32f,.68f),Teal,.06f);
                        m.SoftBox(handle+Vector3.right*(side*.05f),V(.12f,.14f,.49f),Ink("654537"),.055f);
                        m.SoftBox(V(bx+side*.52f,.57f,bz),V(.138f,1.21f,1.464f),Teal,.065f);
                        m.SoftBox(V(bx,.76f,bz+side*.716f),V(.36f,.41f,.073f),White,.035f);
                        m.Oval(V(bx,.77f,bz+side*.763f),V(.08f,.103f,.038f),Wood,0,9);
                    }
                }
                barriers.Add(Footprint(bx,bz,2.3f,2));
            }
            var growth=new System.Random(310+i);
            for(int patch=0;patch<70;patch++)
            {
                float gx=x+(float)growth.NextDouble()*27-13.5f, gz=(float)growth.NextDouble()*40-20;
                if(Mathf.Abs(gz)<2 || Mathf.Abs(Mathf.Abs(gz)-10)<2 || Mathf.Abs(Mathf.Abs(gx-x)-8)<1.6f) continue;
                if(i==0 && Mathf.Abs(gx-x)<4.2f && Mathf.Abs(gz)<8f) continue;
                float h=TidalCoast.Height(gx,gz);
                if(h>TidalCoast.WaterY+.3f)
                    TidalCoast.DuneGrass(m,V(gx,h,gz),patch*1.9f,.72f+.21f*(patch%4));
            }
            var tower=V(x+10,TidalCoast.Height(x+10,18),18);
            TidalCoast.Beacon(m,tower,i);
            barriers.Add(Footprint(tower.x,tower.z,2.4f,2.4f));
        }
        for(int j=0;j<2;j++)
        {
            float x=Channels[j];
            tideSigns[j]=TrailSignal.Create("Tidal crossing sign",mat,root,V(x,.1f,12));
            TrailSignal.Create("Permanent bridge sign",mat,root,V(x,.1f,-12)).Show(true);
            // Both branches start at one fork on the approach bank.
            foreach(float side in new[]{-1f,1f})
                for(int step=0;step<8;step++)
                {
                    float t=step/7f, px=x-8+4*t, pz=side*10*t;
                    float ground=TidalCoast.Height(px,pz);
                    m.Oval(V(px,ground+.035f,pz),V(.43f,.07f,.70f),side<0?Wood:Sand);
                }
            foreach(float z in new[]{-10f,10f})
            {
                var planks=new DioramaMesh();
                for(int k=-4;k<=4;k++)
                    if(z<0) planks.SoftBox(V(k*.83f,0,0),V(.8f,.20f,3.6f),k%2==0?Wood:Sand,.09f);
                    else planks.Oval(V(k*.83f,-.08f,0),V(.93f,.19f,1.88f),Sand);
                var bridge=planks.Finish("Crossing",mat,root);
                bridge.position=V(x,.07f,z);
                if(z>0) shortcuts[j]=bridge;
                if(z<0) for(int side=-1;side<=1;side+=2)
                {
                    var rail=V(x,.55f,z+side*1.95f);
                    m.Beam(rail-Vector3.right*3.65f,rail+Vector3.right*3.65f,.096f,White,12);
                    for(int post=-1;post<=1;post++)
                    {
                        var at=rail+Vector3.right*(post*3.45f);
                        m.Disc(at-Vector3.up*.62f,V(.127f,.78f,.127f),Wood,10);
                        m.Oval(at+Vector3.up*.162f,Vector3.one*.165f,Teal,0,10);
                    }
                }
            }
            var marker=new DioramaMesh();
            marker.SoftBox(V(0,.8f,0),V(7.1f,.22f,.18f),Red,.082f);
            gates[j]=marker.Finish("High tide marker",mat,root);
            gates[j].position=V(x,0,10);
        }
        foreach(var center in new[]{TurtlePool,OtterPool})
        {
            TidalCoast.Pool(m,center,4.45f,2.35f);
        }
        var pool=Treasures.Sites[1];
        TidalCoast.Pool(m,pool,2.15f,1.40f);
        var wreck=Treasures.Sites[3]+V(1.8f,0,1.8f);
        m.SoftBox(wreck+V(0,.5f,0),V(3.2f,.45f,1.1f),Wood,.194f,Quaternion.Euler(0,18,12));
        m.SoftBox(wreck+V(.2f,1.55f,0),V(.18f,3,.18f),Wood,.084f,Quaternion.Euler(0,0,-15));
        SuneggArt.Canvas(m,wreck+V(.33f,2.04f,0),V(.23f,.85f,0),V(1.06f,-.26f,0),White,Red);
        barriers.Add(Footprint(wreck.x,wreck.z,3.2f,1.1f));
        for(int i=0;i<4;i++)
        {
            var rock=Treasures.Sites[2]+V(-2+i*1.1f,0,-2.3f);
            StorybookStone.Build(m,rock,V(.77f,.65f+i*.12f,.85f),Stone);
            barriers.Add(Footprint(rock.x,rock.z,1.5f,1.6f));
        }
        CoastalBend.Reef.Plant(m,2);
        BuildLandmarks(m);
        m.Finish("Tidal archipelago",mat,root);
        for(int k=0;k<15;k++)
        {
            bool bird=k%3==0;
            var creature=new DioramaMesh();
            if(bird)
            {
                creature.Oval(Vector3.zero,V(.23f,.20f,.44f),White);
                creature.Oval(V(0,.16f,.34f),V(.196f,.19f,.19f),White);
                creature.Oval(V(0,.13f,.54f),V(.064f,.06f,.14f),Ink("DDA745"));
                // A fanned tail and charcoal mantle give gliding gulls a readable top silhouette.
                creature.Oval(V(0,.116f,-.12f),V(.203f,.102f,.295f),Ink("8395A5"),0,10);
                for(int plume=-2;plume<=2;plume++)
                    creature.Oval(V(.068f*plume,.05f,-.46f+.023f*plume*plume),
                        V(.058f,.035f,.228f),plume%2==0?White:Ink("D6DDE2"),0,8);
                for(int side=-1;side<=1;side+=2)
                {
                    AnimalArt.Eye(creature,V(side*.149f,.20f,.441f),V(side,.15f,.65f),.044f);
                    creature.Oval(V(side*.158f,.147f,.433f),V(.031f,.021f,.035f),Ink("FFAC83"),0,8);
                    creature.Beam(V(side*.075f,-.12f,-.09f),V(side*.095f,-.19f,-.29f),.026f,Ink("C78F60"),5);
                }
            }
            else
            {
                // Scalloped carapace with an amber lip and dark underside.
                var underside=Ink("AB3543");
                creature.Sculpt(24,8,(row,angle)=>{
                    float r=row switch {1=>.58f,2=>.89f,3=>1,4=>.97f,5=>.78f,6=>.48f,_=>0};
                    r*=1+.07f*Mathf.Cos(8*angle);
                    var point=V(.39f*r*Mathf.Cos(angle),.13f+row*.043f,.28f*r*Mathf.Sin(angle));
                    return (point,row==3?Sand:Color.Lerp(underside,Red,Mathf.Min(1,row*.22f)));
                });
                for(int ridge=-2;ridge<=2;ridge++)
                    creature.Oval(V(ridge*.104f,.423f-.016f*ridge*ridge,.03f),V(.037f,.021f,.082f),Sand,ridge*10,8);
                for(int side=-1;side<=1;side+=2)
                {
                    creature.Beam(V(side*.13f,.31f,.19f),V(side*.17f,.44f,.25f),.038f,Red);
                    creature.Oval(V(side*.17f,.44f,.25f),Vector3.one*.081f,Sand);
                    AnimalArt.Eye(creature,V(side*.17f,.454f,.29f),V(side*.3f,.25f,1),.055f);
                    creature.Beam(V(side*.24f,.23f,.12f),V(side*.40f,.29f,.32f),.07f,Red);
                    creature.Oval(V(side*.40f,.30f,.34f),V(.105f,.08f,.12f),Red);
                    creature.Oval(V(side*.45f,.33f,.45f),V(.035f,.043f,.09f),Sand);
                    creature.Oval(V(side*.36f,.30f,.46f),V(.032f,.035f,.08f),Sand);
                }
            }
            animals[k]=creature.Finish(bird?"Coastal gull":"Shore crab",mat,root);
            joints[k]=bird?GullWings(animals[k],mat):BuildJoints(0,animals[k],mat);
            habitats[k]=V(Centers[k%3]+(k/3-2)*4.2f,bird?3.6f:0,k%2==0?16:-16);
        }
        // Wildlife lives along the playable routes as well as on the outer beaches.
        Vector3[] feedingSpots={V(-8,0,2),V(-5,0,-2),V(17,0,9),V(24,0,12),
            V(51,0,-8),V(57,0,-6),V(60,0,12),V(64,0,15)};
        for(int i=0;i<feedingSpots.Length;i++)
        {
            animals[15+i]=Treasures.Model(i/2,true,mat,root,true);
            joints[15+i]=BuildJoints(i/2,animals[15+i],mat);
            animals[15+i].localScale=Vector3.one*(i%2==0?2.1f:1.6f);
            habitats[15+i]=feedingSpots[i];
        }
        var signal=new DioramaMesh();
        signal.Disc(Vector3.zero,V(.85f,.015f,.85f),Ink("BE624C"));
        warning=signal.Finish("Wildlife warning",mat,root);
        ResetEncounter();
        Tick(0);
    }

    void BuildLandmarks(DioramaMesh m)
    {
        // The delivery dock frames the shared pet deck without blocking its entrance.
        var dock=V(-15,0,0);
        m.Disc(dock+V(0,.14f,0),V(1.7f,.05f,1.7f),Teal);
        for(int side=-1;side<=1;side+=2)
        {
            m.Disc(dock+V(side*1.4f,1.45f,-2),V(.145f,1.45f,.145f),Wood,12);
            m.Oval(dock+V(side*1.4f,3.36f,-2),V(.23f,.21f,.23f),Sand);
            m.SoftBox(dock+V(side*1.4f,2.85f,-2),V(.45f,.5f,.45f),Ink("FFDC74"),.21f);
        }
        // A wave-shaped lintel with a fan shell on both faces of the portico.
        for(int j=-8;j<=8;j++)
        {
            float t=j/8f;
            var p=dock+V(1.62f*t,3.43f-.28f*t*t,-2);
            m.SoftBox(p,V(.29f,.29f,.53f),Teal,.13f,Quaternion.Euler(0,0,-18*t));
            m.Oval(p+V(0,.132f,0),V(.146f,.067f,.28f),Ink("62D8B8"),-18*t,10);
        }
        foreach(int side in new[]{-1,1})
        {
            var hinge=dock+V(0,3.26f,-2+.288f*side);
            for(int k=-3;k<=3;k++)
            {
                float a=k*.31f;
                var ray=V(Mathf.Sin(a),Mathf.Cos(a),0);
                m.Oval(hinge+ray*.278f,V(.103f,.325f,.08f),k%2==0?Sand:White,-a*Mathf.Rad2Deg);
            }
            m.Oval(hinge,V(.162f,.14f,.097f),Red);
            var post=dock+V(1.4f*side,0,-2);
            for(int j=0;j<3;j++)
                m.Disc(post+Vector3.up*(.45f+.083f*j),V(.178f,.038f,.178f),Sand,14);
        }
        // The beach debris and wildlife point out finds once the courier reaches their habitat.
        for(int i=0;i<Treasures.Sites.Length;i++)
        {
            Vector3 site=Treasures.Sites[i];
            m.Oval(site+V(0,.05f,0),V(1.25f,.11f,.95f),i==1?Ink("94C9C0"):Sand);
        }
        CoastalHorizon.Build(m,CoastalHorizon.Habitat.Reef);
        // Offshore stacks and a wave-cut arch form a rocky horizon beyond the beaches.
        for(int i=0;i<11;i++)
        {
            float side=i%2==0?-1:1;
            var foot=V(-31+i*10.3f,-1.25f,side*(28.8f+3.7f*Mathf.Sin(i*1.42f)));
            TidalCoast.Stack(m,foot,1.65f+.41f*(i%4),2.7f+.64f*(i%5),i);
        }
        var arch=V(48,-1.25f,-31);
        TidalCoast.Stack(m,arch,1.6f,4.7f,21);
        TidalCoast.Stack(m,arch+V(5.1f,0,0),1.8f,4.8f,22);
        MangroveForest.Stem(m,new[]{arch+V(-.42f,3.69f,0),arch+V(.35f,4.5f,0),
            arch+V(1.32f,4.96f,.09f),arch+V(2.48f,5.14f,.21f),arch+V(3.6f,4.93f,.16f),
            arch+V(4.54f,4.34f,0),arch+V(4.7f,3.8f,0)},new[]{1f,1.1f,.9f,.83f,.96f,1.08f,1.22f},Stone,16);
        StorybookStone.Build(m,arch+V(2.45f,5.72f,.1f),V(1.43f,.42f,.88f),Grass);
        // A glass beach, a coral lagoon, and a basalt headland break up the island silhouettes.
        for(int i=0;i<12;i++)
        {
            float t=i*.53f;
            Vector3 reef=V(20+5*Mathf.Cos(t),0,10+3.5f*Mathf.Sin(t));
            reef.y=TidalCoast.Height(reef.x,reef.z)-.08f;
            var coral=i%2==0?Red:Ink("BC77AE");
            var end=reef+V(.18f,1.1f,0);
            var fork=reef+V(-.36f,.85f,0);
            m.Beam(reef,end,.16f,coral,10);
            m.Beam(reef+V(.1f,.45f,0),fork,.12f,coral,10);
            m.Oval(end,Vector3.one*.165f,Color.Lerp(coral,White,.24f),0,10);
            m.Oval(fork,Vector3.one*.126f,Color.Lerp(coral,White,.33f),0,10);
            float px=-6+i*.38f,pz=-3.4f+.45f*Mathf.Sin(i);
            var shard=V(px,TidalCoast.Height(px,pz)+.016f,pz);
            if(i%3==0) TidalCoast.Scallop(m,shard,.27f,t,Sand);
            else m.Oval(shard,V(.24f,.086f,.18f),i%2==0?Teal:Stone,i-6,11);
        }
        for(int i=0;i<9;i++)
        {
            float x=48+i*1.9f, z=-16-.9f*Mathf.Sin(i);
            float height=2+2.8f*Mathf.Sin(i*Mathf.PI/8);
            float ground=TidalCoast.Height(x,z);
            m.Rings(V(x,ground-.25f,z),V(1.5f,height+.25f,1.45f),
                new[]{0f,.25f,.76f,.91f,1f},new[]{1f,.99f,.95f,.85f,.63f},16,Stone);
            m.Oval(V(x,ground+height-.1f,z),V(1.35f,.41f,1.25f),Grass,0,16);
            barriers.Add(Footprint(x,z,3,2.9f));
        }
        var hull=Treasures.Sites[3]+V(2,0,3);
        for(int i=-3;i<=3;i++)
        {
            m.SoftBox(hull+V(i*.68f,.62f,1),V(.58f,1.4f,.28f),Wood,.122f,Quaternion.Euler(-18,0,i*5));
        }
        m.Beam(hull+V(-1.8f,.65f,1),hull+V(.6f,4.8f,1),.14f,Wood);
        SuneggArt.Canvas(m,hull+V(-.31f,3.23f,1),V(.77f,1.32f,0),V(1.73f,-.59f,0),White,Teal);
        barriers.Add(Footprint(hull.x,hull.z+1,4.8f,1));
    }

    public void Tick(float dt)
    {
        clock+=dt;
        float phase=clock%24;
        Shader.SetGlobalFloat(TideFill,Mathf.SmoothStep(0,1,Mathf.Min(phase-13,24-phase)));
        for(int i=0;i<2;i++)
        {
            var p=shortcuts[i].position;
            p.y=LowTide?.07f:-.85f;
            shortcuts[i].position=p;
            gates[i].gameObject.SetActive(!LowTide);
            // Leave time to clear the whole bridge at starting speed before it sinks.
            tideSigns[i].Show(LowTide && SecondsToChange>2);
        }
        for(int k=0;k<animals.Length;k++) PoseAnimal(k);
    }

    static Transform[] GullWings(Transform body,Material mat)
    {
        var wings=new Transform[2];
        for(int i=0;i<wings.Length;i++)
        {
            int side=2*i-1;
            var wing=new DioramaMesh();
            wing.Oval(V(side*.27f,0,0),V(.36f,.06f,.20f),Ink("B9C5CB"));
            wing.Oval(V(side*.60f,0,-.10f),V(.30f,.043f,.13f),Ink("A4B2BA"));
            for(int feather=0;feather<3;feather++)
                wing.Oval(V(side*(.77f+feather*.045f),0,-.22f+feather*.07f),V(.18f,.029f,.048f),Ink("35434B"));
            wings[i]=wing.Finish("Gull wing",mat,body);
            wings[i].localPosition=V(side*.15f,.09f,0);
        }
        return wings;
    }

    static Transform[] BuildJoints(int species,Transform body,Material mat)
    {
        int count=species==0?6:species==2?1:2;
        var parts=new Transform[count];
        for(int j=0;j<count;j++)
        {
            int side=j<count/2?-1:1;
            var mesh=new DioramaMesh();
            Vector3 pivot;
            string name;
            if(species==0)
            {
                name="Walking leg";
                pivot=V(side*.22f,.28f,.15f-(j%3)*.14f);
                Vector3 knee=V(side*.21f,-.025f,-.035f);
                mesh.Beam(Vector3.zero,knee,.048f,Red);
                mesh.Oval(knee,Vector3.one*.057f,Red,0,8);
                mesh.Beam(knee,knee+V(side*.13f,-.226f,.045f),.035f,Wood);
            }
            else if(species==1)
            {
                name="Front flipper";
                pivot=V(side*.29f,.25f,.24f);
                mesh.Oval(V(side*.22f,-.025f,.065f),V(.32f,.067f,.15f),Teal,side*8);
            }
            else if(species==2)
            {
                name="Swimming tail";
                pivot=V(0,.26f,-.34f);
                Treasures.OtterTail(mesh,Vector3.zero,Ink("955D43"));
            }
            else
            {
                name="Flight wing";
                pivot=V(side*.19f,.61f,-.015f);
                mesh.Oval(V(side*.27f,0,-.065f),V(.33f,.067f,.17f),Ink("273541"));
                for(int f=0;f<4;f++)
                    mesh.Oval(V(side*(.45f+.044f*f),-.02f,-.217f+.061f*f),V(.192f,.038f,.057f),Ink(f%2==0?"394563":"253652"),0,10);
            }
            parts[j]=mesh.Finish(name,mat,body);
            parts[j].localPosition=pivot;
        }
        return parts;
    }

    void PoseAnimal(int k)
    {
        Transform body=animals[k];
        float t=clock*(.68f+.04f*(k%4))+k*1.61f;
        float sn=Mathf.Sin(t), cs=Mathf.Cos(t);
        if(k<15 && k%3==0)
        {
            body.position=habitats[k]+V(1.4f*sn,.24f*Mathf.Sin(2*t),.65f*cs);
            body.forward=V(1.4f*cs,.48f*Mathf.Cos(2*t),-.65f*sn);
            // Fold back on the upstroke, then hold the wings in a shallow V while gliding.
            float sweep=Mathf.SmoothStep(0,1,Mathf.Sin(t));
            float beat=12*t;
            float flap=10+38*sweep*Mathf.Sin(beat+.24f*Mathf.Cos(beat));
            body.Rotate(0,0,13+9*Mathf.Sin(2*t),Space.Self);
            for(int wing=0;wing<2;wing++)
                joints[k][wing].localRotation=Quaternion.Euler(10*sweep*Mathf.Cos(beat),(wing*2-1)*sweep*(7+10*Mathf.Cos(beat)),(wing*2-1)*flap);
            return;
        }
        int species=k<15?0:(k-15)/2;
        if(species==0)
        {
            // Facing stays stable as the crab reverses its lateral scuttle.
            float stride=sn*17;
            var shore=habitats[k]+V(1.5f*sn,0,.14f*sn);
            shore.y=TidalCoast.Height(shore.x,shore.z)+.025f*Mathf.Abs(Mathf.Sin(stride));
            body.position=shore;
            body.rotation=Quaternion.Euler(0,-5.3f,0);
            for(int j=0;j<6;j++)
            {
                float phase=stride+j*Mathf.PI;
                float step=Mathf.Sin(phase);
                float lift=Mathf.Max(0,Mathf.Cos(phase));
                int side=j<3?-1:1;
                joints[k][j].localRotation=Quaternion.Euler(0,step*17,side*(lift*18-3));
            }
        }
        else if(species==1)
        {
            body.position=TurtlePool+V(2.75f*sn,-.17f+.065f*Mathf.Sin(2*t),1.05f*cs);
            body.forward=V(2.75f*cs,0,-1.05f*sn);
            body.Rotate(3*Mathf.Sin(3*t-.5f),0,6*cs,Space.Self);
            // The recovery is quicker than the long power stroke through the pool.
            float phase=3*t+.38f*Mathf.Sin(3*t);
            float stroke=Mathf.Sin(phase),reach=Mathf.Cos(phase);
            for(int j=0;j<2;j++)
            {
                int side=j==0?-1:1;
                joints[k][j].localRotation=Quaternion.Euler(17*reach,side*(39*reach+5),side*36*stroke);
            }
        }
        else if(species==2)
        {
            // Pitch follows the dive trajectory; the back and tail slip below the surface last.
            float wave=Mathf.Sin(t*2);
            body.position=OtterPool+V(2.75f*sn,-.52f+.73f*wave,1.08f*cs);
            body.forward=V(2.75f*cs,1.46f*Mathf.Cos(t*2),-1.08f*sn);
            joints[k][0].localRotation=Quaternion.Euler(22*Mathf.Sin(2*t-.7f),(15-6*wave)*Mathf.Sin(4*t),0);
        }
        else
        {
            Vector3 wreck=Treasures.Sites[3];
            body.position=wreck+V(3.7f*sn,3.35f+.73f*Mathf.Sin(2*t),2.8f*cs);
            body.forward=V(3.7f*cs,1.46f*Mathf.Cos(2*t),-2.8f*sn);
            body.Rotate(28+4*Mathf.Sin(t*2),0,13+8*Mathf.Cos(2*t),Space.Self);
            float flap=Mathf.Sin(17*t+.18f*Mathf.Cos(17*t));
            float amplitude=Mathf.SmoothStep(.13f,1,Mathf.InverseLerp(-.7f,.1f,Mathf.Sin(.72f*t)));
            for(int j=0;j<2;j++)
                joints[k][j].localRotation=Quaternion.Euler(11*amplitude*Mathf.Cos(17*t),(j==0?-1:1)*(6+9*amplitude*Mathf.Cos(17*t)),(j==0?-1:1)*(9+56*amplitude*flap));
        }
    }

    public bool Walkable(Vector3 p)
    {
        bool ground=TidalCoast.Height(p.x,p.z)>TidalCoast.WaterY+.07f;
        foreach(float x in Channels)
            ground|=Within(Footprint(x,-10,7.5f,3.1f),p) || LowTide && Within(Footprint(x,10,7.5f,3.1f),p);
        if(!ground || CoastalBend.Reef.Blocks(p)) return false;
        foreach(var obstacle in barriers) if(Within(obstacle,p)) return false;
        return true;
    }

    public Vector3 Move(Vector3 from,Vector3 delta)
    {
        // Substeps prevent fast runners from crossing a thin barrier between frames.
        int steps=Mathf.Max(1,Mathf.CeilToInt(delta.magnitude/.3f));
        delta/=steps;
        for(int i=0;i<steps;i++)
        {
            var x=from+Vector3.right*delta.x;
            if(Walkable(x)) from=x;
            var z=from+Vector3.forward*delta.z;
            if(Walkable(z)) from=z;
        }
        from.y=TidalCoast.Height(from.x,from.z);
        foreach(float x in Channels)
            if(Mathf.Abs(x-from.x)<=3.75f && Mathf.Abs(Mathf.Abs(from.z)-10)<1.55f)
                from.y=Mathf.Max(.13f,from.y);
        return from;
    }

    public Vector3 DryBank(Vector3 p)
    {
        if(Walkable(p)) return p;
        foreach(float x in Channels)
            if(Mathf.Abs(p.x-x)<4 && Mathf.Abs(p.z-10)<2)
                return V(x+(p.x<x?-4:4),0,10);
        return p;
    }

}
