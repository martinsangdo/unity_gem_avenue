using UnityEngine;
using static DioramaMesh;

public sealed partial class EggRaid
{
    static readonly string[] OutfitNames={"Courier cap","River Skipper","Polar Explorer","Moon Moth"};
    static readonly string[] InstrumentNames={"Drum","Flute","Chime"};
    int equippedOutfit, previewOutfit;
    Transform harborRack, localRack;

    bool OwnsOutfit(int outfit) => outfit==0 || outfit>=1 && outfit<=3 && deliveries[outfit+2]==3;

    Transform MakeRack(Transform parent,Vector3 position,int outfit)
    {
        var peg=new DioramaMesh();
        peg.Beam(V(0,0,0),V(0,2.2f,0),.11f,Ink("835937"));
        peg.Beam(V(-.68f,1.6f,0),V(.68f,1.6f,0),.09f,Ink("BF905C"));
        var rack=peg.Finish("Courier wardrobe peg",islandMaterial,parent);
        rack.localPosition=position;
        new CourierClothes(outfit,islandMaterial,rack);
        return rack;
    }

    void DressForArrival()
    {
        previewOutfit=0;
        avatar.Wear(equippedOutfit);
        if(!harborRack && OwnsOutfit(1)) harborRack=MakeRack(harbor,home+V(2,0,-1.8f),1);
        localRack=expeditionLevel>=6 ? MakeRack(trailRoot,V(-1.8f,0,1.6f),expeditionLevel-5) : null;
    }

    bool NearRack
    {
        get
        {
            var rack=OnTrail ? localRack : atSea ? null : harborRack;
            return rack && (runner.position-rack.position).sqrMagnitude<16;
        }
    }

    Rect LocalButton(int index)
    {
        var r=FerryRect;
        r.y+=r.height+6;
        r.x+=(index-1)*(r.width+4);
        return r;
    }

    ShopAction LocalAction(Vector2 point)
    {
        if(NearRack)
        {
            if(WardrobeButton.Contains(point)) return ShopAction.Outfit;
            var rack=OnTrail ? localRack : harborRack;
            var screen=view.WorldToScreenPoint(rack.position+Vector3.up*1.4f);
            if(screen.z>0 && Vector2.Distance(point,(Vector2)screen)<ShopRect.height*.65f) return ShopAction.Outfit;
        }
        if(Discovery!=null && Discovery.CanPlay(Stage,holdingParcel,runner.position))
        {
            if(Stage<3) return LocalButton(1).Contains(point) ? (ShopAction)((int)ShopAction.Drum+Stage) : ShopAction.None;
            for(int i=0;i<3;i++)
                if(LocalButton(i).Contains(point)) return (ShopAction)((int)ShopAction.Drum+i);
        }
        return ShopAction.None;
    }

    void UseLocalAction(ShopAction action)
    {
        if(action==ShopAction.Outfit && NearRack)
        {
            int outfit=expeditionLevel-5;
            if(!OnTrail)
            {
                outfit=(equippedOutfit+1)%OutfitNames.Length;
                while(!OwnsOutfit(outfit)) outfit=(outfit+1)%OutfitNames.Length;
            }
            previewOutfit=outfit;
            if(OwnsOutfit(outfit)) equippedOutfit=outfit;
            avatar.Wear(outfit);
            SaveProgress();
        }
        else if(Discovery!=null && Discovery.CanPlay(Stage,holdingParcel,runner.position))
            Discovery.Play(Stage,holdingParcel,(int)action-(int)ShopAction.Drum,soundOn);
    }

    void DiscoveryPicture(Rect rect,int index)
    {
        GUI.DrawTextureWithTexCoords(rect,discoveryPictures,new Rect(index/9f,0,1f/9,1));
    }

    void DrawLocalActions(GUIStyle style)
    {
        var color=new Color(.34f,.21f,.43f);
        if(Discovery!=null && Discovery.CanPlay(Stage,holdingParcel,runner.position))
        {
            for(int i=0;i<3;i++)
                if(Stage==3 || i==Stage)
                {
                    Rect button=LocalButton(Stage==3 ? i : 1);
                    HudButton(button,InstrumentNames[i],"Play",style,color);
                    Rect gui=GuiRect(button);
                    if(discoveryPictures) DiscoveryPicture(new Rect(gui.x+2,gui.y+gui.height*.21f,gui.height*.58f,gui.height*.58f),6+i);
                }
        }
        if(NearRack && expeditionLevel==6) DrawRiverDockAction(WardrobeButton,JournalPicture.Hat,"Try on",style);
        else if(NearRack) HudButton(WardrobeButton,OnTrail ? OutfitNames[expeditionLevel-5] : "Wardrobe",
            OnTrail ? "Try on" : OutfitNames[equippedOutfit],style,color);
    }

    Rect WardrobeButton
    {
        get { var r=LocalButton(1); if(expeditionLevel==8) r.y+=r.height+4; return r; }
    }
}
