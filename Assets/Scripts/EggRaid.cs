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
        new RaidNest("Amethyst",new Vector3(22,0,-8),"C986FF",4.0f,2.1f,45),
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
    Material islandMaterial;
    Transform sails;
    SuneggArt.RunnerAvatar avatar;
    float guardDelay;
    const int MaxSpeedLevel = 10;
    int coins, speedLevel, shopFinger = -1;
    [System.Serializable]
    sealed class SaveData
    {
        public bool tidal, visitedIslands;
        public float zoom;
        public int pets, balance, level, baseLevel;
        public int[] counts, slots, selected;
        public long[] respawns;
    }

    const string ProgressKey = "Sunegg.Progress.v1";
    string saveKey = ProgressKey;
    bool ready, suspended;
    static long Now => System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    const int MaxBaseLevel = 4;
    int baseLevel;
    int DisplayCapacity => 8 + 4 * baseLevel;
    int BaseCost => 25 * (1 << baseLevel);
    enum ShopAction { None, Speed, Base, Pets, Rarest, Auto, MinusSun, PlusSun, MinusJade, PlusJade, MinusAmethyst, PlusAmethyst, MinusCoral, PlusCoral, Page, Ferry, Settings, Sound, Minimap, Reset, CancelReset, ConfirmReset }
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
            float w=Mathf.Min(safe.width*.8f,safe.height*.99f), h=safe.height*.73f;
            return new Rect(safe.center.x-w/2,safe.center.y-h/2,w,h);
        }
    }

    Rect ControlRect(ShopAction action)
    {
        var r=ManagerRect;
        float row=r.height/7, pad=row*.13f;
        if(action==ShopAction.Page) return new Rect(r.x+pad,r.y+row+pad,r.width-2*pad,row-pad);
        if(action==ShopAction.Pets) return new Rect(r.xMax-row,r.yMax-row,row,row);
        if(action==ShopAction.Rarest || action==ShopAction.Auto)
            return new Rect(r.x+pad+(action==ShopAction.Auto?r.width*.5f:0),r.y+pad,r.width*.5f-2*pad,row);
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
        if(settingsOpen) return SettingsActionAt(point);
        if(editingDisplay)
        {
            for(int i=(int)ShopAction.Pets;i<=(int)ShopAction.Page;i++)
                if(ControlRect((ShopAction)i).Contains(point)) return (ShopAction)i;
            return ShopAction.None;
        }
        if(SettingsRect.Contains(point)) return ShopAction.Settings;
        if(CanSail && FerryRect.Contains(point)) return ShopAction.Ferry;
        if(PetsRect.Contains(point)) return ShopAction.Pets;
        if(BaseRect.Contains(point)) return ShopAction.Base;
        return ShopRect.Contains(point) ? ShopAction.Speed : ShopAction.None;
    }

    void Purchase(ShopAction action)
    {
        if(action==ShopAction.None) return;
        if((int)action>=(int)ShopAction.Settings) { ApplySetting(action); return; }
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
            float height = Mathf.Clamp(safe.height * .054f, 44, 76);
            return new Rect(safe.xMax - height*2.9f - 12, safe.yMin + 12, height*2.9f, height);
        }
    }

    void SaveProgress()
    {
        var save = new SaveData { zoom=cameraDistance, tidal=atSea, visitedIslands=visitedIslands,pets=hatched, balance=coins, level=speedLevel, baseLevel=baseLevel,
            counts=tierCounts, slots=recentSlots, selected=customDisplay ? selected : null,
            respawns=System.Array.ConvertAll(nests,n=>n.readyAt) };
        PlayerPrefs.SetString(saveKey, JsonUtility.ToJson(save));
        PlayerPrefs.Save();
    }

    void LoadProgress()
    {
        cameraDistance=DefaultDistance;
        if (PlayerPrefs.HasKey(saveKey))
        {
            var saved = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(saveKey));
            if (saved != null)
            {
                if(saved.zoom>0 && !float.IsInfinity(saved.zoom)) cameraDistance=Mathf.Clamp(saved.zoom,7f,26f);
                hatched = Mathf.Max(0,saved.pets);
                // Before tiers were introduced every saved hatchling was a Sun pet.
                tierCounts[0]=hatched;
                if (saved.counts!=null && saved.counts.Length<=tierCounts.Length && System.Array.TrueForAll(saved.counts,n=>n>=0)
                    && System.Linq.Enumerable.Sum(saved.counts,n=>(long)n)==hatched)
                    saved.counts.CopyTo(tierCounts,0);
                atSea=saved.tidal && FerryUnlocked;
                // Older saves recorded the current region and animal discoveries, but no travel history.
                visitedIslands=saved.visitedIslands || atSea || System.Array.Exists(tierCounts[4..],count=>count>0);
                BeginFirstCrossing();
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
        SaveProgress();
    }

    Vector2 StickOrigin(Vector2 point) =>
        Vector2.Distance(point,StickHome) <= StickRadius ? StickHome : point;
    float timer, noticeUntil;
    int hatched, moveFinger = -1, lookFinger = -1;
    const float DefaultDistance=15f;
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

    void Shadow(Transform parent, float radius)
    {
        var mesh = new DioramaMesh();
        mesh.Disc(new Vector3(0,.155f,0),new Vector3(radius,.008f,radius*.72f),DioramaMesh.Ink("718668"),16);
        mesh.Finish("Contact shadow",islandMaterial,parent);
    }

    void Start()
    {
        splashIcon = Resources.Load<Texture2D>("SplashIcon");
        Input.simulateMouseWithTouches = false;
        Application.targetFrameRate = 60;
        view = Root("Follow camera",Vector3.zero).gameObject.AddComponent<Camera>();
        view.orthographic = false;
        view.fieldOfView = 56;
        view.nearClipPlane = .15f;
        view.farClipPlane = 120;
        view.clearFlags = CameraClearFlags.SolidColor;
        view.backgroundColor = DioramaMesh.Ink("AFDDE0");
        islandMaterial = new Material(Resources.Load<Shader>("MeadowTint"));
        harbor=Root("Harbor",Vector3.zero);
        SuneggArt.Island(islandMaterial,harbor);
        TidalIslands.Ferry(islandMaterial,harbor,HarborDock);
        var hatchery=Root("Hatchery",home);
        hatchery.SetParent(harbor,true);
        sails = SuneggArt.Hatchery(islandMaterial,hatchery);
        runner = Root("Raider",home);
        Shadow(runner,.54f);
        avatar = new SuneggArt.RunnerAvatar(islandMaterial,runner);
        runner.rotation = Quaternion.Euler(0,yaw,0);
        for(int i=0;i<nests.Length;i++)
        {
            var n=nests[i];
            var stand=Root(i==0?"Nest":n.name+" nest",n.position);
            stand.SetParent(harbor,true);
            SuneggArt.Nest(islandMaterial,stand,n.color);
            n.guard=Root(i==0?"Nest guard":n.name+" guardian",n.PatrolCenter);
            n.guard.SetParent(harbor,true);
            Shadow(n.guard,.72f);
            var rooster = SuneggArt.Rooster(islandMaterial,n.guard,n.color);
            if(i==CoralTier) coralMotion=rooster.GetComponent<RoosterMotion>();
            n.guard.localScale=Vector3.one*(1.2f+.12f*i);
            n.egg=SuneggArt.Egg(islandMaterial,harbor,n.color);
            n.egg.name=n.name+" egg";
            n.egg.localScale=Vector3.one*(1f+.17f*i);
            n.egg.position=n.position+Vector3.up;
        }
        cameraFocus = CameraTarget();
        PositionCamera();
#if UNITY_EDITOR
        if (Application.isBatchMode) saveKey += ".test." + System.Guid.NewGuid();
#endif
        InitializeSettings();
        LoadProgress();
        ApplyRegion();
    }

    void OnDestroy()
    {
        ReleaseSettings();
        if (islandMaterial) Destroy(islandMaterial);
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
        if (Input.GetKeyDown(KeyCode.Escape) && HandleBack()) return;
        if (!ready || suspended || splashIcon && Time.realtimeSinceStartupAsDouble < splashEndsAt) return;
        bool wasInSettings=settingsOpen;
        Vector2 axis=ReadMovement();
        if(wasInSettings || settingsOpen) return;
        if(editingDisplay) axis=Vector2.zero;
        Vector3 direction=Quaternion.Euler(0,yaw,0) * new Vector3(axis.x,0,axis.y);
        Vector3 previous = runner.position;
        Vector3 pos=previous+direction*(RunSpeed*Time.deltaTime);
        if(atSea) { islands.Tick(Time.deltaTime); runner.position=islands.Move(islands.DryBank(previous), pos-previous); }
        else runner.position=new Vector3(Mathf.Clamp(pos.x,-24f,24f),0,Mathf.Clamp(pos.z,-11f,11f));
        if(direction.sqrMagnitude>.01f) runner.forward=direction;
        float distance = Vector3.Distance(previous,runner.position);
        float effort = Mathf.Clamp01(distance / Mathf.Max(.0001f, RunSpeed*Time.deltaTime));
        avatar.Animate(distance,effort,phase==Phase.Carrying || carried>=0);
        sails.Rotate(0,0,Time.deltaTime*35);
        if(atSea) StepHunt(); else StepRaid(Time.deltaTime);
        if(Input.GetKeyDown(KeyCode.F) && !editingDisplay) Travel();
    }

    void ApplyPinch(float previousSpan,float currentSpan)
    {
        if(previousSpan<4 || currentSpan<4) return;
        float next=Mathf.Clamp(cameraDistance*previousSpan/currentSpan,7f,26f);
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
        if(editingDisplay || settingsOpen) return;
        float degreesPerPixel = 160f / Mathf.Max(1, Screen.height);
        yaw = Mathf.Repeat(yaw + pixels.x * degreesPerPixel, 360f);
        pitch = Mathf.Clamp(pitch - pixels.y * degreesPerPixel, 7f, 65f);
    }

    Vector3 CameraTarget() => runner.position + Vector3.up * 1.45f;

    void LateUpdate()
    {
        cameraFocus = Vector3.Lerp(cameraFocus, CameraTarget(), 1f - Mathf.Exp(-14f * Time.deltaTime));
        PositionCamera();
    }

    void PositionCamera()
    {
        Quaternion orbit = Quaternion.Euler(pitch,yaw,0);
        float distance = cameraDistance * Mathf.Max(1f,1.45f/view.aspect);
        view.transform.SetPositionAndRotation(cameraFocus - orbit * Vector3.forward * distance, orbit);
    }

    void AimCoral(Transform guard)
    {
        Vector3 towardRunner = runner.position - guard.position;
        coralHeading = towardRunner.sqrMagnitude > .00001f ? towardRunner.normalized : coralMotion.transform.forward;
        coralAttack = CoralAttack.Windup;
        coralTimeLeft = CoralWindup;
        coralMotion.SetWindup(coralHeading, 0f);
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
                    stride = Mathf.Max(0, stride);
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
                phase=Phase.Carrying;
                caught=false;
                guardDelay=site.reaction;
                if(i==CoralTier) AimCoral(site.guard);
                PlayCue(Cue.Pickup);
                avatar.Hold(site.egg);
                return;
            }
        }
        var n=nests[activeTier];
        var egg=n.egg;
        var guard=n.guard;
        if(phase==Phase.Carrying)
        {
            avatar.Hold(egg);
            bool hit;
            if(activeTier==CoralTier)
                hit=StepCoral(guard,dt);
            else
            {
                float reaction = Mathf.Min(dt,guardDelay);
                guardDelay -= reaction;
                GuardMove(guard,runner.position,n.speed*(dt-reaction));
                hit=guardDelay<=0 && Vector3.Distance(runner.position,guard.position)<.7f;
            }
            if(Vector3.Distance(runner.position,home)<1.7f)
            {
                if(activeTier==CoralTier) coralMotion.EndWindup();
                phase=Phase.Hatching;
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
                    recentSlots[(hatched-1)%recentSlots.Length]=activeTier;
                    if(!customDisplay) ShowPet(hatched);
                }
                PlayCue(Cue.Success);
                n.readyAt=now+n.respawnSeconds*1000L;
                egg.gameObject.SetActive(n.respawnSeconds==0);
                egg.rotation=Quaternion.identity;
                egg.position=n.position+Vector3.up;
                guard.position=n.PatrolCenter;
                phase=Phase.Exploring;
                noticeUntil=Time.time+2;
                if(BeginFirstCrossing()) ApplyRegion();
                SaveProgress();
            }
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
        if(tier<4) SuneggArt.Chick(islandMaterial,chick,slot,tier,nests[tier].color);
        else Treasures.Model(tier-4,true,islandMaterial,chick);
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

    static void HudButton(Rect target, string title, string detail, GUIStyle style, Color fill)
    {
        var rect=GuiRect(target);
        GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,fill,0,10);
        style.fontSize=Mathf.RoundToInt(rect.height*.36f);
        if(detail.Length==0) HudText(rect,title,style,Color.white);
        else
        {
            rect.height*=.5f;
            rect.y+=1;
            HudText(rect,title,style,Color.white);
            rect.y+=rect.height-2;
            style.fontSize=Mathf.RoundToInt(rect.height*.55f);
            HudText(rect,detail,style,new Color(1,.91f,.64f));
        }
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
        Disc(center,radius*.88f,new Color(.84f,.94f,.93f,.88f));
        Disc(center,radius*.84f,new Color(.08f,.16f,.18f,.76f));
        Vector2 knob=center+drag*radius*.49f;
        Disc(knob,radius*.31f,new Color(.14f,.36f,.38f));
        Disc(knob,radius*.26f,new Color(.91f,.98f,.96f));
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
                    ScaleMode.StretchToFill, false, 0, Color.black, 0, 0);
                float size = Mathf.Min(splashIcon.width, Mathf.Min(Screen.width, Screen.height));
                GUI.DrawTexture(new Rect((Screen.width - size) * .5f, (Screen.height - size) * .5f,
                    size, size), splashIcon, ScaleMode.ScaleToFit);
            }
            return;
        }
        Rect safe=Screen.safeArea;
        float h=ShopRect.height;
        var style=new GUIStyle(GUI.skin.label) { padding=new RectOffset(), fontStyle=FontStyle.Bold, fontSize=Mathf.RoundToInt(h*.47f), alignment=TextAnchor.MiddleCenter };
        if(settingsOpen) { DrawSettings(style); return; }
        // Keep labels readable close to the base and clear the HUD while raiding.
        if(view && (runner.position-home).sqrMagnitude < 100)
        {
            var rateStyle=new GUIStyle(style) {fontSize=Mathf.RoundToInt(h*.32f)};
            for(int i=0;i<DisplayCapacity;i++)
            {
                if(!pets[i]) continue;
                Vector3 point=view.WorldToScreenPoint(pets[i].position+Vector3.up*1.3f);
                if(point.z<=0 || !safe.Contains((Vector2)point)) continue;
                int tier=displayTiers[i];
                GUI.backgroundColor=new Color(.10f,.16f,.20f,.92f);
                var caption=new GUIContent(PetName(tier));
                float width=rateStyle.CalcSize(caption).x+8;
                HudText(new Rect(point.x-width*.5f,Screen.height-point.y-h*.27f,width,h*.54f),caption.text,rateStyle,Color.white);
            }
        }
        if(atSea && !editingDisplay) DrawHuntMarkers(style,h);
        string hint=phase==Phase.Carrying?(guardDelay>0?"Egg secured! Head back to the hatchery":"Guard chasing! Get back to the hatchery"):
            phase==Phase.Hatching?"Hatching…":Time.time<noticeUntil?(caught?"Caught! Try another raid":"Pet hatched! Raid again"):(Application.isMobilePlatform ? "Left drag: move   •   Right: drag to look, pinch to zoom" : "WASD: move   •   Right-drag: look");
        if(phase==Phase.Carrying) hint=$"{nests[activeTier].name} egg • Return to the hatchery";
        if(phase==Phase.Carrying && activeTier==CoralTier && coralAttack==CoralAttack.Windup)
            hint="Coral winds up! Dodge sideways";
        else if(phase==Phase.Exploring && Time.time>=noticeUntil)
        {
            foreach(var n in nests)
            {
                if(Vector3.Distance(runner.position,n.position)>6) continue;
                long wait=n.readyAt-Now;
                hint=wait>0 ? $"{n.name} nest • Egg in {(wait+999)/1000}s" : $"{n.name} nest • Egg ready";
                break;
            }
        }
        if(atSea) hint="Level 2 • "+HuntHint();
        else if(phase==Phase.Exploring) hint+=FerryUnlocked?"  •  Ferry at southwest dock":"  •  Ferry eggs "+EggKinds+"/4";
        float y=Screen.height-safe.yMax+8;
        if(atSea && showMinimap && !editingDisplay) DrawIslandChart(safe,y+h*.85f);
        string balance=$"Coins {coins}";
        float countWidth=style.CalcSize(new GUIContent(balance)).x+4;
        HudText(new Rect(safe.xMax-countWidth-12,y,countWidth,h*.65f),balance,style,new Color(1,.85f,.32f));
        style.fontSize=Mathf.RoundToInt(h*.34f);
        style.alignment=TextAnchor.UpperLeft;
        style.wordWrap=true;
        HudText(new Rect(safe.x+12,y+3,Mathf.Max(1,safe.width-countWidth-32),h*1.5f),hint,style,Color.white);
        style.alignment=TextAnchor.MiddleCenter;
        style.wordWrap=false;
        var slate=new Color(.11f,.20f,.24f,.92f);
        var green=new Color(.03f,.40f,.28f,.96f);
        HudButton(ShopRect,$"Speed {RunSpeed:F1}",speedLevel==MaxSpeedLevel?"MAX":$"↑ {UpgradeCost} coins",
            style,coins>=UpgradeCost && speedLevel<MaxSpeedLevel?green:slate);
        HudButton(BaseRect,$"Base {Shown}/{DisplayCapacity}",baseLevel==MaxBaseLevel?"MAX":$"+4 slots · {BaseCost} coins",
            style,coins>=BaseCost && baseLevel<MaxBaseLevel?green:slate);
        HudButton(PetsRect,"Display pets","",style,new Color(.08f,.34f,.42f,.95f));
        if(!editingDisplay) HudButton(SettingsRect,"Settings","",style,slate);
        if(CanSail && !editingDisplay) HudButton(FerryRect,"Board ferry",atSea?"Home harbor":"Tidal Islands",style,green);
        DrawMovementPad();
        GUI.backgroundColor=Color.white;
        var baseStyle=new GUIStyle(GUI.skin.box){fontSize=Mathf.RoundToInt(h*.37f),alignment=TextAnchor.MiddleCenter};
        if(editingDisplay)
        {
            Rect panel=ManagerRect;
            GUI.color=new Color(.09f,.15f,.18f,.98f);
            GUI.DrawTexture(GuiRect(panel),Texture2D.whiteTexture);
            GUI.color=Color.white;
            float row=panel.height/7;
            GUI.Label(GuiRect(new Rect(panel.x+8,panel.yMax-row,panel.width-row-8,row)),$"Display pets   {Shown}/{DisplayCapacity}",baseStyle);
            for(int rowIndex=0;rowIndex<4;rowIndex++)
            {
                int i=(wildlifePage?4:0)+rowIndex;
                GUI.Label(GuiRect(new Rect(panel.x+8,panel.yMax-(rowIndex+2)*row,panel.width-2*row-16,row)),
                    $"{PetName(i)}   {VisibleCount(i)} / {tierCounts[i]} owned",baseStyle);
            }
            for(int i=(int)ShopAction.Pets;i<=(int)ShopAction.Page;i++)
            {
                var action=(ShopAction)i;
                string label=action==ShopAction.Page?(wildlifePage?"View egg pets":"View island animals"):action==ShopAction.Pets?"Done":action==ShopAction.Rarest?"Show rarest":
                    action==ShopAction.Auto?"Auto: latest":(i-(int)ShopAction.MinusSun)%2==0?"−":"+";
                GUI.Box(GuiRect(ControlRect(action)),label,baseStyle);
            }
        }
        GUI.backgroundColor=Color.white;
    }
}
