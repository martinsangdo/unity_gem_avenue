using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Rebuild the reusable models after editing their shapes or sign art.
public static class NightMarketArt
{
    const string Art = "Assets/MarketArt/";
    const string Models = "Assets/Resources/NightMarket/";
    static readonly Dictionary<string, Material> materials = new();
    static Transform Root(string name, Transform parent=null)
    {
        var t=new GameObject(name).transform;
        t.SetParent(parent,false);
        return t;
    }
    static Material Paint(string hex,bool glow=false)
    {
        string key=hex+(glow?"Lit":"");
        if(materials.TryGetValue(key,out var found)) return found;
        string path=Art+key+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat){
            mat=new Material(Shader.Find("Standard"));
            ColorUtility.TryParseHtmlString("#"+hex,out Color col);
            mat.color=col; mat.SetFloat("_Glossiness",.26f);
            if(glow){mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor",col*.85f);}
            AssetDatabase.CreateAsset(mat,path);
        }
        return materials[key]=mat;
    }
    static Transform Part(Transform root,string name,PrimitiveType type,float x,float y,float z,float w,float h,float d,string col,bool glow=false)
    {
        var obj=GameObject.CreatePrimitive(type);
        Object.DestroyImmediate(obj.GetComponent<Collider>());
        obj.name=name; var t=obj.transform;t.SetParent(root,false);
        t.localPosition=new Vector3(x,y,z);t.localScale=new Vector3(w,h,d);
        obj.GetComponent<Renderer>().sharedMaterial=Paint(col,glow);
        return t;
    }
    static Transform Box(Transform p,string n,float x,float y,float z,float w,float h,float d,string c,bool lit=false)
        =>Part(p,n,PrimitiveType.Cube,x,y,z,w,h,d,c,lit);
    static Transform Oval(Transform p,string n,float x,float y,float z,float w,float h,float d,string c,bool lit=false)
        =>Part(p,n,PrimitiveType.Sphere,x,y,z,w,h,d,c,lit);
    static Transform Drum(Transform p,string n,float x,float y,float z,float w,float h,string c)
        =>Part(p,n,PrimitiveType.Cylinder,x,y,z,w,h/2,w,c);
    const string Wood="733F30", Cream="FFE4AE", Iron="27313C", Gold="FFBC59";
    static void Save(Transform t){
        PrefabUtility.SaveAsPrefabAsset(t.gameObject,Models+t.name+".prefab");
        Object.DestroyImmediate(t.gameObject);
    }
    // Static pieces can share one draw per material on each model. Keep rig joints separate.
    static void Batch(Transform root)
    {
        var groups=new Dictionary<Material,List<CombineInstance>>();
        var filters=root.GetComponentsInChildren<MeshFilter>();
        foreach(var f in filters){
            var mat=f.GetComponent<MeshRenderer>().sharedMaterial;
            if(!groups.TryGetValue(mat,out var list)) groups[mat]=list=new List<CombineInstance>();
            list.Add(new CombineInstance{mesh=f.sharedMesh,transform=root.worldToLocalMatrix*f.transform.localToWorldMatrix});
        }
        foreach(var f in filters) Object.DestroyImmediate(f.gameObject);
        int i=0;
        foreach(var group in groups){
            var mesh=new Mesh(); mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.CombineMeshes(group.Value.ToArray());
            string path=Art+root.name+"-"+i++ +".asset";
            var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(old){EditorUtility.CopySerialized(mesh,old);Object.DestroyImmediate(mesh);mesh=old;}
            else AssetDatabase.CreateAsset(mesh,path);
            var part=Root(group.Key.name,root);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterial=group.Key;
        }
    }
    static void Stall(int variant)
    {
        var t=Root("Stall"+variant);
        string cloth=new[]{"A63D40","276753","72516F"}[variant];
        Box(t,"Back panel",0,1.45f,1,4.9f,2.9f,.16f,Wood);
        Box(t,"Counter",0,.64f,-.55f,4.9f,1.22f,1,Wood);
        for(int i=0;i<17;i++) Box(t,"Fluted timber",-2.31f+i*.29f,.68f,-1.07f,.21f,1.16f,.08f,i%3==0?"99583A":"874A33");
        Box(t,"Steel worktop",0,1.3f,-.58f,5,.13f,1.16f,"C3AA88");
        foreach(float x in new[]{-2.4f,2.4f}) Box(t,"Upright",x,1.6f,-.75f,.1f,3.2f,.1f,Iron);
        for(int i=0;i<11;i++){
            float x=(i-5)*.49f; string band=i%3==0?Cream:cloth;
            var canvas=Box(t,"Canvas",x,3.17f,0,.5f,.09f,2.65f,band);
            canvas.localRotation=Quaternion.Euler(-12,0,0);
            Oval(t,"Scalloped valance",x,2.84f,-1.26f,.5f,.35f,.09f,band);
        }
        Box(t,"Sign frame",0,3.78f,.55f,4.9f,1.24f,.2f,Iron);
        var placard=Part(t,"Illustrated shop sign",PrimitiveType.Quad,0,3.78f,.43f,4.8f,1.2f,1,Cream);
        string signPath=Art+"Placard"+variant+".mat";
        var sign=AssetDatabase.LoadAssetAtPath<Material>(signPath);
        if(!sign){sign=new Material(Shader.Find("Unlit/Texture"));sign.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"Sign"+variant+".png");AssetDatabase.CreateAsset(sign,signPath);}
        placard.GetComponent<Renderer>().sharedMaterial=sign;
        foreach(float x in new[]{-1.86f,1.86f}){
            Box(t,"Cord",x,2.72f,-1,.035f,.42f,.035f,Iron);
            Oval(t,"Paper lantern",x,2.39f,-1,.45f,.64f,.45f,Gold,true);
            for(int k=-1;k<=1;k++) Drum(t,"Lantern rib",x,2.39f+k*.16f,-1,k==0?.46f:.40f,.023f,"9E5939");
            Drum(t,"Tassel cap",x,2.08f,-1,.16f,.07f,Iron);
        }
        for(int j=0;j<4;j++){
            float x=-1.78f+j*1.16f;
            if(variant==0){
                Drum(t,"Serving bowl",x,1.46f,-.62f,.62f,.23f,Cream);
                Drum(t,"Broth",x,1.58f,-.62f,.55f,.016f,"AD6233");
                for(int k=0;k<3;k++) Oval(t,"Scallions",x-.16f+k*.12f,1.6f,-.61f,.08f,.03f,.1f,"5E9054");
            }else if(variant==1){
                Box(t,"Produce crate",x,1.49f,-.6f,1,.29f,.73f,"B4804D");
                for(int k=0;k<6;k++) Oval(t,"Fruit",x-.32f+k%3*.31f,1.7f,-.76f+k/3*.31f,.32f,.32f,.32f,j%2==0?"F48D38":"B5C15A");
            }else{
                Drum(t,"Tea canister",x,1.65f,-.45f,.61f,.57f,"81938C");
                Drum(t,"Brass lid",x,1.96f,-.45f,.66f,.08f,Gold);
                Drum(t,"Porcelain cup",x+.3f,1.48f,-.88f,.19f,.22f,Cream);
            }
        }
        Batch(t);Save(t);
    }
    static void Van(){
        var t=Root("DeliveryVan");
        Box(t,"Undercarriage",0,.42f,0,1.7f,.3f,2.65f,Iron);
        Box(t,"Cargo shell",0,1.19f,-.29f,1.86f,1.52f,2.12f,"D9CFB5");
        Box(t,"Cab",0,.87f,1,1.79f,.9f,.96f,"BE593C");
        Box(t,"Windscreen",0,1.43f,.96f,1.6f,.61f,.75f,"354854");
        Box(t,"Cab roof",0,1.78f,.92f,1.76f,.12f,.83f,"D9CFB5");
        foreach(int s in new[]{-1,1}){
            Box(t,"Stamped rear door",s*.446f,1.22f,-1.37f,.85f,1.36f,.07f,"C2B89F");
            Box(t,"Tinted glass",s*.445f,1.55f,-1.418f,.68f,.38f,.03f,"354854");
            Box(t,"Door latch",s*.16f,1.04f,-1.428f,.15f,.058f,.035f,Iron);
            Box(t,"Brake lamp",s*.82f,.77f,-1.431f,.125f,.32f,.035f,"FF493E",true);
            Box(t,"Express stripe",s*.94f,.96f,-.25f,.025f,.19f,2,"B15338");
            foreach(float z in new[]{-.85f,.89f}){
                var wheel=Drum(t,"Tire",s*.85f,.36f,z,.65f,.24f,Iron);wheel.localRotation=Quaternion.Euler(0,0,90);
                var hub=Drum(t,"Hub",s*.98f,.36f,z,.34f,.04f,"A3A69C");hub.localRotation=wheel.localRotation;
            }
        }
        Box(t,"Rear bumper",0,.46f,-1.42f,1.92f,.17f,.19f,Iron);
        Box(t,"License plate",0,.69f,-1.428f,.42f,.15f,.03f,Gold);
        Batch(t);Save(t);
    }
    static void Courier(){
        var t=Root("MarketCourier");
        Oval(t,"Windbreaker",0,1.19f,0,.72f,.87f,.48f,"DA6845");
        Oval(t,"Hood",0,1.52f,-.045f,.56f,.32f,.48f,"A44332");
        Oval(t,"Head",0,1.78f,.03f,.44f,.53f,.43f,"B88064");
        Oval(t,"Helmet shell",0,1.98f,0,.54f,.37f,.56f,"F0BA52");
        Box(t,"Helmet stripe",0,2.123f,-.035f,.08f,.035f,.35f,Cream);
        Oval(t,"Helmet rim",0,1.91f,.045f,.58f,.085f,.65f,Iron);
        Box(t,"Canvas satchel",0,1.16f,-.266f,.53f,.59f,.23f,"366A65");
        Box(t,"Flap",0,1.32f,-.39f,.55f,.22f,.07f,"51958A");
        Box(t,"Reflector",0,1.08f,-.395f,.39f,.055f,.035f,Cream,true);
        foreach(int s in new[]{-1,1}){
            string side=s<0?"Left":"Right";
            var arm=Root(side+"Arm",t);arm.localPosition=new Vector3(s*.35f,1.42f,0);
            Oval(arm,"Sleeve",0,-.14f,0,.22f,.42f,.22f,"C95D40");
            Oval(arm,"Gloved hand",0,-.34f,.13f,.16f,.17f,.22f,Iron);
            var leg=Root(side+"Leg",t);leg.localPosition=new Vector3(s*.16f,.88f,0);
            Oval(leg,"Trousers",0,-.28f,0,.265f,.67f,.29f,"293B50");
            Oval(leg,"Lower leg",0,-.57f,-.035f,.19f,.43f,.21f,"354558");
            Oval(leg,"Trainer",0,-.77f,.063f,.255f,.18f,.42f,Cream);
        }
        Save(t);
    }
    [MenuItem("Tools/Gem Avenue/Play night market")]
    public static void PlayOpening()
    {
        if(!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/GemAvenue.unity");
        EditorApplication.EnterPlaymode();
    }
    [MenuItem("Tools/Gem Avenue/Rebuild opening models")]
    public static void Build(){Stall(0);Stall(1);Stall(2);Van();Courier();AssetDatabase.SaveAssets();}
}
