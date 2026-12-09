using UnityEngine;
using System.Collections.Generic;

public class CityRunner : MonoBehaviour
{
    const float Span = 16f;
    readonly List<Transform> blocks = new();
    readonly List<Transform> gems = new();
    readonly List<int> gemLanes = new();
    enum Action { Dodge, Jump, Slide }
    enum Phase { Ready, Running, Failed, Finished }
    Phase phase;
    readonly (int z, Action action, int lane)[] course = {
        (32,Action.Dodge,0), (64,Action.Jump,0), (96,Action.Slide,0),
        (128,Action.Dodge,-1), (152,Action.Jump,0), (176,Action.Dodge,1),
        (200,Action.Slide,0), (232,Action.Jump,0), (256,Action.Dodge,0),
        (280,Action.Slide,0), (312,Action.Jump,0), (336,Action.Slide,0)
    };
    const float Finish = 360f, Speed = 8f, JumpDuration = .95f;
    int next;
    float jump, slide, height;
    Transform train, footShadow;
    readonly Dictionary<Color, Material> palette = new();
    Transform runner, left, right, leftArm, rightArm;
    readonly GameObject[] stalls = new GameObject[3];
    Camera cam;
    int lane, score, best;
    float distance, laneOffset;
    const int BlockCount = 26;
    static float RoadX(float z)
    {
        float a = z * (Mathf.PI * 2 / (192f));
        return 12f * Mathf.Sin(a) + 5f * Mathf.Cos(2 * a);
    }
    static float Heading(float z) => Mathf.Atan2(RoadX(z+0.5f)-RoadX(z-0.5f),1f)*Mathf.Rad2Deg;

    void FollowRoute()
    {
        float x = RoadX(distance);
        runner.position = new Vector3(x + laneOffset, height + Mathf.Abs(Mathf.Sin(distance*2.4f))*.06f, 0);
        footShadow.position=new Vector3(x+laneOffset,.013f,0);
        runner.rotation = Quaternion.Euler(0,Heading(distance),0);
        var heading = Quaternion.Euler(0,Heading(distance+2),0);
        cam.transform.position = new Vector3(x,3.65f,0) + heading * new Vector3(0,0,-6.3f);
        cam.transform.rotation = heading * Quaternion.Euler(12,0,0);
    }

    void Pave(Transform root,float z,float offset,float width,float y,string color)
    {
        var strip = Box("Road surface",root,0,y,0,1,1,1,color);
        const int cuts = 8;
        var vertices = new Vector3[(cuts+1)*2];
        var indices = new int[cuts*6];
        for(int i=0;i<=cuts;i++)
        {
            float localZ = -Span/2 + i*Span/cuts;
            float center = RoadX(z+localZ)+offset;
            vertices[2*i] = new Vector3(center-width/2,0,localZ);
            vertices[2*i+1] = new Vector3(center+width/2,0,localZ);
            if(i==cuts) break;
            int v=i*2, t=i*6;
            indices[t]=v; indices[t+1]=v+2; indices[t+2]=v+1;
            indices[t+3]=v+1; indices[t+4]=v+2; indices[t+5]=v+3;
        }
        var mesh = new Mesh {name="Curved pavement", vertices=vertices, triangles=indices};
        mesh.RecalculateNormals();
        strip.GetComponent<MeshFilter>().sharedMesh=mesh;
        pavementMeshes.Add(mesh);
    }
    readonly List<Mesh> pavementMeshes = new();

    Vector2 press;
    static Color C(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out var color) ? color : Color.white;

