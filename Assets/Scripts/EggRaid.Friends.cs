using UnityEngine;

public sealed partial class EggRaid
{
    int favorite=-1, albumMask;
    readonly int[] friendship=new int[8], villagePlots={2,1,3,0,0,0};
    readonly string[] petNames=new string[8];
    static readonly string[] Visitors={"Chick","Hermit crab","Otter","Puffin","Ember chick","Beaver","Penguin","Moth"};
    static readonly string[] Nicknames={"Peach","Mochi","Bubbles","Pip","Coco","Sunny","Lulu","Bean"};
    static readonly string[] Gifts={"Cottage","Tree","Garden","Pond","Playground","Bridge","Fence","Windmill"};
    static Color TrailFlower(int level)=>DioramaMesh.Ink(level switch
    {
        1=>"FF98AE",2=>"FFF3BE",3=>"FFA99D",4=>"DDB9FF",
        5=>"7EEAD7",6=>"FFDB73",7=>"88D7FA",_=>"F3A9ED"
    });

    void RestoreFriends(SaveData data)
    {
        // Zero is the missing field in saves from before companions. -1 means rest at home.
        int id=data.favoriteCode-1;
        favorite=data.favoriteCode==0 ? System.Array.FindIndex(tierCounts,n=>n>0)
            : id>=0 && id<8 && tierCounts[id]>0 ? id : -1;
        albumMask=data.albumMask&255;
        for(int i=0;i<8;i++)
        {
            friendship[i]=data.friendship!=null && i<data.friendship.Length ? Mathf.Clamp(data.friendship[i],0,3) : 0;
            string name=data.petNames!=null && i<data.petNames.Length ? data.petNames[i] : null;
            petNames[i]=name!=null && name.Length<=12 ? name : "";
        }
        if(data.villagePlots?.Length==6)
            for(int i=0;i<6;i++) villagePlots[i]=Mathf.Clamp(data.villagePlots[i],0,8);
    }

    Texture2D pocketArt;
    bool friendsOpen;
    int friendPage, albumCard, brush=1, noticePicture, undoPlot=-1, undoItem;
    float friendNoticeUntil;
    static readonly Color MintPaper=new Color32(161,232,197,255), Milk=new Color32(255,253,238,255);
    Rect FriendsButton
    {
        get
        {
            var r=SettingsRect;
            r.x=r.xMax+9;
            r.width=r.height*1.16f;
            return r;
        }
    }

    void SetFriends(bool open)
    {
        if(friendsOpen==open) return;
        friendsOpen=open;
        PauseForMenu(open);
        if(open)
        {
            albumCard=CurrentLevel-1;
            if(Time.time<friendNoticeUntil) friendPage=noticePicture/8;
            friendNoticeUntil=0;
        }
        else SaveProgress();
    }

    void ChooseFriend(int id)
    {
        if(id>=8 || id< -1 || id>=0 && tierCounts[id]==0) return;
        favorite=id;
        RefreshCompanion();
    }

    void CareForFriend(int action)
    {
        if(favorite<0) return;
        int bonds=friendship[favorite];
        friendship[favorite]=Mathf.Min(3,bonds+1);
        if(bonds==2) RefreshCompanion();
        SetFriends(false);
        CompanionTrick(action);
        PlayCue(bonds==2?Cue.Success:Cue.Pickup);
    }

    void AnnounceFriend(int icon)
    {
        noticePicture=icon;
        friendNoticeUntil=Time.time+5;
    }

    void DiscoverFriend(int id)
    {
        if((albumMask&(1<<id))!=0) return;
        albumMask|=1<<id;
        AnnounceFriend(8+id);
        PlayCue(Cue.Success);
        SaveProgress();
    }

    void PlaceGift(int plot,int item)
    {
        if(villagePlots[plot]==item) return;
        undoPlot=plot;
        undoItem=villagePlots[plot];
        villagePlots[plot]=item;
        RefreshVillage();
        PlayCue(Cue.Pickup);
        SaveProgress();
    }

    void Sticker(Rect rect,int index,bool silhouette=false)
    {
        if(!pocketArt) pocketArt=PocketArt.Create();
        var tint=GUI.color;
        if(silhouette) GUI.color=new Color(.11f,.23f,.27f,.52f);
        GUI.DrawTextureWithTexCoords(rect,pocketArt,new Rect(index%8/8f,index/8/4f,.125f,.25f));
        GUI.color=tint;
    }

    void DrawFriendsButton(GUIStyle style)
    {
        var r=GuiRect(FriendsButton);
        bool fresh=Time.time<friendNoticeUntil;
        JournalFrame(r,fresh?MintPaper:JournalPaper,r.height*.4f);
        Sticker(new Rect(r.center.x-r.height*.42f,r.y+r.height*.08f,r.height*.84f,r.height*.84f),24);
        if(!fresh) return;
        float h=r.height;
        var badge=new Rect(r.xMax+4,r.y,h*3.6f,h);
        JournalFrame(badge,Milk,h*.4f);
        Sticker(new Rect(badge.x+3,badge.y,h,h),noticePicture);
        JournalText(new Rect(badge.x+h,badge.y,badge.width-h,h),noticePicture>=8?"New picture!":"New friend!",style,JournalInk,
            Mathf.RoundToInt(h*.32f),TextAnchor.MiddleCenter);
    }

