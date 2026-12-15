using UnityEngine;
using static DioramaMesh;

internal sealed class CourierClothes
{
    readonly Transform model, hat;
    readonly Transform[] moving=new Transform[2];
    readonly int style;

    public CourierClothes(int outfit,Material mat,Transform parent,Transform[] legs=null,Transform head=null)
    {
        style=outfit;
        var cloth=new DioramaMesh();
        var crown=new DioramaMesh();
        var yellow=Ink("FFDB4B"); var green=Ink("317A58"); var blue=Ink("3471AA");
        var red=Ink("EF514B"); var purple=Ink("8651AB"); var mint=Ink("BCECA5");
        if(style==1)
        {
            crown.Oval(V(0,2.045f,.025f),V(.643f,.063f,.613f),yellow,0,28);
            crown.Oval(V(0,2.135f,0),V(.493f,.302f,.463f),yellow,0,24);
            crown.Disc(V(0,2.138f,0),V(.497f,.042f,.47f),blue,28);
            cloth.Profile(Color.white,24,(.765f,.352f,.25f,0),(.82f,.388f,.276f,0),
                (1.20f,.39f,.278f,0),(1.29f,.363f,.251f,0),(1.325f,.309f,.216f,0));
            for(int i=0;i<3;i++)
            {
                float y=.91f+i*.155f;
                cloth.Profile(blue,24,(y-.034f,.39f,.282f,0),(y,.397f,.286f,0),(y+.034f,.39f,.282f,0));
            }
            cloth.Oval(V(0,.897f,.237f),V(.257f,.128f,.088f),green,0,18);
            cloth.Oval(V(0,.93f,.32f),V(.038f,.038f,.014f),yellow);
        }
        else if(style==2)
        {
            crown.Oval(V(0,2.112f,0),V(.503f,.334f,.474f),red,0,24);
            crown.Profile(red,28,(2f,.452f,.421f,0),(2.044f,.507f,.482f,0),(2.111f,.497f,.468f,0));
            crown.Oval(V(0,2.462f,0),V(.135f,.14f,.135f),Color.white);
            cloth.Profile(blue,24,(.699f,.332f,.24f,0),(.76f,.398f,.29f,0),
                (.94f,.423f,.311f,0),(1.18f,.407f,.304f,0),(1.31f,.356f,.26f,0),(1.38f,.27f,.18f,0));
            cloth.Oval(V(0,1.356f,0),V(.385f,.12f,.296f),red,0,22);
            for(int i=0;i<3;i++)
                cloth.Oval(V(0,.86f+i*.147f,.303f),V(.036f,.036f,.024f),yellow);
        }
        else
        {
            cloth.Point(V(0,.99f,-.22f),V(.51f,.45f,.26f),purple);
            for(int side=-1;side<=1;side+=2)
            {
                var tip=V(side*.424f,2.596f,.07f);
                crown.Beam(V(side*.224f,2.169f,0),tip,.038f,purple);
                crown.Oval(tip,V(.09f,.095f,.09f),mint);
            }
        }
        hat=crown.Finish("Outfit hat",mat,head ? head : parent);
        model=cloth.Finish("Courier outfit",mat,parent);
        for(int i=0;i<2;i++)
        {
            int side=i*2-1;
            var detail=new DioramaMesh();
            if(style==1) detail.SoftBox(V(0,-.33f,.014f),V(.31f,.60f,.38f),green,.115f);
            else if(style==2) detail.SoftBox(V(0,-.21f,0),V(.13f,.46f,.06f),red,.025f);
            else detail.Oval(V(side*.24f,.14f,0),V(.31f,.49f,.075f),mint,-side*29);
            moving[i]=detail.Finish("Outfit detail",mat,style==1 && legs!=null ? legs[i] : model);
            moving[i].localPosition=style==1 ? (legs==null ? V(side*.175f,.72f,0) : Vector3.zero) :
                style==2 ? V(side*.12f,1.34f,-.34f) : V(side*.16f,1.08f,-.37f);
        }
    }

    public void Show(bool visible)
    {
        model.gameObject.SetActive(visible);
        hat.gameObject.SetActive(visible);
        foreach(var part in moving) part.gameObject.SetActive(visible);
    }

    public void Animate(float effort,float stride)
    {
        if(style==1) return;
        for(int i=0;i<2;i++)
            moving[i].localRotation=style==2 ? Quaternion.Euler(20+effort*52+8*Mathf.Sin(stride+i),0,0) :
                Quaternion.Euler(0,(2*i-1)*(48-36*effort+6*Mathf.Sin(stride)),0);
    }
}