    Transform Shape(string name, PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, string hex)
    {
        var obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition = pos;
        obj.transform.localScale = scale;
        Destroy(obj.GetComponent<Collider>());
        Color color = C(hex);
        if (!palette.TryGetValue(color,out var mat))
        {
            mat = new Material(Shader.Find("Standard"));
            mat.color = color;
            if(hex=="FFCA69" || hex=="0AF4D5" || hex=="FF6889")
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor",color*.85f);
            }
            palette[color] = mat;
        }
        obj.GetComponent<Renderer>().sharedMaterial = mat;
        return obj.transform;
    }

    Transform Box(string name, Transform parent, float x,float y,float z,float w,float h,float d,string color)
        => Shape(name,PrimitiveType.Cube,parent,new Vector3(x,y,z),new Vector3(w,h,d),color);

    void Start()
    {
        Application.targetFrameRate = 60;
        Screen.orientation = ScreenOrientation.Portrait;
        best = PlayerPrefs.GetInt("avenue-night-best");
        cam = new GameObject("Chase camera").AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = C("1D2448");
        cam.transform.SetPositionAndRotation(new Vector3(0,5,-8),Quaternion.Euler(16,0,0));
        cam.fieldOfView = 58;
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = C("666B86");
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 35;
        RenderSettings.fogEndDistance = 85;
        RenderSettings.fogColor = cam.backgroundColor;
        var sun = new GameObject("Moonlight").AddComponent<Light>();
        sun.color = C("B9C8F4");
        sun.intensity=.6f;
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(45,-30,0);
        for(int i=0;i<stalls.Length;i++) stalls[i]=Resources.Load<GameObject>("NightMarket/Stall"+i);
        runner=Instantiate(Resources.Load<GameObject>("NightMarket/MarketCourier")).transform;
        footShadow=Shape("Courier contact shadow",PrimitiveType.Sphere,null,Vector3.zero,new Vector3(.73f,.012f,.46f),"292B3A");
        left=runner.Find("LeftLeg");
        right=runner.Find("RightLeg");
        leftArm=runner.Find("LeftArm");
        rightArm=runner.Find("RightArm");
        for(int i=0;i<BlockCount;i++) CreateBlock((i-1)*Span,i);
        foreach(var obstacle in course) BuildObstacle(obstacle.z,obstacle.action,obstacle.lane);
        FollowRoute();
    }

    void BuildObstacle(int z, Action action, int targetLane)
    {
        int index=Mathf.RoundToInt(z/Span)+1;
        var block=blocks[index];
        float localZ=z-block.position.z;
        float x=RoadX(z)+targetLane*2.2f;
        if(z==32 && action==Action.Dodge)
        {
            var van=Instantiate(Resources.Load<GameObject>("NightMarket/DeliveryVan"),block).transform;
            van.localPosition=new Vector3(x,0,localZ);
            Shape("Van contact shadow",PrimitiveType.Sphere,block,new Vector3(x,.012f,localZ),new Vector3(2.04f,.016f,3.04f),"252836");
            van.localRotation=Quaternion.Euler(0,Heading(z),0);
            return;
        }
        if(action==Action.Dodge)
        {
            Box("Delivery van",block,x,.95f,localZ,1.9f,1.9f,2.8f,"A44D67");
            Box("Rear window",block,x,1.25f,localZ-1.42f,1.5f,.55f,.08f,"283C58");
            foreach(int side in new[]{-1,1})
                Box("Taillight",block,x+side*.7f,.55f,localZ-1.43f,.22f,.18f,.09f,"FF6889");
        }
        else
        {
            float y=action==Action.Jump?.46f:1.8f;
            Box(action.ToString(),block,x,y,localZ,8,.68f,.55f,"CF7354");
            Box("Reflective stripe",block,x,y,localZ-.3f,8,.16f,.05f,"FFCA69");
            if(action==Action.Slide)
                foreach(int side in new[]{-1,1})
                    Box("Scaffold support",block,x+side*4,1,localZ,.18f,2,.3f,"8198A9");
        }
    }

    void DressFrontage(Transform lot,int side,int seed)
    {
        int theme=(seed+(side+1))%stalls.Length;
        var stall=Instantiate(stalls[theme],lot).transform;
        stall.localPosition=new Vector3(side*5.85f,0,0);
        stall.localRotation=Quaternion.Euler(0,side*90,0);
        float h=7+seed%5;
        Box("Shop house",lot,side*9.6f,h/2,0,5,h,7.85f,"423D50");
        Box("Terracotta cornice",lot,side*7.03f,4.65f,0,.4f,.22f,7.85f,"835746");
        for(int j=0;j<3;j++){
            float offset=-2.35f+j*2.35f;
            Box("Recessed window",lot,side*7.04f,5.9f,offset,.14f,1.35f,1.25f,"292E43");
            Box("Window light",lot,side*6.95f,5.9f,offset,.05f,.99f,.88f,(j+seed)%3==0?"DA9767":"596276");
            Box("Mullion",lot,side*6.9f,5.9f,offset,.06f,1.08f,.09f,"393645");
        }
        if((seed+side+1)%2==0){
            var lamp=new GameObject("Amber stall light").AddComponent<Light>();
            lamp.transform.SetParent(lot,false);
            lamp.transform.localPosition=new Vector3(side*4.85f,2.32f,-.4f);
            lamp.type=LightType.Point;
            lamp.color=C("FFB369"); lamp.range=6.8f; lamp.intensity=3.4f;
            lamp.renderMode=LightRenderMode.ForcePixel; lamp.shadows=LightShadows.None;
        }
    }

    void LanternString(Transform root,float z)
    {
        float x=RoadX(z);
        Vector3 previous=new Vector3(x-6.5f,5.7f,0);
        for(int i=1;i<=8;i++){
            float u=i/8f;
            Vector3 end=new Vector3(x+Mathf.Lerp(-6.5f,6.5f,u),5.7f-3.4f*u*(1-u),0);
            Vector3 mid=(previous+end)/2;
            var wire=Box("Festoon cable",root,mid.x,mid.y,0,(end-previous).magnitude,.045f,.045f,"36303A");
            wire.localRotation=Quaternion.FromToRotation(Vector3.right,end-previous);
            if(i<8){
                Shape("Festival lantern",PrimitiveType.Sphere,root,end-Vector3.up*.25f,new Vector3(.36f,.44f,.36f),i%3==0?"FF6889":"FFCA69");
                Box("Lantern cap",root,end.x,end.y-.045f,0,.21f,.08f,.21f,"58352D");
            }
            previous=end;
        }
    }

    void CreateBlock(float z,int index)
    {
        var root = new GameObject("City block").transform;
        blocks.Add(root);
        root.position = Vector3.forward*z;
        Pave(root,z,0,8,0,z<=64?"303543":"424E60");
        int district=z<208?0:z<272?1:2;
        foreach(int side in new[]{-1,1})
        {
            Pave(root,z,side*5,2,.05f,z<=64?"695B59":"DBC9B5");
            if(district==1) Pave(root,z,side*13,14,.01f,"79A96C");
            for(int i=0;i<2;i++)
            {
                float offset=i*8-4;
                float center=RoadX(z+offset);
                var lot = new GameObject("Street frontage").transform;
                lot.SetParent(root,false);
                lot.localPosition=new Vector3(center,0,offset);
                lot.localRotation=Quaternion.Euler(0,Heading(z+offset),0);
                Box("Lane marking",lot,side*1.1f,.02f,0,.11f,.03f,3,"EEE1BB");
                if(z>=-16 && z<=64) DressFrontage(lot,side,index*2+i);
                else if(district==0)
                {
                    float h=6+(index*5+i*3)%8;
                    Box("Market building",lot,side*10,h/2,0,6,h,7.3f,i==0?"765464":"545978");
                    Box("Canvas awning",lot,side*6.6f,2.7f,0,1.6f,.32f,5.5f,i==0?"CC4142":"338580");
                    Box("Food counter",lot,side*5.8f,.7f,0,1.4f,1.4f,4,"9C5E48");
                    Shape("Paper lantern",PrimitiveType.Sphere,lot,new Vector3(side*5.7f,2.25f,1.6f),new Vector3(.55f,.78f,.55f),"FFCA69");
                    Box("Shop sign",lot,side*6.8f,3.25f,0,.17f,.45f,3,"FF6889");
                    for(float y=4;y<h-.5f;y+=2.5f)
                        Box("Upper windows",lot,side*6.95f,y,0,.15f,1,4.8f,"445A6B");
                }
                else if(district==1)
                {
                    Box("Tree trunk",lot,side*7,1.4f,0,.55f,2.8f,.55f,"74553E");
                    Shape("Tree crown",PrimitiveType.Sphere,lot,new Vector3(side*7,3.5f,0),
                        new Vector3(3.4f,4,3.4f),i==0?"407B59":"6E9855");
                    Box("Park bench",lot,side*5,.55f,1,.8f,.3f,2.4f,"AC724C");
                }
                else
                {
                    Box("Bridge railing",lot,side*5.4f,1,0,.25f,.22f,9,"39737B");
                    Box("Bridge post",lot,side*5.4f,.65f,0,.35f,1.3f,.35f,"315363");
                }
            }
        }
        if(z>=0 && z<=64 && index%2==0) LanternString(root,z);
        if(district==2)
        {
            Pave(root,z,0,130,-2,"579FA8");
            if(index%2==0)
            {
                float cx=RoadX(z);
                foreach(int side in new[]{-1,1})
                    Box("Bridge tower",root,cx+side*5,3.6f,0,.72f,7.2f,.85f,"BB574B");
                Box("Bridge crossbeam",root,cx,7,0,10.7f,.7f,.85f,"BB574B");
            }
        }
        if(z==272)
        {
            float x=RoadX(z);
            Box("Rail viaduct",root,x,6,0,90,.65f,3.4f,"526277");
            train=new GameObject("Night express").transform;
            train.SetParent(root,false);
            for(int i=0;i<4;i++)
            {
                Box("Carriage",train,i*7,7.6f,0,6.7f,2.4f,2.7f,"B76565");
                for(int j=0;j<4;j++)
                    Box("Lit window",train,i*7-2.4f+j*1.55f,7.95f,-1.36f,1,.64f,.06f,"FFCA69");
            }
        }
        if(z>=0 && z<Finish)
        {
            int targetLane=new[]{0,1,1,-1,-1,0}[(index-1)%6];
            foreach(int offset in new[]{3,7,11})
            {
                float gz=z+offset;
                if(gz>=Finish) continue;
                var gem=Shape("Gem",PrimitiveType.Cube,root,new Vector3(RoadX(gz)+targetLane*2.2f,1,offset),Vector3.one*.5f,"0AF4D5");
                gem.localRotation=Quaternion.Euler(35,45,35);
                gems.Add(gem);
                gemLanes.Add(targetLane);
            }
        }
        if(z==352)
            Box("Finish stripe",root,RoadX(Finish),.045f,8,8,.05f,.8f,"FFCA69");
    }

    void Update()
    {
        if(phase!=Phase.Running) return;
        int move=0;
        bool up=Input.GetKeyDown(KeyCode.UpArrow)||Input.GetKeyDown(KeyCode.W)||Input.GetKeyDown(KeyCode.Space);
        bool down=Input.GetKeyDown(KeyCode.DownArrow)||Input.GetKeyDown(KeyCode.S);
        if(Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.A)) move=-1;
        if(Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.D)) move=1;
        if(Input.GetMouseButtonDown(0)) press=Input.mousePosition;
        if(Input.GetMouseButtonUp(0))
        {
            Vector2 delta=(Vector2)Input.mousePosition-press;
            if(delta.magnitude>Mathf.Min(Screen.width,Screen.height)*.045f)
            {
                if(Mathf.Abs(delta.x)>Mathf.Abs(delta.y)) move=delta.x>0?1:-1;
                else if(delta.y>0) up=true;
                else down=true;
            }
        }
        if(jump<=0 && slide<=0)
        {
            if(up) jump=JumpDuration;
            else if(down) slide=1.1f;
        }
        lane=Mathf.Clamp(lane+move,-1,1);
        float dt=Time.deltaTime;
        jump=Mathf.Max(0,jump-dt);
        slide=Mathf.Max(0,slide-dt);
        height=6.4f*(jump/JumpDuration)*(1-jump/JumpDuration);
        laneOffset=Mathf.MoveTowards(laneOffset,lane*2.2f,dt*12);
        distance=Mathf.Min(Finish,distance+Speed*dt);
        runner.localScale=new Vector3(1,slide>0?.43f:1,1);
        FollowRoute();
        float stride=Mathf.Sin(distance*2.4f)*32;
        left.localRotation=Quaternion.Euler(stride,0,0);
        right.localRotation=Quaternion.Euler(-stride,0,0);
        leftArm.localRotation=Quaternion.Euler(-stride-15,0,8);
        rightArm.localRotation=Quaternion.Euler(stride-15,0,-8);
        for(int i=0;i<blocks.Count;i++)
            blocks[i].position=Vector3.forward*((i-1)*Span-distance);
        train.localPosition=Vector3.right*(RoadX(272)+Mathf.Clamp((distance-257)*.95f,-52,52)-10);
        foreach(var gem in gems)
            if(gem.gameObject.activeSelf) gem.Rotate(Vector3.up,dt*90,Space.World);
        for(int i=0;i<gems.Count;i++)
            if(gems[i].gameObject.activeSelf && Mathf.Abs(gems[i].position.z)<.85f &&
                Mathf.Abs(laneOffset-gemLanes[i]*2.2f)<.8f && height<1.25f)
            { score++; gems[i].gameObject.SetActive(false); }
        if(next<course.Length && distance>=course[next].z)
        {
            var obstacle=course[next];
            bool hit=obstacle.action==Action.Jump ? height<.8f :
                obstacle.action==Action.Slide ? slide<=0 : Mathf.Abs(laneOffset-obstacle.lane*2.2f)<1.3f;
            if(hit) EndRun(Phase.Failed);
            else next++;
        }
        if(distance>=Finish) EndRun(Phase.Finished);
    }

    void EndRun(Phase result)
    {
        phase=result;
        best=Mathf.Max(score,best);
        PlayerPrefs.SetInt("avenue-night-best",best);
        PlayerPrefs.Save();
    }

    string Cue()
    {
        if(next>=course.Length) return "Bridge exit ahead";
        switch(course[next].action)
        {
            case Action.Jump: return "JUMP  ·  Fallen barricade";
            case Action.Slide: return "SLIDE  ·  Low scaffold";
            default: return "DODGE  ·  Parked van";
        }
    }

    void OnGUI()
    {
        var safe=Screen.safeArea;
        float scale=Mathf.Min(safe.width/400f,safe.height/550f);
        float w=safe.width/scale,h=safe.height/scale;
        GUI.matrix=Matrix4x4.TRS(new Vector3(safe.x,Screen.height-safe.yMax,0),Quaternion.identity,Vector3.one*scale);
        var label=new GUIStyle(GUI.skin.box){fontSize=18,alignment=TextAnchor.MiddleCenter};
        GUI.Box(new Rect(12,12,w-24,42),"NIGHT MARKET     ◆ "+score+"     "+Mathf.CeilToInt((Finish-distance)/Speed)+" s",label);
        if(phase==Phase.Running)
        {
            if(next==course.Length || course[next].z-distance<18)
                GUI.Box(new Rect(w/2-145,h-65,290,42),Cue(),label);
            return;
        }
        string title=phase==Phase.Ready?"NIGHT MARKET EXPRESS":phase==Phase.Finished?"Delivery complete":"Run ended";
        string detail=phase==Phase.Ready?"45 seconds to the bridge exit":phase==Phase.Failed?Cue():score+" gems   ·   Best "+best;
        GUI.Box(new Rect(w/2-184,h/2-100,368,200),"");
        GUI.Label(new Rect(w/2-180,h/2-90,360,37),title,label);
        GUI.Label(new Rect(w/2-180,h/2-48,360,32),detail,label);
        GUI.Label(new Rect(w/2-180,h/2-10,360,36),"← → lanes    ↑ jump    ↓ slide",label);
        if(GUI.Button(new Rect(w/2-90,h/2+39,180,44),phase==Phase.Ready?"Start run":"Run again",new GUIStyle(GUI.skin.button){fontSize=20}))
        {
            if(phase==Phase.Ready) phase=Phase.Running;
            else UnityEngine.SceneManagement.SceneManager.LoadScene(0);
        }
    }
    void OnDestroy() { foreach(var mat in palette.Values) Destroy(mat); foreach(var mesh in pavementMeshes) Destroy(mesh); }
}
