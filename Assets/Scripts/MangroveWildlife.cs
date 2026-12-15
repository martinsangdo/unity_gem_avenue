using UnityEngine;
using static DioramaMesh;

// Wildlife draws attention to the pick-ups. The turtle and ford signs alone signal when to cross.
internal sealed class MangroveWildlife
{
    readonly Transform bird, otter, hatchling, tail;
    readonly Transform[] flippers=new Transform[2];
    readonly Transform[] wings=new Transform[2];
    readonly Vector3 featherPerch, shellBed;
    static readonly Vector3 RootPerch=V(6,.62f,2.86f);
    static readonly Vector3 DockPerch=V(1.4f,1.5f,2.7f);
    static readonly Color Cream=Ink("FFE9BB"), Dark=Ink("343337");
    float clock, flight, spread;
    int delivered;

    public MangroveWildlife(Material material,Transform root,Vector3 feather,Vector3 shell)
    {
        featherPerch=feather+V(.10f,1.45f,.12f);
        shellBed=shell+V(-.8f,0,1);
        var perches=new DioramaMesh();
        foreach(Vector3 top in new[]{DockPerch,featherPerch})
        {
            perches.Beam(top+V(-.4f,-top.y,0),top+V(-.15f,-.32f,0),.12f,Ink("8C6142"));
            perches.Beam(top+V(-.4f,-.48f,0),top+V(.35f,-.28f,0),.09f,Ink("AA805A"));
        }
        perches.Finish("Kingfisher branches",material,root);

        var plumage=new DioramaMesh();
        plumage.Oval(V(0,0,0),V(.29f,.34f,.46f),Ink("168B99"));
        plumage.Oval(V(0,-.07f,.21f),V(.23f,.26f,.28f),Ink("F2A049"));
        plumage.Oval(V(0,.30f,.23f),V(.318f,.29f,.30f),Ink("2689BE"),0,18);
        // A spear-shaped bill, white throat and bright back stripe read even with folded wings.
        plumage.Rings(V(0,.27f,.69f),V(.074f,.285f,.08f),new[]{-1f,-.59f,.51f,.92f,1f},new[]{.96f,1,.57f,.23f,0f},14,Dark,Quaternion.Euler(90,0,0));
        plumage.Oval(V(0,.16f,.39f),V(.16f,.135f,.108f),Cream);
        plumage.Oval(V(0,.225f,-.225f),V(.105f,.095f,.32f),Ink("55BED0"));
        plumage.Oval(V(0,0,-.48f),V(.15f,.09f,.31f),Ink("2777B0"));
        for(int side=-1;side<=1;side+=2)
        {
            plumage.Oval(V(side*.25f,.27f,.19f),V(.055f,.066f,.14f),Ink("D68647"));
            plumage.Oval(V(side*.23f,.26f,.045f),V(.055f,.065f,.09f),Cream);
            AnimalArt.Eye(plumage,V(side*.267f,.36f,.366f),V(side,.22f,.6f),.072f);
            plumage.Oval(V(side*.269f,.25f,.326f),V(.036f,.032f,.061f),Ink("FF9669"),0,10);
            plumage.Oval(V(side*.089f,.53f,.078f),V(.09f,.052f,.18f),Ink("58C6D9"),side*6,10);
            plumage.Beam(V(side*.095f,-.19f,0),V(side*.11f,-.29f,.04f),.028f,Ink("B95A39"),6);
        }
        // Swept crown and graduated tail fan keep the guide legible from overhead.
        for(int k=-2;k<=2;k++)
        {
            float edge=Mathf.Abs(k)*.5f;
            var crest=V(.073f*k,.536f-.05f*edge,-.014f);
            var tip=crest+V(.023f*k,.13f-.08f*edge,-.32f+.09f*edge);
            plumage.Rings((crest+tip)*.5f,V(.068f,(tip-crest).magnitude*.5f,.068f),
                new[]{-1f,-.45f,.72f,1f},new[]{.65f,1,.38f,0},7,
                k%2==0?Ink("137BB4"):Ink("59DADB"),Quaternion.FromToRotation(Vector3.up,tip-crest));
            plumage.Oval(V(k*.074f,.035f,-.60f+.09f*edge),V(.078f,.045f,.29f),
                k%2==0?Ink("194C83"):Ink("27B9C9"),-k*6,8);
        }
        bird=plumage.Finish("Kingfisher",material,root);
        for(int i=0;i<wings.Length;i++)
        {
            int side=i==0?-1:1;
            var wing=new DioramaMesh();
            wing.Oval(V(side*.28f,0,-.07f),V(.37f,.07f,.23f),Ink("278CB9"));
            for(int j=0;j<4;j++)
            {
                float spread=.42f+j*.074f;
                wing.Oval(V(side*spread,.014f,-.22f+j*.06f),V(.155f,.038f,.12f),Ink(j%2==0?"307FA0":"2B708A"),0,8);
                wing.Oval(V(side*(.27f+j*.07f),.065f,-.09f+j*.027f),V(.045f,.017f,.033f),Ink("89D8D6"),0,7);
            }
            wings[i]=wing.Finish("Kingfisher wing",material,bird);
            wings[i].localPosition=V(side*.14f,.09f,0);
        }

        var fur=new DioramaMesh();
        Color brown=Ink("935D44");
        fur.Oval(V(0,.31f,0),V(.34f,.30f,.63f),brown);
        fur.Oval(V(0,.56f,.41f),V(.32f,.29f,.32f),brown);
        fur.Oval(V(0,.50f,.67f),V(.23f,.14f,.14f),Cream);
        fur.Oval(V(0,.58f,.77f),V(.08f,.06f,.06f),Dark);
        fur.Oval(V(0,.37f,.46f),V(.25f,.15f,.26f),Ink("D8B389"));
        for(int side=-1;side<=1;side+=2)
        {
            AnimalArt.Eye(fur,V(side*.187f,.655f,.644f),V(side*.5f,.25f,1),.061f);
            fur.Oval(V(side*.263f,.771f,.388f),V(.063f,.063f,.04f),Ink("EDA184"));
            fur.Oval(V(side*.25f,.76f,.34f),V(.09f,.10f,.075f),brown);
            fur.Oval(V(side*.26f,.15f,.24f),V(.13f,.09f,.19f),brown);
            fur.Oval(V(side*.26f,.14f,-.40f),V(.135f,.09f,.24f),brown);
            for(int whisker=0;whisker<3;whisker++)
                fur.Beam(V(side*.18f,.49f+whisker*.025f,.72f),
                    V(side*(.38f+whisker*.023f),.47f+whisker*.053f,.69f-.06f*whisker),.010f,Cream,5);
        }
        otter=fur.Finish("River otter",material,root);
        var plume=new DioramaMesh();
        Treasures.OtterTail(plume,Vector3.zero,brown);
        tail=plume.Finish("Otter rudder",material,otter);
        tail.localPosition=V(0,.26f,-.44f);
        tail.localScale=V(1.25f,.95f,1.23f);

        var baby=new DioramaMesh();
        Color moss=Ink("66BE84");
        baby.Oval(V(0,.15f,0),V(.48f,.25f,.54f),Ink("4A805E"));
        baby.Oval(V(0,.37f,0),V(.24f,.055f,.29f),Ink("C5DD71"));
        baby.Oval(V(0,.14f,0),V(.504f,.061f,.55f),Cream);
        for(int k=0;k<8;k++)
        {
            float a=k*Mathf.PI/4;
            baby.Oval(V(.30f*Mathf.Cos(a),.314f,.34f*Mathf.Sin(a)),V(.105f,.051f,.12f),moss,0,10);
        }
        baby.Oval(V(0,.21f,.52f),V(.21f,.17f,.23f),moss);
        for(int side=-1;side<=1;side+=2)
        {
            AnimalArt.Eye(baby,V(side*.139f,.27f,.671f),V(side,.22f,.86f),.053f);
            baby.Oval(V(side*.42f,.08f,-.28f),V(.19f,.07f,.12f),moss);
        }
        hatchling=baby.Finish("River turtle hatchling",material,root);
        for(int k=0;k<2;k++)
        {
            int side=2*k-1;
            var fin=new DioramaMesh();
            fin.Oval(V(side*.17f,0,0),V(.25f,.068f,.119f),moss);
            flippers[k]=fin.Finish("Little flipper",material,hatchling);
            flippers[k].localPosition=V(side*.30f,.09f,.26f);
        }
        ShowProgress(0);
        Tick(0,Vector3.zero,0,false);
    }

