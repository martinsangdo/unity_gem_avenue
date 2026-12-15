#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public sealed partial class EggRaid
{
    // Run on the EggRaid component in Play Mode after changing fixed scenery.
    // Keep moving animals, gates, collectibles and player-built decorations out of the bake.
    [ContextMenu("Bake current region ground shade")]
    void BakeGroundShade()
    {
        if(!Application.isPlaying || !runner) return;
        int level=CurrentLevel;
        var root=OnTrail ? trailRoot : atSea ? archipelago : harbor;
        var area=ShadeBounds(level);
        const int density=5;
        int w=(int)area.width*density,h=(int)area.height*density;
        var field=new float[w*h];
        foreach(var filter in root.GetComponentsInChildren<MeshFilter>())
        {
            if(filter.name is not ("Shore and settlement details" or "Brick meadow" or "Harbor ferry"
                or "Hatchery mill" or "Orchard hatchling fence" or "Harbor Bark_NormalTree"
                or "Harbor Leaves_NormalTree" or "Tidal archipelago" or "Lantern dock and creek landmarks"
                or "Mangrove banks and dry root crossing" or "Windward switchbacks and observatory"
                or "Wind-shaped pine" or "Ember Caldera sanctuary" or "Banks and landmarks"
                or "Floodplain aspen stands" or "Beaver lodge and food cache" or "Crooked bell gantry"
                or "Upturned willow roots" or "Cattail beds, gravel bars and pond lilies")) continue;
            using var data=MeshUtility.AcquireReadOnlyMeshData(filter.sharedMesh);
            using var vertices=new Unity.Collections.NativeArray<Vector3>(data[0].vertexCount,Unity.Collections.Allocator.Temp);
            data[0].GetVertices(vertices);
            var matrix=filter.transform.localToWorldMatrix;
            foreach(var vertex in vertices)
            {
                var p=matrix.MultiplyPoint3x4(vertex);
                if(!area.Contains(new Vector2(p.x,p.z))) continue;
                float height=p.y-ScenicTrail.Ground(level,p).y;
                if(height<.13f) continue;
                // Project the lower canopy a short way down-sun. Use max so dense
                // meshes never leave a darker stain just because they have more vertices.
                float reach=Mathf.Min(height,2);
                int x=(int)((p.x-area.x+.21f*reach)*density);
                int y=(int)((p.z-area.y+.17f*reach)*density);
                if(x>=w || y>=h) continue;
                float weight=Mathf.Lerp(.35f,1,Mathf.InverseLerp(.13f,.65f,height));
                field[y*w+x]=Mathf.Max(field[y*w+x],weight);
            }
        }

        var scratch=new float[w*h];
        for(int pass=0;pass<5;pass++)
        {
            for(int y=1;y<h-1;y++)
            for(int x=1;x<w-1;x++)
            {
                int i=y*w+x;
                scratch[i]=(field[i-1]+2*field[i]+field[i+1])*.25f;
            }
            for(int i=w;i<field.Length-w;i++)
                field[i]=(scratch[i-w]+2*scratch[i]+scratch[i+w])*.25f;
        }
        var pixels=new byte[field.Length];
        // Distant sea extends past the map. Keep the clamped border clear at lower mips.
        for(int y=0;y<h;y++)
        for(int x=0;x<w;x++)
        {
            int edge=Mathf.Min(Mathf.Min(x,w-1-x),Mathf.Min(y,h-1-y));
            float fade=Mathf.SmoothStep(0,1,(edge-8)/8f);
            pixels[y*w+x]=(byte)(255*fade*Mathf.Clamp01(1.85f*field[y*w+x]));
        }
        string path="Assets/Resources/Shade/Region"+level+".asset";
        var map=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        bool create=!map;
        if(create) map=new Texture2D(w,h,TextureFormat.R8,true,true);
        map.wrapMode=TextureWrapMode.Clamp;
        map.SetPixelData(pixels,0);
        map.Apply();
        if(create) AssetDatabase.CreateAsset(map,path);
        else EditorUtility.SetDirty(map);
        AssetDatabase.SaveAssets();
        LightRegion(level);
    }
}
#endif
