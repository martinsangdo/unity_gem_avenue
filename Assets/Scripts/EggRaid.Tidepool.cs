using UnityEngine;

public sealed partial class EggRaid
{
    static readonly Vector3 HarborDock=new Vector3(-21,0,-10);
    Transform harbor, archipelago;
    TidalIslands islands;
    readonly Transform[] finds=new Transform[4];
    int carried=-1;
    bool atSea, wildlifePage, visitedIslands;
    string deliveryMessage;
    float messageUntil;
    int EggKinds { get { int total=0; for(int i=0;i<4;i++) if(tierCounts[i]>0) total++; return total; } }
    bool FerryUnlocked=>EggKinds==4;
    bool CanSail=>runner && FerryUnlocked && phase==Phase.Exploring && carried<0 &&
        Vector3.Distance(runner.position,atSea?TidalIslands.Dock:HarborDock)<3;
    Rect FerryRect=>new Rect(Screen.safeArea.center.x-ShopRect.width/2,ShopRect.y,ShopRect.width,ShopRect.height);

    bool BeginFirstCrossing()
    {
        if(visitedIslands || !FerryUnlocked) return false;
        atSea=true;
        visitedIslands=true;
        deliveryMessage="Level 1 complete! Welcome to the Tidal Islands.";
        messageUntil=Time.time+4;
        return true;
    }

    void Travel()
    {
        if(!CanSail) return;
        atSea=!atSea;
        ApplyRegion();
        SaveProgress();
    }

    void ApplyRegion()
    {
        if(atSea && !archipelago)
        {
            archipelago=Root("Tidal Islands",Vector3.zero);
            islands=new TidalIslands(islandMaterial,archipelago);
            TidalIslands.Ferry(islandMaterial,archipelago,TidalIslands.Dock);
            for(int i=0;i<finds.Length;i++)
            {
                finds[i]=Treasures.Model(i,false,islandMaterial,archipelago);
                finds[i].localScale=Vector3.one*1.85f;
            }
        }
        harbor.gameObject.SetActive(!atSea);
        if(archipelago) archipelago.gameObject.SetActive(atSea);
        runner.position=home;
        if(atSea)
        {
            yaw=90;
            runner.rotation=Quaternion.Euler(0,yaw,0);
        }
        cameraFocus=CameraTarget();
        PositionCamera();
        if(atSea) StepHunt();
    }

    bool CollectionComplete => tierCounts[4]>0 && tierCounts[5]>0 && tierCounts[6]>0 && tierCounts[7]>0;

    void StepHunt()
    {
        for(int i=0;i<finds.Length;i++)
        {
            bool available=carried==i || (tierCounts[4+i]==0 || CollectionComplete) && (i!=1 || islands.LowTide);
            finds[i].gameObject.SetActive(available);
            if(!available) continue;
            if(carried<0 && Vector3.Distance(runner.position,Treasures.Sites[i])<1.7f)
            {
                carried=i;
                PlayCue(Cue.Pickup);
            }
            if(carried==i)
            {
                finds[i].localScale=Vector3.one;
                avatar.Hold(finds[i]);
            }
            else
            {
                finds[i].localScale=Vector3.one*1.85f;
                finds[i].position=Treasures.Sites[i]+Vector3.up*(.8f+.12f*Mathf.Sin(Time.time*2+i));
                finds[i].rotation=Quaternion.Euler(0,Time.time*36,0);
            }
        }
        if(islands.HitByWildlife(carried,runner.position))
        {
            finds[carried].position=Treasures.Sites[carried]+Vector3.up;
            carried=-1;
            runner.position=home;
            PlayCue(Cue.Lost);
            deliveryMessage="Treasure dropped! Move clear of the warning circle.";
            messageUntil=Time.time+3;
            islands.ResetEncounter();
            return;
        }
        if(carried<0 || Vector3.Distance(runner.position,home)>=1.7f) return;
        int tier=4+carried;
        if(tierCounts[tier]==0 && hatched<int.MaxValue)
        {
            tierCounts[tier]=1;
            recentSlots[hatched%recentSlots.Length]=tier;
            hatched++;
            if(!customDisplay) ShowPet(hatched);
            deliveryMessage=PetName(tier)+" unlocked! Find it in Display pets.";
        }
        else
        {
            int payout=Treasures.Payout[carried];
            coins=(int)System.Math.Min(int.MaxValue,(long)coins+payout);
            deliveryMessage=Treasures.Names[carried]+" delivered • +"+payout+" coins";
        }
        finds[carried].position=Treasures.Sites[carried]+Vector3.up;
        finds[carried].gameObject.SetActive(CollectionComplete);
        PlayCue(Cue.Success);
        carried=-1;
        islands.ResetEncounter();
        messageUntil=Time.time+4;
        SaveProgress();
    }

