using UnityEngine;

public sealed partial class EggRaid
{
    static readonly Vector3 HarborDock=new Vector3(-21,0,-10);
    Transform harbor, archipelago;
    Skybox paintedSky;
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

    void ApplyRegion()
    {
        if(atSea && !archipelago)
        {
            archipelago=Root("Tidal Islands",Vector3.zero);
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
        // Keep distant landforms in the same palette as the horizon.
        var mist=expeditionLevel switch
        {
            5 => "F5BF9C", 6 => "CFE0CA", 7 => "C6E2FB", 8 => "776397",
            _ => "B5E1E6"
        };
        Shader.SetGlobalColor("_StoryMist",DioramaMesh.Ink(mist));
        view.clearFlags=paintedSky.enabled ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
        if(OnTrail) BuildTrail();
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
        if(islands.HitByWildlife(carried,runner.position))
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
        if(tierCounts[tier]==0 && hatched<int.MaxValue)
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
            int payout=Treasures.Payout[carried];
            coins=(int)System.Math.Min(int.MaxValue,(long)coins+payout);
            deliveryMessage=Treasures.Names[carried]+" delivered • +"+payout+" coins";
        }
        finds[carried].position=Treasures.Sites[carried]+Vector3.up;
        finds[carried].gameObject.SetActive(CollectionComplete);
        PlayCue(Cue.Success);
        carried=-1;
        islands.ResetEncounter();
        messageUntil=Time.time+4;
        SaveProgress();
    }

    // A north-up chart shows the reliable southern crossings even when the tide turns.
    void DrawIslandChart(Rect safe,float top)
    {
        float unit=Mathf.Min(safe.width*.0021f,safe.height*.0045f);
        float left=safe.xMax-10-104*unit;
        Color ocean=new Color32(28,77,92,240);
        void Tile(float x,float z,float width,float depth,Color color)
        {
            var rect=new Rect(left+(x+32-width/2)*unit,top+(24-z-depth/2)*unit,width*unit,depth*unit);
            GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,0);
        }
        Tile(20,0,104,48,ocean);
        for(int i=0;i<3;i++) Tile(-15+35*i,0,29,44,new Color32(111,150,112,255));
        for(int i=0;i<2;i++)
        {
            Tile(2.5f+i*35,-10,7,3,Color.white);
            if(islands.LowTide) Tile(2.5f+i*35,10,7,3,Color.white);
        }
        var reef=CoastalBend.Reef;
        Tile(reef.x,(reef.low+reef.high)*.5f,1.6f,reef.high-reef.low,new Color32(50,102,88,255));
        Tile(home.x,home.z,4,4,new Color32(27,222,231,255));
        for(int i=0;i<finds.Length;i++)
            if(carried!=i && finds[i].gameObject.activeSelf)
                Tile(Treasures.Sites[i].x,Treasures.Sites[i].z,3,3,new Color32(255,198,58,255));
        Tile(runner.position.x,runner.position.z,4,4,Color.black);
        Tile(runner.position.x,runner.position.z,2.6f,2.6f,Color.white);
    }

}
