using UnityEngine;

public sealed partial class EggRaid
{
    enum JournalPicture { Ferry, Bag, Paddle, Bell, Ring, Hat, Coin, Check }
    Texture2D beaverJournal;
    bool satchelOpen;
    GUIStyle journalLabel;
    static readonly Color JournalInk=new Color32(42,65,60,255), JournalPaper=new Color32(255,241,202,255),
        JournalEdge=new Color32(189,149,96,255), JournalTeal=new Color32(35,94,85,255);

    Rect SatchelButton
    {
        get
        {
            Rect safe=Screen.safeArea;
            float size=ShopRect.height*1.17f;
            return new Rect(safe.xMax-size-12,safe.yMax-size-10,size,size);
        }
    }

    void JournalArt(Rect rect,JournalPicture picture)
    {
        GUI.DrawTextureWithTexCoords(rect,beaverJournal,new Rect((int)picture/8f,0,1f/8,1));
    }

    static void JournalBox(Rect rect,Color color,float corner)
    {
        GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,corner);
    }

    static void JournalFrame(Rect rect,Color fill,float corner)
    {
        var shadow=rect;
        shadow.y+=3;
        JournalBox(shadow,new Color(.09f,.16f,.14f,.55f),corner);
        JournalBox(rect,JournalInk,corner);
        rect=InsetJournal(rect,2);
        JournalBox(rect,JournalEdge,corner-1);
        JournalBox(InsetJournal(rect,2),fill,Mathf.Max(1,corner-3));
    }

    static Rect InsetJournal(Rect rect,float inset)=>new Rect(rect.x+inset,rect.y+inset,
        rect.width-2*inset,rect.height-2*inset);

    void JournalText(Rect rect,string label,GUIStyle style,Color color,int size,TextAnchor alignment)
    {
        journalLabel??=new GUIStyle(style){wordWrap=false};
        journalLabel.fontSize=size;
        journalLabel.alignment=alignment;
        journalLabel.normal.textColor=color;
        GUI.Label(rect,label,journalLabel);
    }

    void DrawRiverCard(Rect safe,float h,GUIStyle style)
    {
        float unit=Mathf.Min(h,safe.width/12f);
        Rect card=new Rect(safe.x+10,Screen.height-safe.yMax+9,unit*5.55f,unit*1.55f);
        JournalFrame(card,JournalPaper,unit*.24f);
        Rect ferry=new Rect(card.x+unit*.10f,card.y+unit*.13f,unit*1.35f,unit*1.35f);
        JournalArt(ferry,JournalPicture.Ferry);
        float x=card.x+unit*1.50f;
        bool choosing=Stage==1 && !holdingParcel;
        string instruction=Stage==3 ? "Ferry complete" : holdingParcel ? "Fit it to the ferry" :
            choosing ? "Choose a landing" : ParcelName;
        JournalText(new Rect(x,card.y+unit*.11f,card.xMax-x-5,unit*.46f),instruction,style,
            JournalInk,Mathf.RoundToInt(unit*.32f),TextAnchor.MiddleLeft);
        for(int i=0;i<3;i++)
        {
            bool fitted=(Discovery.PartsMask & (1<<i))!=0;
            float size=unit*.78f;
            Rect socket=new Rect(x+i*unit*.91f,card.y+unit*.60f,size,size);
            JournalBox(socket,fitted ? JournalTeal : JournalEdge,size*.5f);
            JournalBox(InsetJournal(socket,2),fitted ? new Color32(201,224,189,255) : new Color32(234,214,169,255),size*.5f);
            JournalArt(InsetJournal(socket,2),(JournalPicture)((int)JournalPicture.Paddle+i));
            if(fitted) JournalArt(new Rect(socket.xMax-size*.33f,socket.yMax-size*.36f,size*.44f,size*.44f),JournalPicture.Check);
        }
        bool showBearing=!choosing && (Stage<3 || !CanSail);
        if(showBearing)
        {
            var target=Stage==3 ? Vector3.zero : holdingParcel ? trail.Goal(Stage) : trail.Pickup(Stage);
            var direction=GuideBearingTarget(target)-runner.position;
            if(direction.sqrMagnitude>1.4f)
            {
                float size=unit*.68f;
                var compass=new Rect(card.xMax-size-unit*.16f,card.yMax-size-unit*.21f,size,size);
                JournalBox(compass,JournalPaper,size*.5f);
                var matrix=GUI.matrix;
                GUIUtility.RotateAroundPivot(Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg-yaw,compass.center);
                Picture(InsetJournal(compass,2),GuideIcon.Arrow);
                GUI.matrix=matrix;
            }
        }
        if(!showBearing)
            JournalText(new Rect(card.xMax-unit*1.22f,card.y+unit*.6f,unit*1.04f,unit*.77f),
                Stage+"/3",style,JournalTeal,Mathf.RoundToInt(unit*.32f),TextAnchor.MiddleCenter);
        if(Time.time<messageUntil && (Stage==3 || deliveryMessage.StartsWith("Dropped ")))
            HudText(new Rect(card.x,card.yMax+4,safe.width*.72f,h*.58f),deliveryMessage,
                new GUIStyle(style){alignment=TextAnchor.MiddleLeft,fontSize=Mathf.RoundToInt(h*.32f)},Color.white);
    }

    void DrawRiverSatchel()
    {
        var button=GuiRect(SatchelButton);
        JournalFrame(button,JournalTeal,button.height*.32f);
        JournalArt(InsetJournal(button,4),JournalPicture.Bag);
    }

    static readonly ShopAction[] SatchelActions={ShopAction.Speed,ShopAction.Base,ShopAction.Pets,ShopAction.Settings};

    Rect SatchelPanel
    {
        get
        {
            var safe=Screen.safeArea;
            float width=Mathf.Min(safe.width*.68f,Mathf.Max(252,safe.height*.54f));
            float height=Mathf.Min(safe.height*.82f,ShopRect.height*5.85f);
            return new Rect(safe.xMax-width-10,safe.yMax-height-9,width,height);
        }
    }

    Rect SatchelRow(int i)
    {
        var panel=SatchelPanel;
        float height=panel.height/5.55f;
        return new Rect(panel.x+10,panel.yMax-(i+2.23f)*height,panel.width-20,height*.91f);
    }

    ShopAction SatchelActionAt(Vector2 point)
    {
        for(int i=0;i<SatchelActions.Length;i++)
            if(SatchelRow(i).Contains(point)) return SatchelActions[i];
        return SatchelButton.Contains(point) || !SatchelPanel.Contains(point) ? ShopAction.Satchel : ShopAction.None;
    }

    void DrawOpenSatchel(GUIStyle style)
    {
        var panel=GuiRect(SatchelPanel);
        JournalFrame(panel,JournalPaper,16);
        float size=ShopRect.height;
        JournalArt(new Rect(panel.x+7,panel.y+5,size*.9f,size*.9f),JournalPicture.Bag);
        JournalArt(new Rect(panel.x+size*1.04f,panel.y+size*.29f,size*.52f,size*.52f),JournalPicture.Coin);
        JournalText(new Rect(panel.x+size*1.61f,panel.y+6,panel.width*.35f,size*.9f),coins.ToString(),
            style,JournalInk,Mathf.RoundToInt(size*.40f),TextAnchor.MiddleLeft);
        JournalText(GuiRect(SatchelButton),"×",style,JournalInk,Mathf.RoundToInt(size*.66f),TextAnchor.MiddleCenter);
        for(int i=0;i<SatchelActions.Length;i++)
        {
            var row=GuiRect(SatchelRow(i));
            string title=i==0 ? $"Speed  {RunSpeed:F1}" : i==1 ? $"Base  {Shown}/{DisplayCapacity}" :
                i==2 ? "Display pets" : "Settings";
            string cost=i==0 ? speedLevel==MaxSpeedLevel ? "MAX" : UpgradeCost.ToString() :
                i==1 ? baseLevel==MaxBaseLevel ? "MAX" : BaseCost.ToString() : "";
            JournalBox(row,JournalTeal,8);
            JournalText(new Rect(row.x+12,row.y,row.width-24,row.height),title,style,JournalPaper,
                Mathf.RoundToInt(row.height*.43f),TextAnchor.MiddleLeft);
            if(i>=2) continue;
            if(cost!="MAX") JournalArt(new Rect(row.xMax-row.height*1.48f,row.y+row.height*.22f,row.height*.58f,row.height*.58f),JournalPicture.Coin);
            JournalText(new Rect(row.x,row.y,row.width-10,row.height),cost,style,JournalPaper,
                Mathf.RoundToInt(row.height*.40f),TextAnchor.MiddleRight);
        }
    }

    void DrawRiverDockAction(Rect target,JournalPicture icon,string label,GUIStyle style)
    {
        var rect=GuiRect(target);
        JournalFrame(rect,JournalTeal,rect.height*.25f);
        JournalArt(new Rect(rect.x+4,rect.y+3,rect.height-6,rect.height-6),icon);
        var text=new Rect(rect.x+rect.height,rect.y,rect.width-rect.height-5,rect.height);
        JournalText(text,label,style,JournalPaper,Mathf.RoundToInt(rect.height*.31f),TextAnchor.MiddleCenter);
    }
}
