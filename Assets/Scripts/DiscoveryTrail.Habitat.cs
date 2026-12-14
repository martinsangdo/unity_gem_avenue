using UnityEngine;
using static DioramaMesh;

internal sealed partial class DiscoveryTrail
{
    void BuildHabitat()
    {
        if(level==6)
        {
            // Low willow shoots and gravel bars keep the two moorings in view.
            for(int i=0;i<20;i++)
            {
                float angle=i*2.40f;
                Vector3 bank=i%2==0 ? P(-8.6f,14) : P(11,14.7f);
                Vector3 at=bank+P(Mathf.Cos(angle)*1.4f,Mathf.Sin(angle)*1.6f);
                StorybookStone.Build(scenery,at,V(.15f+i%3*.09f,.10f,.20f),Ink(i%2==0?"BBB29B":"989484"));
                if(i%3!=0) continue;
                for(int shoot=0;shoot<4;shoot++)
                {
                    Vector3 tip=at+V(.22f*Mathf.Sin(shoot*2),.45f+shoot*.08f,.22f*Mathf.Cos(shoot*2));
                    scenery.Beam(at,tip,.031f,Ink("9D8850"));
                    scenery.Oval(tip,V(.08f,.2f,.09f),Ink("9FBD65"),shoot*13);
                }
            }
        }
        else if(level==7)
        {
            Skyline(true);
            // A weather hut and a low specimen bench ground the blue arch at the field station.
            Vector3 hut=P(-2.6f,-1.5f);
            SnowLodge(hut,1);
            for(int i=0;i<16;i++)
            {
                Vector3 at=Ground(P(-7.7f+.25f*Mathf.Sin(i*2.4f),12.3f+i*.16f));
                StorybookStone.Build(scenery,at,V(.16f+i%3*.14f,.12f+i%2*.12f,.25f),Ink("788796"));
            }
            // Stunted spruce at the field station and on the outside of the western bend.
            foreach(var site in new[]{P(-3.95f,-1.6f),P(3.7f,-1.3f),P(2.96f,-2.57f),P(-9.84f,8),P(-9.38f,10.22f)})
            {
                float height=1.63f+.44f*Mathf.Sin(site.x*4);
                var basePoint=Ground(site)-Vector3.up*.14f;
                scenery.Beam(basePoint,basePoint+Vector3.up*height*.67f,.106f,RootWood,6);
                for(int j=0;j<3;j++)
                {
                    float span=height*(.36f-.063f*j);
                    var tier=basePoint+V(.046f*j,height*(.44f+j*.23f),0);
                    var radii=V(span,.265f*height,span*.92f);
                    StorybookRidge.FirTier(scenery,tier,radii,Ink("386563"),-5,14);
                    StorybookRidge.FirTier(scenery,tier+Vector3.up*.103f,radii*.95f,Ink("E3F3F6"),-5,14);
                }
            }
            Vector3 ledge=Ground(finds[2]+P(.95f,.65f));
            StorybookStone.Build(scenery,ledge+Vector3.up*.42f,V(1.4f,.67f,.62f),Ink("78808A"),-8);
            Leaf(scenery,ledge+V(-.02f,.56f,-.61f),.9f);
        }
        else
        {
            Skyline(false);
            // An interrupted limestone rim frames the daylight opening above the stage.
            for(int i=0;i<9;i++)
            {
                float a=Mathf.Lerp(.15f,Mathf.PI-.15f,i/8f);
                Vector3 at=P(4.8f*Mathf.Cos(a),-2.7f-1.85f*Mathf.Sin(a));
                float h=.9f+1.4f*Mathf.Sin(a);
                StorybookStone.Build(scenery,at+V(0,h*.41f,0),V(1.15f,h*.59f,.78f),Ink("9E90A2"),-7+i%3*6);
                scenery.Oval(at+V(0,h*.92f,0),V(1.02f,.19f,.72f),Ink("B9ADA8"),0,16);
                var shelf=at+V(0,h+.045f,0);
                StorybookPlants.Rosette(scenery,shelf,a,.94f,Ink("426376"),Ink("91D4B8"));
                if(i%2==0) Flower(scenery,shelf);
            }
            for(int i=0;i<13;i++)
            {
                float a=i*2.4f;
                Vector3 at=P(-10+1.5f*Mathf.Cos(a),13.45f+.74f*Mathf.Sin(a));
                StorybookStone.Build(scenery,at,V(.24f,.14f,.21f),Ink(i%2==0?"A7A2B0":"797282"),12);
            }
            // Pale star-shaped blooms at sheltered path margins below the sinkhole.
            for(int i=0;i<48;i++)
            {
                float a=i*2.4f;
                var at=P(11*Mathf.Cos(a),10+9*Mathf.Sin(a));
                float edge=Edge(at);
                if(edge>-.19f || edge<-.82f || at.z<3) continue;
                StorybookPlants.Rosette(scenery,at,a,.73f,Ink("415775"),Ink("80C8CC"));
                var bloom=at+V(.1f,.46f,.04f);
                scenery.Beam(at,bloom,.032f,Ink("80C8CC"),5);
                StorybookPlants.Blossom(scenery,bloom,.27f,a,Ink("E8C0F2"));
            }
            Vector3 windHole=finds[1]+P(0,.9f);
            scenery.Disc(windHole+Vector3.up*.035f,V(.63f,.045f,.43f),Ink("3C4055"),12);
            scenery.Disc(windHole+Vector3.up*.08f,V(.40f,.02f,.25f),Ink("252C39"),12);
        }
    }

}
