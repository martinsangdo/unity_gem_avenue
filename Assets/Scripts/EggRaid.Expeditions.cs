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
        Rect panel=ManagerRect;
        float row=panel.height/6;
        if(index>=1 && index<=8)
        {
            float w=panel.width*.5f;
            return new Rect(panel.x+(index-1)%2*w+3,panel.yMax-(2+(index-1)/2)*row,w-6,row*.92f);
        }
        if(index==9) index=5;
        return new Rect(panel.x+row*.25f,panel.yMax-(index+1)*row,panel.width-row*.5f,row*.9f);
    }

    ShopAction RouteAction(Vector2 point)
    {
        for(int level=1;level<=LastOpenLevel;level++)
            if(level!=CurrentLevel && RouteRow(level).Contains(point)) return (ShopAction)((int)ShopAction.Route1+level-1);
        return RouteRow(9).Contains(point) ? ShopAction.Ferry : ShopAction.None;
    }

    void DrawRoutes(GUIStyle style)
    {
        GUI.DrawTexture(GuiRect(ManagerRect),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color(.07f,.14f,.18f,.98f),0,10);
        HudText(GuiRect(RouteRow(0)),"Choose a ferry destination",style,Color.white);
        var labels=new GUIStyle(style){alignment=TextAnchor.MiddleLeft};
        for(int level=1;level<=RegionNames.Length;level++)
        {
            bool open=level<=LastOpenLevel;
            string detail=level==CurrentLevel ? "You are here" : open ? "Sail here" :
                level==3 ? "Discover all four tidal animals" : "Complete Level "+(level-1);
            Rect row=GuiRect(RouteRow(level));
            Color fill=open && level!=CurrentLevel ? new Color(.09f,.39f,.33f) : new Color(.21f,.26f,.28f);
            GUI.DrawTexture(row,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,fill,0,10);
            float inset=row.height*.10f;
            Rect content=row;
            content.xMin+=inset;
            if(destinationMaps)
            {
                int count=RegionNames.Length;
                float aspect=destinationMaps.width/(float)(count*destinationMaps.height);
                float height=Mathf.Min(row.height-2*inset,row.width*.28f/aspect);
                var thumbnail=new Rect(content.x,row.center.y-height*.5f,height*aspect,height);
                GUI.DrawTextureWithTexCoords(thumbnail,destinationMaps,new Rect((level-1f)/count,0,1f/count,1));
                content.xMin=thumbnail.xMax+2*inset;
            }
            content.xMax-=inset;
            labels.fontSize=Mathf.RoundToInt(row.height*.25f);
            content.height*=.50f;
            HudText(content,level+"  "+RegionNames[level-1],labels,Color.white);
            content.y+=content.height;
            labels.fontSize=Mathf.RoundToInt(row.height*.20f);
            HudText(content,detail,labels,new Color(1,.91f,.64f));
        }
        HudButton(RouteRow(9),"Close","",style,new Color(.16f,.28f,.32f));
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
                if(!pursuer.Actor.gameObject.activeSelf) pursuer.Begin(p,trail.Goal(stage),stage);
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
        SaveProgress();
        PlayCue(Cue.Success);
    }

}
