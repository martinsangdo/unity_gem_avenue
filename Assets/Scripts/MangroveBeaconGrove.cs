using UnityEngine;
using static DioramaMesh;

// One small encounter at each pickup and a lasting reminder of each delivery at the dock.
internal sealed class MangroveBeaconGrove
{
    readonly Transform[] lanterns=new Transform[3], groups=new Transform[3];
    readonly Vector3[] habitats;
    readonly float[] approach=new float[3];
    static readonly Color Wood=Ink("815139"), Gold=Ink("FFD368"), Ivory=Ink("FFEDC9"),
        Coral=Ink("EF865C"), Jade=Ink("70B99C");
    float time;

    public MangroveBeaconGrove(Material material,Transform root,Vector3[] pickups)
    {
        habitats=new[]{pickups[0]+V(.7f,0,1.8f),pickups[1]+V(-4,0,-.5f),pickups[2]+V(-.5f,0,-2)};
        var scenery=new DioramaMesh();
        // Hang the trophies across the shoreline so they are visible together on arrival.
        var anchors=new[]{V(1.8f,2.9f,-3.8f),V(1.8f,3.15f,-2.5f),V(1.8f,2.9f,-1.2f)};
        scenery.Beam(V(1.8f,0,-4.55f),V(1.8f,3.25f,-4.4f),.16f,Wood);
        scenery.Beam(V(1.8f,0,-.65f),V(1.8f,3.25f,-.7f),.16f,Wood);
        scenery.Beam(V(1.8f,3.25f,-4.4f),V(1.8f,3.5f,-2.5f),.095f,Wood);
        scenery.Beam(V(1.8f,3.5f,-2.5f),V(1.8f,3.25f,-.7f),.095f,Wood);
        string[] names={"Feather lantern lit","Shell lantern lit","Hatchling lantern lit"};
        for(int i=0;i<3;i++)
        {
            scenery.Beam(anchors[i],anchors[i]+Vector3.up*.38f,.035f,Wood);
            scenery.Oval(anchors[i],V(.18f,.08f,.18f),Gold);
            var lamp=new DioramaMesh();
            if(i==0)
            {
                lamp.Oval(Vector3.zero,V(.16f,.48f,.26f),Gold,-24);
                lamp.Beam(V(-.08f,-.43f,-.16f),V(.08f,.40f,.14f),.045f,Ivory);
            }
            else if(i==1)
            {
                for(int rib=-2;rib<=2;rib++)
                    lamp.Oval(V(0,.02f,.105f*rib),V(.19f,.32f-.032f*Mathf.Abs(rib),.12f),rib%2==0?Coral:Ivory);
                lamp.Oval(V(-.12f,-.02f,0),V(.19f,.17f,.18f),Gold);
            }
            else
            {
                lamp.Oval(Vector3.zero,V(.27f,.22f,.40f),Jade);
                lamp.Oval(V(0,.07f,.41f),V(.18f,.17f,.18f),Gold);
                foreach(int side in new[]{-1,1})
                    foreach(int end in new[]{-1,1})
                        lamp.Oval(V(side*.25f,-.08f,end*.22f),V(.17f,.08f,.10f),Ivory);
            }
            lanterns[i]=lamp.Finish(names[i],material,root);
            lanterns[i].localPosition=anchors[i]+Vector3.down*.4f;
        }

        // A flowering root arch, a stranded pearl skiff and a woven reed hide distinguish the banks.
        var arch=Ground(pickups[0]+V(1.4f,0,3.2f));
        for(int side=-1;side<=1;side+=2)
        {
            scenery.Beam(arch+V(0,0,side*2.1f),arch+V(.35f,2.25f,side*1.5f),.31f,Wood);
            scenery.Beam(arch+V(.35f,2.25f,side*1.5f),arch+V(.65f,3.1f,0),.23f,Wood);
            scenery.Oval(arch+V(.55f,2.95f,side*.75f),V(1.18f,.47f,1.12f),Jade);
            for(int j=0;j<4;j++) scenery.Oval(arch+V(-.22f,2.52f+j%2*.2f,side*(.2f+.34f*j)),V(.17f,.21f,.17f),Coral);
        }
        var skiff=Ground(pickups[1]+V(-1.25f,0,-2.5f));
        scenery.Oval(skiff+Vector3.up*.18f,V(.78f,.46f,1.7f),Ink("A96743"));
        scenery.Oval(skiff+Vector3.up*.52f,V(.65f,.12f,1.37f),Wood);
        scenery.Beam(skiff+V(0,.5f,0),skiff+V(0,3.2f,.16f),.07f,Wood);
        scenery.Block(skiff+V(0,2.29f,.7f),V(.07f,1.35f,1.04f),Ivory,Quaternion.Euler(-12,0,0));
        var hide=Ground(pickups[2]+V(1.2f,0,-3.4f));
        for(int post=0;post<4;post++)
        {
            float z=post*.64f;
            scenery.Beam(hide+V(0,0,z),hide+V(0,1.65f+.17f*(post%2),z),.095f,Wood);
            scenery.Oval(hide+V(0,1.7f,z),V(.42f,.15f,.5f),Ink("82A654"),-12);
        }
        scenery.Beam(hide+V(0,.68f,-.2f),hide+V(0,.78f,2.16f),.11f,Wood);
        scenery.Finish("Lantern dock and creek landmarks",material,root);

        for(int i=0;i<3;i++)
        {
            var animals=new DioramaMesh();
            for(int j=0;j<3;j++)
            {
                var at=V(.3f*(j%2),.14f*(j%2),.65f*(j-1));
                if(i==0)
                {
                    animals.Beam(at-V(.34f,0,0),at+V(.1f,0,0),.046f,Jade);
                    animals.Oval(at+V(.14f,0,0),V(.11f,.08f,.09f),Gold);
                    for(int side=-1;side<=1;side+=2)
                        for(int pair=0;pair<2;pair++)
                            animals.Oval(at+V(.05f-pair*.16f,.04f,side*(.19f+pair*.035f)),
                                V(.075f,.022f,.24f),pair==0?Ivory:Jade);

                }
                else if(i==1)
                {
                    animals.Oval(at,V(.32f,.13f,.10f),Ink("CF995A"));
                    for(int side=-1;side<=1;side+=2)
                    {
                        animals.Oval(at+V(.19f,.05f,side*.076f),V(.032f,.032f,.027f),Wood);
                        animals.Beam(at+V(.06f,-.012f,side*.08f),at+V(-.055f,-.095f,side*.15f),.034f,Jade);
                    }
                    animals.Oval(at+V(-.31f,.09f,0),V(.07f,.13f,.04f),Coral,-32);
                    animals.Oval(at+V(-.31f,-.07f,0),V(.07f,.13f,.04f),Coral,32);
                }
                else
                {
                    animals.Oval(at,V(.28f,.16f,.23f),Coral);
                    for(int side=-1;side<=1;side+=2)
                    {
                        animals.Oval(at+V(side*.30f,.14f,.15f),V(.14f,.13f,.12f),Gold);
                        for(int leg=0;leg<3;leg++)
                            animals.Beam(at+V(side*.17f,.05f,-leg*.09f),at+V(side*.39f,-.10f,-leg*.1f),.036f,Coral);
                    }
                }
            }
            groups[i]=animals.Finish(i==0?"Flower dragonflies":i==1?"Jumping amber fish":"Reed crabs",material,root);
        }
        habitats[0]=Ground(habitats[0]);
        habitats[1].y=0; // The fish animate about water level.
        habitats[2]=Ground(habitats[2]);
        Tick(0,Vector3.zero);
    }

