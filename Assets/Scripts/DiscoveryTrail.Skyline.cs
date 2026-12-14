using UnityEngine;
using static DioramaMesh;

internal sealed partial class DiscoveryTrail
{
    // The two basins have different profiles. Snow settles on long shoulders,
    // while the cavern wall folds back over the floor in limestone curtains.
    void Skyline(bool snow)
    {
        const int samples=320;
        for(int layer=0;layer<2;layer++)
        {
            bool far=layer==0;
            Color baseTint=Ink(snow ? (far?"7098B9":"486A8A") : (far?"393157":"302847"));
            Color middle=Ink(snow ? (far?"96B1CB":"779AB3") : (far?"574B7F":"574573"));
            Color rim=Ink(snow ? (far?"F8F5FF":"D1EBF5") : (far?"8870A4":"70608D"));
            Vector3 Point(int i,int band)
            {
                float a=(i%samples)*(Mathf.PI*2/samples);
                float x=Mathf.Cos(a),z=Mathf.Sin(a);
                float fold=Mathf.PerlinNoise(26+x*5+layer*8,29+z*5);
                float chip=Mathf.PerlinNoise(5+x*12,12+z*12);
                float flute=Mathf.Sin(27*a+2*fold);
                float r=(far?76:55)+7*fold+3*chip;
                float h;
                if(snow)
                {
                    h=far ? 5+19*fold+6*chip : 2+7*fold+2*chip;
                    r+=band*3.6f+flute;
                }
                else
                {
                    h=far ? 32+8*fold : 4+10*fold+4*chip;
                    r+=flute*2+(band==1?3:band==3?-1:0);
                }
                float t=band==0?0:band==1?.23f:band==2?.26f+.47f*chip:1;
                return V(r*x,-2.3f+h*t,10+r*z);
            }
            for(int i=0;i<samples;i++)
            {
                var a=Point(i,0);var b=Point(i+1,0);
                if(i%10==0)
                {
                    // Overlapping rounded shoulders break up the distant rim.
                    var top=Point(i,3);
                    var shoulder=Vector3.Lerp(a,top,.81f);
                    float height=top.y-shoulder.y+1.65f;
                    StorybookStone.Build(scenery,shoulder,V(6.4f,height,5.8f),Color.Lerp(middle,rim,.4f));
                    if(snow) scenery.Oval(shoulder+Vector3.up*(height*.78f),V(4.8f,height*.38f,4.1f),rim,0,16);
                }
                for(int j=1;j<=3;j++)
                {
                    var c=Point(i,j);var d=Point(i+1,j);
                    Color low=j==1?baseTint:j==3 && snow?rim:middle;
                    Color high=j==3?rim:middle;
                    scenery.SmoothFace(a,b,c,low,low,high);
                    scenery.SmoothFace(b,d,c,low,high,high);
                    a=c;b=d;
                }
            }
        }
    }

