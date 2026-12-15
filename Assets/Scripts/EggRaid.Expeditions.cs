using UnityEngine;

public sealed partial class EggRaid
{
    static readonly string[] RegionNames={"Home harbor","Tidal Islands","Lantern Mangroves","Windward Cliffs","Ember Caldera","Beaver Bend","Snowcap Rookery","Moonflower Cavern"};
    static readonly string[] MangroveItems={"Kingfisher feather","Otter shell","Turtle egg"};
    readonly int[] deliveries=new int[6];
    int expeditionLevel, beaverParts, calderaWalls;
    DiscoveryTrail Discovery => trail as DiscoveryTrail;
    bool routeMenu, holdingParcel, cliffInvitation;
    Texture2D destinationMaps;
    ExpeditionMap trail;
    ExpeditionPursuer pursuer;
    Transform trailRoot, parcel;
    bool OnTrail => expeditionLevel>=3;
    int CurrentLevel => OnTrail ? expeditionLevel : atSea ? 2 : 1;
    int Stage => deliveries[expeditionLevel-3];
    string ParcelName => Discovery!=null ? Discovery.CargoName(Stage) : expeditionLevel==3 ? MangroveItems[Stage] : expeditionLevel==4 ? "Condor egg" : "Ember egg";

    int LastOpenLevel
    {
        get
        {
            if(!FerryUnlocked) return 1;
            if(!CollectionComplete) return 2;
            for(int i=0;i<deliveries.Length;i++)
                if(deliveries[i]<3) return i+3;
            return RegionNames.Length;
        }
    }

    void RestoreTrails(SaveData saved)
    {
        for(int i=0;i<deliveries.Length;i++)
        {
            bool open=i==0 ? CollectionComplete : deliveries[i-1]==3;
            deliveries[i]=open && saved.deliveries!=null && i<saved.deliveries.Length
                ? Mathf.Clamp(saved.deliveries[i],0,3) : 0;
        }
        beaverParts=deliveries[3] switch {
            1 => 1, 2 => (saved.beaverParts & 4)!=0 ? 5 : 3, 3 => 7, _ => 0
        };
        calderaWalls=saved.calderaWalls & 7;
        equippedOutfit=OwnsOutfit(saved.outfit) ? saved.outfit : 0;
        expeditionLevel=saved.expeditionLevel>=3 && saved.expeditionLevel<=LastOpenLevel ? saved.expeditionLevel : 0;
        if(OnTrail) { visitedIslands=true; atSea=false; }
    }

    void SailTo(int level)
    {
        if(!CanSail || level<1 || level>LastOpenLevel || level==CurrentLevel) return;
        routeMenu=false;
        cliffInvitation=false;
        adDeliveryOffer=false;
        // Consume the milestone on the first confirmed trip, even when offline
        // or on cooldown. Closing the ad resumes SailTo without re-entering it.
        bool milestone=level==pendingAdDestination && level==MilestoneDestination;
        pendingAdDestination=0;
        if(milestone)
        {
            SaveProgress();
            adDeparture=level;
            if(BeginAd(FullAd)) return;
            adDeparture=0;
        }
        atSea=level==2;
        expeditionLevel=level>=3 ? level : 0;
        messageUntil=0;
        ApplyRegion();
        SaveProgress();
    }

    bool OfferCliffs => cliffInvitation && expeditionLevel==3 && CanSail;

    Rect CliffChoice(bool sail)
    {
        var rect=FerryRect;
        rect.x+=(sail ? .51f : -.51f)*rect.width;
        return rect;
    }

    Rect RouteRow(int index)
    {
        // Draw and test the same eight postcards, in map order.
        Rect panel=ManagerRect;
        float h=panel.height, pad=h*.024f, header=h*.15f;
        if(index==9) return new Rect(panel.xMax-pad-header,panel.yMax-pad-header,header,header);
        if(index==0) return new Rect(panel.x+pad,panel.yMax-pad-header,panel.width-3*pad-header,header);
        float width=(panel.width-5*pad)/4, height=(h-header-4*pad)/2;
        return new Rect(panel.x+pad+(index-1)%4*(width+pad),
            panel.yMax-header-2*pad-height-(index-1)/4*(height+pad),width,height);
    }

    ShopAction RouteAction(Vector2 point)
    {
        for(int level=1;level<=LastOpenLevel;level++)
            if(level!=CurrentLevel && RouteRow(level).Contains(point)) return (ShopAction)((int)ShopAction.Route1+level-1);
        return RouteRow(9).Contains(point) ? ShopAction.Ferry : ShopAction.None;
    }