    public static void BuildHabitats(DioramaMesh map,Vector3 shellBed,Vector3 nest)
    {
        // Pale shells sit low along the sand. The single collectible floats above the bed.
        for(int i=0;i<9;i++)
        {
            float angle=i*2.4f;
            var at=shellBed+V(1.5f*Mathf.Cos(angle),.08f,1.1f*Mathf.Sin(angle));
            map.Oval(at,V(.28f,.09f,.21f),i%2==0?Cream:Ink("E6AE92"),12,8);
        }
        // A ring of woven roots and foliage gives the egg a recognizable nesting place.
        for(int i=0;i<12;i++)
        {
            float a=i*Mathf.PI/6, b=(i+1)*Mathf.PI/6;
            var twig=nest+V(1.2f*Mathf.Cos(a),.15f,1.05f*Mathf.Sin(a));
            map.Beam(twig,nest+V(1.2f*Mathf.Cos(b),.19f,1.05f*Mathf.Sin(b)),.12f,Ink("AC7951"));
            if(i%3==0) map.Oval(twig+V(0,.08f,0),V(.36f,.09f,.18f),Ink("88A057"),0,8);
        }

    }

    public void ShowProgress(int count)
    {
        delivered=count;
        otter.gameObject.SetActive(count>=1);
        hatchling.gameObject.SetActive(count>=3);
    }

