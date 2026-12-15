using UnityEngine;

public sealed partial class EggRaid
{
    // All action targets use the same screen coordinates as ShopAt.
    void HudTile(Rect target,int icon,string label,Color paper,JournalPicture? journal=null,int instrument=-1,bool gift=false)
    {
        var r=GuiRect(target);
        float h=r.height;
        Puff(r,paper,h*.41f);
        var art=new Rect(r.x+h*.11f,r.y+h*.11f,h*.78f,h*.78f);
        if(gift) DrawBonusGift(art);
        else if(journal==JournalPicture.Ferry) Picture(art,GuideIcon.Ferry);
        else if(journal.HasValue) JournalArt(art,journal.Value);
        else if(instrument>=0) DiscoveryPicture(art,6+instrument);
        else Sticker(art,icon);
        var text=new Rect(r.x+h*.94f,r.y,r.width-h*1.09f,h);
        if(text.width>=h*.85f)
            BookText(text,label,Mathf.RoundToInt(h*.34f));
    }

    void DrawUpgrade(Rect target,bool speed)
    {
        var r=GuiRect(target);
        float h=r.height;
        bool full=speed?speedLevel>=MaxSpeedLevel:baseLevel>=MaxBaseLevel;
        int cost=speed?UpgradeCost:BaseCost;
        bool readyToBuy=!full && coins>=cost;
        Puff(r,full?MintPaper:readyToBuy?new Color32(255,226,139,255):Milk,h*.38f);
        Sticker(new Rect(r.x+h*.1f,r.y+h*.1f,h*.80f,h*.80f),speed?44:45);
        if(!speed && !full)
        {
            var extra=new Rect(r.x+h*.34f,r.y+h*.53f,h*.59f,h*.36f);
            JournalBox(extra,MintPaper,h*.18f);
            BookText(extra,"+4",Mathf.RoundToInt(h*.26f));
        }
        float left=r.x+h*.91f;
        float right=r.xMax-h*.6f;
        string stat=speed?$"{RunSpeed:F1}":$"{Shown}/{DisplayCapacity}";
        if(r.width>h*4) stat=(speed?"Speed  ":"Base  ")+stat;
        BookText(new Rect(left,r.y+h*.06f,right-left,h*.47f),stat,Mathf.RoundToInt(h*.32f));
        var price=new Rect(left,r.y+h*.46f,right-left,h*.44f);
        if(!full)
        {
            Sticker(new Rect(price.center.x-h*.55f,price.y,h*.44f,h*.44f),46);
            price.xMin+=h*.39f;
        }
        BookText(price,full?"MAX":cost.ToString(),Mathf.RoundToInt(h*.30f));
        var status=Square(new Vector2(right+.23f*h,r.center.y),h*.51f);
        if(readyToBuy) JournalBox(InsetJournal(status,-h*.045f),Milk,h*.31f);
        Sticker(status,full?33:readyToBuy?49:47);
    }

    float WalletWidth(float h)
    {
        int digits=1;
        for(int value=coins;value>=10;value/=10) digits++;
        return Mathf.Max(2.12f,1.16f+.235f*digits)*h;
    }

    void DrawWallet(Rect safe,float top,float h)
    {
        string amount=coins.ToString();
        float width=WalletWidth(h);
        var r=new Rect(safe.xMax-width-11,top,width,h*.87f);
        JournalBox(r,BerryInk,r.height*.5f);
        Sticker(new Rect(r.x+.09f*h,r.y+.08f*h,.71f*h,.71f*h),46);
        JournalText(new Rect(r.x+.8f*h,r.y,width-h,r.height),amount,hudLabel,Milk,Mathf.RoundToInt(h*.4f),TextAnchor.MiddleCenter);
    }

    void DrawDisplayBook()
    {
        JournalBox(new Rect(0,0,Screen.width,Screen.height),new Color(.09f,.06f,.22f,.68f),0);
        Rect panel=GuiRect(ManagerRect);
        float row=panel.height/7;
        MenuPanel(panel,Lilac);
        Sticker(new Rect(panel.x+row*.24f,panel.y+row*.1f,row*.8f,row*.8f),45);
        MenuTitle(new Rect(panel.x,panel.y,panel.width,row),$"Display pets    {Shown} / {DisplayCapacity}");
        var close=InsetJournal(GuiRect(ControlRect(ShopAction.Pets)),row*.1f);
        Puff(close,RosePaper,row*.32f);
        Sticker(InsetJournal(close,row*.09f),34);
        for(int n=0;n<4;n++)
        {
            int id=(wildlifePage?4:0)+n;
            int count=VisibleCount(id);
            var minus=(ShopAction)((int)ShopAction.MinusSun+n*2);
            Rect less=GuiRect(ControlRect(minus)),more=GuiRect(ControlRect(minus+1));
            var cell=new Rect(panel.x+row*.2f,less.y+2,less.x-panel.x-row*.28f,less.height-4);
            JournalBox(cell,Milk,row*.32f);
            Sticker(Square(new Vector2(cell.x+row*.57f,cell.center.y),row*.82f),id,tierCounts[id]==0);
            BookText(new Rect(cell.x+row*1.1f,cell.y,cell.width-row*3.7f,cell.height),PetName(id),Mathf.RoundToInt(row*.33f));
            var number=new Rect(cell.xMax-row*2.54f,cell.y+cell.height*.13f,row*2.42f,cell.height*.74f);
            JournalBox(number,count>0?MintPaper:Lilac,number.height*.5f);
            BookText(number,count+" / "+tierCounts[id],Mathf.RoundToInt(row*.32f));
            void Step(Rect hit,bool add,bool enabled)
            {
                Rect pill=InsetJournal(hit,row*.055f);
                Puff(pill,enabled?(add?MintPaper:RosePaper):Milk,row*.31f);
                Sticker(InsetJournal(pill,row*.115f),add?49:50,!enabled);
            }
            Step(less,false,count>0);
            Step(more,true,count<tierCounts[id] && Shown<DisplayCapacity);
        }
        Rect page=InsetJournal(GuiRect(ControlRect(ShopAction.Page)),row*.05f);
        Puff(page,SkyPaper,row*.34f);
        for(int i=0;i<4;i++)
            Sticker(Square(new Vector2(page.x+row*(.6f+i*.73f),page.center.y),row*.69f),(wildlifePage?0:4)+i);
        BookText(new Rect(page.x+row*3.2f,page.y,page.width-row*4.25f,page.height),
            wildlifePage?"Hatchlings":"Island pets",Mathf.RoundToInt(row*.33f));
        Sticker(Square(new Vector2(page.xMax-row*.58f,page.center.y),row*.65f),39);
        HudTile(ControlRect(ShopAction.Rarest),51,"Rarest",Honey);
        HudTile(ControlRect(ShopAction.Auto),52,"Newest",MintPaper);
    }
}
