using UnityEngine;
using static DioramaMesh;

// The cliff tops and movement share footprints. A gust sends the courier to a lower
// shelf with a ramp back to the trail. Only a collision with a charging ram costs an egg.
internal sealed class CliffTrail : ExpeditionMap
{
    static readonly Color Shale=Ink("697789"), Ochre=Ink("C29766"), Moss=Ink("A4B678"),
        Straw=Ink("E7C67F"), Cream=Ink("F6E7CB"), Dark=Ink("4E424B"), Rust=Ink("C86846");
    static readonly Rect[] Terraces={
        new Rect(-3,-3,8,6), new Rect(4,-1.5f,9,3), new Rect(12,-3,8,17),
        new Rect(5,10,8,3), new Rect(1,9,5,14)
    };
    static readonly Vector3[] Eggs={V(17,0,0), V(17,0,12), V(3,0,21)};
    static readonly Vector3 Nest=V(1.5f,0,1.6f);
    readonly Transform[] grasses=new Transform[8], chicks=new Transform[3], rams=new Transform[2],
        ramTracks=new Transform[2], pikas=new Transform[2];
    readonly Transform glider, basket;
    static readonly Vector3[] RamOrigins={V(13,0,6), V(1.4f,0,16)};
    static readonly float[] RamDistances={6,4};
    const float Cycle=7.8f, WindWarning=2f, GustStart=3.6f, GustEnd=4.9f;
    readonly TrailSignal[] windSigns=new TrailSignal[2], ramSigns=new TrailSignal[2];
    float elapsed, slideTime;
    Vector3 slideStart, slideEnd;

