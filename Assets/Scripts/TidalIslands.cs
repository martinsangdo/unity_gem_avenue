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
    int attacker=-1;
    Vector3 attackOrigin, attackGoal;
    readonly Transform warning;
    bool attackSpent;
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
        m.Block(V(0,.04f,0),V(3.4f,.18f,2.5f),Wood);
        m.Block(V(0,.22f,-1.9f),V(3.6f,.54f,3.4f),Teal);
        m.Block(V(0,.55f,-2),V(3.4f,.18f,3.1f),White);
        for(int i=-1;i<=1;i+=2)
        {
            m.Block(V(i*1.3f,1.16f,-2.4f),V(.14f,1.28f,.14f),Wood);
            m.Block(V(i*1.6f,.84f,-2),V(.1f,.36f,2.4f),Red);
        }
        m.Block(V(0,1.91f,-2.4f),V(3.2f,.21f,1.7f),Red);
        m.Block(V(0,2.4f,-2.5f),V(.09f,1.0f,.09f),Wood);
        m.Block(V(.31f,2.68f,-2.5f),V(.57f,.32f,.07f),Teal);
        m.Finish("Harbor ferry",mat,parent).position=landing;
    }

    public TidalIslands(Material mat,Transform root)
    {
        var m=new DioramaMesh();
        var water=new DioramaMesh();
        water.Block(V(20,-1.25f,0),V(210,.5f,145),Ink("4ABBD1"));
        var waves=new MaterialPropertyBlock();
        waves.SetFloat("_CoastalWater",1);
        water.Finish("Tidal water",mat,root).GetComponent<Renderer>().SetPropertyBlock(waves);
        for(int i=0;i<Centers.Length;i++)
        {
            float x=Centers[i];
            m.Block(V(x,-.72f,0),V(30,.95f,46),Sand);
            m.Block(V(x,-.18f,0),V(29,.32f,44),i==1?Ink("9DCA71"):Grass);
            foreach(float z in new[]{-10f,0f,10f})
                m.Block(V(x,.008f,z),V(29,.04f,2.65f),Sand);
            foreach(float dx in new[]{-8f,8f})
                m.Block(V(x+dx,.034f,0),V(2.3f,.032f,36),Ink("DFBF91"));
            for(int k=0;k<9;k++)
            {
                float tx=x-12+k*3, tz=k%2==0?20:-20;
                Vector3 foot=V(tx,0,tz), crown=foot+V(.38f,2.8f+k%3*.35f,.14f);
                Vector3 mid=Vector3.Lerp(foot,crown,.52f)-V(.18f,0,.1f);
                m.Beam(foot,mid,.22f,Wood,8);
                m.Beam(mid,crown,.16f,Wood,8);
                for(int branch=0;branch<7;branch++)
                {
                    var rot=Quaternion.Euler(0,branch*51.4f+k*29,0);
                    Vector3 joint=crown+rot*V(.75f,.28f,0);
                    m.Beam(crown,joint,.09f,Teal);
                    for(int leaf=0;leaf<4;leaf++)
                    {
                        float t=leaf/3f;
                        Vector3 stem=joint+rot*V(t*.95f,-t*t*.68f,0);
                        foreach(int side in new[]{-1,1})
                            m.Beam(stem,stem+rot*V(.28f,-.19f,side*(.36f-.15f*t)),.095f,
                                branch%2==0?Ink("418755"):Ink("71AA5D"),5);
                    }
                }
                barriers.Add(Footprint(tx,tz,1,1));
            }
            for(int k=0;k<8;k++)
            {
                float bx=x+(k%4-1.5f)*4.1f, bz=(k<4?-1:1)*(4.5f+k%2);
                if(i==0 && Mathf.Abs(bx+15)<6) continue;
                bool crate=k%3==0;
                if(!crate) {
                    m.Oval(V(bx,.38f,bz),V(1,.81f,.76f),Stone,k*7,8);
                    m.Oval(V(bx+.45f,.20f,bz+.37f),V(.53f,.41f,.43f),Ink("A3AD9E"),13,7);
                } else {
                m.Block(V(bx,.48f,bz),V(1.7f,.96f,1.4f),crate?Wood:Stone);
                m.Block(V(bx+.15f,1.10f,bz),V(1.12f,.32f,1.05f),crate?Sand:Ink("A9B7B2"));
                }
                barriers.Add(Footprint(bx,bz,2.3f,2));
            }
            var growth=new System.Random(310+i);
            for(int patch=0;patch<70;patch++)
            {
                float gx=x+(float)growth.NextDouble()*27-13.5f, gz=(float)growth.NextDouble()*40-20;
                if(Mathf.Abs(gz)<2 || Mathf.Abs(Mathf.Abs(gz)-10)<2 || Mathf.Abs(Mathf.Abs(gx-x)-8)<1.6f) continue;
                for(int j=0;j<4;j++)
                    m.Point(V(gx+j*.13f,.19f,gz+.1f*Mathf.Sin(j)),V(.09f,.24f,.08f),j%2==0?Ink("67945A"):Ink("A6B875"),j*12-18,4);
            }
            var tower=V(x+10,0,18);
            for(int j=0;j<4;j++) m.Block(tower+Vector3.up*(j+.5f),V(1.75f-j*.18f,1,1.75f-j*.18f),j%2==0?White:Red);
            m.Block(tower+Vector3.up*4.3f,V(1.2f,.6f,1.2f),Sand);
            barriers.Add(Footprint(tower.x,tower.z,2.4f,2.4f));
        }
        for(int j=0;j<2;j++)
        {
            float x=Channels[j];
            tideSigns[j]=TrailSignal.Create("Tidal crossing sign",mat,root,V(x,.1f,12));
            TrailSignal.Create("Permanent bridge sign",mat,root,V(x,.1f,-12)).Show(true);
            foreach(float z in new[]{-10f,10f})
            {
                var planks=new DioramaMesh();
                for(int k=-4;k<=4;k++) planks.Block(V(k*.83f,0,0),V(.8f,.20f,3.6f),k%2==0?Wood:Sand);
                var bridge=planks.Finish("Crossing",mat,root);
                bridge.position=V(x,.07f,z);
                if(z>0) shortcuts[j]=bridge;
                for(int side=-1;side<=1;side+=2)
                    m.Block(V(x,.55f,z+side*1.95f),V(7.3f,.17f,.16f),White);
            }
            var marker=new DioramaMesh();
            marker.Block(V(0,.8f,0),V(7.1f,.22f,.18f),Red);
            gates[j]=marker.Finish("High tide marker",mat,root);
            gates[j].position=V(x,0,10);
        }
        foreach(var center in new[]{TurtlePool,OtterPool})
        {
            m.Disc(center+V(0,.065f,0),V(4.8f,.045f,2.6f),Sand,36);
            m.Disc(center+V(0,.13f,0),V(4.45f,.035f,2.35f),Ink("4CB8B1"),36);
            m.Disc(center+V(0,.17f,0),V(3.65f,.013f,1.72f),Ink("328F99"),36);
        }
        var pool=Treasures.Sites[1];
        m.Disc(pool+Vector3.up*.08f,V(2.4f,.03f,1.65f),Ink("55BFC3"));
        var wreck=Treasures.Sites[3]+V(1.8f,0,1.8f);
        m.Block(wreck+V(0,.5f,0),V(3.2f,.45f,1.1f),Wood,Quaternion.Euler(0,18,12));
        m.Block(wreck+V(.2f,1.55f,0),V(.18f,3,.18f),Wood,Quaternion.Euler(0,0,-15));
        m.Block(wreck+V(.55f,2.45f,0),V(1.2f,.85f,.08f),White,Quaternion.Euler(0,0,-15));
        barriers.Add(Footprint(wreck.x,wreck.z,3.2f,1.1f));
        for(int i=0;i<4;i++)
        {
            var rock=Treasures.Sites[2]+V(-2+i*1.1f,0,-2.3f);
            m.Oval(rock,V(.77f,.65f+i*.12f,.85f),Stone);
            barriers.Add(Footprint(rock.x,rock.z,1.5f,1.6f));
        }
        BuildLandmarks(m);
        m.Finish("Tidal archipelago",mat,root);
        for(int k=0;k<15;k++)
        {
            bool bird=k%3==0;
            var creature=new DioramaMesh();
            if(bird)
            {
                creature.Oval(Vector3.zero,V(.23f,.20f,.44f),White);
                creature.Oval(V(0,.16f,.34f),V(.15f,.15f,.17f),White);
                creature.Oval(V(0,.13f,.54f),V(.064f,.06f,.14f),Ink("DDA745"));
                creature.Oval(V(0,.05f,-.44f),V(.19f,.045f,.27f),Ink("BCC6C9"));
                for(int side=-1;side<=1;side+=2)
                    creature.Oval(V(side*.13f,.20f,.40f),Vector3.one*.032f,Ink("253039"));
            }
            else
            {
                creature.Oval(V(0,.27f,0),V(.38f,.15f,.27f),Ink("AF593D"));
                for(int side=-1;side<=1;side+=2)
                {
                    creature.Beam(V(side*.13f,.31f,.19f),V(side*.17f,.44f,.25f),.038f,Red);
                    creature.Oval(V(side*.17f,.44f,.25f),Vector3.one*.048f,Ink("302B29"));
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
            m.Block(dock+V(side*1.4f,1.45f,-2),V(.24f,2.9f,.24f),Wood);
            m.Block(dock+V(side*1.4f,2.85f,-2),V(.45f,.5f,.45f),Ink("FFDC74"));
        }
        m.Block(dock+V(0,3.2f,-2),V(3.4f,.3f,.45f),Teal);
        var colors=new[]{Ink("21DBC6"),Ink("F6ACD6"),Ink("FFBA48"),Red};
        for(int i=0;i<Treasures.Sites.Length;i++)
        {
            Vector3 site=Treasures.Sites[i];
            m.Disc(site+V(0,.13f,0),V(1.6f,.04f,1.6f),colors[i]);
            m.Disc(site+V(0,.18f,0),V(1.32f,.02f,1.32f),i==1?Teal:Sand);
            Vector3 mast=site+V(0,0,2);
            m.Block(mast+V(0,1.8f,0),V(.15f,3.6f,.15f),Wood);
            m.Block(mast+V(.6f,3.25f,0),V(1.2f,.65f,.12f),colors[i]);
        }
        // Shallow sandbanks and offshore rock stacks vary the coastline beyond the walking paths.
        for(int i=0;i<18;i++)
        {
            float x=-27+i*5.4f;
            float side=i%2==0?-1:1;
            var bank=V(x,-.71f,side*(23+Mathf.Sin(i)*1.3f));
            m.Oval(bank,V(4.8f,.51f,3.7f),Sand,0,12);
            if(i%3==0)
            {
                var stack=bank+V(1,0,side*4);
                m.Oval(stack,V(2.2f,2.3f,2),Stone,0,8);
                m.Oval(stack+V(-.6f,1.8f,0),V(1.4f,1.4f,1.3f),Stone,0,8);
            }
        }
        // A glass beach, a coral lagoon, and a basalt headland break up the island silhouettes.
        for(int i=0;i<12;i++)
        {
            float t=i*.53f;
            Vector3 reef=V(20+5*Mathf.Cos(t),0,10+3.5f*Mathf.Sin(t));
            m.Beam(reef,reef+V(.18f,1.1f,0),.16f,i%2==0?Red:Ink("BC77AE"));
            m.Beam(reef+V(.1f,.45f,0),reef+V(-.36f,.85f,0),.12f,Red);
            Vector3 shard=V(-6+i*.38f,.16f,-3.4f+.45f*Mathf.Sin(i));
            m.Oval(shard,V(.24f,.066f,.18f),Stone,i*3,7);
        }
        for(int i=0;i<9;i++)
        {
            float x=48+i*1.9f, z=-16-.9f*Mathf.Sin(i);
            float height=2+2.8f*Mathf.Sin(i*Mathf.PI/8);
            m.Disc(V(x,height*.5f,z),V(1.5f,height*.5f,1.45f),Stone,7);
            m.Disc(V(x,height,z),V(1.5f,.18f,1.45f),Grass,7);
            barriers.Add(Footprint(x,z,3,2.9f));
        }
        var hull=Treasures.Sites[3]+V(2,0,3);
        for(int i=-3;i<=3;i++)
        {
            m.Block(hull+V(i*.68f,.62f,1),V(.58f,1.4f,.28f),Wood,Quaternion.Euler(-18,0,i*5));
        }
        m.Beam(hull+V(-1.8f,.65f,1),hull+V(.6f,4.8f,1),.14f,Wood);
        m.Block(hull+V(.42f,3.7f,1),V(1.9f,1.35f,.12f),White,Quaternion.Euler(0,0,-16));
        barriers.Add(Footprint(hull.x,hull.z+1,4.8f,1));
    }

    public void Tick(float dt)
    {
        clock+=dt;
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
                mesh.Beam(knee,knee+V(side*.13f,-.20f,.045f),.035f,Wood);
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
                mesh.Beam(Vector3.zero,V(.07f,-.11f,-.47f),.12f,Wood);
                mesh.Beam(V(.07f,-.11f,-.47f),V(.18f,-.16f,-.66f),.065f,Wood);
            }
            else
            {
                name="Flight wing";
                pivot=V(side*.19f,.61f,-.015f);
                mesh.Oval(V(side*.27f,0,-.065f),V(.33f,.067f,.17f),Ink("273541"));
                mesh.Oval(V(side*.54f,-.01f,-.17f),V(.21f,.045f,.10f),Ink("364650"));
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
            float flap=8+32*Mathf.Max(0,Mathf.Sin(t))*Mathf.Sin(12*t);
            for(int wing=0;wing<2;wing++)
                joints[k][wing].localRotation=Quaternion.Euler(0,0,(wing*2-1)*flap);
            return;
        }
        int species=k<15?0:(k-15)/2;
        if(species==0)
        {
            // Facing stays stable as the crab reverses its lateral scuttle.
            float stride=sn*17;
            body.position=habitats[k]+V(1.5f*sn,.025f*Mathf.Abs(Mathf.Sin(stride)),.14f*sn);
            body.rotation=Quaternion.Euler(0,-5.3f,0);
            for(int j=0;j<6;j++)
            {
                float step=Mathf.Sin(stride+j*Mathf.PI);
                int side=j<3?-1:1;
                joints[k][j].localRotation=Quaternion.Euler(0,step*13,side*(step*17+5));
            }
        }
        else if(species==1)
        {
            body.position=TurtlePool+V(2.75f*sn,-.17f+.065f*Mathf.Sin(2*t),1.05f*cs);
            body.forward=V(2.75f*cs,0,-1.05f*sn);
            float stroke=Mathf.Sin(3*t);
            for(int j=0;j<2;j++)
            {
                int side=j==0?-1:1;
                joints[k][j].localRotation=Quaternion.Euler(0,side*30*Mathf.Cos(3*t),side*36*stroke);
            }
        }
        else if(species==2)
        {
            // Pitch follows the dive trajectory; the back and tail slip below the surface last.
            float wave=Mathf.Sin(t*2);
            body.position=OtterPool+V(2.75f*sn,-.52f+.73f*wave,1.08f*cs);
            body.forward=V(2.75f*cs,1.46f*Mathf.Cos(t*2),-1.08f*sn);
            joints[k][0].localRotation=Quaternion.Euler(18*Mathf.Sin(2*t-.6f),12*Mathf.Sin(4*t),0);
        }
        else
        {
            Vector3 wreck=Treasures.Sites[3];
            body.position=wreck+V(3.7f*sn,3.35f+.73f*Mathf.Sin(2*t),2.8f*cs);
            body.forward=V(3.7f*cs,1.46f*Mathf.Cos(2*t),-2.8f*sn);
            body.Rotate(28,0,12,Space.Self);
            float flap=Mathf.Sin(17*t);
            float amplitude=Mathf.SmoothStep(.13f,1,Mathf.InverseLerp(-.7f,.1f,Mathf.Sin(.72f*t)));
            for(int j=0;j<2;j++)
                joints[k][j].localRotation=Quaternion.Euler(0,0,(j==0?-1:1)*(9+56*amplitude*flap));
        }
    }

    public bool Walkable(Vector3 p)
    {
        bool ground=false;
        foreach(float x in Centers) ground|=Within(Footprint(x,0,28.6f,43.5f),p);
        foreach(float x in Channels)
            ground|=Within(Footprint(x,-10,7.5f,3.1f),p) || LowTide && Within(Footprint(x,10,7.5f,3.1f),p);
        if(!ground) return false;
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
