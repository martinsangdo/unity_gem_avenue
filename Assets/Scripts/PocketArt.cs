using UnityEngine;

// The book uses the same pictures at several sizes. Bake all 32 stickers once,
// with a 2x scratch tile for soft edges and a common plum silhouette.
internal sealed class PocketArt
{
    const int Size=64, Samples=Size*2;
    const int Ink=0x392F4B, Cream=0xFFF3CF, Gold=0xFFC439, Red=0xF44E64,
        Peach=0xFF987D, Orange=0xF77932, Tea=0x51CD91, Pine=0x168777,
        Sky=0x68E1FF, Sea=0x2188C4, Wood=0xB36340, Cocoa=0x753D37, White=0xFFFFFF;
    readonly int[] tile=new int[Samples*Samples];
    readonly Color32[] pixels=new Color32[Size*Size*32];

    public static Texture2D Create()
    {
        var art=new PocketArt();
        int[] visitors={8,4,6,7,9,10,11,12};
        for(int row=0;row<4;row++)
            for(int col=0;col<8;col++)
            {
                System.Array.Clear(art.tile,0,art.tile.Length);
                if(row==0) art.Animal(col);
                if(row==1) art.Animal(visitors[col]);
                if(row==2) art.Building(col);
                if(row==3) art.Tool(col);
                art.Stamp(col,row);
            }
        var atlas=new Texture2D(Size*8,Size*4,TextureFormat.RGBA32,false)
        {
            name="Pocket stickers", wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Bilinear
        };
        atlas.SetPixels32(art.pixels);
        atlas.Apply(false,true);
        return atlas;
    }

    int Sample(int i)
    {
        if(tile[i]!=0) return tile[i];
        // Draw outside only, keeping the small details inside the portrait bright.
        if(tile[i-3]!=0 || tile[i+3]!=0 || tile[i-3*Samples]!=0 || tile[i+3*Samples]!=0 ||
           tile[i-2*Samples-2]!=0 || tile[i-2*Samples+2]!=0 ||
           tile[i+2*Samples-2]!=0 || tile[i+2*Samples+2]!=0) return Ink;
        return 0;
    }

    void Stamp(int col,int row)
    {
        for(int y=2;y<Size-2;y++)
            for(int x=2;x<Size-2;x++)
            {
                int r=0,g=0,b=0,count=0;
                for(int k=0;k<4;k++)
                {
                    int c=Sample((2*y+(k>>1))*Samples+2*x+(k&1));
                    if(c==0) continue;
                    r+=c>>16;
                    g+=(c>>8)&255;
                    b+=c&255;
                    count++;
                }
                if(count>0)
                    pixels[(row*Size+y)*Size*8+col*Size+x]=new Color32(
                        (byte)(r/count),(byte)(g/count),(byte)(b/count),(byte)(count*255/4));
            }
    }

    void Oval(float x,float y,float w,float h,int c)
    {
        int end=Mathf.Min(Samples,Mathf.CeilToInt((y+h)*2));
        for(int j=Mathf.Max(0,(int)((y-h)*2));j<end;j++)
        {
            float fy=(j*.5f+.25f-y)/h;
            if(fy*fy>=1) continue;
            float d=w*Mathf.Sqrt(1-fy*fy);
            int left=Mathf.Max(0,Mathf.RoundToInt(2*(x-d)));
            int right=Mathf.Min(Samples,Mathf.RoundToInt(2*(x+d)));
            for(int i=left;i<right;i++) tile[j*Samples+i]=c;
        }
    }

    void Line(int x,int y,int u,int v,float radius,int c)
    {
        float dx=u-x,dy=v-y;
        float scale=1/Mathf.Max(1,dx*dx+dy*dy);
        int endX=Mathf.Min(Samples,Mathf.CeilToInt((Mathf.Max(x,u)+radius)*2));
        int endY=Mathf.Min(Samples,Mathf.CeilToInt((Mathf.Max(y,v)+radius)*2));
        int startX=Mathf.Max(0,(int)((Mathf.Min(x,u)-radius)*2));
        for(int j=Mathf.Max(0,(int)((Mathf.Min(y,v)-radius)*2));j<endY;j++)
            for(int i=startX;i<endX;i++)
            {
                float a=i*.5f+.25f-x,b=j*.5f+.25f-y;
                float t=Mathf.Clamp01((dx*a+dy*b)*scale);
                a-=t*dx;
                b-=t*dy;
                if(a*a+b*b<=radius*radius) tile[j*Samples+i]=c;
            }
    }

