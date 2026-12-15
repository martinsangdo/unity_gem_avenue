using UnityEngine;
using UnityEngine.SceneManagement;

public sealed partial class EggRaid
{
    bool soundOn, showMinimap, settingsOpen, confirmingReset;
    float timeScaleBeforeSettings;

    Rect SettingsRect
    {
        get
        {
            Rect safe=Screen.safeArea;
            float h=ShopRect.height;
            return new Rect(safe.xMin+12,safe.yMax-h*2.65f-8,h*2.74f,h);
        }
    }

    void InitializeSettings()
    {
        soundOn=PlayerPrefs.GetInt(saveKey+".Sound",1)!=0;
        showMinimap=PlayerPrefs.GetInt(saveKey+".Minimap",1)!=0;
        InitializeAudio();
    }

    void SetSettingsOpen(bool open)
    {
        if(open==settingsOpen) return;
        settingsOpen=open;
        adDiagnostics=bonusOpen=false;
        infoTaps=0;
        confirmingReset=false;
        PauseForMenu(open);
    }

    void PauseForMenu(bool open)
    {
        if(open)
        {
            timeScaleBeforeSettings=Time.timeScale;
            Time.timeScale=0;
        }
        else Time.timeScale=timeScaleBeforeSettings;
        FinishZoom();
        moveFinger=lookFinger=secondLookFinger=-1;
        mouseMove=mouseLook=false;
        drag=Vector2.zero;
    }

    void ReleaseSettings()
    {
        if(settingsOpen) Time.timeScale=timeScaleBeforeSettings;
    }

    Rect SettingsRow(int row)
    {
        Rect panel=ManagerRect;
        float step=panel.height*.19f;
        return new Rect(panel.x+step*.38f,panel.yMax-panel.height*.02f-(row+1)*step,
            panel.width-step*.76f,step*.89f);
    }

    ShopAction SettingsActionAt(Vector2 point)
    {
        if(bonusOpen) return BonusActionAt(point);
        if(adDiagnostics) return SettingsRow(4).Contains(point) ? ShopAction.AdInfo : ShopAction.None;
        if(!confirmingReset && SettingsRow(0).Contains(point)) return ShopAction.AdInfo;
        if(confirmingReset)
        {
            if(SettingsRow(3).Contains(point)) return ShopAction.CancelReset;
            if(SettingsRow(4).Contains(point)) return ShopAction.ConfirmReset;
        }
        else
        {
            if(SettingsRow(1).Contains(point)) return ShopAction.Sound;
            if(SettingsRow(2).Contains(point)) return ShopAction.Minimap;
            if(SettingsRow(3).Contains(point)) return ShopAction.Reset;
            if(SettingsRow(4).Contains(point)) return ShopAction.Settings;
        }
        return ShopAction.None;
    }

    void ApplySetting(ShopAction action)
    {
        switch(action)
        {
            case ShopAction.AdInfo:
                if(adDiagnostics) adDiagnostics=false;
                else TapAdInfo();
                break;
            case ShopAction.Settings:
                SetSettingsOpen(!settingsOpen);
                break;
            case ShopAction.Sound:
                soundOn=!soundOn;
                UpdateSoundSwitch();
                PlayerPrefs.SetInt(saveKey+".Sound",soundOn?1:0);
                PlayerPrefs.Save();
                PlayCue(Cue.Tap);
                break;
            case ShopAction.Minimap:
                showMinimap=!showMinimap;
                PlayerPrefs.SetInt(saveKey+".Minimap",showMinimap?1:0);
                PlayerPrefs.Save();
                break;
            case ShopAction.Reset:
                confirmingReset=true;
                break;
            case ShopAction.CancelReset:
                confirmingReset=false;
                break;
            case ShopAction.ConfirmReset:
                if(!confirmingReset) return;
                SetSettingsOpen(false);
                ready=false; // Prevent lifecycle callbacks from rewriting the deleted save.
                PlayerPrefs.DeleteKey(saveKey);
                PlayerPrefs.Save();
                SceneManager.LoadScene(gameObject.scene.buildIndex);
                break;
        }
    }

    bool HandleBack()
    {
        if(friendsOpen) { SetFriends(false); return true; }
        if(satchelOpen) { satchelOpen=false; return true; }
        if(routeMenu) { routeMenu=false; return true; }
        if(OfferCliffs && !settingsOpen && !editingDisplay) { cliffInvitation=false; return true; }
        if(adDiagnostics) { adDiagnostics=false; return true; }
        if(confirmingReset) { confirmingReset=false; return true; }
        if(settingsOpen) { SetSettingsOpen(false); return true; }
        if(editingDisplay) { editingDisplay=false; return true; }
#if UNITY_ANDROID && !UNITY_EDITOR
        if(ready) SaveProgress();
        Application.Quit();
        return true;
#else
        return false;
#endif
    }

    void DrawSettings(GUIStyle style)
    {
        JournalBox(new Rect(0,0,Screen.width,Screen.height),new Color(.09f,.06f,.22f,.68f),0);
        if(bonusOpen) { DrawBonus(); return; }
        if(adDiagnostics) { DrawAdDiagnostics(); return; }
        var title=GuiRect(SettingsRow(0));
        float h=title.height;
        MenuPanel(GuiRect(ManagerRect),confirmingReset?RosePaper:SkyPaper);
        Sticker(new Rect(title.x,title.y,h,h),confirmingReset?55:40);
        MenuTitle(title,confirmingReset?"Erase everything?":"Settings",confirmingReset);

        void Row(int index,string label,int icon,Color fill)
        {
            var row=GuiRect(SettingsRow(index));
            Puff(row,fill,h*.4f);
            Sticker(new Rect(row.x+h*.22f,row.y+h*.1f,h*.8f,h*.8f),icon);
            BookText(row,label,Mathf.RoundToInt(h*.34f));
        }
        void Toggle(int index,string label,int icon,bool on)
        {
            Row(index,label,icon,on?SkyPaper:Milk);
            var row=GuiRect(SettingsRow(index));
            var track=new Rect(row.xMax-h*1.55f,row.center.y-h*.3f,h*1.3f,h*.6f);
            JournalBox(track,BerryInk,h*.3f);
            JournalBox(InsetJournal(track,h*.032f),on?JournalTeal:Lilac,h*.27f);
            var knob=Square(new Vector2(on?track.xMax-h*.3f:track.x+h*.3f,track.center.y),h*.52f);
            JournalBox(knob,Milk,h*.26f);
            Sticker(knob,on?33:34);
        }
        if(confirmingReset)
        {
            var warning=GuiRect(SettingsRow(1));
            for(int i=0;i<6;i++)
            {
                int icon=i switch { 0=>0, 1=>46, 2=>44, 3=>25, 4=>39, _=>43 };
                Sticker(Square(new Vector2(warning.center.x+(i-2.5f)*h,warning.center.y),h*.91f),icon);
            }
            BookText(GuiRect(SettingsRow(2)),"All pets, coins, upgrades and progress will be lost.",Mathf.RoundToInt(h*.25f));
            Row(3,"Cancel",35,MintPaper);
            Row(4,"Erase progress",43,RosePaper);
        }
        else
        {
            Toggle(1,soundOn?"Sound on":"Sound off",soundOn?41:53,soundOn);
            Toggle(2,showMinimap?"Map on":"Map off",showMinimap?42:54,showMinimap);
            Row(3,"Reset game",43,RosePaper);
            Row(4,"Done",33,MintPaper);
        }
    }
}