    void SnowLodge(Vector3 at,float size)
    {
        var wall=Ink("A55838");var timber=Ink("6B3A34");var snow=Ink("EDF7FB");
        scenery.SoftBox(at+V(0,.68f,0)*size,V(1.96f,1.4f,1.54f)*size,wall,.19f*size);
        scenery.SoftBox(at+V(.57f,1.82f,.23f)*size,V(.31f,1.12f,.32f)*size,timber,.065f*size);
        scenery.SoftBox(at+V(.57f,2.39f,.23f)*size,V(.42f,.17f,.42f)*size,snow,.07f*size);
        for(int s=-1;s<=1;s+=2)
        {
            var roof=at+V(s*.59f,1.77f,0)*size;
            var tilt=Quaternion.Euler(0,0,-s*36);
            scenery.SoftBox(roof,V(1.53f,.19f,2.08f)*size,timber,.088f*size,tilt);
            scenery.SoftBox(roof+Vector3.up*.16f*size,V(1.55f,.2f,2.12f)*size,snow,.095f*size,tilt);
            for(int j=-2;j<=2;j++)
                scenery.Oval(at+V(s*1.18f,1.51f,j*.4f)*size,V(.17f,.135f,.265f)*size,snow,0,10);
            // Soft drifts sag from the ridge and a round attic window faces both trails.
            scenery.Oval(at+V(0,2.29f,s*.53f)*size,V(.29f,.18f,.63f)*size,snow);
            var attic=at+V(0,1.62f,s*.817f)*size;
            Loop(scenery,attic,.185f*size,.048f*size,timber,false);
            scenery.Oval(attic,V(.16f,.16f,.032f)*size,Ink("FFDD83"));
            var front=at+V(0,1.36f,s*.766f)*size;
            scenery.Face(front+Vector3.left*size*s,front+Vector3.right*size*s,front+Vector3.up*.78f*size,wall);
            scenery.SoftBox(at+V(.44f,.55f,s*.78f)*size,V(.48f,1.1f,.06f)*size,timber,.065f*size);
            scenery.Oval(at+V(.44f,1.04f,s*.79f)*size,V(.24f,.25f,.04f)*size,timber);
            scenery.Oval(at+V(.59f,.55f,s*.83f)*size,Vector3.one*.055f*size,HoneyWood);
            scenery.SoftBox(at+V(-.4f,.79f,s*.85f)*size,V(.68f,.06f,.06f)*size,timber,.025f*size);
            scenery.SoftBox(at+V(-.4f,.48f,s*.88f)*size,V(.81f,.11f,.25f)*size,snow,.05f*size);
            scenery.SoftBox(at+V(-.4f,.82f,s*.79f)*size,V(.62f,.54f,.07f)*size,Ink("FFD57C"),.03f*size);
            scenery.SoftBox(at+V(-.4f,.82f,s*.84f)*size,V(.07f,.58f,.05f)*size,timber,.065f*size);
        }
    }

    void SnowFir(Vector3 foot,float height,int seed)
    {
        scenery.Beam(foot-Vector3.up*.32f,foot+Vector3.up*height*.8f,height*.052f,RootWood,6);
        for(int j=0;j<4;j++)
        {
            float radius=height*(.285f-j*.048f);
            var center=foot+V(j*.014f,height*(.31f+.175f*j),0);
            float tilt=6*Mathf.Sin(seed*.85f);
            var scale=V(radius,.19f*height,radius*.93f);
            StorybookRidge.FirTier(scenery,center,scale,Ink(j<2?"24616B":"368583"),tilt,9);
            StorybookRidge.FirTier(scenery,center+Vector3.up*(height*.054f),scale*.92f,Ink("E1F4FF"),tilt,9);
        }
    }

    void MoonGarden(Vector3 foot,float size,int seed)
    {
        var stone=Ink("554E7D");
        StorybookStone.Build(scenery,foot,V(2.6f,.92f,1.84f)*size,stone);
        StorybookPlants.Rosette(scenery,foot+Vector3.up*size*.68f,seed,size*2.2f,Ink("314065"),Ink("499991"),7);
        for(int j=0;j<2+seed%4;j++)
        {
            float angle=seed+j*2.4f;
            var basePoint=foot+V(1.36f*Mathf.Cos(angle),.61f,1.03f*Mathf.Sin(angle))*size;
            float h=(.74f+.33f*(j%3))*size;
            var head=basePoint+V(.28f*Mathf.Sin(angle),h,0);
            scenery.Beam(basePoint,head,.13f*size,Ink("9D85B3"),6);
            scenery.Oval(head,V(.71f,.31f,.66f)*size,j%2==0?Ink("65C5C3"):Ink("C08BD0"),j*7-10,9);
            scenery.Oval(head+Vector3.up*.18f*size,V(.43f,.14f,.37f)*size,Ink("A6E1D8"),0,8);
        }
    }
}