    void Eyes(int y,int gap)
    {
        for(int s=-1;s<=1;s+=2)
        {
            int x=32+s*gap;
            Oval(x+3*s,y-5,4,2,Peach);
            Oval(x,y,3.2f,4,Ink);
            Oval(x-1,y+1.5f,1.25f,1.25f,White);
        }
    }

    void Animal(int id)
    {
        if(id==4)
        {
            Oval(35,38,19,18,Wood);
            Oval(35,40,16,15,0xFFAE65);
            for(int i=0;i<29;i++)
            {
                float a=i*.32f,r=12-i*.39f;
                Oval(35+r*Mathf.Cos(a),40+r*Mathf.Sin(a),1.8f,1.8f,Cocoa);
            }
            for(int s=-1;s<=1;s+=2)
            {
                Line(32+s*9,18,32+s*17,10,3,Orange);
                Line(32+s*13,21,32+s*24,15,3,Red);
                Oval(32+s*20,28,8,9,Red);
                Oval(32+s*22,31,5,5,Peach);
                Oval(32+s*9,31,7,8,Cream);
            }
            Oval(32,20,15,10,Orange);
            Eyes(31,9);
            Oval(32,18,4,3,Ink);
            Oval(32,17,3,1.5f,Peach);
            return;
        }
        if(id==5)
        {
            Oval(32,33,20,20,Pine);
            Oval(32,38,15,12,0x85CB45);
            for(int s=-1;s<=1;s+=2)
            {
                Line(32+s*14,37,32+s*24,26,5,Tea);
                Line(32+s*13,20,32+s*19,13,4,Pine);
                Oval(32+s*6,40,4,6,Pine);
            }
            Oval(32,23,17,15,Tea);
            Oval(32,16,13,7,Cream);
            Eyes(26,9);
            Oval(32,18,4,2,Ink);
            Oval(32,20,5,2,Cream);
            return;
        }
        if(id==6 || id==10)
        {
            bool beaver=id==10;
            int fur=beaver?0xBA653C:0xD48B58;
            for(int s=-1;s<=1;s+=2)
            {
                Oval(32+17*s,46,7,7,Cocoa);
                Oval(32+17*s,46,4,4,Peach);
            }
            Oval(32,29,24,22,Cocoa);
            Oval(32,32,23,20,fur);
            if(!beaver) Oval(32,24,22,14,Cream);
            Eyes(33,12);
            if(beaver)
            {
                Line(28,17,36,17,5,Cocoa);
                for(int s=-1;s<=1;s+=2) Line(32+3*s,17,32+3*s,13,2.5f,White);
            }
            for(int s=-1;s<=1;s+=2)
            {
                Oval(32+s*5,23,7,5,0xFFDE98);
                if(!beaver) Line(32+12*s,22,32+26*s,19,1,Ink);
            }
            Oval(32,27,5,3,Ink);
            Oval(30,28,1.5f,1,White);
            return;
        }
        if(id==12)
        {
            for(int s=-1;s<=1;s+=2)
            {
                Line(32,38,32+9*s,54,1.5f,Ink);
                Oval(32+9*s,54,3,3,Gold);
                Oval(32+10*s,19,10,12,Peach);
                Oval(32+10*s,19,5,6,Gold);
                Oval(32+14*s,35,13,12,Gold);
                Oval(32+16*s,37,11,10,0xFFF8AD);
                Oval(32+18*s,38,5,5,Orange);
                Oval(32+19*s,39,2,2,Cream);
            }
            Oval(32,24,6,15,Wood);
            Oval(32,34,10,9,Gold);
            Eyes(35,5);
            return;
        }
        bool seabird=id==7 || id==11;
        int down=id==1?0x37D9A0:id==2?0xC986FF:id==3?0xFF786D:id==8?0xFFAB57:Gold;
        if(seabird) down=0x314765;
        for(int s=-1;s<=1;s+=2)
        {
            Oval(32+s*9,10,7,4,Orange);
            Line(32+s*12,25,32+s*22,19,5,id==9?Orange:down);
        }
        Oval(32,21,17,13,id==9?Orange:down);
        Oval(32,17,12,7,Cream);
        if(!seabird)
        {
            Line(32,48,26,55,4,id==9?Red:Cream);
            Line(32,48,37,55,4,id==9?Orange:down);
        }
        Oval(32,35,22,18,down);
        if(seabird)
        {
            for(int s=-1;s<=1;s+=2) Oval(32+s*8,33,11,13,White);
        }
        else Oval(23,45,4,2,Cream);
        Eyes(35,10);
        Oval(32,28,id==7?8:5,4,id==7?Red:Cocoa);
        Oval(32,30,id==7?8:6,id==7?6:3,seabird?Gold:Orange);
        if(id==7) Line(32,34,32,27,2,Orange);
    }