    public void Tick(float dt,Vector3 player,int stage,bool carrying)
    {
        clock+=dt;
        bool lead=stage==0 && !carrying && (player.x>.7f || flight>0);
        float previous=flight;
        flight=Mathf.MoveTowards(flight,lead?(player.x>=4.5f || flight>.5f?1:.5f):0,dt/2.8f);
        bool flying=flight!=previous;
        float leg=flight<=.5f?flight*2:(flight-.5f)*2;
        float arc=Mathf.Sin(Mathf.PI*leg);
        Vector3 perch=flight<=.5f?Vector3.Lerp(DockPerch,RootPerch,leg):Vector3.Lerp(RootPerch,featherPerch,leg);
        bird.localPosition=perch+Vector3.up*(1.35f*arc+.035f*Mathf.Sin(clock*3));
        Vector3 heading=featherPerch-DockPerch;
        heading.y=0;
        spread=Mathf.MoveTowards(spread,flying?1:0,dt*6);
        float direction=flight<previous?-1:1;
        Vector3 tangent=flight<=.5f?RootPerch-DockPerch:featherPerch-RootPerch;
        tangent.y=0;
        Vector3 aim=flying?tangent*direction:heading;
        var gaze=Quaternion.LookRotation(aim)*Quaternion.Euler(
            flying?-direction*21*Mathf.Cos(Mathf.PI*leg):6*Mathf.Sin(clock*2.1f),
            flying?0:11*Mathf.Sin(clock*1.38f),flying?direction*14*arc:0);
        bird.localRotation=dt<=0?gaze:Quaternion.Slerp(bird.localRotation,gaze,1-Mathf.Exp(-11*dt));
        // Flick the folded wings between flights.
        float flick=Mathf.Max(0,Mathf.Sin(clock*2.7f)-.7f)*Mathf.Abs(Mathf.Sin(clock*11));
        float beat=Mathf.Lerp(-44+48*flick,13+42*Mathf.Sin(clock*19),spread);
        for(int i=0;i<wings.Length;i++)
        {
            float side=i==0?-1:1;
            wings[i].localRotation=Quaternion.Euler(9*spread*Mathf.Cos(clock*19),side*(1-spread)*54,side*beat);
        }

        if(delivered>=1)
        {
            // Swim from the shell bed into the creek and dip below its surface at the outer turn.
            bool atBed=delivered==1;
            float t=clock*(atBed?.95f:.75f);
            float span=atBed?1.8f:.65f;
            Vector3 center=atBed?shellBed-Vector3.right*span:V(5.7f,-.54f,-4);
            Vector3 offset=V(span*Mathf.Cos(t),0,.65f*Mathf.Sin(t));
            float dip=atBed?Mathf.Clamp01(20-(center.x+offset.x)):Mathf.Max(0,Mathf.Sin(2*t))*.4f;
            otter.localPosition=center+offset-Vector3.up*(1.25f*dip);
            otter.localRotation=Quaternion.LookRotation(V(-span*Mathf.Sin(t),0,.65f*Mathf.Cos(t)))*Quaternion.Euler(30*dip+6*Mathf.Sin(3*t),0,5*Mathf.Sin(4*t));
            tail.localRotation=Quaternion.Euler(9*Mathf.Sin(4*t-.64f),18*Mathf.Sin(3*t-.58f),0);
        }
        if(delivered>=3)
        {
            float t=clock*.7f;
            hatchling.localPosition=V(5.4f+.58f*Mathf.Cos(t),-.56f+.08f*Mathf.Sin(2*t),-.8f+.65f*Mathf.Sin(t));
            hatchling.localRotation=Quaternion.LookRotation(V(-.58f*Mathf.Sin(t),0,.65f*Mathf.Cos(t)));
            for(int k=0;k<2;k++)
            {
                float side=2*k-1;
                flippers[k].localRotation=Quaternion.Euler(0,side*34*Mathf.Cos(6*t),side*32*Mathf.Sin(6*t));
            }
        }
    }
}
