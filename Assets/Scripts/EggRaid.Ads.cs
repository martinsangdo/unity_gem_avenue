using UnityEngine;

public sealed partial class EggRaid
{
    [Header("AdMob • pacing and rewards")]
    [SerializeField] bool automaticAds=true, rewardedAds=true;
    [SerializeField, Min(0)] float interstitialMinutes=3;
    [SerializeField, Min(0)] int fullPerSession=2, fullPerDay=5, rewardsPerDay=6;
    [SerializeField, Min(1)] int giftCoins=15, deliveryCoins=5;
#if UNITY_EDITOR
    [SerializeField] bool simulateAds=true, simulateOffline;
    string AdKey => saveKey==ProgressKey ? "Sunegg.Ads.Editor" : saveKey+".Ads";
#else
    const string AdKey="Sunegg.Ads";
#endif
    const int FullAd=SuneggAdMob.Interstitial, GiftAd=SuneggAdMob.DailyGift, DeliveryAd=SuneggAdMob.Treasure;
    [System.Serializable]
    sealed class DailyAds
    {
        public int day, full, deliveries, attempts;
        public bool gift;
    }

    readonly SuneggAdMob ads=new SuneggAdMob();
    int adAttempts, adDay, adDailyFull, adDailyRewards, adInterstitials, adKind, adDeparture;
    bool adGiftClaimed, adShowing, adDeliveryOffer;
    int pendingAdDestination;
    float adMinutes, adPreviousScale;
    static int Today => (int)(System.DateTime.UtcNow.Ticks/System.TimeSpan.TicksPerDay);

    // A progress reset reloads the scene, but is still the same play session.
    static bool sessionAdShown;
    static int sessionFull;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetAdSession()
    {
        sessionAdShown=false;
        sessionFull=0;
    }

    void StartAds()
    {
        adInterstitials=sessionFull;
        var saved=JsonUtility.FromJson<DailyAds>(PlayerPrefs.GetString(AdKey,"{}"));
        adAttempts=saved.attempts;
        adDay=saved.day;
        adDailyFull=saved.full;
        adDailyRewards=saved.deliveries;
        adGiftClaimed=saved.gift;
        RefreshAdDay();
        if(automaticAds || rewardedAds) ads.Init();
    }

    void RefreshAdDay()
    {
        int day=Today;
        if(adDay==day) return;
        adDay=day;
        adAttempts=adDailyRewards=adDailyFull=0;
        adGiftClaimed=false;
        SaveAds();
    }

    void SaveAds()
    {
        if(Application.isBatchMode) return;
        PlayerPrefs.SetString(AdKey,JsonUtility.ToJson(new DailyAds {
            attempts=adAttempts,day=adDay,full=adDailyFull,deliveries=adDailyRewards,gift=adGiftClaimed
        }));
        PlayerPrefs.Save();
    }

    float MinutesUntilFull => sessionAdShown ? Mathf.Max(0,interstitialMinutes-adMinutes) : 0;

    bool AdAllowed(int kind)
    {
        if(adShowing) return false;
        if(kind==FullAd) return automaticAds && MinutesUntilFull<=0 &&
            adInterstitials<fullPerSession && adDailyFull<fullPerDay;
        return rewardedAds && adAttempts<rewardsPerDay && (kind==GiftAd ? !adGiftClaimed :
            kind==DeliveryAd && adDeliveryOffer);
    }

    // A delivery always banks first. Only one pending bonus is held, until the
    // next pickup or departure. A late load must never interrupt the next trip.
    void StartCargoTrip()
    {
        adDeliveryOffer=false;
    }

    int MilestoneDestination => CurrentLevel switch { 2 => 3, 4 => 5, 6 => 7, _ => 0 };

    void RecordDelivery(bool newlyCompleted)
    {
        adDeliveryOffer=true;
        if(newlyCompleted) pendingAdDestination=MilestoneDestination;
    }

    bool AdReady(int kind)
    {
#if UNITY_EDITOR
        return simulateAds && !simulateOffline;
#else
        return Application.internetReachability!=NetworkReachability.NotReachable && ads.Ready(kind);
#endif
    }