    string HuntHint()
    {
        if(Time.time<messageUntil && carried<0) return deliveryMessage;
        if(carried>=0) return Treasures.Names[carried]+" • Return to delivery dock "+Bearing(home);
        int target=-1;
        for(int i=0;i<finds.Length;i++)
            if(tierCounts[i+4]==0 && (i!=1 || islands.LowTide)) { target=i; break; }
        if(target<0 && tierCounts[5]==0) return "Giant pearl surfaces at low tide in "+islands.SecondsToChange+"s • "+Bearing(Treasures.Sites[1]);
        if(target<0) return "4/4 animals discovered • Deliver treasures for coins • Ferry "+Bearing(TidalIslands.Dock);
        return "Find "+Treasures.Names[target]+" "+Bearing(Treasures.Sites[target])+
            (islands.LowTide?" • Low tide ":" • High tide, use south bridges ")+islands.SecondsToChange+"s";
    }

    void DrawHuntMarkers(GUIStyle hud,float height)
    {
        var label=new GUIStyle(hud){alignment=TextAnchor.MiddleCenter,fontSize=Mathf.RoundToInt(height*.34f)};
        void Mark(Vector3 position,string title)
        {
            Vector3 screen=view.WorldToScreenPoint(position);
            if(screen.z<=0 || !Screen.safeArea.Contains((Vector2)screen)) return;
            float width=label.CalcSize(new GUIContent(title)).x+16;
            Rect rect=new Rect(screen.x-width/2,Screen.height-screen.y-height*.3f,width,height*.6f);
            GUI.color=new Color(.04f,.12f,.16f,.88f);
            GUI.DrawTexture(rect,Texture2D.whiteTexture);
            GUI.color=Color.white;
            GUI.Label(rect,title,label);
        }
        if(carried>=0) { Mark(home+Vector3.up*2,"Delivery dock"); return; }
        for(int i=0;i<finds.Length;i++)
        {
            float distance=Vector3.Distance(runner.position,Treasures.Sites[i]);
            if(distance>28 || !finds[i].gameObject.activeSelf) continue;
            Mark(Treasures.Sites[i]+Vector3.up*2.45f,Treasures.Names[i]+" · "+Mathf.RoundToInt(distance)+"m");
        }
    }

    // A north-up chart shows the reliable southern crossings even when the tide turns.
    void DrawIslandChart(Rect safe,float top)
    {
        float unit=Mathf.Min(safe.width*.0021f,safe.height*.0045f);
        float left=safe.xMax-10-104*unit;
        Color ocean=new Color32(28,77,92,240);
        void Tile(float x,float z,float width,float depth,Color color)
        {
            var rect=new Rect(left+(x+32-width/2)*unit,top+(24-z-depth/2)*unit,width*unit,depth*unit);
            GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,0);
        }
        Tile(20,0,104,48,ocean);
        for(int i=0;i<3;i++) Tile(-15+35*i,0,29,44,new Color32(111,150,112,255));
        for(int i=0;i<2;i++)
        {
            Tile(2.5f+i*35,-10,7,3,Color.white);
            if(islands.LowTide) Tile(2.5f+i*35,10,7,3,Color.white);
        }
        Tile(home.x,home.z,4,4,new Color32(27,222,231,255));
        for(int i=0;i<finds.Length;i++)
            if(carried!=i && finds[i].gameObject.activeSelf)
                Tile(Treasures.Sites[i].x,Treasures.Sites[i].z,3,3,new Color32(255,198,58,255));
        Tile(runner.position.x,runner.position.z,4,4,Color.black);
        Tile(runner.position.x,runner.position.z,2.6f,2.6f,Color.white);
    }

    string Bearing(Vector3 destination)
    {
        Vector3 d=destination-runner.position;
        float angle=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg-yaw;
        string[] directions={"ahead","ahead-right","right","back-right","behind","back-left","left","ahead-left"};
        return directions[(Mathf.RoundToInt(Mathf.Repeat(angle,360)/45))%8]+" "+Mathf.RoundToInt(d.magnitude)+"m";
    }
}