    void DrawFriends(GUIStyle style)
    {
        JournalBox(new Rect(0,0,Screen.width,Screen.height),new Color(.04f,.14f,.19f,.7f),0);
        var safe=GuiRect(Screen.safeArea);
        float scale=Mathf.Min(safe.width/924,safe.height/524);
        var previous=GUI.matrix;
        GUI.matrix=Matrix4x4.TRS(safe.center-new Vector2(450,250)*scale,Quaternion.identity,Vector3.one*scale);
        JournalFrame(new Rect(0,0,900,500),JournalPaper,32);
        void Text(Rect r,string label,int size=21)
        {
            JournalText(r,label,style,JournalInk,size,TextAnchor.MiddleCenter);
        }
        bool Button(Rect r,string label,int icon=-1,bool active=false)
        {
            JournalFrame(r,active?MintPaper:Milk,19);
            var text=r;
            if(icon>=0)
            {
                float s=r.height-12;
                Sticker(new Rect(r.x+10,r.y+6,s,s),icon);
                text.xMin+=s+6;
            }
            Text(text,label);
            return GUI.Button(r,GUIContent.none,GUIStyle.none);
        }
        if(Button(new Rect(22,16,245,68),"My pets",24,friendPage==0)) friendPage=0;
        if(Button(new Rect(279,16,245,68),"Album",25,friendPage==1)) friendPage=1;
        if(Button(new Rect(536,16,245,68),"Village",26,friendPage==2)) friendPage=2;
        if(Button(new Rect(805,16,72,68),"X")) SetFriends(false);
        if(friendPage==2)
        {
            Text(new Rect(20,91,510,42),"Tap a picture, then a spot");
            Text(new Rect(545,91,330,42),"My Harbor village");
            JournalBox(new Rect(20,139,512,265),new Color32(123,190,151,255),28);
            for(int i=0;i<6;i++)
            {
                var r=new Rect(31+i%3*166,149+i/3*127,158,118);
                JournalBox(r,new Color32(204,240,179,255),29);
                if(villagePlots[i]==0) Text(r,"+",38);
                else Sticker(new Rect(r.x+22,r.y+2,114,114),15+villagePlots[i]);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none)) PlaceGift(i,brush);
            }
            for(int i=0;i<8;i++)
            {
                var r=new Rect(548+i%3*111,139+i/3*111,103,103);
                JournalFrame(r,brush==i+1?MintPaper:Milk,19);
                Sticker(InsetJournal(r,7),16+i);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none)) brush=i+1;
            }
            if(Button(new Rect(770,361,103,103),"",31,brush==0)) brush=0;
            Text(new Rect(20,414,320,64),brush==0?"Clear a spot":Gifts[brush-1]);
            if(undoPlot>=0 && Button(new Rect(350,414,181,64),"Undo"))
            {
                PlaceGift(undoPlot,undoItem);
                undoPlot=-1;
            }
        }
        else
        {
            bool album=friendPage==1;
            int total=0;
            for(int i=0;i<8;i++)
            {
                bool found=album?(albumMask&(1<<i))!=0:tierCounts[i]>0;
                if(found) total++;
                bool selected=i==(album?albumCard:favorite);
                var r=new Rect(22+i%4*215,101+i/4*137,208,128);
                JournalFrame(r,selected?MintPaper:Milk,19);
                Sticker(new Rect(r.center.x-46,r.y+3,92,92),i+(album?8:0),!found);
                if(album || selected)
                    Sticker(new Rect(r.x+9,r.y+7,39,39),album?30:27);
                string label=album?RegionNames[i]:found?PetName(i):i<4?"Hatch an egg":"Find treasure";
                Text(new Rect(r.x,r.yMax-37,r.width,31),label,18);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none))
                {
                    if(album) albumCard=i;
                    else if(found && favorite!=i) { ChooseFriend(i); PlayCue(Cue.Pickup); SaveProgress(); }
                }
            }
            if(album)
            {
                bool found=(albumMask&(1<<albumCard))!=0;
                JournalBox(new Rect(32,389,84,84),TrailFlower(albumCard+1),42);
                Sticker(new Rect(39,396,70,70),found?albumCard+8:30);
                Text(new Rect(120,388,565,84),found?Visitors[albumCard]:albumCard>=LastOpenLevel?
                    "Reach "+RegionNames[albumCard]:"Follow the flowers in "+RegionNames[albumCard]);
                Text(new Rect(700,388,174,84),total+" / 8",32);
            }
            else if(favorite<0)
                Text(new Rect(20,385,860,87),total==0?"Bring an egg home to meet your first friend!":"Tap a pet to take it along");
            else
            {
                int id=favorite;
                Text(new Rect(24,369,219,34),"Name",18);
                var field=new GUIStyle(GUI.skin.textField){fontSize=22,alignment=TextAnchor.MiddleCenter,richText=false};
                var input=new Rect(24,404,219,65);
                petNames[id]=GUI.TextField(input,petNames[id]??"",12,field);
                if(string.IsNullOrEmpty(petNames[id]) && GUIUtility.keyboardControl==0) Text(input,PetName(id));
                if(Button(new Rect(252,404,122,65),"Pick one"))
                    petNames[id]=Nicknames[(System.Array.IndexOf(Nicknames,petNames[id])+1)%Nicknames.Length];
                for(int i=0;i<3;i++)
                {
                    Sticker(new Rect(433+i*44,368,35,35),27,friendship[id]<=i);
                    if(Button(new Rect(384+i*122,404,116,65),i==0?"Pet":i==1?"Feed":"Play",27+i)) CareForFriend(i);
                }
                if(Button(new Rect(758,404,118,65),"Rest")) { ChooseFriend(-1); SaveProgress(); }
            }
        }
        GUI.matrix=previous;
    }
}