    bool BeginAd(int kind)
    {
        RefreshAdDay();
        if(!AdAllowed(kind) || !AdReady(kind)) return false;
        if(bonusOpen) SetSettingsOpen(false);
        adKind=kind;
        adShowing=true;
        adPreviousScale=Time.timeScale;
        Time.timeScale=0;
        SuspendAudio(true);
        moveFinger=lookFinger=secondLookFinger=shopFinger=-1;
        mouseMove=mouseLook=false;
        mouseShop=touchShop=ShopAction.None;
        drag=Vector2.zero;
        if(kind==FullAd) { sessionFull=++adInterstitials; adDailyFull++; }
        else adAttempts++;
        if(kind==DeliveryAd) { adDeliveryOffer=false; adDailyRewards++; }
        SaveAds();
#if UNITY_EDITOR
        simulatedShown[kind]++;
#else
        ads.Show(kind,FinishAd,PresentationFailed);
#endif
        return true;
    }

    void PresentationFailed()
    {
        if(!adShowing) return;
        // Failed presentation differs from a player closing a video early.
        if(adKind==FullAd) { sessionFull=--adInterstitials; adDailyFull--; }
        else adAttempts--;
        if(adKind==DeliveryAd) { adDailyRewards--; adDeliveryOffer=true; }
        SaveAds();
        bonusNotice="Unavailable";
        bonusNoticeUntil=Time.unscaledTime+2;
        EndAd(false);
    }

    void FinishAd(bool earned)
    {
        if(!adShowing) return;
        sessionAdShown=true;
        adMinutes=0;
        EndAd(earned);
    }

    void EndAd(bool earned)
    {
        adShowing=false;
        Time.timeScale=adPreviousScale;
        if(!suspended) SuspendAudio(false);
        if(earned && adKind!=FullAd)
        {
            if(adKind==GiftAd) adGiftClaimed=true;
            int bonus=adKind==GiftAd?giftCoins:deliveryCoins;
            coins=(int)System.Math.Min(int.MaxValue,(long)coins+bonus);
            bonusNotice="+"+bonus+" coins";
            bonusNoticeUntil=Time.unscaledTime+2;
            SaveAds();
            SaveProgress();
            PlayCue(Cue.Success);
        }
#if UNITY_EDITOR
        if(earned && adKind!=FullAd) simulatedEarned[adKind]++;
#endif
        if(adDeparture!=0)
        {
            int destination=adDeparture;
            adDeparture=0;
            SailTo(destination);
        }
    }

#if UNITY_EDITOR
    [UnityEditor.MenuItem("Sunegg/Test Ads/Prepare offers and next departure")]
    static void PrepareTestAds()
    {
        var game=FindAnyObjectByType<EggRaid>();
        if(!Application.isPlaying || !game || !game.ready || game.adShowing) return;
        game.adMinutes=game.interstitialMinutes;
        sessionFull=game.adAttempts=game.adInterstitials=game.adDailyFull=game.adDailyRewards=0;
        game.adGiftClaimed=false;
        game.adDeliveryOffer=true;
        game.pendingAdDestination=game.MilestoneDestination==game.LastOpenLevel ? game.MilestoneDestination : 0;
        game.SaveAds();
    }

    [UnityEditor.MenuItem("Sunegg/Test Ads/Show interstitial")]
    static void PreviewFullAd()
    {
        var game=FindAnyObjectByType<EggRaid>();
        if(!Application.isPlaying || !game || !game.ready || game.adShowing || game.friendsOpen ||
            game.settingsOpen || game.routeMenu || game.satchelOpen || game.editingDisplay) return;
        PrepareTestAds();
        game.BeginAd(FullAd);
    }

    void DrawTestAd()
    {
        float w=Mathf.Min(Screen.width*.78f,Screen.height*1.2f), h=w*.14f;
        float x=(Screen.width-w)/2, y=Screen.height*.5f;
        GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture,
            ScaleMode.StretchToFill,false,0,new Color(.04f,.12f,.19f,.97f),0,0);
        var label=new GUIStyle(GUI.skin.label) {alignment=TextAnchor.MiddleCenter,fontSize=(int)(h*.37f)};
        GUI.Label(new Rect(x,y-h*1.6f,w,h),adKind==FullAd?"TEST AD  /  Interstitial":"TEST AD  /  Rewarded",label);
        var button=new GUIStyle(GUI.skin.button) {fontSize=(int)(h*.3f)};
        if(GUI.Button(new Rect(x,y,w,h),"Close",button)) FinishAd(false);
        else if(adKind!=FullAd && GUI.Button(new Rect(x,y+h*1.2f,w,h),
            "Complete  +"+(adKind==GiftAd?giftCoins:deliveryCoins)+" coins",button)) FinishAd(true);
    }
#endif
}
