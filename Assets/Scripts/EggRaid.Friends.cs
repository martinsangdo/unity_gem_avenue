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
    float friendNoticeUntil, lessonStart, placedAt=-10;
    bool villageLesson;
    int lockedPet=-1;
    GUIStyle bookName, bookLabel;

    static readonly Color MintPaper=new Color32(103,230,183,255), Milk=new Color32(255,253,238,255);
    Rect FriendsButton
    {
        get
        {
            if(expeditionLevel==6)
            {
                var bag=SatchelButton;
                bag.x-=bag.width+9;
                return bag;
            }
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
        // Gameplay reads individual fingers. The book uses the first touch for IMGUI.
        Input.simulateMouseWithTouches=open;
        PauseForMenu(open);
        if(open)
        {
            albumCard=CurrentLevel-1;
            lockedPet=-1;
            villageLesson=undoPlot<0 && System.Array.IndexOf(villagePlots,0)>=0;
            lessonStart=Time.unscaledTime;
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
        SetFriends(false);
        CompanionTrick(action);
        PlayCue(bonds==2?Cue.Success:Cue.Pet);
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
        if(!pocketArt) pocketArt=PocketArt.Load();
        var tint=GUI.color;
        if(silhouette) GUI.color=new Color(.11f,.23f,.27f,.52f);
        GUI.DrawTextureWithTexCoords(rect,pocketArt,new Rect(index%8/8f,(index/8)/(float)PocketArt.Rows,.125f,1f/PocketArt.Rows));
        GUI.color=tint;
    }

    void DrawFriendsButton(GUIStyle style)
    {
        var r=GuiRect(FriendsButton);
        bool fresh=Time.time<friendNoticeUntil;
        Puff(r,fresh?Honey:RosePaper,r.height*.4f);
        Sticker(new Rect(r.center.x-r.height*.42f,r.y+r.height*.08f,r.height*.84f,r.height*.84f),24);
        if(!fresh) return;
        float h=r.height;
        var badge=new Rect(r.xMax+4,r.y,h*3.6f,h);
        if(expeditionLevel==6)
        {
            badge.x=(rewardedAds ? AdRect.xMin : r.xMin)-badge.width-4;
            Rect safe=Screen.safeArea;
            if(badge.x<safe.xMin+16+5.55f*Mathf.Min(ShopRect.height,safe.width/12f))
                badge.position=new Vector2(safe.xMax-11-WalletWidth(ShopRect.height)-8-badge.width,r.yMax+8);
        }
        Puff(badge,Milk,h*.4f,interactive:false);
        Sticker(new Rect(badge.x+3,badge.y,h,h),noticePicture);
        JournalText(new Rect(badge.x+h,badge.y,badge.width-h,h),noticePicture>=8?"New picture!":"New friend!",style,JournalInk,
            Mathf.RoundToInt(h*.32f),TextAnchor.MiddleCenter);
    }

    static readonly Color BerryInk=new Color32(43,43,78,255), Honey=new Color32(255,199,62,255),
        Lilac=new Color32(190,166,255,255), SkyPaper=new Color32(115,213,255,255),
        RosePaper=new Color32(255,140,161,255), LeafPaper=new Color32(191,237,135,255);
    static readonly Color[] BookTabs={RosePaper,SkyPaper,MintPaper};
    static readonly string[] TabTitles={"My pets","Album","Village"};

    static Rect Square(Vector2 center,float size)=>new Rect(center.x-size/2,center.y-size/2,size,size);
    readonly GUIContent bookCaption=new GUIContent();
    void BookText(Rect r,string label,int size=19,Color? color=null)
    {
        if(bookLabel==null)
        {
            bookLabel=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,font=titleFont,fontStyle=FontStyle.Normal,
                padding=new RectOffset(),richText=false,wordWrap=false,clipping=TextClipping.Clip};
            bookLabel.normal.textColor=BerryInk;
        }
        if(r.width<=0 || size<=0 || Event.current.type!=EventType.Repaint) return;
        bookLabel.normal.textColor=color??BerryInk;
        bookLabel.fontSize=size;
        bookCaption.text=label;
        float width=bookLabel.CalcSize(bookCaption).x;
        if(width>r.width) bookLabel.fontSize=Mathf.Max(1,Mathf.FloorToInt(size*r.width/width));
        GUI.Label(r,bookCaption,bookLabel);
    }

    bool PictureButton(Rect r,int icon,Color fill,string label=null)
    {
        Puff(r,fill,24);
        float size=Mathf.Min(r.width-12,r.height-(label==null?12:28));
        Sticker(Square(r.center-Vector2.up*(label==null?0:9),size),icon);
        if(label!=null) BookText(new Rect(r.x,r.yMax-29,r.width,24),label,16);
        return GUI.Button(r,GUIContent.none,GUIStyle.none);
    }

    static Rect BookBounds(Rect safe)
    {
        float scale=Mathf.Min(safe.width/924,safe.height/524);
        return new Rect(safe.center-new Vector2(450,250)*scale,new Vector2(900,500)*scale);
    }

    void DrawFriends(GUIStyle style)
    {
        JournalBox(new Rect(0,0,Screen.width,Screen.height),new Color(.09f,.06f,.22f,.68f),0);
        Rect bounds=BookBounds(GuiRect(Screen.safeArea));
        var previous=GUI.matrix;
        GUI.matrix=Matrix4x4.TRS(bounds.position,Quaternion.identity,Vector3.one*(bounds.width/900));
        try
        {
            MenuPanel(new Rect(0,0,900,500),BookTabs[friendPage]);
            for(int i=0;i<3;i++)
            {
                bool active=friendPage==i;
                var r=new Rect(18+i*261,14,251,76);
                Puff(r,active?BookTabs[i]:Milk,31,active);
                Sticker(new Rect(r.x+15,r.y+6,64,64),24+i);
                BookText(new Rect(r.x+78,r.y,142,76),TabTitles[i],25);
                if(active) Sticker(new Rect(r.xMax-40,r.yMax-39,36,36),33);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none))
                {
                    GUI.FocusControl(null);
                    PlayCue(Cue.Tap);
                    friendPage=i;
                    lockedPet=-1;
                    lessonStart=Time.unscaledTime;
                }
            }
            if(PictureButton(new Rect(805,14,76,76),34,RosePaper))
            {
                GUI.FocusControl(null);
                SetFriends(false);
                return;
            }
            if(friendPage==2) DrawVillagePage();
            else DrawPortraits(friendPage==1);
        }
        finally { GUI.matrix=previous; }
    }

    // Use the same petal colours as the actual flower trails.
    static void TrailBlossom(Vector2 c,float size,int level)
    {
        var tint=TrailFlower(level);
        for(int i=0;i<5;i++)
        {
            float a=i*Mathf.PI*.4f;
            var p=c+new Vector2(Mathf.Sin(a),-Mathf.Cos(a))*size*.28f;
            JournalBox(Square(p,size*.47f),BerryInk,size);
            JournalBox(Square(p,size*.39f),tint,size);
        }
        JournalBox(Square(c,size*.4f),BerryInk,size);
        JournalBox(Square(c,size*.31f),Honey,size);
    }

    static Rect PortraitCard(int i)=>new Rect(19+i%4*217,102+i/4*132,210,124);

    void DrawPortraits(bool album)
    {
        int total=0;
        for(int i=0;i<8;i++)
        {
            bool found=album?(albumMask&(1<<i))!=0:tierCounts[i]>0;
            if(found) total++;
            bool selected=i==(album?albumCard:favorite);
            var r=PortraitCard(i);
            Color paper=found?Color.Lerp(Milk,TrailFlower(i+1),.51f):new Color32(228,226,239,255);
            Puff(r,paper,24,selected);
            var center=r.center-Vector2.up*11;
            float size=selected && found?93+3*Mathf.Sin(Time.unscaledTime*3):88;
            if(found)
            {
                JournalBox(Square(center,83),new Color(1,1,1,.48f),42);
                Sticker(Square(center+new Vector2(-51,-16),17),69);
                Sticker(Square(center+new Vector2(47,16),13),69);
            }
            Sticker(Square(center,size),i+(album?8:0),!found);
            if(album)
            {
                TrailBlossom(r.position+new Vector2(31,32),36,i+1);
                if(i==CurrentLevel-1) JournalBox(new Rect(r.x+18,r.y+55,26,6),BerryInk,3);
            }
            else if(!found) Picture(new Rect(r.x+10,r.y+10,45,45),i<4?GuideIcon.Egg:TreasurePictures[i-4]);
            if(album ? found : selected)
                Sticker(new Rect(r.xMax-53,r.y+6,47,47),selected && !album?27:33);
            string label=album?RegionNames[i]:found?PetName(i):i<4?"Egg":"Treasure";
            if(!album && found && !string.IsNullOrWhiteSpace(petNames[i])) label=petNames[i];
            BookText(new Rect(r.x+6,r.yMax-32,r.width-12,25),label,17);
            if(!GUI.Button(r,GUIContent.none,GUIStyle.none)) continue;
            GUI.FocusControl(null);
            if(album) albumCard=i;
            else if(!found) lockedPet=i;
            else
            {
                lockedPet=-1;
                if(favorite!=i) { ChooseFriend(i); SaveProgress(); }
                PlayCue(Cue.Pickup);
            }
        }
        JournalBox(new Rect(16,368,868,117),Milk,27);
        if(album) DrawAlbumClue(total);
        else if(lockedPet>=0 || favorite<0) DrawPetClue(total);
        else DrawCare();
    }

    void DrawAlbumClue(int total)
    {
        bool found=(albumMask&(1<<albumCard))!=0;
        if(destinationMaps)
            GUI.DrawTextureWithTexCoords(new Rect(28,383,158,88),destinationMaps,new Rect(albumCard/8f,0,.125f,1));
        for(int j=0;j<3;j++)
            TrailBlossom(new Vector2(214+j*45,425+9*Mathf.Cos(j*3)),37+3*Mathf.Sin(Time.unscaledTime*4-j),albumCard+1);
        Sticker(new Rect(324,403,46,46),39);
        Sticker(new Rect(367,375,102,102),albumCard+8,!found);
        BookText(new Rect(466,383,272,86),found?Visitors[albumCard]:albumCard>=LastOpenLevel?"Visit level "+(albumCard+1):"Follow the flowers",22);
        Puff(new Rect(743,391,127,68),SkyPaper,27);
        BookText(new Rect(743,391,127,68),total+" / 8",26);
    }

    void DrawPetClue(int total)
    {
        bool choose=lockedPet<0 && total>0;
        int id=choose?System.Array.FindIndex(tierCounts,n=>n>0):Mathf.Max(0,lockedPet);
        if(choose) Sticker(new Rect(54,382,90,90),32);
        else Picture(new Rect(54,382,90,90),id<4?GuideIcon.Egg:TreasurePictures[id-4]);
        Sticker(new Rect(153,402,50,50),39);
        if(choose) Sticker(new Rect(218,386,80,80),id);
        else Picture(new Rect(218,386,80,80),GuideIcon.Home);
        Sticker(new Rect(310,402,50,50),39);
        Sticker(new Rect(373,378,98,98),choose?27:id);
        if(lockedPet>=0 && favorite>=0 && PictureButton(new Rect(792,387,74,76),35,SkyPaper))
            lockedPet=-1;
        BookText(new Rect(471,380,favorite>=0?316:390,94),choose?"Tap a friend":id<4?"Bring an egg home":"Bring treasure to the dock",20);
    }

    void DrawCare()
    {
        int id=favorite;
        var input=new Rect(29,411,201,63);
        for(int i=0;i<3;i++) Sticker(new Rect(70+i*41,370,40,40),27,friendship[id]<=i);
        Puff(input,Milk,21);
        Sticker(new Rect(35,423,39,39),38);
        var field=new Rect(73,415,149,55);
        if(bookName==null)
        {
            bookName=new GUIStyle(GUI.skin.textField){fontSize=18,alignment=TextAnchor.MiddleCenter,richText=false,padding=new RectOffset()};
            foreach(var state in new[]{bookName.normal,bookName.focused,bookName.hover,bookName.active})
            {
                state.background=null;
#if UNITY_EDITOR
                state.scaledBackgrounds=System.Array.Empty<Texture2D>();
#endif
                state.textColor=BerryInk;
            }
        }
        GUI.SetNextControlName("PetNickname");
        petNames[id]=GUI.TextField(field,petNames[id]??"",12,bookName);
        if(string.IsNullOrEmpty(petNames[id]) && GUI.GetNameOfFocusedControl()!="PetNickname") BookText(field,PetName(id),18);
        if(PictureButton(new Rect(239,378,91,97),36,Lilac,"Name"))
        {
            GUI.FocusControl(null);
            petNames[id]=Nicknames[(System.Array.IndexOf(Nicknames,petNames[id])+1)%Nicknames.Length];
        }
        for(int i=0;i<3;i++)
        {
            if(!PictureButton(new Rect(350+i*131,378,122,97),27+i,i==0?RosePaper:i==1?LeafPaper:Honey,
                i==0?"Pet":i==1?"Feed":"Play")) continue;
            GUI.FocusControl(null);
            CareForFriend(i);
            return;
        }
        if(PictureButton(new Rect(763,378,108,97),37,SkyPaper,"Rest"))
        {
            GUI.FocusControl(null);
            ChooseFriend(-1);
            SaveProgress();
        }
    }

    static Rect ToolCard(int i)=>new Rect(19+i%3*113,106+i/3*127,105,117);
    static Rect GardenSpot(int i)=>new Rect(375+i%3*166,117+i/3*137,158,128);

    void DrawVillagePage()
    {
        for(int i=0;i<9;i++)
        {
            int item=(i+1)%9;
            Rect r=ToolCard(i);
            bool active=item==brush;
            Puff(r,active?Honey:i==8?RosePaper:Milk,24,active);
            Sticker(Square(r.center,88),item==0?31:15+item);
            if(active) Sticker(new Rect(r.xMax-39,r.y+3,36,36),33);
            if(GUI.Button(r,GUIContent.none,GUIStyle.none))
            {
                PlayCue(Cue.Tap);
                brush=item;
                villageLesson=false;
            }
        }
        JournalBox(new Rect(362,105,521,290),new Color32(98,188,154,255),28);
        AssignResidents();
        for(int i=0;i<6;i++)
        {
            Rect r=GardenSpot(i);
            JournalBox(r,(i+i/3)%2==0?LeafPaper:new Color32(212,245,170,255),26);
            int item=villagePlots[i];
            if(item==0)
            {
                JournalBox(Square(r.center,63),Milk,32);
                JournalBox(Square(r.center,14),JournalTeal,6);
                JournalBox(new Rect(r.center.x-20,r.center.y-5,40,10),JournalTeal,5);
                JournalBox(new Rect(r.center.x-5,r.center.y-20,10,40),JournalTeal,5);
            }
            else
            {
                float age=Time.unscaledTime-placedAt;
                float pop=undoPlot==i && age<.32f?10*Mathf.Sin(age*9.82f):0;
                Sticker(Square(r.center,116+pop),15+item);
                if(plotSpecies[i]>=0)
                {
                    var photo=new Rect(r.xMax-58,r.yMax-58,56,56);
                    JournalBox(photo,Milk,28);
                    Sticker(InsetJournal(photo,3),plotSpecies[i]);
                }
            }
            if(GUI.Button(r,GUIContent.none,GUIStyle.none))
            {
                villageLesson=false;
                PlaceGift(i,brush);
                placedAt=Time.unscaledTime;
            }
        }
        var bar=new Rect(362,404,404,79);
        JournalBox(bar,Milk,24);
        Sticker(new Rect(374,409,68,68),brush==0?31:15+brush);
        Sticker(new Rect(451,422,44,44),39);
        Sticker(new Rect(505,412,62,62),32);
        BookText(new Rect(570,407,185,72),brush==0?"Clear a spot":Gifts[brush-1],20);
        var undo=new Rect(774,404,107,79);
        if(undoPlot>=0)
        {
            if(PictureButton(undo,35,SkyPaper))
            {
                PlaceGift(undoPlot,undoItem);
                undoPlot=-1;
            }
        }
        else Sticker(Square(undo.center,60),35,true);
        int empty=System.Array.IndexOf(villagePlots,0);
        if(!villageLesson || empty<0 || brush==0) return;
        // Demonstrate both taps without modifying the child's village.
        float t=Mathf.Repeat(Time.unscaledTime-lessonStart,3.8f);
        var target=GardenSpot(empty).center;
        Vector2 tip=Vector2.Lerp(ToolCard(brush-1).center,target,Mathf.SmoothStep(0,1,(t-.85f)/1.1f));
        float tap=Mathf.Min(Mathf.Abs(t-.56f),Mathf.Abs(t-2.24f));
        Color old=GUI.color;
        if(t>2.24f)
        {
            GUI.color=new Color(1,1,1,.68f*Mathf.Clamp01((3.65f-t)*2));
            Sticker(Square(target,108),15+brush);
        }
        GUI.color=new Color(1,1,1,Mathf.Clamp01(Mathf.Min(t,3.4f-t)*4));
        float size=84-19*Mathf.Clamp01(1-tap*4);
        Sticker(new Rect(tip-Vector2.one*(size*.125f),Vector2.one*size),32);
        GUI.color=old;
    }
}
