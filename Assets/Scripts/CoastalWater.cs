using UnityEngine;
using static DioramaMesh;

// Sample the same seabed the player sees. Red stores relative depth around the
// waterline, green distinguishes the two coasts. No camera depth pass needed.
internal static class CoastalWater
{
    public static void Build(Transform parent,bool harbor)
    {
        float y=harbor?-1.7f:TidalCoast.WaterY;
        int west=harbor?-32:-35, east=harbor?32:77;
        int south=harbor?-19:-30, north=harbor?31:30;
        int width=east-west+3;
        var previous=new Color[width];
        var current=new Color[width];
        var ocean=new DioramaMesh();
        float X(int i)=>i==0?west-260:i==width-1?east+260:west+i-1;
        float lastZ=south-260;
        for(int row=south-1;row<=north+1;row++)
        {
            float z=row<south?south-260:row>north?north+260:row;
            for(int i=0;i<width;i++)
            {
                float x=X(i);
                float bed=harbor?HarborLandscape.Height(x,z):TidalCoast.Height(x,z);
                float depth=(y-bed)/(harbor?.44f:.76f);
                current[i]=new Color(Mathf.Clamp01(.5f+.5f*depth),harbor?1:0,0);
                if(i==0 || row<south) continue;
                Vector3 a=V(X(i-1),y,lastZ), b=V(x,y,lastZ), c=V(X(i-1),y,z), d=V(x,y,z);
                ocean.SmoothFace(a,c,d,previous[i-1],current[i-1],current[i]);
                ocean.SmoothFace(a,d,b,previous[i-1],current[i],previous[i]);
            }
            (current,previous)=(previous,current);
            lastZ=z;
        }
        ocean.Finish(harbor?"Harbor water":"Tidal water",Resources.Load<Material>("TidalWater"),parent);
    }
}
