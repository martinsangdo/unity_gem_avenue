using UnityEngine;

public sealed partial class EggRaid
{
    bool bonusOpen, adDiagnostics;
    int infoTaps;
    float lastInfoTap, bonusNoticeUntil;
    string bonusNotice;
#if UNITY_EDITOR
    readonly int[] simulatedShown=new int[3], simulatedEarned=new int[3];
#endif

    // Keep the upper row clear of the chart, travel, wardrobe and instruments.
    Rect AdRect
    {
        get
        {
            var safe=Screen.safeArea;
            float h=ShopRect.height;
            float right=expeditionLevel==6 ? FriendsButton.xMin : safe.xMax-11-WalletWidth(h);
            float width=Mathf.Min(h*3.1f,safe.width*.23f);
            return new Rect(right-width-9,safe.yMax-h-8,width,h);
        }
    }

    void DrawAdOffer()
    {
        if(!rewardedAds) return;
        bool notice=Time.unscaledTime<bonusNoticeUntil;
        string label=notice ? bonusNotice : AdAllowed(DeliveryAd) ? "Bonus +"+deliveryCoins :
            AdAllowed(GiftAd) ? "Bonus +"+giftCoins : "Bonus";
        HudTile(AdRect,0,label,notice ? MintPaper : Milk,gift:true);
    }

    static void DrawBonusGift(Rect art)
    {
        float u=art.width/64f;
        void Box(float x,float y,float w,float h,float radius,Color color)
            => JournalBox(new Rect(art.x+x*u,art.y+y*u,w*u,h*u),color,radius*u);
        Color gold=new Color32(255,200,48,255);
        for(int x=12;x<=32;x+=20)
        {
            Box(x,4,20,21,10,BerryInk);
            Box(x+3,7,14,15,7,gold);
            Box(x+7,11,6,7,3,BerryInk);
        }
        Box(7,26,50,35,6,BerryInk);
        Box(10,29,44,29,4,new Color32(34,191,191,255));
        Box(3,19,58,17,5,BerryInk);
        Box(6,22,52,11,3,new Color32(255,86,105,255));
        Box(26,22,12,36,1,gold);
        Box(24,13,16,13,6,BerryInk);
        Box(27,16,10,8,4,gold);
    }

    string PlacementState(int kind)
    {
#if UNITY_EDITOR
        return !simulateAds ? "Off" : simulateOffline ? "Offline" : "Ready";
#else
        return ads.Status(kind);
#endif
    }

    string RewardState(int kind)
    {
        if(!rewardedAds) return "Off";
        if(kind==GiftAd && adGiftClaimed) return "Claimed";
        if(adAttempts>=rewardsPerDay) return "Daily limit";
        if(kind==DeliveryAd && !adDeliveryOffer) return "Deliver first";
        if(AdReady(kind)) return "Watch ad";
        return PlacementState(kind)=="Offline" ? "Offline" : "Loading";
    }

    ShopAction BonusActionAt(Vector2 point)
    {
        if(SettingsRow(4).Contains(point)) return ShopAction.Settings;
        for(int kind=GiftAd;kind<=DeliveryAd;kind++)
            if(SettingsRow(kind).Contains(point) && AdAllowed(kind) && AdReady(kind))
                return kind==GiftAd ? ShopAction.AdGift : ShopAction.AdDelivery;
        return ShopAction.None;
    }