    void DrawRoutes(GUIStyle style)
    {
        JournalBox(new Rect(0,0,Screen.width,Screen.height),new Color(.09f,.06f,.22f,.68f),0);
        Rect header=GuiRect(RouteRow(0)), close=GuiRect(RouteRow(9));
        MenuPanel(GuiRect(ManagerRect),SkyPaper);
        Picture(new Rect(header.x,header.y,header.height,header.height),GuideIcon.Ferry);
        header.xMax=close.xMax;
        MenuTitle(header,"Where shall we sail?");
        Puff(close,RosePaper,close.height*.45f);
        Sticker(InsetJournal(close,close.height*.16f),34);

        int unlocked=LastOpenLevel;
        for(int level=1;level<=RegionNames.Length;level++)
        {
            bool open=level<=unlocked, here=level==CurrentLevel;
            Rect card=GuiRect(RouteRow(level));
            float w=card.width, h=card.height;
            Color fill=here?Honey:open?Color.Lerp(Milk,TrailFlower(level),.48f):new Color32(225,222,237,255);
            Puff(card,fill,h*.15f,here,open && !here);
            if(destinationMaps)
            {
                float aspect=destinationMaps.width/(float)(RegionNames.Length*destinationMaps.height);
                float height=Mathf.Min(h*.51f,w*.86f/aspect);
                var map=new Rect(card.center.x-height*aspect*.5f,card.y+h*.075f,height*aspect,height);
                GUI.DrawTextureWithTexCoords(map,destinationMaps,new Rect((level-1)/8f,0,.125f,1));
            }
            var badge=new Rect(card.x+w*.055f,card.y+h*.055f,h*.2f,h*.2f);
            JournalBox(InsetJournal(badge,-h*.012f),BerryInk,badge.height);
            JournalBox(badge,here?Honey:Milk,badge.height*.5f);
            BookText(badge,level.ToString(),Mathf.RoundToInt(h*.13f));
            BookText(new Rect(card.x,card.y+h*.55f,w,h*.16f),RegionNames[level-1],Mathf.RoundToInt(w*.092f));

            var strip=new Rect(card.x+w*.08f,card.y+h*.72f,w*.84f,h*.22f);
            JournalBox(strip,here?Milk:open?MintPaper:new Color32(245,244,252,255),strip.height*.5f);
            var icon=Square(new Vector2(strip.x+strip.height*.58f,strip.center.y),strip.height*.96f);
            if(here || !open) Sticker(icon,here?48:47);
            else Picture(icon,GuideIcon.Ferry);
            strip.xMin=icon.xMax;
            if(!open && level==3)
            {
                for(int i=0;i<4;i++)
                    Sticker(Square(new Vector2(strip.x+strip.width*(i+.5f)/4,strip.center.y),strip.width*.24f),4+i,tierCounts[4+i]==0);
            }
            else
            {
                string hint=here?"Here":open?"Sail":"Finish "+(level-1);
                BookText(strip,hint,Mathf.RoundToInt(w*.105f));
            }
        }
    }

    void BuildTrail()
    {
        trailRoot=Root(RegionNames[expeditionLevel-1],Vector3.zero);
        trail=expeditionLevel switch {
            3 => new MangroveTrail(islandMaterial,trailRoot),
            4 => new CliffTrail(islandMaterial,trailRoot),
            5 => new CalderaTrail(islandMaterial,trailRoot),
            _ => new DiscoveryTrail(expeditionLevel,islandMaterial,trailRoot,beaverParts)
        };
        if(trail is CalderaTrail caldera) caldera.RestoreWalls(calderaWalls);
        if(expeditionLevel<=4) pursuer=new ExpeditionPursuer(expeditionLevel,islandMaterial,trailRoot);
        if(expeditionLevel<=5) TidalIslands.Ferry(islandMaterial,trailRoot,expeditionLevel==5 ? CalderaTrail.FerryLanding : Vector3.zero);
        trail.ShowProgress(Stage);
        PlaceParcel();
    }

