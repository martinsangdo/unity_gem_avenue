using UnityEngine;

public sealed partial class EggRaid
{
    static readonly Vector3 HarborDock=new Vector3(-21,0,-10);
    Transform harbor, archipelago;
    Skybox paintedSky;
    RegionAir air;
    TidalIslands islands;
    readonly Transform[] finds=new Transform[4];
    readonly Transform[] dockPairs=new Transform[4];
    Transform peckingBird;
    float birdHop;
    int carried=-1;
    bool atSea, wildlifePage, visitedIslands;
    string deliveryMessage;
    float messageUntil;
    int EggKinds { get { int total=0; for(int i=0;i<4;i++) if(tierCounts[i]>0) total++; return total; } }
    bool FerryUnlocked=>EggKinds==4;
    bool CanSail=>runner && FerryUnlocked && phase==Phase.Exploring && carried<0 && !holdingParcel &&
        Vector3.Distance(runner.position,OnTrail?Vector3.zero:atSea?TidalIslands.Dock:HarborDock)<3;
    Rect FerryRect=>new Rect(Screen.safeArea.center.x-ShopRect.width/2,ShopRect.y,ShopRect.width,ShopRect.height);

    bool BeginFirstCrossing()
    {
        if(visitedIslands || !FerryUnlocked) return false;
        atSea=true;
        visitedIslands=true;
        deliveryMessage="Level 1 complete! Welcome to the Tidal Islands.";
        messageUntil=Time.time+4;
        return true;
    }

    void Travel()
    {
        if(!CanSail) return;
        if(LastOpenLevel==2) SailTo(atSea?1:2);
        else routeMenu=!routeMenu;
    }