    public CliffTrail(Material material, Transform root) : base(material,root)
    {
        var land=new DioramaMesh();
        land.Block(V(7,-6,9),V(110,.6f,90),Ink("B3CBD2"));
        foreach(Rect terrace in Terraces) BuildLedge(land,terrace,0,Moss);
        for(int i=0;i<2;i++)
        {
            float z=i==0?0:11.5f;
            windSigns[i]=TrailSignal.Create("Wind crossing sign",material,root,V(8.7f,0,z-1.55f));
            windSigns[i].Show(true);
            BuildLedge(land,new Rect(4,z-5,9,2),-.65f,Ochre);
            float rampX=i==0?4.5f:12.5f;
            for(int step=0;step<6;step++)
                BuildLedge(land,new Rect(rampX-.75f,z-3.4f+step*.36f,1.5f,.42f),
                    -.65f+step*.13f,Straw);
            for(int j=0;j<4;j++)
            {
                var tuft=new DioramaMesh();
                for(int blade=0;blade<4;blade++)
                    tuft.Beam(V((blade-1.5f)*.13f,0,0),V((blade-1.5f)*.23f,.7f,0),.065f,Straw,4);
                tuft.Beam(V(0,0,0),V(0,1.4f,0),.055f,Dark);
                tuft.Block(V(0,1.25f,-.24f),V(.07f,.31f,.48f),Rust);
                var grass=tuft.Finish("Wind grass and pennant",material,root);
                grass.localPosition=V(5.5f+j*2,0,z+1.3f);
                grasses[i*4+j]=grass;
            }
        }
        for(int i=0;i<3;i++)
        {
            land.Disc(Eggs[i]+V(0,.03f,0),V(1.18f,.055f,.96f),Ochre,12);
            for(int j=0;j<7;j++)
            {
                float a=j*2*Mathf.PI/7;
                land.Oval(Eggs[i]+V(Mathf.Cos(a)*.96f,.11f,Mathf.Sin(a)*.8f),V(.34f,.13f,.24f),Straw,0,6);
            }
        }
        // A brass telescope marks home from the lower saddle.
        Vector3 scope=V(-1.6f,0,1.8f);
        land.Disc(scope+V(0,.4f,0),V(.8f,.4f,.8f),Shale);
        land.Beam(scope+V(0,.8f,0),scope+V(0,2.1f,0),.16f,Dark);
        land.Beam(scope+V(-.6f,1.72f,0),scope+V(.8f,2.45f,0),.27f,Straw);
        land.Oval(scope+V(.8f,2.45f,0),V(.24f,.3f,.31f),Ink("80BBC8"));
        land.Disc(Nest+V(0,.09f,0),V(1.2f,.14f,.94f),Straw,12);
        // Shelter stones sit outside the walkable lane, framing safe waiting points.
        foreach(var rock in new[]{V(4.5f,0,2.7f),V(13,0,-2.7f),V(4,0,9.2f),V(1.1f,0,13)})
            land.Oval(rock+Vector3.up*.61f,V(.73f,1.04f,.57f),Shale,-12,7);
        land.Finish("Windward switchbacks and observatory",material,root);

        for(int i=0;i<rams.Length;i++)
        {
            ramSigns[i]=TrailSignal.Create("Ram crossing sign",material,root,RamOrigins[i]+V(RamDistances[i]+.3f,0,0));
            ramSigns[i].gameObject.SetActive(false);
            rams[i]=BuildRam(material,root);
            var warning=new DioramaMesh();
            for(int j=0;j<7;j++)
                warning.Block(V(RamDistances[i]*j/6f,.055f,0),V(.37f,.055f,.62f),Rust);
            ramTracks[i]=warning.Finish("Ram hoof marks",material,root);
            ramTracks[i].localPosition=RamOrigins[i];
            rams[i].gameObject.SetActive(false);
            ramTracks[i].gameObject.SetActive(false);

            var pika=new DioramaMesh();
            pika.Oval(V(0,.25f,0),V(.32f,.26f,.22f),Ochre);
            pika.Oval(V(.23f,.46f,0),V(.2f,.18f,.16f),Ochre);
            for(int side=-1;side<=1;side+=2)
            {
                pika.Oval(V(.18f,.63f,side*.09f),V(.085f,.13f,.065f),Cream);
                pika.Oval(V(.34f,.49f,side*.12f),V(.038f,.04f,.035f),Dark);
            }
            pikas[i]=pika.Finish("Lookout pika",material,root);
        }
        var flight=new DioramaMesh();
        flight.Oval(V(0,0,0),V(.28f,.26f,.66f),Dark);
        flight.Oval(V(0,.12f,.59f),V(.2f,.2f,.24f),Rust);
        for(int side=-1;side<=1;side+=2)
        {
            flight.Beam(V(side*.18f,.03f,0),V(side*1.1f,.24f,0),.21f,Dark,5);
            flight.Beam(V(side*1.1f,.24f,0),V(side*1.85f,.17f,-.26f),.14f,Cream,5);
        }
        glider=flight.Finish("Soaring condor",material,root);
        var woven=new DioramaMesh();
        woven.Disc(V(0,.22f,0),V(.42f,.19f,.3f),Ochre,9);
        woven.Disc(V(0,.39f,0),V(.46f,.04f,.34f),Straw,9);
        woven.Disc(V(0,.437f,0),V(.35f,.013f,.25f),Dark,9);
        basket=woven.Finish("Empty wind basket",material,root);
        for(int i=0;i<chicks.Length;i++)
        {
            var chick=new DioramaMesh();
            chick.Oval(V(0,.25f,0),V(.28f,.3f,.23f),Cream);
            chick.Oval(V(0,.54f,.11f),V(.22f,.2f,.2f),Shale);
            chick.Oval(V(0,.5f,.29f),V(.09f,.07f,.13f),Ochre);
            for(int s=-1;s<=1;s+=2)
                chick.Oval(V(s*.13f,.57f,.24f),V(.04f,.04f,.04f),Dark);
            chicks[i]=chick.Finish("Rescued condor chick",material,root);
            chicks[i].localPosition=Nest+V((i-1)*.62f,.15f,(i%2)*.34f);
        }
        ShowProgress(0);
    }

    static void BuildLedge(DioramaMesh mesh,Rect footprint,float top,Color surface)
    {
        float x=footprint.center.x,z=footprint.center.y;
        mesh.Block(V(x,top-2.1f,z),V(footprint.width,4.04f,footprint.height),Shale);
        mesh.Block(V(x,top-.035f,z),V(footprint.width,.08f,footprint.height),surface);
    }

