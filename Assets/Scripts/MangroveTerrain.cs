using UnityEngine;
using static DioramaMesh;

// Shared triangle surface for the bank mesh, walking height and grounded vegetation.
internal static class MangroveTerrain
{
    const float West=-8, South=-15, Step=.5f;
    const int Columns=105, Rows=75;
    static readonly float[] Left={-4,8,20,32}, Right={4,15,27,40};
    static readonly float[] Crossings={2,-3,4};
    static readonly float[,] elevations=new float[Columns,Rows], distances=new float[Columns,Rows];
    static readonly Color mud=Ink("79654C"), silt=Ink("A49566"), sand=Ink("CABA85"),
        sedge=Ink("8FA664"), grove=Ink("658953");

    static MangroveTerrain()
    {
        for(int z=0;z<Rows;z++)
            for(int x=0;x<Columns;x++)
            {
                float px=West+x*Step,pz=South+z*Step;
                distances[x,z]=ShoreDistance(px,pz);
                elevations[x,z]=Elevation(px,pz,distances[x,z]);
            }
    }

    static float Ramp(float lo,float hi,float v)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(lo,hi,v));

    // Each bank has independent tidal cuts. The solid edges meet the exact crossing ends.
    static float Bend(float z,int edge,float landing)
    {
        float tide=.76f*Mathf.Sin(z*.46f+edge*1.57f)+.43f*Mathf.Cos(z*.81f-edge*.88f);
        float anchor=Ramp(1.8f,4.8f,Mathf.Abs(z-landing))*Ramp(.3f,2.1f,Mathf.Abs(z));
        return tide*anchor;
    }

    static float ShoreDistance(float x,float z)
    {
        float best=-100;
        for(int bank=0;bank<4;bank++)
        {
            float left=Left[bank]+Bend(z,bank*2,Crossings[Mathf.Max(0,bank-1)]);
            float right=Right[bank]+Bend(z,bank*2+1,Crossings[Mathf.Min(2,bank)]);
            float center=(left+right)*.5f;
            float half=(right-left)*.5f;
            float across=(x-center)/half;
            // Narrow the ends into asymmetrical points, with the banks ending at different depths.
            float endTaper=1.7f*Mathf.Pow(Mathf.Abs(across),2);
            float south=-10.8f+.8f*Mathf.Sin(.62f*x+bank)+endTaper;
            float north=11.1f+1.1f*Mathf.Sin(.57f*x-bank*2)-endTaper;
            float d=Mathf.Min(Mathf.Min(x-left,right-x),Mathf.Min(z-south,north-z));
            best=Mathf.Max(best,d);
        }
        return z>6 ? Mathf.Max(best,1.6f-ScenicTrail.Distance(3,x,z)) : best;
    }

    static float Elevation(float x,float z,float shore)
    {
        if(shore<0)
        {
            float bed=Mathf.Lerp(-1.38f,.015f,Ramp(-1.45f,0,shore));
            if(x>27 && x<32)
            {
                float ford=-.79f*Mathf.Sin((x-27)/5*Mathf.PI);
                float shelf=1-Ramp(1.05f,1.95f,Mathf.Abs(z-4));
                bed=Mathf.Lerp(bed,ford,shelf);
            }
            return bed;
        }
        float relief=.64f+.32f*Mathf.Sin(.42f*x+.21f*z)+.19f*Mathf.Cos(.71f*z-.18f*x);
        float height=.015f+Ramp(.04f,2.7f,shore)*relief;
        // Keep the dock and the occupied exhibit beds level. The walking trails climb between them.
        float reliefMask=Ramp(2.3f,4.4f,new Vector2(x,z).magnitude);
        reliefMask*=Ramp(1.65f,3.6f,new Vector2(x-11,z-4).magnitude);
        reliefMask*=Ramp(1.95f,3.7f,new Vector2(x-23,z+5).magnitude);
        reliefMask*=Ramp(1.8f,3.6f,new Vector2(x-37,z-6).magnitude);
        return height*reliefMask;
    }

    public static bool OnBank(float x,float z)=>Sample(distances,x,z)>=-.0001f;

    public static float Height(float x,float z)=>Sample(elevations,x,z);

    static float Sample(float[,] surface,float x,float z)
    {
        float col=Mathf.Clamp((x-West)/Step,0,Columns-1),row=Mathf.Clamp((z-South)/Step,0,Rows-1);
        int i=Mathf.Min((int)col,Columns-2),j=Mathf.Min((int)row,Rows-2);
        float u=col-i,v=row-j;
        float a=surface[i,j],d=surface[i+1,j+1];
        return v>u ? a+(surface[i,j+1]-a)*(v-u)+(d-a)*u :
                     a+(surface[i+1,j]-a)*(u-v)+(d-a)*v;
    }

    static Color GroundColor(float x,float z,float height,float distance)
    {
        float patches=Mathf.Sin(.61f*x+.32f*z)*.5f+Mathf.Sin(.42f*z-.29f*x)*.35f;
        Color wet=Color.Lerp(mud,silt,Ramp(-.94f,.06f,distance+.12f*patches));
        Color dry=Color.Lerp(sand,sedge,Ramp(.42f,2.3f,distance+.62f*patches));
        dry=Color.Lerp(dry,grove,Ramp(.15f,1.1f,height+.16f*patches)*.83f);
        // A soft band of damp sand describes the rounded bank beside each landing.
        float lip=1-Ramp(.03f,.56f,Mathf.Abs(distance-.18f+.09f*patches));
        Color bank=Color.Lerp(wet,dry,Ramp(-.14f,.86f,distance+.14f*patches));
        return Color.Lerp(bank,sand,.44f*lip);
    }

    public static void Backdrop(DioramaMesh m)
    {
        CoastalHorizon.Build(m,CoastalHorizon.Habitat.Estuary);
        // Disconnected forest cays are visible across open water, outside the playable banks.
        Vector2[] centers={new(-11,24),new(3,-23),new(18,27),new(36,-26),new(48,20),new(57,-18)};
        for(int island=0;island<centers.Length;island++)
        {
            Vector2 center=centers[island];
            float width=5.4f+(island%3)*1.5f,depth=3.6f+island%2;
            Vector3 Ring(int i,float radius,float y)
            {
                float angle=(i%36)*2*Mathf.PI/36;
                float bend=1+.14f*Mathf.Sin(angle*3+island)+.07f*Mathf.Cos(angle*5);
                return V(center.x+width*bend*radius*Mathf.Cos(angle),y,
                         center.y+depth*bend*radius*Mathf.Sin(angle));
            }
            var peak=V(center.x,.86f,center.y);
            for(int i=0;i<36;i++)
            {
                Vector3 a=Ring(i,1,-1.12f),b=Ring(i+1,1,-1.12f);
                Vector3 c=Ring(i,.65f,.29f),d=Ring(i+1,.65f,.29f);
                m.SmoothFace(a,c,b,mud,sedge,mud); m.SmoothFace(b,c,d,mud,sedge,sedge);
                m.SmoothFace(c,peak,d,sedge,grove,sedge);
            }
            for(int j=0;j<3+island%3;j++)
            {
                Vector3 foot=Ring((j*5+island)*2,.19f+j*.045f,0);
                foot.y=Mathf.Lerp(.86f,.29f,(.19f+j*.045f)/.65f)-.07f;
                MangroveForest.Tree(m,foot,island*11+j*3);
            }
        }
    }

    public static void Build(DioramaMesh mesh)
    {
        var tints=new Color[Columns,Rows];
        for(int j=0;j<Rows;j++)
            for(int i=0;i<Columns;i++)
            {
                float x=West+i*Step,z=South+j*Step;
                tints[i,j]=GroundColor(x,z,elevations[i,j],distances[i,j]);
            }
        for(int j=0;j<Rows-1;j++)
            for(int i=0;i<Columns-1;i++)
            {
                float x=West+i*Step,z=South+j*Step;
                Vector3 a=V(x,elevations[i,j],z),b=V(x+Step,elevations[i+1,j],z);
                Vector3 c=V(x,elevations[i,j+1],z+Step),d=V(x+Step,elevations[i+1,j+1],z+Step);
                // Submerged floor beyond the mud shelf is hidden by the opaque water.
                if(Mathf.Max(Mathf.Max(a.y,b.y),Mathf.Max(c.y,d.y))<-.86f) continue;
                mesh.SmoothFace(a,c,d,tints[i,j],tints[i,j+1],tints[i+1,j+1]);
                mesh.SmoothFace(a,d,b,tints[i,j],tints[i+1,j+1],tints[i+1,j]);
            }
    }
}