    void Blossom(int x,int y,int c)
    {
        for(int i=0;i<5;i++)
        {
            float a=i*1.256637f;
            Oval(x+4*Mathf.Sin(a),y+4*Mathf.Cos(a),4,4,c);
        }
        Oval(x,y,3,3,Gold);
    }

    void Building(int id)
    {
        if(id==0)
        {
            Line(23,24,41,24,14,Cream);
            Line(24,33,40,33,10,Cream);
            Line(44,36,44,49,4,Wood);
            for(int s=-1;s<=1;s+=2)
            {
                Line(32,50,32+s*21,33,5,Cocoa);
                Line(32,52,32+s*21,35,5,Red);
                Oval(32+s*13,23,5,6,Wood);
                Oval(32+s*13,24,3,4,Sky);
            }
            Line(32,24,32,14,6,Pine);
            Oval(35,18,1.5f,1.5f,Gold);
            Oval(32,38,5,5,Wood);
            Oval(32,38,3,3,Gold);
        }
        else if(id==1)
        {
            Oval(32,10,16,4,Tea);
            Line(32,11,32,35,6,Wood);
            Line(32,17,44,30,3,Wood);
            Oval(32,35,24,15,Pine);
            Oval(22,36,13,12,Tea);
            Oval(43,37,13,12,Tea);
            Oval(32,45,15,13,0xA0DF4C);
            Oval(26,52,5,2,Cream);
            Oval(19,33,4,4,Red);
            Oval(35,43,4,4,Red);
            Oval(44,32,4,4,Red);
        }
        else if(id==2)
        {
            Oval(32,16,25,9,Wood);
            Oval(32,20,25,8,Tea);
            for(int i=-1;i<=1;i++)
            {
                int x=32+i*17,y=i==0?48:35;
                Line(x,19,x,y,2,Pine);
                Line(x,21,x+5,25,3,Pine);
                Blossom(x,y,i==0?Red:i==1?Cream:0xBF75FA);
            }
        }
        else if(id==3)
        {
            Oval(32,25,27,14,Pine);
            Oval(32,26,24,11,Sea);
            Oval(32,28,22,9,Sky);
            for(int x=13;x<=21;x+=8)
            {
                Line(x,30,x,x+25,1.5f,Pine);
                Line(x,x+25,x,x+30,3,Wood);
            }
            Line(19,24,28,24,1.5f,White);
            Oval(41,32,12,5,Tea);
            Blossom(41,36,0xFF7AA1);
        }
        else if(id==4)
        {
            Line(12,12,12,47,3,Pine);
            Line(28,12,28,47,3,Pine);
            for(int i=0;i<4;i++) Line(13,16+i*8,27,16+i*8,2,Gold);
            Line(12,46,28,46,5,Red);
            Line(28,46,47,15,5,Red);
            Line(47,15,54,15,5,Red);
            Line(30,49,49,18,2,Peach);
        }
        else if(id==5)
        {
            Line(14,13,50,13,6,Sea);
            Line(12,16,52,16,3,Sky);
            for(int x=-20;x<=20;x+=10)
            {
                int y=31-x*x/44;
                Line(32+x,y-7,32+x,y+14,3,Cocoa);
                Oval(32+x,y+14,3,3,Gold);
                Line(27+x,y,37+x,y,4,Wood);
                if(x<20) Line(32+x,y+9,42+x,40-(x+10)*(x+10)/44,2,Orange);
            }
        }
        else if(id==6)
        {
            for(int y=20;y<=35;y+=15) Line(9,y,55,y,4,Wood);
            for(int x=14;x<=50;x+=18)
            {
                Line(x,15,x,45,6,Cocoa);
                Line(x,16,x,46,5,0xFFB86F);
                Oval(x,35,2,2,Wood);
                Oval(x,20,2,2,Wood);
            }
        }
        else
        {
            Line(26,18,38,18,10,Cream);
            Line(32,18,32,39,12,Cream);
            Oval(32,40,15,11,Red);
            Line(32,13,32,18,4,Wood);
            for(int s=-1;s<=1;s+=2)
                for(int t=-1;t<=1;t+=2)
                {
                    Line(32,36,32+s*17,36+t*17,3,Wood);
                    Line(32+s*10,36+t*10,32+s*17,36+t*17,4,Gold);
                }
            Oval(32,36,6,6,Cocoa);
            Oval(32,36,3,3,Cream);
        }
    }

