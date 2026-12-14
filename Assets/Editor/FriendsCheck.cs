using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class FriendsCheck
{
    const string Pending="Sunegg.FriendsCheck";
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static int start;
    static bool errors;

    public static void Run()
    {
        if(!Application.isBatchMode) throw new InvalidOperationException("Use a batch save.");
        EditorSceneManager.OpenScene("Assets/Scenes/EggRaid.unity");
        SessionState.SetBool(Pending,true);
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void Register()=>EditorApplication.update+=Check;

    static void CheckLayout()
    {
        Rect Layout(string method,object arg)=>(Rect)typeof(EggRaid).GetMethod(method,
            BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new[]{arg});
        foreach(var safe in new[]{new Rect(0,0,1280,720),new Rect(40,8,1600,720),new Rect(0,0,1024,768),new Rect(18,4,604,352)})
        {
            Rect panel=Layout("BookBounds",safe);
            if(!safe.Contains(panel.min) || !safe.Contains(panel.max)) throw new Exception("Book outside safe area");
            var cells=new System.Collections.Generic.List<Rect>();
            void Grid(string name,int count)
            {
                for(int i=0;i<count;i++)
                {
                    var cell=Layout(name,i);
                    var bounds=new Rect(0,0,900,500);
                    if(!bounds.Contains(cell.min) || !bounds.Contains(cell.max) || cells.Exists(r=>r.Overlaps(cell))
                        || Mathf.Min(cell.width,cell.height)*panel.width/900<44)
                        throw new Exception(name+" overlaps or is too small at "+safe);
                    cells.Add(cell);
                }
            }
            Grid("PortraitCard",8);
            cells.Clear();
            Grid("ToolCard",9);
            Grid("GardenSpot",6);
        }
        Debug.Log("BOOK LAYOUT PASSED: safe areas, portrait, palette and plot targets");
    }

    static void Check()
    {
        if(!SessionState.GetBool(Pending,false) || !EditorApplication.isPlaying || Time.frameCount<4) return;
        var game=UnityEngine.Object.FindFirstObjectByType<EggRaid>();
        object Get(string key)=>typeof(EggRaid).GetField(key,Private).GetValue(game);
        void Set(string key,object value)=>typeof(EggRaid).GetField(key,Private).SetValue(game,value);
        object Call(string key,params object[] args)=>typeof(EggRaid).GetMethod(key,Private).Invoke(game,args);
        void Require(bool value,string reason) { if(!value) throw new Exception(reason); }
        Rect RectOf(string property)=>(Rect)typeof(EggRaid).GetProperty(property,Private).GetValue(game);
        void Hit(Rect target,string expected)
        {
            string actual=Call("ShopAt",target.center).ToString();
            Require(actual==expected,expected+" tapped "+actual+" at "+target);
        }
        void CheckHud(int level)
        {
            if(level==6)
            {
                Hit(RectOf("SatchelButton"),"Satchel");
                Set("satchelOpen",true);
                string[] actions={"Speed","Base","Pets","Settings"};
                for(int n=0;n<4;n++) Hit((Rect)Call("SatchelRow",n),actions[n]);
                Set("satchelOpen",false);
            }
            else
            {
                Hit(RectOf("ShopRect"),"Speed");
                Hit(RectOf("BaseRect"),"Base");
                Hit(RectOf("PetsRect"),"Pets");
                Hit(RectOf("SettingsRect"),"Settings");
            }
            if(level==8)
                for(int i=0;i<3;i++)
                    Require(!RectOf("BaseRect").Overlaps((Rect)Call("LocalButton",i)),"Instrument overlaps shop");
            Set("routeMenu",true);
            for(int n=1;n<=8;n++) Hit((Rect)Call("RouteRow",n),level==n?"None":"Route"+n);
            Hit((Rect)Call("RouteRow",9),"Ferry");
            Set("routeMenu",false);
            Set("editingDisplay",true);
            var type=typeof(EggRaid).GetNestedType("ShopAction",BindingFlags.NonPublic);
            foreach(string name in new[]{"Pets","Rarest","Auto","MinusSun","PlusSun","MinusJade","PlusJade",
                "MinusAmethyst","PlusAmethyst","MinusCoral","PlusCoral","Page"})
                Hit((Rect)Call("ControlRect",Enum.Parse(type,name)),name);
            Set("editingDisplay",false);
        }
        var key=(string)Get("saveKey");
        try
        {
            if(start==0)
            {
                CheckLayout();
                Application.logMessageReceived+=(message,trace,type)=>errors|=type==LogType.Exception || type==LogType.Error;
                Set("routeMenu",true);
                Hit((Rect)Call("RouteRow",8),"None");
                Set("routeMenu",false);
                Call("SetSettingsOpen",true);
                Hit((Rect)Call("SettingsRow",1),"Sound");
                Hit((Rect)Call("SettingsRow",2),"Minimap");
                Hit((Rect)Call("SettingsRow",3),"Reset");
                Hit((Rect)Call("SettingsRow",4),"Settings");
                Set("confirmingReset",true);
                Hit((Rect)Call("SettingsRow",3),"CancelReset");
                Hit((Rect)Call("SettingsRow",4),"ConfirmReset");
                Call("HandleBack");
                Require((bool)Get("settingsOpen") && !(bool)Get("confirmingReset"),"Back must cancel erase");
                Call("HandleBack");
                Set("coins",0);
                Call("BuySpeed");
                Call("BuyBase");
                Require((int)Get("coins")==0 && (int)Get("speedLevel")==0 && (int)Get("baseLevel")==0,"Insufficient funds");
                Set("coins",35);
                Call("BuySpeed");
                Call("BuyBase");
                Require((int)Get("coins")==0 && (int)Get("speedLevel")==1 && (int)Get("baseLevel")==1,"Upgrade costs");
                Set("coins",1000);
                Set("speedLevel",10);
                Set("baseLevel",4);
                Call("BuySpeed");
                Call("BuyBase");
                Require((int)Get("coins")==1000,"Max level costs");
                PlayerPrefs.SetString(key,"{\"pets\":8,\"counts\":[1,1,1,1,1,1,1,1],\"visitedIslands\":true,\"deliveries\":[3,3,3,3,3,3]}");
                Call("LoadProgress");
                Require((int)Get("favorite")==0,"Legacy pet selection");
                for(int i=0;i<8;i++)
                {
                    Set("atSea",i==1);
                    Set("expeditionLevel",i>1?i+1:0);
                    Call("ApplyRegion");
                    CheckHud(i+1);
                    Call("ChooseFriend",i);
                    var runner=(Transform)Get("runner");
                    runner.position=(Vector3)Get("lookout");
                    Call("TickCompanion");
                    var pet=(Transform)Get("companion");
                    Require(pet && pet.gameObject.activeInHierarchy && Vector3.Distance(pet.position,runner.position)<2,"Companion "+i);
                    Call("RevealVisitor");
                    Call("RevealVisitor");
                    Require((int)Get("albumMask")==((2<<i)-1),"Visitor "+i);
                    var paw=(Rect)typeof(EggRaid).GetProperty("FriendsButton",Private).GetValue(game);
                    var action=Call("ShopAt",paw.center);
                    Require(action.ToString()=="Friends","Paw hit target "+i);
                    Call("Purchase",action);
                    Require(Time.timeScale==0 && Input.simulateMouseWithTouches,"Menu pause and touch");
                    Call("PlaceGift",i%6,i+1);
                    Call("HandleBack");
                    Require(Time.timeScale==1 && !Input.simulateMouseWithTouches,"Back");
                }
                Debug.Log("HUD PASSED: all eight regions, travel, satchel, display, reset and upgrade costs");
                ((string[])Get("petNames"))[7]="Bubbles";
                for(int i=0;i<3;i++) { Call("SetFriends",true); Call("CareForFriend",i); }
                Require(((Transform)Get("companionBow")).gameObject.activeSelf,"Bow");
                Set("albumMask",0);
                Set("favorite",-1);
                ((string[])Get("petNames"))[7]="";
                ((int[])Get("villagePlots"))[1]=0;
                ((int[])Get("friendship"))[7]=0;
                Call("LoadProgress");
                Require((int)Get("favorite")==7 && ((int[])Get("friendship"))[7]==3 && ((string[])Get("petNames"))[7]=="Bubbles","Pet restore");
                Require((int)Get("albumMask")==255,"Album restore");
                Set("expeditionLevel",0);
                Call("ApplyRegion");
                Require(((int[])Get("builtPlots"))[1]==8 && ((Transform[])Get("residents"))[1],"Village restore");
                Set("splashEndsAt",0d);
                Call("SetFriends",true);
                start=Time.frameCount;
            }
            int frame=Time.frameCount-start;
            if(frame<18)
            {
                Set("friendPage",frame/6);
                if(frame==3 && !(Texture2D)Get("pocketArt"))
                {
                    // A batch Editor may skip OnGUI entirely. Exercise the sticker bake separately.
                    var art=typeof(EggRaid).Assembly.GetType("PocketArt").GetMethod("Create");
                    Set("pocketArt",art.Invoke(null,null));
                    Debug.Log("Batch skipped OnGUI, baked stickers directly.");
                }
                if(frame==4)
                {
                    var atlas=(Texture2D)Get("pocketArt");
                    Require(atlas && atlas.width==512 && atlas.height==448,"56 book and HUD stickers");
                    if(Environment.GetEnvironmentVariable("SUNEGG_STICKERS") is string output)
                    {
                        var rt=RenderTexture.GetTemporary(atlas.width,atlas.height);
                        var previous=RenderTexture.active;
                        Graphics.Blit(atlas,rt);
                        RenderTexture.active=rt;
                        var image=new Texture2D(atlas.width,atlas.height);
                        image.ReadPixels(new Rect(0,0,atlas.width,atlas.height),0,0);
                        System.IO.File.WriteAllBytes(output,image.EncodeToPNG());
                        RenderTexture.active=previous;
                        RenderTexture.ReleaseTemporary(rt);
                        UnityEngine.Object.Destroy(image);
                    }
                }
                return;
            }
            Call("HandleBack");
            Call("ChooseFriend",-1);
            Call("SaveProgress");
            Call("LoadProgress");
            Require((int)Get("favorite")==-1 && !(Transform)Get("companion"),"Rest");
            Require(!errors,"Play Mode logged errors");
            Debug.Log("FRIENDS PASSED: eight regions, album, care, pause, village and save migration");
            Exit(0);
        }
        catch(Exception error) { Debug.LogException(error); Exit(1); }
        void Exit(int status)
        {
            SessionState.EraseBool(Pending);
            Set("ready",false);
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
            EditorApplication.Exit(status);
        }
    }
}
