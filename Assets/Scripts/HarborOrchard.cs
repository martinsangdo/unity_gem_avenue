using System.Collections.Generic;
using UnityEngine;
using static HarborLandscape;

internal static class HarborOrchard
{
    // Standard kit OBJs are split by surface so repeated plants share one draw per texture.
    public static void Build(Transform parent)
    {
        var batches=new Dictionary<string,List<CombineInstance>>();
        var models=new Dictionary<string,Mesh>();
        void Plant(string model,string surface,float x,float z,float scale,float angle)
        {
            string key=model+"_"+surface;
            if(!models.TryGetValue(key,out var mesh))
            {
                var asset=Resources.Load<GameObject>("Orchard/"+key);
                mesh=asset.GetComponentInChildren<MeshFilter>().sharedMesh;
                models.Add(key,mesh);
            }
            if(!batches.TryGetValue(surface,out var parts))
                batches.Add(surface,parts=new List<CombineInstance>());
            var foot=new Vector3(x,Height(x,z)-.012f,z);
            parts.Add(new CombineInstance { mesh=mesh,
                transform=Matrix4x4.TRS(foot,Quaternion.Euler(0,angle,0),Vector3.one*scale) });
        }

        void Grove(int variety,float x,float z,float size,float angle)
        {
            string tree="CommonTree_"+variety;
            Plant(tree,"Bark_NormalTree",x,z,size,angle);
            Plant(tree,"Leaves_NormalTree",x,z,size,angle);
            Plant("Bush_Common_Flowers","Leaves_NormalTree",x+.52f,z-.68f,.69f,angle);
            Plant("Bush_Common_Flowers","Flowers",x+.52f,z-.68f,.69f,angle);
            Plant("Fern_1","Leaves",x-.7f,z-.8f,.22f,angle);
        }
        Grove(1,-21.7f,12.8f,.84f,35);
        Grove(5,-16.1f,13.1f,.72f,108);
        Grove(3,-10,12.6f,.73f,203);
        Grove(1,-5,13,.69f,255);
        Grove(5,4.6f,12.7f,.8f,76);
        Grove(3,11,13,.65f,144);
        Grove(1,21.6f,12.8f,.76f,10);

        // Flowering shrubs anchor the solid sections of the hedges, away from both gaps.
        void Shrub(float x,float z,float angle)
        {
            Plant("Bush_Common_Flowers","Leaves_NormalTree",x,z,.65f,angle);
            Plant("Bush_Common_Flowers","Flowers",x,z,.65f,angle);
        }
        Shrub(-2.64f,4.7f,40);
        Shrub(-1.37f,1,165);
        Shrub(-2.61f,-7,270);
        Shrub(7.87f,-1.6f,90);
        Shrub(9.1f,6.7f,210);
        Shrub(8,9.7f,54);

        // Group low plants along the outside of the turns. Keep the two pink gaps distinct.
        void Border(float x,float z,int i)
        {
            if(TrailDistance(x,z)<1.75f || ScenicTrail.Distance(1,x,z)<1.9f ||
                Mathf.Abs(x+2)<1.5f || Mathf.Abs(x-8.5f)<1.5f) return;
            float a=i*137.5f;
            float dx=.42f*Mathf.Sin(a*Mathf.Deg2Rad),dz=.42f*Mathf.Cos(a*Mathf.Deg2Rad);
            Plant("Fern_1","Leaves",x,z,.12f+.018f*(i%3),a);
            Plant("Grass_Common_Short","Grass",x-dx,z-dz,.31f,a);
            Plant("Grass_Common_Short","Grass",x-dz,z+dx,.23f,a+65);
            if(i%3==0) return;
            Plant("Flower_3_Group","Leaves",x+dx,z+dz,.28f,a);
            Plant("Flower_3_Group","Flowers",x+dx,z+dz,.28f,a);
        }
        for(int i=0;i<94;i++)
        {
            float x=21*Mathf.Sin(i*2.4f),z=10*Mathf.Sin(i*1.13f);
            if(i%3==0 || Mathf.Abs(x+15)<4.2f && Mathf.Abs(z)<8 || x<-18 && z<-7) continue;
            Border(x,z,i);
        }
        Border(-12,4.5f,7);
        Border(-11.5f,-.6f,8);
        Border(-13,-5.1f,10);
        Border(-7.3f,2.6f,11);
        Border(5.3f,2.4f,13);
        Border(12,-5.8f,14);

        var shader=Resources.Load<Shader>("Orchard/Orchard");
        foreach(var batch in batches)
        {
            var group=new GameObject("Harbor "+batch.Key);
            group.transform.SetParent(parent,false);
            var mesh=new Mesh { name=group.name };
            mesh.CombineMeshes(batch.Value.ToArray());
            mesh.UploadMeshData(true);
            group.AddComponent<MeshFilter>().sharedMesh=mesh;
            var mat=new Material(shader) { mainTexture=Resources.Load<Texture2D>("Orchard/"+batch.Key) };
            if(batch.Key=="Leaves_NormalTree") mat.color=new Color(.83f,1.06f,1);
            if(QualitySettings.GetQualityLevel()>=2 || QualitySettings.antiAliasing>1)
                mat.SetFloat("_Coverage",1);
            var renderer=group.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=mat;
            if(batch.Key!="Bark_NormalTree" && batch.Key!="Leaves_NormalTree")
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