    // Run once when a destination is built. Small moving parts still receive shadows,
    // but don't each need a separate draw into the mobile shadow map.
    static void LimitDetailShadows(Transform region)
    {
        if(!Application.isMobilePlatform && QualitySettings.GetQualityLevel()>2) return;
        foreach(var renderer in region.GetComponentsInChildren<MeshRenderer>(true))
        {
            Vector3 size=Vector3.Scale(renderer.localBounds.size,renderer.transform.lossyScale);
            if(size.sqrMagnitude<1.5f*1.5f)
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    // Static scenery shares the landscape palette and never participates in collision.
    void AddLandmarks(Transform parent,int level)
    {
        var obj=new GameObject("Shore and settlement details");
        obj.transform.SetParent(parent,false);
        var mesh=Resources.Load<Mesh>("Places/Region"+level);
        // The player never needs a second, CPU-readable copy of the baked geometry.
        if(!Application.isEditor && mesh.isReadable) mesh.UploadMeshData(true);
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=obj.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=Resources.Load<Material>("BiomeGround");
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void ApplyRegion()
    {
        if(atSea && !archipelago)
        {
            archipelago=Root("Tidal Islands",Vector3.zero);
            AddLandmarks(archipelago,2);
            islands=new TidalIslands(islandMaterial,archipelago);
            TidalIslands.Ferry(islandMaterial,archipelago,TidalIslands.Dock);
            for(int i=0;i<finds.Length;i++)
            {
                finds[i]=Treasures.Model(i,false,islandMaterial,archipelago);
                finds[i].localScale=Vector3.one*1.85f;
                var pair=Root(Treasures.Names[i]+" discovery",home+new Vector3((i-1.5f)*2,0,2.2f));
                pair.SetParent(archipelago,true);
                Treasures.Model(i,true,characterMaterial,pair);
                var souvenir=Treasures.Model(i,false,islandMaterial,pair);
                souvenir.localPosition=new Vector3(.68f,.28f,-.25f);
                dockPairs[i]=pair;
            }
            peckingBird=Treasures.Model(3,true,characterMaterial,archipelago);
            peckingBird.name="Sea glass shorebird";
            LimitDetailShadows(archipelago);
        }
        if(trailRoot) { trailRoot.gameObject.SetActive(false); Destroy(trailRoot.gameObject); }
        pursuer=null; trail=null; parcel=null; holdingParcel=false;
        view.backgroundColor=DioramaMesh.Ink(expeditionLevel==8 ? "79778F" : expeditionLevel==7 ? "CADFEC" : "AFDDE0");
        if(!paintedSky)
        {
            paintedSky=view.gameObject.AddComponent<Skybox>();
            paintedSky.material=Resources.Load<Material>("AspenSky");
        }
        paintedSky.enabled=expeditionLevel!=8;
        LightRegion(CurrentLevel);
        SelectTheme();
        if(QualitySettings.GetQualityLevel()>=2)
        {
            air??=new RegionAir(transform);
            air.SetRegion(CurrentLevel);
        }
        // Keep distant landforms in the same palette as the horizon.
        var mist=expeditionLevel switch
        {
            5 => "F5BF9C", 6 => "CFE0CA", 7 => "C6E2FB", 8 => "776397",
            _ => "B5E1E6"
        };
        Shader.SetGlobalColor("_StoryMist",DioramaMesh.Ink(mist));
        view.clearFlags=paintedSky.enabled ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
        if(OnTrail)
        {
            BuildTrail();
            AddLandmarks(trailRoot,CurrentLevel);
            LimitDetailShadows(trailRoot);
        }
        BuildScenicTrail();
        DressForArrival();
        deck.gameObject.SetActive(!OnTrail);
        foreach(var pet in pets) if(pet) pet.gameObject.SetActive(!OnTrail);
        harbor.gameObject.SetActive(!atSea && !OnTrail);
        if(archipelago) archipelago.gameObject.SetActive(atSea);
        runner.position=OnTrail ? Vector3.zero : home;
        if(atSea || OnTrail)
        {
            yaw=expeditionLevel>=6 ? 0 : 90;
            runner.rotation=Quaternion.Euler(0,yaw,0);
        }
        cameraFocus=CameraTarget();
        PositionCamera();
        RefreshCompanion();
        RefreshVillage();
        if(atSea) StepHunt();
    }

    bool CollectionComplete => tierCounts[4]>0 && tierCounts[5]>0 && tierCounts[6]>0 && tierCounts[7]>0;

    void StepHunt()
    {
        bool nearGlass=Vector3.Distance(runner.position,Treasures.Sites[0])<4.5f;
        birdHop=Mathf.MoveTowards(birdHop,nearGlass?1:0,Time.deltaTime*1.6f);
        peckingBird.position=Treasures.Sites[0]+new Vector3(.65f+birdHop*1.9f,.08f+.85f*Mathf.Sin(birdHop*Mathf.PI),.1f);
        float peck=Mathf.Pow(Mathf.Max(0,Mathf.Sin(Time.time*3.4f)),4f);
        peckingBird.rotation=Quaternion.Euler(16f*peck-8f*Mathf.Sin(2*Mathf.PI*birdHop),-90,0);
        for(int i=0;i<finds.Length;i++)
        {
            dockPairs[i].gameObject.SetActive(tierCounts[4+i]>0);
            bool available=carried==i || (tierCounts[4+i]==0 || CollectionComplete) && (i!=1 || islands.LowTide);
            finds[i].gameObject.SetActive(available);
            if(!available) continue;
            if(carried<0 && Vector3.Distance(runner.position,Treasures.Sites[i])<1.7f)
            {
                StartCargoTrip();
                carried=i;
                PlayCue(Cue.Pickup);
            }
            if(carried==i)
            {
                finds[i].localScale=Vector3.one;
                avatar.Hold(finds[i]);
            }
            else
            {
                finds[i].localScale=Vector3.one*1.85f;
                finds[i].position=Treasures.Sites[i]+Vector3.up*(i==0?.17f:.8f+.12f*Mathf.Sin(Time.time*2+i));
                finds[i].rotation=i==0 ? Quaternion.Euler(8,22,-14) : Quaternion.Euler(0,Time.time*36,0);
            }
        }
        bool warning=islands.ActiveAttacker;
        bool hit=islands.HitByWildlife(carried,runner.position);
        if(!warning && islands.ActiveAttacker) PlayCue(Cue.Alert);
        if(hit)
        {
            finds[carried].position=Treasures.Sites[carried]+Vector3.up;
            carried=-1;
            runner.position=home;
            PlayCue(Cue.Lost);
            deliveryMessage="Treasure dropped! Move clear of the warning circle.";
            messageUntil=Time.time+3;
            islands.ResetEncounter();
            return;
        }
        if(carried<0 || Vector3.Distance(runner.position,home)>=1.7f) return;
        int tier=4+carried;
        bool discovered=tierCounts[tier]==0 && hatched<int.MaxValue;
        int payout=discovered ? DeliveryReward : Treasures.Payout[carried];
        if(discovered)
        {
            tierCounts[tier]=1;
            recentSlots[hatched%recentSlots.Length]=tier;
            hatched++;
            if(!customDisplay) ShowPet(hatched);
            AnnounceFriend(tier);
            deliveryMessage=PetName(tier)+" unlocked! Tap the paw.";
        }
        else
        {
            deliveryMessage=Treasures.Names[carried]+" delivered • +"+payout+" coins";
        }
        finds[carried].position=Treasures.Sites[carried]+Vector3.up;
        finds[carried].gameObject.SetActive(CollectionComplete);
        PlayCue(Cue.Success);
        carried=-1;
        islands.ResetEncounter();
        messageUntil=Time.time+4;
        BankDelivery(discovered && CollectionComplete,payout);
    }

    // A north-up chart shows the reliable southern crossings even when the tide turns.
    void DrawIslandChart(Rect safe,float top)
    {
        float unit=Mathf.Min(safe.width*.0021f,safe.height*.0045f);
        float left=safe.xMax-10-104*unit;
        Color ocean=new Color32(65,166,201,245);
        void Tile(float x,float z,float width,float depth,Color color)
        {
            var rect=new Rect(left+(x+32-width/2)*unit,top+(24-z-depth/2)*unit,width*unit,depth*unit);
            JournalBox(rect,color,Mathf.Min(rect.width,rect.height)*.21f);
        }
        Puff(new Rect(left-5,top-5,104*unit+10,48*unit+10),ocean,10*unit+5,interactive:false);
        for(int i=0;i<3;i++) Tile(-15+35*i,0,29,44,LeafPaper);
        for(int i=0;i<2;i++)
        {
            Tile(2.5f+i*35,-10,7,3,Color.white);
            if(islands.LowTide) Tile(2.5f+i*35,10,7,3,Color.white);
        }
        var reef=CoastalBend.Reef;
        Tile(reef.x,(reef.low+reef.high)*.5f,1.6f,reef.high-reef.low,new Color32(50,102,88,255));
        Rect Marker(Vector3 at,float size)=>Square(new Vector2(left+(at.x+32)*unit,top+(24-at.z)*unit),size*unit);
        Picture(Marker(home,12),GuideIcon.Home);
        for(int i=0;i<finds.Length;i++)
            if(carried!=i && finds[i].gameObject.activeSelf)
                Picture(Marker(Treasures.Sites[i],10),TreasurePictures[i]);
        Tile(runner.position.x,runner.position.z,6,6,BerryInk);
        Tile(runner.position.x,runner.position.z,4,4,Color.white);
    }

}
