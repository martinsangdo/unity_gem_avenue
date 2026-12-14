using UnityEngine;

public sealed partial class EggRaid
{
    // Left-to-right cells in Resources/GuidePictures.
    enum GuideIcon { Egg, Treasure, Home, Ferry, Feather, Shell, Arrow, Danger, Pearl, Fossil, Compass, Wait }
    const int GuidePictures=12;
    Texture2D guideAtlas, discoveryPictures;
    Transform chargeLane;
    static readonly GuideIcon[] TreasurePictures={GuideIcon.Treasure,GuideIcon.Pearl,GuideIcon.Fossil,GuideIcon.Compass};

    void InitializeGuide()
    {
        beaverJournal=Resources.Load<Texture2D>("BeaverJournal");
        discoveryPictures=Resources.Load<Texture2D>("DiscoveryPictures");
        guideAtlas=Resources.Load<Texture2D>("GuidePictures");
        destinationMaps=Resources.Load<Texture2D>("DestinationMaps");
        var marks=new DioramaMesh();
        for(float z=.5f;z<CoralReach;z+=1f)
        {
            Vector3 tip=new Vector3(0,.18f,z+.3f);
            marks.Beam(new Vector3(-.48f,.18f,z-.12f),tip,.09f,DioramaMesh.Ink("FFCA69"));
            marks.Beam(new Vector3(.48f,.18f,z-.12f),tip,.09f,DioramaMesh.Ink("FFCA69"));
        }
        chargeLane=marks.Finish("Coral charge direction",islandMaterial,harbor);
        chargeLane.gameObject.SetActive(false);
    }

    void UpdateChargeGuide()
    {
        bool show=!atSea && !OnTrail && phase==Phase.Carrying && activeTier==CoralTier && coralAttack!=CoralAttack.Recovery;
        chargeLane.gameObject.SetActive(show);
        if(!show) return;
        var start=nests[CoralTier].guard.position;
        float reach=coralAttack==CoralAttack.Windup ? CoralReach : CoralSpeed*coralTimeLeft;
        if(Mathf.Abs(coralHeading.x)>.00001f) reach=Mathf.Min(reach,(Mathf.Sign(coralHeading.x)*24f-start.x)/coralHeading.x);
        if(Mathf.Abs(coralHeading.z)>.00001f) reach=Mathf.Min(reach,(Mathf.Sign(coralHeading.z)*11f-start.z)/coralHeading.z);
        reach=CoralClearance(start,Mathf.Max(0,reach));
        chargeLane.SetPositionAndRotation(start,Quaternion.LookRotation(coralHeading));
        chargeLane.localScale=new Vector3(1,1,Mathf.Clamp01(reach/CoralReach));
    }

    void GetGuide(out Vector3 target,out GuideIcon icon,out string caption)
    {
        if(OnTrail)
        {
            target=Stage==3 ? Vector3.zero : holdingParcel ? trail.Goal(Stage) : trail.Pickup(Stage);
            icon=Stage==3 ? GuideIcon.Ferry : holdingParcel ? GuideIcon.Home :
                expeditionLevel==3 && Stage==0 ? GuideIcon.Feather : expeditionLevel==3 && Stage==1 ? GuideIcon.Shell : expeditionLevel>=6 ? GuideIcon.Treasure : GuideIcon.Egg;
            caption=Discovery!=null ? Stage==3 || holdingParcel ? trail.Hint(Stage,holdingParcel) : ParcelName : Stage==3 ? "Find the boat" : holdingParcel ? "Bring it here" : ParcelName;
            return;
        }
        icon=GuideIcon.Home; target=home; caption="Bring it here";
        if(atSea)
        {
            if(carried>=0) return;
            for(int i=0;i<finds.Length;i++)
            {
                if(tierCounts[4+i]>0 || i==1 && !islands.LowTide) continue;
                target=Treasures.Sites[i]+(i==1 ? Vector3.forward*3.5f : i==2 ? new Vector3(-1,0,3.2f) : Vector3.zero);
                icon=TreasurePictures[i]; caption=Treasures.Names[i]; return;
            }
            if(!CollectionComplete)
            {
                // Wait on the pearl island's dry bank, away from the submerged pearl.
                target=Treasures.Sites[1]+Vector3.back*3; icon=GuideIcon.Wait; caption="Wait for the water"; return;
            }
            target=TidalIslands.Dock;
        }
        else
        {
            if(phase!=Phase.Exploring) { if(phase==Phase.Hatching) caption="Hatching"; return; }
            if(EggKinds==1 && tierCounts[CoralTier]==0 && Now>=nests[CoralTier].readyAt)
            {
                target=nests[CoralTier].position; icon=GuideIcon.Egg; caption="Coral egg"; return;
            }
            for(int i=0;i<nests.Length;i++)
            {
                if(tierCounts[i]>0 || Now<nests[i].readyAt) continue;
                target=nests[i].position; icon=GuideIcon.Egg; caption=nests[i].name+" egg"; return;
            }
            target=HarborDock;
        }
        icon=GuideIcon.Ferry; caption="Find the boat";
    }

