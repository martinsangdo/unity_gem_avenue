using UnityEngine;

public sealed partial class EggRaid : MonoBehaviour
{
    enum Phase { Exploring, Carrying, Hatching }
    Phase phase;
    readonly Vector3 home = new Vector3(-15, 0, 0);
    sealed class RaidNest
    {
        public readonly string name;
        public readonly Vector3 position;
        public readonly int respawnSeconds;
        public readonly float speed, reaction;
        public readonly Color color;
        public Transform guard, egg;
        public long readyAt;

        public RaidNest(string name, Vector3 position, string tint, float speed, float reaction, int respawn)
        {
            this.name=name; this.position=position; color=DioramaMesh.Ink(tint);
            this.speed=speed; this.reaction=reaction; respawnSeconds=respawn;
        }
        public Vector3 PatrolCenter => position + Vector3.forward*(position.z>6 ? -3.1f : 3.1f);
    }

    readonly RaidNest[] nests = {
        new RaidNest("Sun",new Vector3(15,0,0),"FFC53D",3.0f,2.6f,0),
        new RaidNest("Jade",new Vector3(2,0,9),"37D9A0",3.5f,2.4f,20),
        new RaidNest("Amethyst",new Vector3(22,0,-8),"C986FF",2.65f,2.1f,45),
        new RaidNest("Coral",new Vector3(-6,0,-9),"FF786D",3.8f,2.2f,30)
    };
    const int CoralTier = 3;
    const float CoralWindup = .95f, CoralSpeed = 12f, CoralReach = 8f, CoralRecovery = .85f;
    enum CoralAttack { Windup, Charge, Recovery }
    CoralAttack coralAttack;
    float coralTimeLeft;
    Vector3 coralHeading;
    RoosterMotion coralMotion;
    int activeTier;
    readonly int[] tierCounts=new int[8], recentSlots=new int[24];
    string PetName(int i)=>i<4?nests[i].name:Treasures.Animals[i-4];
    Transform runner;
    Camera view;
    Texture2D splashIcon;
    double splashEndsAt = double.PositiveInfinity;
    Vector3 cameraFocus;
    Material islandMaterial,characterMaterial;
    Transform sails;
    SuneggArt.RunnerAvatar avatar;
    float guardDelay;
    const int MaxSpeedLevel = 10;
    int coins, speedLevel, shopFinger = -1;
    [System.Serializable]
    sealed class SaveData
    {
        public bool tidal, visitedIslands;
        public int pendingAdDestination;
        public float zoom;
        public int zoomVersion;
        public int pets, balance, level, baseLevel;
        public int expeditionLevel, beaverParts, outfit, calderaWalls;
        public int[] counts, slots, selected, deliveries;
        public long[] respawns;
        public int favoriteCode, albumMask;
        public int[] friendship, villagePlots;
        public string[] petNames;
    }

    const string ProgressKey = "Sunegg.Progress.v1";
    string saveKey = ProgressKey;
    bool ready, suspended;
    static long Now => System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    const int MaxBaseLevel = 4;
    int baseLevel;
    int DisplayCapacity => 8 + 4 * baseLevel;
    int BaseCost => 25 * (1 << baseLevel);
    enum ShopAction { None, Speed, Base, Pets, Rarest, Auto, MinusSun, PlusSun, MinusJade, PlusJade, MinusAmethyst, PlusAmethyst, MinusCoral, PlusCoral, Page, Ferry, Route1, Route2, Route3, Route4, Route5, Route6, Route7, Route8, Stay, ContinueCliffs, Outfit, Drum, Flute, Chime, Satchel, Friends, Bonus, AdGift, AdDelivery, Settings, AdInfo, Sound, Minimap, Reset, CancelReset, ConfirmReset }
    bool editingDisplay, customDisplay;
    readonly int[] selected=new int[8];
    Transform deck;
    int deckCapacity;
    int Shown => customDisplay ? System.Linq.Enumerable.Sum(selected) : Mathf.Min(hatched,DisplayCapacity);
    Rect PetsRect { get { var r=BaseRect; r.y+=r.height+6; return r; } }
    Rect ManagerRect
    {
        get
        {
            var safe=Screen.safeArea;
            float w=Mathf.Min(safe.width*.94f,safe.height*1.44f), h=safe.height*.93f;
            return new Rect(safe.center.x-w/2,safe.center.y-h/2,w,h);
        }
    }

    Rect ControlRect(ShopAction action)
    {
        var r=ManagerRect;
        float row=r.height/7, pad=Mathf.Min(row*.13f,Mathf.Max(0,row-44));
        if(action==ShopAction.Page) return new Rect(r.x+pad,r.y+row+pad,r.width-2*pad,row-pad);
        if(action==ShopAction.Pets) return new Rect(r.xMax-row,r.yMax-row,row,row);
        if(action==ShopAction.Rarest || action==ShopAction.Auto)
            return new Rect(r.x+pad+(action==ShopAction.Auto?r.width*.5f:0),r.y+pad,r.width*.5f-2*pad,row-pad);
        int index=(int)action-(int)ShopAction.MinusSun;
        return new Rect(r.xMax-(index%2==0?2:1)*row-pad,r.yMax-(index/2+2)*row,row-pad,row-pad);
    }

    static Rect GuiRect(Rect r) { r.y=Screen.height-r.yMax; return r; }

    ShopAction mouseShop, touchShop;
    Rect BaseRect
    {
        get { Rect r=ShopRect; r.y += r.height+6; return r; }
    }

