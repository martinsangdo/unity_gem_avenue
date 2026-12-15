using UnityEngine;
using static DioramaMesh;

// One reusable mesh for windblown petals, glints, embers and snow.
// Positions are seeds. The vertex shader drifts them in world space.
internal sealed class RegionAir
{
    readonly MeshRenderer clouds;
    readonly MaterialPropertyBlock properties=new MaterialPropertyBlock();

    public RegionAir(Transform parent)
    {
        int count=Application.isMobilePlatform || QualitySettings.GetQualityLevel()<=2 ? 68 : 100;
        var seeds=new Vector3[count*4];
        var corners=new Vector2[count*4];
        var triangles=new int[count*6];
        var random=new System.Random(726);
        float Seed()=>(float)random.NextDouble();
        for(int i=0;i<count;i++)
        {
            int v=4*i, t=6*i;
            var seed=V(Seed(),Seed(),Seed());
            seeds[v]=seeds[v+1]=seeds[v+2]=seeds[v+3]=seed;
            corners[v]=new Vector2(-1,-1); corners[v+1]=new Vector2(-1,1);
            corners[v+2]=new Vector2(1,1); corners[v+3]=new Vector2(1,-1);
            triangles[t]=triangles[t+3]=v;
            triangles[t+1]=v+1;triangles[t+2]=triangles[t+4]=v+2;triangles[t+5]=v+3;
        }
        var mesh=new Mesh { name="Airborne details", vertices=seeds,uv=corners,triangles=triangles };
        // Cover all eight maps, including the long Caldera route, after vertex displacement.
        mesh.bounds=new Bounds(V(35,4,10),V(230,60,160));
        mesh.UploadMeshData(true);
        var go=new GameObject(mesh.name);
        go.transform.SetParent(parent,false);
        go.AddComponent<DioramaMeshLifetime>().owned=mesh;
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        clouds=go.AddComponent<MeshRenderer>();
        clouds.sharedMaterial=Resources.Load<Material>("RegionAir");
        clouds.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        clouds.receiveShadows=false;
    }

    public void SetRegion(int level)
    {
        // Horizontal drift, vertical drift, radius, width-to-height ratio.
        (string tint,Vector4 motion)=level switch
        {
            1=>("FFDAD3",new Vector4(.67f,-.48f,.105f,.63f)),
            2=>("DBFFFF",new Vector4(1.35f,.19f,.058f,.82f)),
            3=>("E9FF90",new Vector4(.14f,.21f,.076f,1)),
            4=>("FFECB7",new Vector4(2.12f,-.33f,.11f,.34f)),
            5=>("FFB35B",new Vector4(.21f,.92f,.08f,.57f)),
            6=>("FFD15F",new Vector4(.52f,-.41f,.12f,.58f)),
            7=>("FFFFFF",new Vector4(-.65f,-.95f,.082f,.92f)),
            _=>("BAFFF0",new Vector4(-.12f,.22f,.085f,1))
        };
        properties.SetColor("_Tint",Ink(tint));
        properties.SetVector("_Motion",motion);
        clouds.SetPropertyBlock(properties);
    }
}