    void Picture(Rect rect,GuideIcon icon)
    {
        GUI.DrawTextureWithTexCoords(rect,guideAtlas,new Rect((int)icon/(float)GuidePictures,0,1f/GuidePictures,1));
    }

    void WorldPicture(Vector3 at,GuideIcon icon,float size)
    {
        if((at-runner.position).sqrMagnitude>18*18) return;
        Vector3 p=view.WorldToScreenPoint(at);
        if(p.z<=0 || !Screen.safeArea.Contains((Vector2)p)) return;
        Picture(new Rect(p.x-size*.5f,Screen.height-p.y-size*.5f,size,size),icon);
    }

    void DrawChaseWarning(Vector3 at,float size)
    {
        Vector3 p=view.WorldToScreenPoint(at);
        if(p.z<=0 || !Screen.safeArea.Contains((Vector2)p)) return;
        float x=p.x-size*.5f, y=Screen.height-p.y-size*.5f;
        // Draw the punctuation as shapes so the warning works with every device font.
        void Shape(float u,float v,float w,float h,Color color,float radius)
        {
            GUI.DrawTexture(new Rect(x+u*size,y+v*size,w*size,h*size),Texture2D.whiteTexture,
                ScaleMode.StretchToFill,true,0,color,0,size*radius);
        }
        Shape(0,0,1,1,new Color32(255,242,208,255),.27f);
        Shape(.063f,.063f,.874f,.874f,new Color32(182,46,38,255),.21f);
        Shape(.415f,.19f,.17f,.39f,Color.white,.065f);
        Shape(.415f,.66f,.17f,.17f,Color.white,.085f);
    }

    // Aim at a crossing entrance before pointing across the channel.
    Vector3 GuideBearingTarget(Vector3 target)
    {
        var p=runner.position;
        if(Discovery!=null) return Discovery.Waypoint(p,target);
        if(ScenicTrail.ExitTurn(CurrentLevel,p,target,out var exit)) return exit;
        if(trail is CliffTrail cliffs) return cliffs.Guide(p,target);
        if(trail is CalderaTrail caldera) return caldera.Guide(p,target);
        if(expeditionLevel==3) return MangroveTrail.Waypoint(p,target);
        if(!atSea) return CoastalBend.HarborGuide(p,target);
        return CoastalBend.Reef.Guide(p,IslandTurn(p,target));
    }

    Vector3 IslandTurn(Vector3 p,Vector3 target)
    {
        foreach(float channel in TidalChannels)
            if(Mathf.Abs(p.x-channel)<3.2f && Mathf.Abs(Mathf.Abs(p.z)-10)<1.55f)
                return new Vector3(channel+Mathf.Sign(target.x-channel)*4.5f,0,Mathf.Sign(p.z)*10);
        int bank=Mathf.Clamp(Mathf.FloorToInt((p.x+32.5f)/35),0,2);
        int goalBank=Mathf.Clamp(Mathf.FloorToInt((target.x+32.5f)/35),0,2);
        if(bank==goalBank) return target;
        int direction=goalBank>bank ? 1 : -1;
        float mid=2.5f+35*Mathf.Min(bank,bank+direction);
        float z=islands.LowTide && islands.SecondsToChange>3 && p.z>0 ? 10 : -10;
        if(Mathf.Abs(p.x-mid)<4 && Mathf.Abs(Mathf.Abs(p.z)-10)<2) z=Mathf.Sign(p.z)*10;
        float near=mid-direction*4;
        bool aligned=Mathf.Abs(p.z-z)<1;
        return new Vector3(aligned ? mid+direction*4 : near,0,z);
    }