    ShopAction ShopAt(Vector2 point)
    {
        if(routeMenu) return RouteAction(point);
        if(settingsOpen) return SettingsActionAt(point);
        if(editingDisplay)
        {
            for(int i=(int)ShopAction.Pets;i<=(int)ShopAction.Page;i++)
                if(ControlRect((ShopAction)i).Contains(point)) return (ShopAction)i;
            return ShopAction.None;
        }
        if(expeditionLevel==6)
        {
            if(satchelOpen) return SatchelActionAt(point);
            if(SatchelButton.Contains(point)) return ShopAction.Satchel;
        }
        if(rewardedAds && AdRect.Contains(point)) return ShopAction.Bonus;
        if(FriendsButton.Contains(point)) return ShopAction.Friends;
        var local=LocalAction(point);
        if(local!=ShopAction.None) return local;
        if(expeditionLevel!=6 && SettingsRect.Contains(point)) return ShopAction.Settings;
        if(OfferCliffs)
        {
            if(CliffChoice(false).Contains(point)) return ShopAction.Stay;
            if(CliffChoice(true).Contains(point)) return ShopAction.ContinueCliffs;
        }
        if(CanSail && FerryRect.Contains(point)) return ShopAction.Ferry;
        if(expeditionLevel==6) return ShopAction.None;
        if(PetsRect.Contains(point)) return ShopAction.Pets;
        if(BaseRect.Contains(point)) return ShopAction.Base;
        return ShopRect.Contains(point) ? ShopAction.Speed : ShopAction.None;
    }

    void Purchase(ShopAction action)
    {
        if(action==ShopAction.None) return;
        if(action!=ShopAction.Sound && action!=ShopAction.Base && action!=ShopAction.Speed &&
            (action<ShopAction.Drum || action>ShopAction.Chime) &&
            (action<ShopAction.Route1 || action>ShopAction.Route8)) PlayCue(Cue.Tap);
        if(action==ShopAction.Bonus)
        {
            SetSettingsOpen(true);
            bonusOpen=true;
            return;
        }
        if(action==ShopAction.AdGift || action==ShopAction.AdDelivery)
        {
            if(bonusOpen) BeginAd(action==ShopAction.AdGift ? GiftAd : DeliveryAd);
            return;
        }
        if(action==ShopAction.Friends) { SetFriends(true); return; }
        if(action==ShopAction.Satchel)
        {
            satchelOpen=!satchelOpen;
            moveFinger=lookFinger=secondLookFinger=-1;
            mouseMove=mouseLook=false;
            drag=Vector2.zero;
            return;
        }
        if(action==ShopAction.Settings || action==ShopAction.Pets) satchelOpen=false;
        if((int)action>=(int)ShopAction.Settings) { ApplySetting(action); return; }
        if((int)action>=(int)ShopAction.Route1 && (int)action<=(int)ShopAction.Route8)
        { SailTo(1+(int)action-(int)ShopAction.Route1); return; }
        if(action>=ShopAction.Outfit && action<=ShopAction.Chime) { UseLocalAction(action); return; }
        if(action==ShopAction.Stay) { cliffInvitation=false; return; }
        if(action==ShopAction.ContinueCliffs) { if(OfferCliffs) SailTo(4); return; }
        if(action==ShopAction.Ferry) { Travel(); return; }
        if(action==ShopAction.Page) { wildlifePage=!wildlifePage; return; }
        if(action==ShopAction.Speed) { BuySpeed(); return; }
        if(action==ShopAction.Base) { BuyBase(); return; }
        if(action==ShopAction.Pets) { editingDisplay=!editingDisplay; return; }
        if(action==ShopAction.Auto) customDisplay=false;
        else if(action==ShopAction.Rarest)
        {
            customDisplay=true;
            int free=DisplayCapacity;
            for(int i=tierCounts.Length-1;i>=0;i--)
            {
                selected[i]=Mathf.Min(tierCounts[i],free);
                free-=selected[i];
            }
        }
        else
        {
            int index=(int)action-(int)ShopAction.MinusSun;
            int tier=(wildlifePage?4:0)+index/2, change=index%2==0 ? -1 : 1;
            int count=VisibleCount(tier);
            if(change>0 && (Shown>=DisplayCapacity || count>=tierCounts[tier]) || change<0 && count==0) return;
            if(!customDisplay)
                for(int i=0;i<tierCounts.Length;i++) selected[i]=VisibleCount(i);
            customDisplay=true;
            selected[tier]+=change;
        }
        RefreshDisplay();
        SaveProgress();
    }

    int VisibleCount(int tier)
    {
        if(customDisplay) return selected[tier];
        int count=0;
        for(int i=0;i<pets.Length;i++) if(pets[i] && displayTiers[i]==tier) count++;
        return count;
    }

    void BuyBase()
    {
        if(baseLevel>=MaxBaseLevel || coins<BaseCost) return;
        coins-=BaseCost;
        baseLevel++;
        PlayCue(Cue.Upgrade);
        RefreshDisplay();
        SaveProgress();
    }

    void RefreshDisplay()
    {
        if(deckCapacity!=DisplayCapacity)
        {
            if(deck) {deck.gameObject.SetActive(false); Destroy(deck.gameObject);}
            deck=SuneggArt.DisplayDeck(islandMaterial,transform,DisplayCapacity);
            deck.position=home;
            deckCapacity=DisplayCapacity;
        }
        deck.gameObject.SetActive(!OnTrail);
        for(int i=0;i<pets.Length;i++)
        {
            if(!pets[i]) continue;
            pets[i].gameObject.SetActive(false);
            Destroy(pets[i].gameObject);
            pets[i]=null;
        }
        if(customDisplay)
        {
            int slot=0;
            for(int tier=tierCounts.Length-1;tier>=0;tier--)
                for(int i=0;i<selected[tier];i++,slot++) PlacePet(slot,slot+1,tier);
        }
        else for(int offset=Shown-1;offset>=0;offset--) ShowPet(hatched-offset);
    }

    float RunSpeed => 5.4f + speedLevel * .6f;
    int UpgradeCost => (speedLevel + 1) * 10;
    float StickRadius => Mathf.Max(32, Screen.safeArea.height * .115f);
    Vector2 StickHome => new Vector2(Screen.safeArea.xMin + StickRadius * 1.5f,
                                     Screen.safeArea.yMin + StickRadius * 1.5f);
    Rect ShopRect
    {
        get
        {
            Rect safe = Screen.safeArea;
            float height = Mathf.Clamp(safe.height * .068f, 44, 84);
            return new Rect(safe.xMax - height*2.9f - 12, safe.yMin + 12, height*2.9f, height);
        }
    }

