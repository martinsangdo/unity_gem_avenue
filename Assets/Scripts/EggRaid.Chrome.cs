using System.Collections.Generic;
using UnityEngine;

public sealed partial class EggRaid
{
    // Each palette entry shares one small nine-sliced frame at every screen size.
    readonly Dictionary<(Color32,bool),GUIStyle> frames=new();
    GUIStyle hudLabel,petLabel;
    Font titleFont;

    static GUIStyle Frame(Color fill,bool selected)
    {
        const int size=64;
        var pixels=new Color32[size*size];
        Color edge=selected ? new Color32(157,86,33,255) : Color.Lerp(BerryInk,fill,.17f);
        Color lip=selected ? Honey : Color.Lerp(fill,BerryInk,.31f);
        float Distance(float x,float y)
        {
            float u=Mathf.Abs(x-32)-10,v=Mathf.Abs(y-32)-10;
            return 22-Mathf.Sqrt(Mathf.Max(u,0)*Mathf.Max(u,0)+Mathf.Max(v,0)*Mathf.Max(v,0));
        }
        for(int y=0;y<size;y++)
        for(int x=0;x<size;x++)
        {
            float d=Distance(x+.5f,y+.5f);
            float face=Distance(x+.5f,y-3.5f);
            float t=y/63f;
            var c=Color.Lerp(edge,lip,Mathf.Clamp01(d-1.65f));
            var glaze=Color.Lerp(fill,Color.white,.05f+.27f*t*t);
            c=Color.Lerp(c,selected?Honey:Color.Lerp(fill,Color.white,.83f),Mathf.Clamp01(Mathf.Min(face,d)-2));
            c=Color.Lerp(c,glaze,Mathf.Clamp01(Mathf.Min(face,d)-(selected?6:4)));
            c.a=Mathf.Clamp01(d+.3f);
            pixels[y*size+x]=c;
        }
        var tex=new Texture2D(size,size,TextureFormat.RGBA32,false)
            { name="Button frame",wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave };
        tex.SetPixels32(pixels);
        tex.Apply(false,true);
        var style=new GUIStyle{border=new RectOffset(24,24,25,27)};
        style.normal.background=tex;
        return style;
    }

    bool ButtonHeld(Rect r)
    {
        if(shopFinger<0) return Input.GetMouseButton(0) && r.Contains(Event.current.mousePosition);
        for(int i=0;i<Input.touchCount;i++)
        {
            Touch t=Input.GetTouch(i);
            if(t.fingerId==shopFinger)
                return r.Contains(new Vector2(t.position.x,Screen.height-t.position.y)) && ShopAt(t.position)==touchShop;
        }
        return false;
    }

    void Puff(Rect r,Color fill,float radius,bool selected=false,bool interactive=true)
    {
        if(Event.current.type!=EventType.Repaint) return;
        bool down=interactive && ButtonHeld(r);
        var key=((Color32)fill,selected);
        if(!frames.TryGetValue(key,out var frame)) frames.Add(key,frame=Frame(fill,selected));
        float depth=Mathf.Clamp(radius*.13f,2,5);
        if(down) { r.y+=depth; r.height-=depth; }
        else JournalBox(new Rect(r.x,r.y+depth,r.width,r.height),new Color(.09f,.06f,.20f,.31f),Mathf.Min(22,radius));
        frame.Draw(r,GUIContent.none,false,false,false,false);
    }

    void MenuPanel(Rect panel,Color accent)
    {
        Puff(panel,Color.Lerp(Milk,accent,.19f),32,interactive:false);
    }

    void MenuTitle(Rect header,string label,bool warning=false)
    {
        float h=header.height;
        float width=Mathf.Min(header.width-2.12f*h,5.8f*h);
        var plaque=new Rect(header.center.x-width*.5f,header.center.y-h*.37f,width,h*.74f);
        JournalBox(InsetJournal(plaque,-h*.035f),Honey,h*.32f);
        JournalBox(plaque,warning ? new Color32(134,46,79,255) : new Color32(33,87,108,255),h*.30f);
        Sticker(Square(new Vector2(plaque.x+h*.36f,plaque.center.y),h*.39f),70);
        Sticker(Square(new Vector2(plaque.xMax-h*.36f,plaque.center.y),h*.39f),70);
        var text=plaque;
        text.xMin+=h*.58f;
        text.xMax-=h*.58f;
        BookText(text,label,Mathf.RoundToInt(h*.39f),Milk);
    }

    void ClearFrames()
    {
        foreach(var frame in frames.Values) Destroy(frame.normal.background);
        frames.Clear();
    }
}