    static readonly float[] TidalChannels={2.5f,37.5f};

    void DrawGuide(Rect safe,float h,GUIStyle style)
    {
        if(!guideAtlas || !runner) return;
        if(expeditionLevel==6) { DrawRiverCard(safe,h,style); return; }
        GetGuide(out Vector3 target,out GuideIcon icon,out string caption);
        float size=h*.94f;
        float top=Screen.height-safe.yMax+6;
        float guideLeft=safe.x+10;
        var direction=GuideBearingTarget(target)-runner.position;
        if(direction.sqrMagnitude>.42f)
        {
            var arrow=new Rect(guideLeft,top+size*.13f,size*.74f,size*.74f);
            var saved=GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg-yaw,arrow.center);
            Picture(arrow,GuideIcon.Arrow);
            GUI.matrix=saved;
        }
        float left=guideLeft+size*.82f;
        var textStyle=new GUIStyle(style){alignment=TextAnchor.MiddleLeft,fontSize=Mathf.RoundToInt(h*.34f)};
        bool notice=(atSea || OnTrail) && Time.time<messageUntil;
        string line=notice ? deliveryMessage : !OnTrail && !atSea && phase==Phase.Exploring && Time.time<noticeUntil
            ? caught ? "Try again" : "Egg hatched!" : caption;
        HudText(new Rect(left,top,Mathf.Max(1,safe.width*.72f-size*2),size*.67f),line,textStyle,Color.white);
        int slots=OnTrail ? 3 : 4;
        float segment=size*.26f;
        for(int i=0;i<slots;i++)
        {
            bool done=OnTrail ? i<Stage : tierCounts[(atSea?4:0)+i]>0;
            var mark=new Rect(left+i*(segment+4),top+size*.71f,segment,done?6:3);
            GUI.DrawTexture(mark,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,
                done ? new Color(1,.78f,.32f) : Color.white,0,1);
        }
        if(atSea && CollectionComplete && carried<0)
            for(int i=0;i<finds.Length;i++)
                if(finds[i].gameObject.activeSelf && (runner.position-Treasures.Sites[i]).sqrMagnitude<28*28)
                    WorldPicture(Treasures.Sites[i]+Vector3.up*2.15f,TreasurePictures[i],size*.63f);
        if(Discovery!=null && Stage<3 && !holdingParcel && discoveryPictures)
        {
            Vector3 point=view.WorldToScreenPoint(target+Vector3.up*2.15f);
            if((target-runner.position).sqrMagnitude<18*18 && point.z>0 && Screen.safeArea.Contains((Vector2)point))
                DiscoveryPicture(new Rect(point.x-size*.4f,Screen.height-point.y-size*.4f,size*.8f,size*.8f),
                    (expeditionLevel-6)*3+Discovery.CargoIndex(Stage));
        }
        else WorldPicture(target+Vector3.up*2.15f,icon,size*.82f);
        if(OnTrail && holdingParcel && pursuer!=null && pursuer.Chasing && !trail.IsChaseSheltered(runner.position,Stage))
            DrawChaseWarning(pursuer.Actor.position+Vector3.up,size*.8f);
        if(!OnTrail && !atSea && phase==Phase.Carrying &&
            (activeTier!=CoralTier || coralAttack!=CoralAttack.Recovery))
            DrawChaseWarning(nests[activeTier].guard.position+Vector3.up*2.2f,size*.8f);
        if(atSea && carried>=0 && islands.ActiveAttacker is Transform attacker)
            DrawChaseWarning(attacker.position+Vector3.up*1.25f,size*.8f);
    }
}