    const int DeliveryReward=5;

    void BankDelivery(bool newlyCompleted,int payout=DeliveryReward)
    {
        coins=(int)System.Math.Min(int.MaxValue,(long)coins+payout);
        RecordDelivery(newlyCompleted);
        SaveProgress();
    }

    void SaveProgress()
    {
        var save = new SaveData { expeditionLevel=expeditionLevel, beaverParts=beaverParts, calderaWalls=calderaWalls, outfit=equippedOutfit, deliveries=deliveries, zoomVersion=ZoomVersion, zoom=cameraDistance, tidal=atSea, visitedIslands=visitedIslands,pets=hatched, balance=coins, level=speedLevel, baseLevel=baseLevel,
            pendingAdDestination=pendingAdDestination,
            favoriteCode=favorite<0?-1:favorite+1, friendship=friendship, petNames=petNames, albumMask=albumMask, villagePlots=villagePlots,
            counts=tierCounts, slots=recentSlots, selected=customDisplay ? selected : null,
            respawns=System.Array.ConvertAll(nests,n=>n.readyAt) };
        PlayerPrefs.SetString(saveKey, JsonUtility.ToJson(save));
        PlayerPrefs.Save();
    }

    void LoadProgress()
    {
        pendingAdDestination=0;
        cameraDistance=DefaultDistance;
        if (PlayerPrefs.HasKey(saveKey))
        {
            var saved = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(saveKey));
            if (saved != null)
            {
                if(saved.zoom>0 && !float.IsInfinity(saved.zoom))
                {
                    float minimum=saved.zoomVersion<ZoomVersion ? DefaultDistance : MinDistance;
                    cameraDistance=Mathf.Clamp(saved.zoom,minimum,MaxDistance);
                }
                hatched = Mathf.Max(0,saved.pets);
                // Before tiers were introduced every saved hatchling was a Sun pet.
                tierCounts[0]=hatched;
                if (saved.counts!=null && saved.counts.Length<=tierCounts.Length && System.Array.TrueForAll(saved.counts,n=>n>=0)
                    && System.Linq.Enumerable.Sum(saved.counts,n=>(long)n)==hatched)
                    saved.counts.CopyTo(tierCounts,0);
                atSea=saved.tidal && FerryUnlocked;
                // Older saves recorded the current region and animal discoveries, but no travel history.
                RestoreFriends(saved);
                visitedIslands=saved.visitedIslands || atSea || System.Array.Exists(tierCounts[4..],count=>count>0);
                RestoreTrails(saved);
                BeginFirstCrossing();
                // Old saves do not queue ads for already unlocked levels.
                if(saved.pendingAdDestination==MilestoneDestination && MilestoneDestination==LastOpenLevel)
                    pendingAdDestination=saved.pendingAdDestination;
                baseLevel=Mathf.Clamp(saved.baseLevel,0,MaxBaseLevel);
                RestoreRecentPets(saved.slots);
                if (saved.respawns!=null)
                    for(int i=0;i<Mathf.Min(nests.Length,saved.respawns.Length);i++) nests[i].readyAt=saved.respawns[i];
                coins = Mathf.Max(0,saved.balance);
                speedLevel = Mathf.Clamp(saved.level,0,MaxSpeedLevel);
                customDisplay=saved.selected!=null && saved.selected.Length>0 && saved.selected.Length<=selected.Length;
                int free=DisplayCapacity;
                if(customDisplay)
                    for(int i=tierCounts.Length-1;i>=0;i--)
                    {
                        selected[i]=Mathf.Clamp(i<saved.selected.Length?saved.selected[i]:0,0,Mathf.Min(tierCounts[i],free));
                        free-=selected[i];
                    }
            }
        }
        RefreshDisplay();
        ready = true;
    }

    void RestoreRecentPets(int[] previous)
    {
        // Older saves kept the last eight tiers and lifetime counts for the rest.
        var remaining=(int[])tierCounts.Clone();
        int known=Mathf.Min(hatched,previous?.Length ?? 0);
        for(int offset=0;offset<Mathf.Min(hatched,recentSlots.Length);offset++)
        {
            int index=hatched-1-offset;
            int tier=offset<known ? previous[index%previous.Length] : -1;
            if(tier<0 || tier>=remaining.Length || remaining[tier]==0)
                tier=System.Array.FindIndex(remaining,count=>count>0);
            recentSlots[index%recentSlots.Length]=tier;
            remaining[tier]--;
        }
    }

    void OnApplicationPause(bool paused)
    {
        if (!ready || suspended == paused) return;
        suspended = paused;
        SuspendAudio(paused || adShowing);
        if (paused) SaveProgress();
    }

    void OnApplicationQuit()
    {
        if (!ready || suspended) return;
        SaveProgress();
    }

    void BuySpeed()
    {
        if (speedLevel >= MaxSpeedLevel || coins < UpgradeCost) return;
        coins -= UpgradeCost;
        speedLevel++;
        PlayCue(Cue.Upgrade);
        SaveProgress();
    }

    Vector2 StickOrigin(Vector2 point) =>
        Vector2.Distance(point,StickHome) <= StickRadius ? StickHome : point;
    float timer, noticeUntil;
    int hatched, moveFinger = -1, lookFinger = -1;
    const int ZoomVersion=1;
    const float MinDistance=16f, DefaultDistance=24f, MaxDistance=36f;
    float cameraDistance=DefaultDistance;
    int secondLookFinger=-1;
    bool zoomDirty;
    float yaw = 90f, pitch = 30f;
    Vector2 previousMouse;
    bool mouseMove, mouseLook;
    Vector2 anchor, drag;
    bool caught;
    Transform Root(string label, Vector3 position)
    {
        var root = new GameObject(label).transform;
        root.SetParent(transform, false);
        root.position = position;
        return root;
    }

    static readonly int CourierFoot = Shader.PropertyToID("_CourierFoot");

    void Start()
    {
        titleFont=Resources.Load<Font>("SuneggRounded");
        splashIcon = Resources.Load<Texture2D>("SplashIcon");
        Input.simulateMouseWithTouches = false;
        Application.targetFrameRate = 60;
        view = Root("Follow camera",Vector3.zero).gameObject.AddComponent<Camera>();
        view.orthographic = false;
        // A tighter lens shows the next stretch while keeping existing pinch saves.
        view.fieldOfView = 56;
        view.nearClipPlane = .15f;
        view.farClipPlane = 220;
        view.clearFlags = CameraClearFlags.SolidColor;
        view.backgroundColor = DioramaMesh.Ink("AFDDE0");
        islandMaterial = new Material(Resources.Load<Shader>("MeadowTint"));
        characterMaterial=new Material(islandMaterial);
        characterMaterial.SetFloat("_Character",1);
        Shader.SetGlobalTexture("_StoryBrush",Resources.Load<Texture2D>("StoryBrush"));
        sun=Root("Afternoon sun",Vector3.zero).gameObject.AddComponent<Light>();
        sun.type=LightType.Directional;
        sun.transform.rotation=Quaternion.LookRotation(new Vector3(.45f,-1,.38f));
        sun.shadows=LightShadows.Soft;
        sun.shadowBias=.16f;
        GameplayQuality(true);
        sun.shadowNormalBias=.24f;
        harbor=Root("Harbor",Vector3.zero);
        SuneggArt.Island(islandMaterial,harbor);
        AddLandmarks(harbor,1);
        TidalIslands.Ferry(islandMaterial,harbor,HarborDock);
        var hatchery=Root("Hatchery",home);
        hatchery.SetParent(harbor,true);
        sails = SuneggArt.Hatchery(islandMaterial,hatchery);
        runner = Root("Raider",home);
        avatar = new SuneggArt.RunnerAvatar(characterMaterial,runner);
        runner.rotation = Quaternion.Euler(0,yaw,0);
        for(int i=0;i<nests.Length;i++)
        {
            var n=nests[i];
            var stand=Root(i==0?"Nest":n.name+" nest",n.position);
            stand.SetParent(harbor,true);
            SuneggArt.Nest(islandMaterial,stand,n.color);
            n.guard=Root(i==0?"Nest guard":n.name+" guardian",n.PatrolCenter);
            n.guard.SetParent(harbor,true);
            var rooster = SuneggArt.Rooster(characterMaterial,n.guard,n.color);
            if(i==CoralTier) coralMotion=rooster.GetComponent<RoosterMotion>();
            n.guard.localScale=Vector3.one*(1.2f+.12f*i);
            n.egg=SuneggArt.Egg(islandMaterial,harbor,n.color);
            n.egg.name=n.name+" egg";
            n.egg.localScale=Vector3.one*(1f+.17f*i);
            n.egg.position=n.position+Vector3.up;
        }
        BuildOrchardFence();
        cameraFocus = CameraTarget();
        PositionCamera();
#if UNITY_EDITOR
        SelectEditorSave();
#endif
        InitializeGuide();
        InitializeSettings();
        LoadProgress();
        StartAds();
        ApplyRegion();
        if(OnTrail) { runner.position=TrailCheckpoint; cameraFocus=CameraTarget(); PositionCamera(); }
    }

    Light sun;
    int previousSamples=-1;
    float previousShadowDistance;
    ShadowResolution previousShadowResolution;

    // QualitySettings are shared by every camera. Restore the original preset when the game scene closes.
    void GameplayQuality(bool active)
    {
        if(active==(previousSamples>=0)) return;
        if(active)
        {
            previousSamples=QualitySettings.antiAliasing;
            previousShadowDistance=QualitySettings.shadowDistance;
            previousShadowResolution=QualitySettings.shadowResolution;
            // Respect the two low-end presets. Medium uses the mobile budget in Editor too.
            int tier=QualitySettings.GetQualityLevel();
            if(tier<2) return;
            int samples=Application.isMobilePlatform || tier==2 ? 2 : 4;
            if(previousSamples<samples) QualitySettings.antiAliasing=samples;
            if(QualitySettings.shadows!=ShadowQuality.Disable)
            {
                // At maximum zoom the courier is 36 units away. Reserve space for the next bend.
                QualitySettings.shadowDistance=46;
                if(previousShadowResolution==ShadowResolution.Low)
                    QualitySettings.shadowResolution=ShadowResolution.Medium;
            }
        }
        else
        {
            QualitySettings.antiAliasing=previousSamples;
            QualitySettings.shadowDistance=previousShadowDistance;
            QualitySettings.shadowResolution=previousShadowResolution;
            previousSamples=-1;
        }
    }

    void OnDestroy()
    {
        ads.Dispose();
        if(adShowing) Time.timeScale=adPreviousScale;
        GameplayQuality(false);
        if(friendsOpen)
        {
            Time.timeScale=timeScaleBeforeSettings;
            Input.simulateMouseWithTouches=false;
        }
        ClearFrames();
        ReleaseSettings();
        if (islandMaterial) Destroy(islandMaterial);
        if (characterMaterial) Destroy(characterMaterial);
    }

    Vector2 ReadMovement()
    {
        float radius = StickRadius;
        if (Input.touchCount > 0)
        {
            mouseLook = mouseMove = false;
            bool hadPair=secondLookFinger>=0;
            Touch first=default, second=default;
            bool haveFirst=false, haveSecond=false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                bool left = touch.position.x < Screen.width * .5f;
                if (touch.phase == TouchPhase.Began)
                {
                    if (ShopAt(touch.position)!=ShopAction.None)
                    {
                        if(shopFinger<0) {shopFinger=touch.fingerId; touchShop=ShopAt(touch.position);}
                    }
                    else if (left && !settingsOpen && moveFinger < 0)
                    {
                        moveFinger = touch.fingerId;
                        anchor = StickOrigin(touch.position);
                    }
                    else if (!left && !editingDisplay && !settingsOpen)
                    {
                        if(lookFinger<0) lookFinger=touch.fingerId;
                        else if(secondLookFinger<0) secondLookFinger=touch.fingerId;
                    }
                }
                bool ended = touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled;
                if (touch.fingerId == shopFinger)
                {
                    if (touch.phase == TouchPhase.Ended && ShopAt(touch.position)==touchShop) Purchase(touchShop);
                    if (ended) shopFinger = -1;
                }
                else if (touch.fingerId == moveFinger)
                {
                    drag = ended ? Vector2.zero : Vector2.ClampMagnitude((touch.position-anchor)/radius,1);
                    if (ended) moveFinger = -1;
                }
                else if (touch.fingerId == lookFinger)
                {
                    first=touch;
                    haveFirst=!ended;
                }
                else if(touch.fingerId==secondLookFinger)
                {
                    second=touch;
                    haveSecond=!ended;
                }
            }
            if(haveFirst && haveSecond && !editingDisplay && !settingsOpen)
            {
                if(first.phase!=TouchPhase.Began && second.phase!=TouchPhase.Began)
                {
                    Vector2 span=first.position-second.position;
                    ApplyPinch((span-first.deltaPosition+second.deltaPosition).magnitude,span.magnitude);
                }
            }
            else
            {
                FinishZoom();
                if(haveFirst && !hadPair && first.phase==TouchPhase.Moved) Orbit(first.deltaPosition);
                if(!haveFirst) lookFinger=haveSecond?secondLookFinger:-1;
                secondLookFinger=-1;
            }
            return drag;
        }
        FinishZoom();
        moveFinger = lookFinger = secondLookFinger = shopFinger = -1;
        drag = Vector2.zero;
        Vector2 mouse = Input.mousePosition;
        if (Input.GetMouseButtonDown(0))
        {
            mouseShop = ShopAt(mouse);
            mouseMove = !settingsOpen && mouseShop==ShopAction.None && mouse.x < Screen.width * .5f;
            mouseLook = !settingsOpen && mouseShop==ShopAction.None && !mouseMove;
            anchor = StickOrigin(mouse);
            previousMouse = mouse;
        }
        if (Input.GetMouseButtonUp(0))
        {
            if (mouseShop==ShopAt(mouse)) Purchase(mouseShop);
            mouseShop=ShopAction.None; mouseMove=mouseLook=false;
        }
        if (Input.GetMouseButtonDown(1)) previousMouse = mouse;
        if (Input.GetMouseButton(1) || (mouseLook && Input.GetMouseButton(0))) Orbit(mouse-previousMouse);
        previousMouse = mouse;
        if (mouseMove && Input.GetMouseButton(0)) return drag = Vector2.ClampMagnitude((mouse-anchor)/radius,1);
        float x=(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0);
        float y=(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?1:0);
        return Vector2.ClampMagnitude(new Vector2(x,y),1);
    }

    void Update()
    {
        if(ready && !suspended) ads.Tick();
        if(adShowing)
        {
#if UNITY_EDITOR
            if(Input.GetKeyDown(KeyCode.Escape)) FinishAd(false);
#endif
            return;
        }
        if (Input.GetKeyDown(KeyCode.Escape) && HandleBack()) return;
        if (!ready || suspended || splashIcon && Time.realtimeSinceStartupAsDouble < splashEndsAt) return;
        TickMusic(Time.unscaledDeltaTime);
        RefreshAdDay();
        if(friendsOpen) return;
        bool wasInSettings=settingsOpen || routeMenu || satchelOpen;
        Vector2 axis=ReadMovement();
        if(adShowing || friendsOpen || wasInSettings || settingsOpen || routeMenu || satchelOpen) return;
        if(!editingDisplay) adMinutes+=Time.deltaTime/60f;
        if(OnTrail && editingDisplay) return;
        if(editingDisplay) axis=Vector2.zero;
        Vector3 direction=Quaternion.Euler(0,yaw,0) * new Vector3(axis.x,0,axis.y);
        Vector3 previous = runner.position;
        Vector3 pos=previous+direction*(RunSpeed*Time.deltaTime);
        if(OnTrail) runner.position=trail.Move(previous,pos-previous);
        else if(atSea) { islands.Tick(Time.deltaTime); runner.position=islands.Move(islands.DryBank(previous), pos-previous); }
        else runner.position=MoveHarbor(previous,pos-previous);
        if(direction.sqrMagnitude>.01f) runner.forward=direction;
        float distance = Vector3.Distance(previous,runner.position);
        float effort = Mathf.Clamp01(distance / Mathf.Max(.0001f, RunSpeed*Time.deltaTime));
        // The home planks and hatchery pad sit above the movement plane.
        float floor=0;
        if(!OnTrail)
        {
            Vector3 local=runner.position-home;
            float edge=Mathf.Max(Mathf.Abs(local.x)-3.4f,Mathf.Abs(local.z)-2.5f);
            floor=.045f*(1-Mathf.SmoothStep(0,1,edge/.25f))
                +.099f*(1-Mathf.SmoothStep(0,1,(local.magnitude-1.55f)/.2f));
        }
        SoundMovement(distance,effort);
        avatar.Animate(distance,effort,phase==Phase.Carrying || carried>=0 || holdingParcel,floor);
        sails.Rotate(0,0,Time.deltaTime*35);
        if(OnTrail) StepTrail(Time.deltaTime); else if(atSea) StepHunt(); else StepRaid(Time.deltaTime);
        if(Input.GetKeyDown(KeyCode.F) && !editingDisplay) Travel();
    }

    static Vector3 MoveHarbor(Vector3 from,Vector3 delta)
    {
        bool Inside(Vector3 p)=>Mathf.Abs(p.x)<=24 && Mathf.Abs(p.z)<=11 && !VillageBlocked(p) && !CoastalBend.HarborBlocked(p) ||
            p.z>10 && ScenicTrail.Distance(1,p.x,p.z)<=1.46f;
        int steps=Mathf.Max(1,Mathf.CeilToInt(delta.magnitude/.3f));
        var step=delta/steps;
        for(int i=0;i<steps;i++)
        {
            Vector3 x=from+Vector3.right*step.x;
            if(Inside(x)) from=x;
            Vector3 z=from+Vector3.forward*step.z;
            if(Inside(z)) from=z;
        }
        from.y=0;
        return from;
    }

    void ApplyPinch(float previousSpan,float currentSpan)
    {
        if(satchelOpen || previousSpan<4 || currentSpan<4) return;
        float next=Mathf.Clamp(cameraDistance*previousSpan/currentSpan,MinDistance,MaxDistance);
        zoomDirty|=next!=cameraDistance;
        cameraDistance=next;
    }

    void FinishZoom()
    {
        if(!zoomDirty) return;
        SaveProgress();
        zoomDirty=false;
    }

    void Orbit(Vector2 pixels)
    {
        if(editingDisplay || settingsOpen || routeMenu || satchelOpen) return;
        float degreesPerPixel = 160f / Mathf.Max(1, Screen.height);
        yaw = Mathf.Repeat(yaw + pixels.x * degreesPerPixel, 360f);
        pitch = Mathf.Clamp(pitch - pixels.y * degreesPerPixel, 7f, 65f);
    }

    Vector3 CameraTarget() => runner.position + Vector3.up * 1.45f;

    void LateUpdate()
    {
        if(adShowing || friendsOpen) return;
        TickCompanion();
        TickVillage();
        UpdateChargeGuide();
        RevealVisitor();
        cameraFocus = Vector3.Lerp(cameraFocus, CameraTarget(), 1f - Mathf.Exp(-14f * Time.deltaTime));
        PositionCamera();
    }

    void PositionCamera()
    {
        Shader.SetGlobalVector(CourierFoot,runner.position);
        Quaternion orbit = Quaternion.Euler(pitch,yaw,0);
        float distance = cameraDistance * Mathf.Max(1f,1.45f/view.aspect);
        view.transform.SetPositionAndRotation(cameraFocus - orbit * Vector3.forward * distance, orbit);
    }

    void AimCoral(Transform guard)
    {
        Vector3 towardRunner = runner.position - guard.position;
        coralHeading = towardRunner.sqrMagnitude > .00001f ? towardRunner.normalized : coralMotion.transform.forward;
        coralAttack = CoralAttack.Windup;
        PlayCue(Cue.Coral);
        coralTimeLeft = CoralWindup;
        coralMotion.SetWindup(coralHeading, 0f);
    }

    float CoralClearance(Vector3 origin,float length)
    {
        for(float d=.12f;d<length;d+=.12f)
            if(CoastalBend.HarborBlocked(origin+coralHeading*d)) return d-.12f;
        return CoastalBend.HarborBlocked(origin+coralHeading*length)?Mathf.Max(0,length-.12f):length;
    }

    bool StepCoral(Transform guard, float dt)
    {
        while (dt > 0)
        {
            float step = Mathf.Min(dt, coralTimeLeft);
            coralTimeLeft -= step;
            dt -= step;
            switch (coralAttack)
            {
                case CoralAttack.Windup:
                    coralMotion.SetWindup(coralHeading, 1f - coralTimeLeft / CoralWindup);
                    if (coralTimeLeft > 0) break;
                    coralMotion.EndWindup();
                    coralAttack = CoralAttack.Charge;
                    coralTimeLeft = CoralReach / CoralSpeed;
                    break;
                case CoralAttack.Charge:
                    Vector3 start = guard.position;
                    float stride = step * CoralSpeed;
                    // Shorten the stride at shore so a diagonal charge never slides along it.
                    if (Mathf.Abs(coralHeading.x) > .00001f)
                        stride = Mathf.Min(stride, (Mathf.Sign(coralHeading.x)*24f-start.x)/coralHeading.x);
                    if (Mathf.Abs(coralHeading.z) > .00001f)
                        stride = Mathf.Min(stride, (Mathf.Sign(coralHeading.z)*11f-start.z)/coralHeading.z);
                    stride = CoralClearance(start,Mathf.Max(0,stride));
                    guard.position = start + coralHeading * stride;
                    float along = Mathf.Clamp(Vector3.Dot(runner.position-start,coralHeading), 0, stride);
                    if ((runner.position - (start + along * coralHeading)).sqrMagnitude < .7f*.7f) return true;
                    if (coralTimeLeft > 0 && stride >= step * CoralSpeed) break;
                    coralAttack = CoralAttack.Recovery;
                    coralTimeLeft = CoralRecovery;
                    break;
                case CoralAttack.Recovery:
                    if (coralTimeLeft <= 0) AimCoral(guard);
                    break;
            }
        }
        return false;
    }

    void StepRaid(float dt)
    {
        AnimateOrchardFlock(dt);
        long now=Now;
        for(int i=0;i<nests.Length;i++)
        {
            var site=nests[i];
            bool selected=phase!=Phase.Exploring && activeTier==i;
            if(selected) continue;
            GuardMove(site.guard,site.PatrolCenter+Vector3.right*(1.6f*Mathf.Sin(Time.time+i)),2f*dt);
            bool available=now>=site.readyAt;
            site.egg.gameObject.SetActive(available);
            site.egg.position=site.position+Vector3.up*(1f+.09f*Mathf.Sin(Time.time*3+i));
            if(phase==Phase.Exploring && available && Vector3.Distance(runner.position,site.position)<=2f)
            {
                activeTier=i;
                StartCargoTrip();
                phase=Phase.Carrying;
                caught=false;
                guardDelay=site.reaction;
                if(i==CoralTier) AimCoral(site.guard);
                PlayCue(Cue.Pickup);
                avatar.HoldEgg(site.egg);
                return;
            }
        }
        var n=nests[activeTier];
        var egg=n.egg;
        var guard=n.guard;
        if(phase==Phase.Carrying)
        {
            avatar.HoldEgg(egg);
            bool hit;
            if(activeTier==CoralTier)
                hit=StepCoral(guard,dt);
            else
            {
                float reaction = Mathf.Min(dt,guardDelay);
                guardDelay -= reaction;
                // A sprint off the nest, then a sustainable pace through the orchard.
                // Follow the same turns as the child instead of cutting through hedges.
                float pace=(guard.position-n.position).sqrMagnitude>36 ? Mathf.Min(n.speed,2.46f) : n.speed;
                var aim=CoastalBend.HarborGuide(guard.position,runner.position);
                var advance=Vector3.ClampMagnitude(aim-guard.position,pace*(dt-reaction));
                guard.position=MoveHarbor(guard.position,advance);
                hit=guardDelay<=0 && Vector3.Distance(runner.position,guard.position)<.7f;
            }
            if(Vector3.Distance(runner.position,home)<1.7f)
            {
                if(activeTier==CoralTier) coralMotion.EndWindup();
                phase=Phase.Hatching;
                PlayCue(Cue.Crack);
                timer=0;
                egg.position=home+Vector3.up;
            }
            else if(hit)
            {
                runner.position=home;
                guard.position=n.PatrolCenter;
                phase=Phase.Exploring;
                PlayCue(Cue.Lost);
                caught=true;
                noticeUntil=Time.time+2;
            }
        }
        else if(phase==Phase.Hatching)
        {
            timer+=dt;
            egg.rotation=Quaternion.Euler(0,0,20*Mathf.Sin(timer*22));
            if(timer>=1.25f)
            {
                if (hatched < int.MaxValue)
                {
                    hatched++;
                    tierCounts[activeTier]++;
                    if(hatched==1) ChooseFriend(activeTier);
                    if(tierCounts[activeTier]==1) { RefreshVillage(); AnnounceFriend(activeTier); }
                    recentSlots[(hatched-1)%recentSlots.Length]=activeTier;
                    if(!customDisplay) ShowPet(hatched);
                }
                PlayCue(Cue.Hatch);
                n.readyAt=now+n.respawnSeconds*1000L;
                egg.gameObject.SetActive(n.respawnSeconds==0);
                egg.rotation=Quaternion.identity;
                egg.position=n.position+Vector3.up;
                guard.position=n.PatrolCenter;
                phase=Phase.Exploring;
                noticeUntil=Time.time+2;
                if(BeginFirstCrossing()) ApplyRegion();
                BankDelivery(false);
            }
        }
    }

    readonly Transform[] fenceChicks=new Transform[4];

    Vector3 Perch(int i) => home+new Vector3((i-1.5f)*1.35f,.78f,5.4f);

    void BuildOrchardFence()
    {
        var fence=new DioramaMesh();
        var wood=DioramaMesh.Ink("A16C42");
        var honey=DioramaMesh.Ink("E8AA60");
        var rail=home+new Vector3(0,.68f,5.4f);
        fence.SoftBox(rail,new Vector3(6,.2f,.24f),wood,.088f);
        fence.SoftBox(rail-Vector3.up*.43f,new Vector3(5.7f,.13f,.16f),honey,.058f);
        for(int i=-1;i<=1;i++)
        {
            var post=rail+new Vector3(i*2.8f,-.19f,0);
            fence.SoftBox(post,new Vector3(.27f,1,.29f),wood,.108f);
            fence.Oval(post+Vector3.up*.49f,new Vector3(.19f,.095f,.19f),honey);
            fence.Oval(post+Vector3.up*.6f,new Vector3(.13f,.16f,.13f),nests[0].color);
            for(int side=-1;side<=1;side+=2)
                fence.Oval(post+new Vector3(0,.19f,.15f*side),Vector3.one*.057f,honey,0,9);
        }
        fence.Finish("Orchard hatchling fence",islandMaterial,harbor);
        // A pennant lifts the hatchery silhouette above the orchard on the Sun return.
        var pennant=new DioramaMesh();
        Vector3 peak=home+new Vector3(-.94f,2.37f,2.13f);
        pennant.Beam(peak,peak+Vector3.up*2.5f,.065f,wood);
        pennant.Oval(peak+Vector3.up*2.52f,Vector3.one*.105f,honey);
        // A folded ribbon with a rolled seam. Both sides are visible in orbit.
        Vector3 Cloth(float t,float edge)=>peak+new Vector3(t*1.27f,
            2.11f+.16f*t+.08f*Mathf.Sin(t*6)+edge*(.34f-.29f*t),.14f*Mathf.Sin(t*7));
        for(int j=0;j<12;j++)
        {
            float t=j/12f,u=(j+1)/12f;
            var a=Cloth(t,-1);var b=Cloth(u,-1);var c=Cloth(u,1);var d=Cloth(t,1);
            var tint=Color.Lerp(nests[0].color,honey,.3f+.22f*Mathf.Sin(7*t));
            pennant.Face(a,b,c,tint);pennant.Face(a,c,d,tint);
            pennant.Face(a,c,b,tint);pennant.Face(a,d,c,tint);
            pennant.Beam(d,c,.022f,Color.white,6);
        }
        pennant.Finish("Sun pennant on hatchery roof",islandMaterial,harbor);
        for(int i=0;i<4;i++)
        {
            var perch=Root(nests[i].name+" fence chick",Perch(i));
            perch.SetParent(harbor,true);
            SuneggArt.Chick(characterMaterial,perch,0,i,nests[i].color);
            perch.gameObject.SetActive(false);
            fenceChicks[i]=perch;
        }
    }

    void AnimateOrchardFlock(float dt)
    {
        for(int i=0;i<4;i++)
        {
            var chick=fenceChicks[i];
            if(!chick) continue;
            bool emerging=phase==Phase.Hatching && activeTier==i && tierCounts[i]==0 && EggKinds==3;
            chick.gameObject.SetActive(tierCounts[i]>0 && favorite!=i || emerging);
            if(emerging)
            {
                chick.position=Perch(i);
                chick.localScale=Vector3.one*Mathf.SmoothStep(0,1,timer*3);
                continue;
            }
            if(tierCounts[i]==0) continue;
            chick.localScale=Vector3.one;
            chick.position=Perch(i);
        }
    }

    void ShowPet(int number)
    {
        int slot=(number-1)%DisplayCapacity;
        PlacePet(slot,number,recentSlots[(number-1)%recentSlots.Length]);
    }

    void PlacePet(int slot,int number,int tier)
    {
        if(pets[slot]) Destroy(pets[slot].gameObject);
        var chick=Root("Hatchling "+number,home+SuneggArt.DisplayPosition(slot));
        displayTiers[slot]=tier;
        // Both rows look in toward the courier. Chicks face local -Z,
        // while coastal pets face +Z.
        var inward=home-chick.position;
        inward.y=0;
        inward.x*=.43f;
        chick.rotation=Quaternion.LookRotation(tier<4?-inward:inward);
        if(tier<4) SuneggArt.Chick(characterMaterial,chick,slot,tier,nests[tier].color);
        else Treasures.Model(tier-4,true,characterMaterial,chick);
        chick.gameObject.SetActive(!OnTrail);
        pets[slot]=chick;
    }

    readonly Transform[] pets=new Transform[24];
    readonly int[] displayTiers=new int[24];

    static void GuardMove(Transform guard, Vector3 target,float distance)
    {
        guard.position=Vector3.MoveTowards(guard.position,target,distance);
    }

    static void HudText(Rect rect, string value, GUIStyle style, Color color)
    {
        var shadow=rect;
        shadow.y+=2;
        shadow.x+=1;
        GUI.color=new Color(.07f,.12f,.14f);
        GUI.Label(shadow,value,style);
        GUI.color=color;
        GUI.Label(rect,value,style);
        GUI.color=Color.white;
    }

    void DrawMovementPad()
    {
        void Disc(Vector2 center,float radius,Color color)
        {
            var rect=new Rect(center.x-radius,Screen.height-center.y-radius,radius*2,radius*2);
            GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
        }

        Vector2 center=StickHome;
        float radius=StickRadius;
        Disc(center,radius*.9f,new Color(.11f,.13f,.26f,.65f));
        Disc(center,radius*.86f,new Color(1,.98f,.88f,.90f));
        Disc(center,radius*.81f,new Color(.06f,.14f,.26f,.72f));
        Disc(center,radius*.55f,new Color(.1f,.16f,.32f,.36f));
        for(int i=0;i<4;i++)
        {
            var offset=(i%2==0?Vector2.right:Vector2.up)*(i<2?1:-1);
            Disc(center+offset*radius*.66f,radius*.066f,Milk);
        }
        Vector2 knob=center+drag*radius*.49f;
        Disc(knob-Vector2.up*radius*.048f,radius*.38f,new Color(.06f,.06f,.16f,.52f));
        Sticker(Square(new Vector2(knob.x,Screen.height-knob.y),radius*.88f),68);
    }

    void OnGUI()
    {
        if (splashIcon && Time.realtimeSinceStartupAsDouble < splashEndsAt)
        {
            if (Event.current.type == EventType.Repaint)
            {
                if (double.IsPositiveInfinity(splashEndsAt))
                    splashEndsAt = Time.realtimeSinceStartupAsDouble + 1.0;
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture,
                    ScaleMode.StretchToFill, false, 0, Color.white, 0, 0);
                float size = Mathf.Min(splashIcon.width, Mathf.Min(Screen.width, Screen.height));
                GUI.DrawTexture(new Rect((Screen.width - size) * .5f, (Screen.height - size) * .5f,
                    size, size), splashIcon, ScaleMode.ScaleToFit);
            }
            return;
        }
        if(adShowing)
        {
#if UNITY_EDITOR
            DrawTestAd();
#endif
            return;
        }
        // Only the book uses IMGUI controls and needs layout, keyboard and pointer events.
        if(!friendsOpen && Event.current.type!=EventType.Repaint) return;
        Rect safe=Screen.safeArea;
        float h=ShopRect.height;
        var style=hudLabel??=new GUIStyle(GUI.skin.label) { padding=new RectOffset(),font=titleFont,alignment=TextAnchor.MiddleCenter,wordWrap=false };
        style.fontSize=Mathf.RoundToInt(h*.47f);
        if(friendsOpen) { DrawFriends(style); return; }
        if(routeMenu) { DrawRoutes(style); return; }
        if(settingsOpen) { DrawSettings(style); return; }
        if(editingDisplay) { DrawDisplayBook(); return; }
        // Keep labels readable close to the base and clear the HUD while raiding.
        if(!OnTrail && view && (runner.position-home).sqrMagnitude < 100)
        {
            var rateStyle=petLabel??=new GUIStyle(style);
            rateStyle.fontSize=Mathf.RoundToInt(h*.32f);
            for(int i=0;i<DisplayCapacity;i++)
            {
                if(!pets[i]) continue;
                Vector3 point=view.WorldToScreenPoint(pets[i].position+Vector3.up*1.3f);
                if(point.z<=0 || !safe.Contains((Vector2)point)) continue;
                int tier=displayTiers[i];
                var caption=new GUIContent(PetName(tier));
                float width=rateStyle.CalcSize(caption).x+8;
                HudText(new Rect(point.x-width*.5f,Screen.height-point.y-h*.27f,width,h*.54f),caption.text,rateStyle,Color.white);
            }
        }
        float y=Screen.height-safe.yMax+8;
        DrawGuide(safe,h,style);
        if(atSea && showMinimap) DrawIslandChart(safe,y+h*1.13f);
        if(expeditionLevel==6)
        {
            if(satchelOpen) { DrawOpenSatchel(style); return; }
            DrawRiverSatchel();
            DrawWallet(safe,GuiRect(SatchelButton).yMax+8,h);
        }
        else
        {
            DrawWallet(safe,y,h);
            DrawUpgrade(ShopRect,true);
            DrawUpgrade(BaseRect,false);
            HudTile(PetsRect,45,"Display",Lilac);
            HudTile(SettingsRect,40,"Settings",SkyPaper);
        }
        if(OfferCliffs)
        {
            HudTile(CliffChoice(false),26,"Stay",Milk);
            HudTile(CliffChoice(true),0,"Sail on",MintPaper,JournalPicture.Ferry);
        }
        else if(CanSail) HudTile(FerryRect,0,"Travel",MintPaper,JournalPicture.Ferry);
        DrawAdOffer();
        DrawLocalActions();
        DrawMovementPad();
        DrawFriendsButton(style);
    }
}