    void PlaceParcel()
    {
        if(parcel) { parcel.gameObject.SetActive(false); Destroy(parcel.gameObject); }
        parcel=null;
        holdingParcel=false;
        if(Stage==3) return;
        if(Discovery!=null) parcel=Discovery.BuildParcel(Stage);
        else if(expeditionLevel==3 && Stage<2)
        {
            var mesh=new DioramaMesh();
            if(Stage==0)
            {
                mesh.Beam(new Vector3(-.35f,-.32f,0),new Vector3(.35f,.45f,0),.04f,Color.white);
                mesh.Oval(new Vector3(.04f,.07f,0),new Vector3(.19f,.46f,.08f),DioramaMesh.Ink("28BEE1"),-40);
            }
            else
            {
                mesh.Oval(Vector3.zero,new Vector3(.42f,.32f,.18f),DioramaMesh.Ink("FFBC9E"));
                for(int i=-2;i<=2;i++)
                    mesh.Beam(Vector3.down*.23f,new Vector3(i*.15f,.22f-Mathf.Abs(i)*.04f,.12f),.035f,Color.white);
            }
            parcel=mesh.Finish(ParcelName,islandMaterial,trailRoot);
        }
        else parcel=SuneggArt.Egg(islandMaterial,trailRoot,DioramaMesh.Ink(expeditionLevel==5?"FF8948":expeditionLevel==4?"D4CCB4":"95CE94"));
        parcel.name=ParcelName;
        parcel.position=trail.Pickup(Stage)+Vector3.up;
        if(expeditionLevel==6) Discovery.PlaceRiverFind(parcel,Stage);
    }

    Vector3 TrailCheckpoint => Stage==0 ? Vector3.zero : trail.Goal(Stage-1);

    void StepTrail(float dt)
    {
        int stage=Stage;
        if(stage<3 && !holdingParcel && Discovery!=null && Discovery.SelectFind(runner.position,stage)) PlaceParcel();
        bool hit=trail.Tick(dt,runner.position,stage,holdingParcel);
        if(trail is CalderaTrail caldera && caldera.OpenWallMask!=calderaWalls)
        {
            calderaWalls=caldera.OpenWallMask;
            PlayCue(Cue.Rock);
            SaveProgress();
        }
        if(stage==3) return;
        bool caughtByPursuer=false;
        if(pursuer!=null)
        {
            var p=runner.position;
            bool exposed=stage==2 && holdingParcel && (expeditionLevel==3 ? p.x>22.5f && p.x<25.5f : p.z>36 && p.z<47);
            if(exposed)
            {
                if(!pursuer.Actor.gameObject.activeSelf)
                {
                    pursuer.Begin(p,trail.Goal(stage),stage);
                    PlayCue(Cue.Alert);
                }
                caughtByPursuer=pursuer.Tick(dt,p,trail.IsChaseSheltered(p,stage));
            }
            else pursuer.Leave(dt,p);
        }
        bool atGoal=Vector3.Distance(runner.position,trail.Goal(stage))<=1.45f;
        if(holdingParcel && (hit || caughtByPursuer && !atGoal))
        {
            pursuer?.End();
            Discovery?.ResetTrip();
            runner.position=TrailCheckpoint;
            holdingParcel=false;
            parcel.position=trail.Pickup(stage)+Vector3.up;
            if(expeditionLevel==6) Discovery.PlaceRiverFind(parcel,stage);
            deliveryMessage="Dropped "+ParcelName+" • Retry from checkpoint";
            messageUntil=Time.time+2;
            PlayCue(Cue.Lost);
            return;
        }
        if(!holdingParcel)
        {
            parcel.position=trail.Pickup(stage)+Vector3.up*(.95f+.1f*Mathf.Sin(Time.time*2));
            if(expeditionLevel==6) Discovery.PlaceRiverFind(parcel,stage);
            if(Vector3.Distance(runner.position,trail.Pickup(stage))>1.35f) return;
            if(expeditionLevel==6) parcel.localScale=Vector3.one;
            StartCargoTrip();
            holdingParcel=true;
            if(expeditionLevel==4 && stage==0)
            {
                Vector3 descent=trail.Goal(stage)-runner.position;
                yaw=Mathf.Atan2(descent.x,descent.z)*Mathf.Rad2Deg;
                PositionCamera();
            }
            messageUntil=0;
            PlayCue(Cue.Pickup);
        }
        avatar.Hold(parcel);
        if(!atGoal) return;
        pursuer?.End();
        if(Discovery!=null)
        {
            Discovery.Bank(stage);
            if(expeditionLevel==6) beaverParts=Discovery.PartsMask;
        }
        deliveries[expeditionLevel-3]++;
        if(expeditionLevel==3 && Stage==3) cliffInvitation=true;
        if(expeditionLevel>=6 && Stage==3 && previewOutfit==expeditionLevel-5) equippedOutfit=previewOutfit;
        trail.ShowProgress(Stage);
        PlaceParcel();
        deliveryMessage=Stage==3 ? RegionNames[expeditionLevel-1]+" complete!" : "Delivery saved • "+Stage+"/3";
        messageUntil=Time.time+3;
        BankDelivery(Stage==3);
        PlayCue(Cue.Success);
    }

}
