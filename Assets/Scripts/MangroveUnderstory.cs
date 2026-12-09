using UnityEngine;
using static DioramaMesh;

// Broad folded leaves and sparse tussocks follow the terrain instead of lining its border.
internal static class MangroveUnderstory
{
    static readonly Color Fern=Ink("52783E"), Leaf=Ink("799646"), Tip=Ink("A2AA5E"),
        Grass=Ink("96975A"), Mud=Ink("786143");

    public static void Build(DioramaMesh map)
    {
        var random=new System.Random(193);
        float Next()=>(float)random.NextDouble();
        for(int cluster=0;cluster<100;cluster++)
        {
            float x=Mathf.Lerp(-3,40,Next()), z=Mathf.Lerp(-10,10,Next());
            // Keep the main route and the crossing sightlines open.
            if(Mathf.Abs(z)<5.6f || !MangroveTerrain.OnBank(x,z)) continue;
            var center=V(x,MangroveTerrain.Height(x,z),z);
            if(center.y<-.18f) continue;
            float size=.48f+Next()*.50f;
            for(int blade=0;blade<7;blade++)
            {
                float angle=blade*2.4f+Next()*.7f;
                Vector3 outwards=V(Mathf.Cos(angle),0,Mathf.Sin(angle)), side=Vector3.Cross(Vector3.up,outwards);
                Vector3 basePoint=center+outwards*.06f-Vector3.up*.06f;
                bool wide=cluster%3==0;
                float height=size*(.65f+Next()*.45f);
                Vector3 middle=basePoint+outwards*size*.46f+Vector3.up*height;
                Vector3 tip=basePoint+outwards*size*(wide?1f:.62f)+Vector3.up*(wide?.68f*height:1.3f*height);
                Vector3 bend=middle+Vector3.up*.04f;
                Vector3 left=middle-side*(wide?.14f:.041f), right=middle+side*(wide?.14f:.041f);
                // Two-sided ribbons keep the blades legible from either orbit direction.
                LeafFace(map,basePoint,left,bend,wide?Fern:Grass);
                LeafFace(map,left,tip,bend,wide?Leaf:Grass);
                LeafFace(map,basePoint,bend,right,wide?Leaf:Tip);
                LeafFace(map,bend,tip,right,Tip);
            }
            if(cluster%7==0)
            {
                Vector3 end=center+V(.81f,.19f,.42f);
                map.Beam(center,end,.11f,Mud,7);
                map.Beam(end,end+V(.28f,-.09f,.52f),.065f,Mud,6);
            }
        }
    }

    static void LeafFace(DioramaMesh map,Vector3 a,Vector3 b,Vector3 c,Color tint)
    {
        map.Face(a,b,c,tint);
        map.Face(c,b,a,tint);
    }
}
