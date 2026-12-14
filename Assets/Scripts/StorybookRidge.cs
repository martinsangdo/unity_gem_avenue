using UnityEngine;
using static DioramaMesh;

// Connected folds give each pass a shoulder, a shaded gully and a broken snow
// or ochre line. The two ranges overlap below the skyline on every heading.
internal static class StorybookRidge
{
    // Wide drooping skirts, curling tips and lighter new growth. Keep the
    // distant tree line inexpensive, where each crown is only a few pixels.
    static readonly float[] FirY={-.68f,-.53f,-.39f,-.21f,.14f,.61f,.84f,.96f,1f};
    static readonly float[] FirRadius={0,.73f,.96f,1,.86f,.52f,.32f,.16f,0};
    static readonly float[] FarY={-.68f,-.43f,-.22f,.35f,.86f,1};
    static readonly float[] FarR={0,.91f,1,.72f,.29f,0};

    public static void FirTier(DioramaMesh m,Vector3 center,Vector3 scale,Color color,float tilt,int sides=7)
    {
        var rotation=Quaternion.Euler(0,0,tilt);
        if(sides<9)
        {
            m.Rings(center,scale,FarY,FarR,8,color,rotation);
            return;
        }
        float phase=center.x+center.z;
        var shade=Color.Lerp(color,Ink("174858"),.24f);
        var sun=Color.Lerp(color,Ink("FCF9CF"),.18f);
        m.Sculpt(20,FirY.Length,(row,a)=>{
            float h=FirY[row],r=FirRadius[row];
            float lobe=Mathf.Cos(5*a+phase+h*.85f);
            float edge=r*r*(.65f-.45f*h);
            float w=r+edge*(.082f*lobe+.05f*Mathf.Cos(3*a));
            var local=V(w*Mathf.Cos(a)+.11f*h,h-.12f*lobe*edge,w*Mathf.Sin(a));
            return (center+rotation*Vector3.Scale(scale,local),Color.Lerp(shade,sun,.42f+h*.6f+edge*lobe*.13f));
        });
    }

    public static void Build(DioramaMesh m,bool volcanic)
    {
        const int count=320;
        Vector3 center=volcanic?V(53,0,0):V(10,0,24);
        var foot=volcanic?Ink("664552"):Ink("385E67");
        var rock=volcanic?Ink("9A5442"):Ink("556187");
        var sunny=volcanic?Ink("E59555"):Ink("97ACBF");
        var crest=volcanic?Ink("F6BC79"):Ink("FFF7E4");
        var haze=volcanic?Ink("B07870"):Ink("849CC7");
        for(int layer=0;layer<2;layer++)
        {
            var points=new Vector3[count,8];
            for(int i=0;i<count;i++)
            {
                float a=i*2*Mathf.PI/count;
                float phase=a+.31f*layer;
                float x=Mathf.Cos(a),z=Mathf.Sin(a);
                float swell=.5f+.29f*Mathf.Sin(phase*7)+.21f*Mathf.Cos(phase*13);
                float ridge=Mathf.PerlinNoise(27+8*Mathf.Cos(phase),15+8*Mathf.Sin(phase));
                float cut=Mathf.PerlinNoise(11+x*12,33+z*12);
                float h=(volcanic?1:4)+layer*8+swell*10+ridge*9-5*cut;
                // Keep the rising portion beyond the low, fully extended orbit.
                float baseX=volcanic?97:53,baseZ=volcanic?56:61;
                float depth=layer*19+Mathf.Sin(a*6+layer)*4+ridge*6;
                Vector3 Sample(float r,float y)=>center+V(x*(baseX+r+depth),y,z*(baseZ+r+depth));
                points[i,0]=Sample(0,-12);
                points[i,1]=Sample(6+7*ridge,-6+layer*3+swell*4);
                points[i,2]=Sample(14+6*cut,h*.31f);
                points[i,3]=Sample(22+4*ridge,h*(.55f+.33f*cut));
                // A rounded crest rolls away behind the skyline. A second
                // shoulder breaks up the repeated sawtooth of a single strip.
                float crown=27+4*ridge;
                points[i,4]=Sample(crown-2.5f,h*(.88f+.05f*cut));
                points[i,5]=Sample(crown-1.3f,h-.46f);
                points[i,6]=Sample(crown,h);
                points[i,7]=Sample(crown+3.1f,h-2.8f);
            }
            for(int i=0;i<count;i++)
            {
                int next=(i+1)%count;
                float exposure=Mathf.Clamp01(.36f+.14f*(points[next,6].y-points[i,6].y));
                Color tone=Color.Lerp(rock,sunny,exposure);
                Color Band(int j)
                {
                    var color=j<2 ? foot : j==2 ? Color.Lerp(foot,tone,.6f) :
                        j==3 ? tone : Color.Lerp(crest,sunny,.32f*(1-exposure));
                    return Color.Lerp(color,haze,.42f*layer);
                }
                if(!volcanic && layer==0 && i%2==0 && Mathf.Sin(i*.21f)+Mathf.Cos(i*.435f)>.2f)
                {
                    // Narrow pine bands sit on the actual ledge between two folds.
                    for(int k=0;k<4;k++)
                    {
                        var tree=Vector3.Lerp(points[i,1],points[next,1],k*.25f);
                        float size=2.7f+1.2f*Mathf.Sin(i*4+k*1.9f);
                        FirTier(m,tree+Vector3.up*(size*.24f),V(.32f,.55f,.32f)*size,foot,6);
                        FirTier(m,tree+Vector3.up*(size*.62f),V(.22f,.4f,.22f)*size,Ink("507872"),6);
                    }
                }
                for(int j=0;j<7;j++)
                {
                    var a=points[i,j];var b=points[next,j];
                    var c=points[next,j+1];var d=points[i,j+1];
                    Color low=Band(j),high=Band(j+1);
                    if(!volcanic && j==1) low=Ink("41766B");

                    m.SmoothFace(a,b,c,low,low,high);
                    m.SmoothFace(a,c,d,low,high,high);
                }
            }
        }
    }
}