    void DrawBonus()
    {
        MenuPanel(GuiRect(ManagerRect),SkyPaper);
        MenuTitle(GuiRect(SettingsRow(0)),"Bonus coins");
        void Offer(int kind,string name,int amount)
        {
            Rect row=GuiRect(SettingsRow(kind));
            float size=row.height;
            string status=RewardState(kind);
            bool enabled=AdAllowed(kind) && AdReady(kind);
            Puff(row,enabled ? MintPaper : Milk,size*.32f,interactive:enabled);
            Sticker(new Rect(row.x+size*.15f,row.y+size*.12f,size*.76f,size*.76f),46);
            var text=new Rect(row.x+size,row.y,row.width-size*1.2f,row.height);
            BookText(text,name+"  +"+amount+"    ·    "+status,Mathf.RoundToInt(size*.31f));
        }
        Offer(GiftAd,"Daily",giftCoins);
        Offer(DeliveryAd,"Delivery",deliveryCoins);
        var note=GuiRect(SettingsRow(3));
        BookText(note,"Finish an ad to get the coins.",Mathf.RoundToInt(note.height*.28f));
        var back=GuiRect(SettingsRow(4));
        Puff(back,Milk,back.height*.4f);
        Sticker(new Rect(back.x+back.height*.22f,back.y+back.height*.1f,back.height*.8f,back.height*.8f),34);
        BookText(back,"Back",Mathf.RoundToInt(back.height*.34f));
    }

    void TapAdInfo()
    {
        if(Time.unscaledTime-lastInfoTap>1.5f) infoTaps=0;
        lastInfoTap=Time.unscaledTime;
        if(++infoTaps<5) return;
        infoTaps=0;
        adDiagnostics=true;
    }

    string AdStats(int kind)
    {
#if UNITY_EDITOR
        return $"-- / -- / {simulatedShown[kind]} / {simulatedEarned[kind]}";
#else
        return ads.Stats(kind);
#endif
    }

    string FullAdStatus()
    {
        if(!automaticAds) return "Off";
        if(adInterstitials>=fullPerSession) return "Session limit";
        if(adDailyFull>=fullPerDay) return "Daily limit";
        if(MinutesUntilFull>0) return $"Wait {Mathf.CeilToInt(MinutesUntilFull*60)}s";
        if(pendingAdDestination==0) return "No pending crossing";
        return AdReady(FullAd) ? $"Level {CurrentLevel} to {pendingAdDestination}" : PlacementState(FullAd);
    }

    void DrawAdDiagnostics()
    {
        var panel=GuiRect(ManagerRect);
        MenuPanel(panel,SkyPaper);
        float step=panel.height*.078f;
        var line=new Rect(panel.x+step*.55f,panel.y+step*.27f,panel.width-step*1.1f,step);
        void TextLine(string value, bool bold=false)
        {
            BookText(line,value,Mathf.RoundToInt(step*(bold ? .55f : .45f)),bold ? JournalTeal : BerryInk);
            line.y+=step;
        }
#if UNITY_EDITOR
        string mode="Editor simulation";
#else
        string mode=SuneggAdMob.LiveUnits ? "Live units" : "Test units";
#endif
        TextLine("AdMob   ·   "+mode+"   ·   "+ads.SdkStatus,true);
        TextLine("Session: requests / loads / impressions / rewards");
        void Entry(int kind,string label)=>TextLine($"{label}    {PlacementState(kind)}    {AdStats(kind)}");
        Entry(FullAd,"0  Interstitial");
        Entry(GiftAd,"1  Daily");
        Entry(DeliveryAd,"2  Delivery");
        TextLine($"Auto: {FullAdStatus()}   ·   {adInterstitials}/{fullPerSession} session   ·   {adDailyFull}/{fullPerDay} today");
        TextLine($"Reward attempts: {adAttempts}/{rewardsPerDay} today (UTC)");
        TextLine("Daily: "+RewardState(GiftAd)+"   ·   Delivery: "+RewardState(DeliveryAd));
        string error="Last error: "+(ads.LastError.Length==0 ? "none" : ads.LastError);
        int split=error.Length>80 ? error.LastIndexOf(' ',80) : error.Length;
        if(split<35 && error.Length>80) split=80;
        TextLine(error.Substring(0,split));
        if(split<error.Length) TextLine(error.Substring(split).TrimStart());
        var back=GuiRect(SettingsRow(4));
        Puff(back,Milk,back.height*.35f);
        BookText(back,"Back to Settings",Mathf.RoundToInt(back.height*.32f));
    }
}
