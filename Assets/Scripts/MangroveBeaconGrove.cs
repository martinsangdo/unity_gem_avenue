using UnityEngine;
using static DioramaMesh;

// One small encounter at each pickup and a lasting reminder of each delivery at the dock.
internal sealed class MangroveBeaconGrove
{
    readonly Transform[] lanterns=new Transform[3], groups=new Transform[9];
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
        // The leaf roof is part of the bank mesh. Wrap its front and back edges
        // with curved rafters, leaving the entire lantern opening unobstructed.
        var lacquer=Ink("215857");
        var reed=Ink("C2874A");
        for(int side=-1;side<=1;side+=2)
        {
            Vector3 Eave(float z)=>V(1.8f+side*.615f,3.66f-.062f*z*z,-2.52f+z);
            for(int bay=-5;bay<5;bay++)
            {
                var a=Eave(bay*.426f);var b=Eave((bay+1)*.426f);
                scenery.Beam(a,b,.081f,lacquer,7);
                scenery.Beam(a+Vector3.up*.065f,b+Vector3.up*.065f,.034f,Gold,5);
                scenery.Beam((a+b)*.5f,(a+b)*.5f-V(side*.58f,.116f,0),.044f,reed,5);
            }
            float postZ=side<0?-4.55f:-.65f;
            var post=V(1.8f,0,postZ);
            scenery.Rings(post,Vector3.one,new[]{-.14f,.12f,.24f,.41f,1.02f,1.14f},
                new[]{.32f,.32f,.263f,.225f,.219f,.178f},10,lacquer);
            scenery.Disc(post+Vector3.up*.29f,V(.287f,.052f,.287f),Coral,10);
            scenery.Disc(post+Vector3.up*1.04f,V(.244f,.047f,.244f),Gold,10);
            for(int fork=-1;fork<=1;fork+=2)
            {
                var heel=post+V(fork*.51f,-.075f,side*.16f);
                scenery.Beam(heel,post+Vector3.up*.85f,.11f,Wood,7);
                scenery.Beam(post+Vector3.up*2.27f,Eave(side*1.98f)+V(-.615f*side+.615f*fork,0,0),.091f,reed,7);
            }
        }
        // Fans of sunset-colored petals mark the dock when viewed over the mangroves.
        var crown=V(1.8f,3.95f,-2.52f);
        for(int petal=-3;petal<=3;petal++)
        {
            var tilt=Quaternion.Euler(petal*23,0,0);
            scenery.Rings(crown+tilt*V(0,.31f,0),V(.134f,.46f,.179f),
                new[]{-1f,-.44f,.18f,.57f,1f},new[]{0f,.88f,1f,.66f,0f},
                8,petal%2==0?Coral:Ivory,tilt);
        }
        scenery.Oval(crown,V(.292f,.26f,.322f),Gold,0,10);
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
            // Caps and knotted tassels move together with each hanging lantern.
            float depth=i==0?.46f:i==1?.31f:.21f;
            lamp.Oval(Vector3.down*depth,V(.118f,.075f,.118f),Gold,0,10);
            for(int strand=-1;strand<=1;strand++)
                lamp.Oval(V(0,-depth-.131f,strand*.054f),V(.046f,.124f,.042f),strand==0?Gold:Coral,0,8);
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
        SuneggArt.Canvas(scenery,skiff+V(0,1.49f,.057f),V(0,1.48f,.087f),V(0,.09f,1.22f),Ivory,Coral);
        scenery.Oval(skiff+V(0,3.21f,.16f),Vector3.one*.122f,Gold);
        for(int side=-1;side<=1;side+=2)
        {
            scenery.Beam(skiff+V(side*.42f,.49f,-1.08f),skiff+V(side*.54f,.64f,.85f),.052f,Gold);
            var pearl=skiff+V(.28f*side,.62f,-.57f);
            scenery.Oval(pearl,Vector3.one*.175f,Ivory);
            scenery.Oval(pearl+V(-.099f,.117f,.05f),Vector3.one*.053f,Color.white,0,8);
        }
        var hide=Ground(pickups[2]+V(1.2f,0,-3.4f));
        for(int post=0;post<4;post++)
        {
            float z=post*.64f;
            scenery.Beam(hide+V(0,0,z),hide+V(0,1.65f+.17f*(post%2),z),.095f,Wood);
            scenery.Oval(hide+V(0,1.7f,z),V(.42f,.15f,.5f),Ink("82A654"),-12);
            if(post==3) continue;
            for(int slat=0;slat<4;slat++)
            {
                var basePoint=hide+V(.04f,0,z+.12f+.136f*slat);
                scenery.Beam(basePoint,basePoint+V(.11f,1.58f,.036f*slat),.068f,
                    (post+slat)%2==0?reed:Ink("CDB668"),6);
            }
        }
        scenery.Beam(hide+V(0,.68f,-.2f),hide+V(0,.78f,2.16f),.11f,Wood);
        scenery.Finish("Lantern dock and creek landmarks",material,root);

        for(int i=0;i<3;i++)
        {
            for(int j=0;j<3;j++)
            {
                var animals=new DioramaMesh();
                var at=Vector3.zero;
                if(i==0)
                {
                    animals.Beam(at-V(.34f,0,0),at+V(.1f,0,0),.046f,Jade);
                    animals.Oval(at+V(.14f,0,0),V(.11f,.095f,.107f),Gold);
                    for(int s=-1;s<=1;s+=2)
                        AnimalArt.Eye(animals,at+V(.18f,.038f,s*.078f),V(1,.4f,s),.038f);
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
                        AnimalArt.Eye(animals,at+V(.19f,.05f,side*.076f),V(.5f,.18f,side),.037f);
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
                        AnimalArt.Eye(animals,at+V(side*.115f,.117f,.13f),V(side*.38f,.31f,1),.045f);
                        for(int leg=0;leg<3;leg++)
                            animals.Beam(at+V(side*.17f,.05f,-leg*.09f),at+V(side*.39f,-.10f,-leg*.1f),.036f,Coral);
                    }
                }
                groups[i*3+j]=animals.Finish(i==0?"Flower dragonflies":i==1?"Jumping amber fish":"Reed crabs",material,root);
            }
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
        // Stagger each response, preserving the approach triggers while
        // breaking up the rigid formation of the school and flock.
        for(int j=0;j<3;j++)
        {
            float t=time+j*.51f;
            float spread=.65f*(j-1);
            float angle=t*1.9f;
            groups[j].localPosition=habitats[0]+V(.65f*Mathf.Cos(angle),.75f+1.3f*approach[0]+.17f*Mathf.Sin(t*3),spread+.45f*Mathf.Sin(angle));
            groups[j].localRotation=Quaternion.Euler(14*Mathf.Sin(t*9),-angle*Mathf.Rad2Deg-90,5*Mathf.Cos(t*3));
            float leap=approach[1]*Mathf.Max(0,Mathf.Sin(t*2.1f));
            groups[3+j].localPosition=habitats[1]+V(.64f*Mathf.Sin(t),-.81f+1.45f*leap,spread+.3f*Mathf.Cos(t));
            groups[3+j].localRotation=Quaternion.Euler(0,15,leap*47*Mathf.Cos(t*2.1f));
            float scuttle=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.09f*j,1,approach[2]));
            groups[6+j].localPosition=habitats[2]+V(1.55f*scuttle+.29f*(j%2),.15f+.046f*scuttle*Mathf.Abs(Mathf.Sin(t*10)),spread-.8f*scuttle);
            groups[6+j].localRotation=Quaternion.Euler(0,23,scuttle*6*Mathf.Sin(t*10));
        }
    }
}