    static Transform BuildRam(Material material,Transform root)
    {
        var m=new DioramaMesh();
        m.Oval(V(0,.69f,0),V(.82f,.51f,.41f),Cream);
        m.Oval(V(.69f,.94f,0),V(.37f,.38f,.28f),Ochre);
        for(int s=-1;s<=1;s+=2)
        {
            m.Oval(V(.81f,1.02f,s*.23f),V(.06f,.065f,.045f),Dark);
            m.Beam(V(.68f,1.24f,s*.15f),V(.45f,1.38f,s*.38f),.13f,Dark);
            m.Beam(V(.45f,1.38f,s*.38f),V(.37f,1.11f,s*.43f),.1f,Dark);
            m.Beam(V(.37f,1.11f,s*.43f),V(.53f,1.07f,s*.43f),.07f,Dark);
            for(int l=-1;l<=1;l+=2)
                m.Beam(V(l*.45f,.45f,s*.24f),V(l*.48f,.09f,s*.25f),.11f,Dark);
        }
        return m.Finish("Windward ram",material,root);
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
        if(carrying) return "Bring the egg to the telescope nest. Wait for the flags to settle.";
        if(stage==0) return "Find the first egg over the windy bridge. Watch the flags!";
        if(stage==1) return "Follow the bend. Wait for the ram to run past.";
        return "Cross the second bridge. Rest by the rocks before the last ram.";
    }

    static bool In(Rect rect,Vector3 p)=>rect.Contains(new Vector2(p.x,p.z));
    static bool Walkable(Vector3 p)
    {
        foreach(Rect terrace in Terraces) if(In(terrace,p)) return true;
        for(int i=0;i<2;i++)
        {
            float z=i==0?0:11.5f, rampX=i==0?4.5f:12.5f;
            if(In(new Rect(4,z-5,9,2),p) || In(new Rect(rampX-.75f,z-3.4f,1.5f,2.3f),p)) return true;
        }
        return false;
    }

    static float GroundHeight(Vector3 p)
    {
        foreach(Rect terrace in Terraces) if(In(terrace,p)) return 0;
        float z=p.z>3?11.5f:0;
        return -.65f*(1-Mathf.InverseLerp(z-3.4f,z-1.5f,p.z));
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
        elapsed+=dt;
        float phase=elapsed%Cycle;
        bool gust=phase>=GustStart && phase<GustEnd;
        foreach(var sign in windSigns) sign.Show(phase<WindWarning || phase>=GustEnd);
        if(slideTime>0)
        {
            // Keep the last interpolation step alive for Move, even on a slow frame.
            if(slideTime<=.001f) slideTime=0;
            else slideTime=Mathf.Max(.001f,slideTime-dt);
        }
        if(slideTime==0 && gust && pos.x>5.5f && pos.x<12 && (Mathf.Abs(pos.z)<1.5f || Mathf.Abs(pos.z-11.5f)<1.5f))
        {
            slideTime=.48f;
            slideStart=pos;
            slideEnd=V(pos.x,-.65f,pos.z>5?7.5f:-4);
        }
        float bend=gust?64:phase>=WindWarning && phase<GustStart?Mathf.Lerp(6,48,(phase-WindWarning)/(GustStart-WindWarning)):6;
        for(int i=0;i<grasses.Length;i++) grasses[i].localRotation=Quaternion.Euler(-bend,0,0);
        float sweep=Mathf.Clamp01((phase-GustStart)/.9f);
        basket.localPosition=V(8.6f,.05f+.28f*Mathf.Sin(sweep*Mathf.PI),1-sweep*5);
        basket.gameObject.SetActive(phase<GustEnd+.7f);
        glider.localPosition=V(10+Mathf.Cos(elapsed*.2f)*7,4.8f,9+Mathf.Sin(elapsed*.2f)*5);
        glider.localRotation=Quaternion.Euler(0,-elapsed*.2f*Mathf.Rad2Deg,12);
        for(int i=0;i<pikas.Length;i++)
        {
            float peek=Mathf.Clamp01((Mathf.Sin(elapsed*1.2f+i*2)+.4f)*2);
            pikas[i].localPosition=(i==0?V(4.3f,.02f,2.3f):V(3.4f,.02f,13))+V(.4f*peek,-.43f*(1-peek),0);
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
            rams[i].localPosition=target+Vector3.up*(paw?.09f*Mathf.Abs(Mathf.Sin(t*17)):0);
            rams[i].localRotation=Quaternion.Euler(0,t>=4.65f && t<5.95f?180:0,paw?-12:0);
            if(charge && carrying && (target-pos).sqrMagnitude<1.05f) hit=true;
        }
        return hit;
    }
}