    static Vector3 Ground(Vector3 p)=>V(p.x,MangroveTerrain.Height(p.x,p.z),p.z);

    public void ShowProgress(int count)
    {
        for(int i=0;i<lanterns.Length;i++) lanterns[i].gameObject.SetActive(i<count);
    }

    public void Tick(float dt,Vector3 player)
    {
        time+=dt;
        for(int i=0;i<3;i++)
        {
            Vector3 delta=player-habitats[i];
            float distance=Mathf.Sqrt(delta.x*delta.x+delta.z*delta.z);
            approach[i]=Mathf.MoveTowards(approach[i],Mathf.InverseLerp(6,2,distance),dt*1.15f);
        }
        float lift=approach[0];
        groups[0].localPosition=habitats[0]+V(.65f*Mathf.Cos(time*1.9f),.75f+1.3f*lift+.17f*Mathf.Sin(time*3),.45f*Mathf.Sin(time*1.9f));
        groups[0].localRotation=Quaternion.Euler(0,-time*100,0);
        float leap=approach[1]*Mathf.Max(0,Mathf.Sin(time*2.1f));
        groups[1].localPosition=habitats[1]+V(.64f*Mathf.Sin(time),-.81f+1.45f*leap,.3f*Mathf.Cos(time));
        groups[1].localRotation=Quaternion.Euler(0,15,leap*23*Mathf.Cos(time*2.1f));
        float scuttle=approach[2];
        groups[2].localPosition=habitats[2]+V(1.55f*scuttle,.15f+.055f*scuttle*Mathf.Abs(Mathf.Sin(time*10)),-.8f*scuttle);
    }
}