    void Tool(int id)
    {
        if(id==0)
        {
            for(int s=-1;s<=1;s+=2)
            {
                Oval(32+s*8,49,6,8,Pine);
                Oval(32+s*21,38,6,8,Pine);
                Oval(32+s*9,19,11,10,Pine);
            }
            Oval(32,23,15,14,Pine);
        }
        if(id==1)
        {
            Line(15,29,49,29,10,Pine);
            Line(15,42,49,42,10,Pine);
            for(int s=-1;s<=1;s+=2)
            {
                for(int y=18;y<48;y++) Line(32+4*s,y,32+21*s,y+3,3,Cream);
                for(int y=28;y<=42;y+=7) Line(32+6*s,y,32+19*s,y+2,1.5f,Wood);
            }
            Line(14,26,14,12,3,Red);
        }
        if(id==2) Building(0);
        if(id==3)
        {
            for(int s=-1;s<=1;s+=2)
            {
                Oval(32+s*11,40,15,15,Red);
                for(int i=0;i<24;i++) Line(32,12+i,32+s*i,12+i,3,Red);
            }
            Oval(17,46,5,3,Peach);
        }
        if(id==4)
        {
            Line(32,38,28,53,3,Cocoa);
            Line(34,46,45,53,5,Tea);
            for(int s=-1;s<=1;s+=2) Oval(32+s*7,26,15,18,Red);
            Oval(20,36,5,3,Peach);
        }
        if(id==5)
        {
            Oval(32,32,25,25,Sea);
            Oval(31,34,23,22,Sky);
            Oval(34,37,19,19,Cream);
            Oval(36,37,14,19,Red);
            Oval(39,38,8,16,Gold);
            Oval(25,44,7,4,White);
        }
        if(id==6)
        {
            for(int i=0;i<5;i++)
            {
                float a=i*1.256637f;
                Oval(32+15*Mathf.Sin(a),32+15*Mathf.Cos(a),11,11,0xFF7CA2);
            }
            Oval(32,32,12,12,Orange);
            Oval(32,33,10,10,Gold);
            Oval(29,36,4,2,Cream);
        }
        if(id==7)
        {
            Line(15,11,54,11,2,Ink);
            for(int i=-9;i<=9;i++)
            {
                Line(19+i,21-i,44+i,46-i,4,Red);
                Line(19+i,21-i,31+i,33-i,4,Sky);
            }
            Line(24,36,42,18,2,Ink);
        }
    }
}
