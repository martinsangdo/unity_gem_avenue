#if UNITY_EDITOR
using UnityEngine;

public sealed partial class PocketArt
{
    // Facets are baked at sticker resolution, never rasterized by the gameplay HUD.
    void Facet(int x,int y,int u,int v,int p,int q,int color)
    {
        int left=Mathf.Max(0,Mathf.FloorToInt(Scale*Mathf.Min(x,Mathf.Min(u,p))));
        int right=Mathf.Min(Samples,Mathf.CeilToInt(Scale*Mathf.Max(x,Mathf.Max(u,p))));
        int top=Mathf.Min(Samples,Mathf.CeilToInt(Scale*Mathf.Max(y,Mathf.Max(v,q))));
        for(int j=Mathf.Max(0,Mathf.FloorToInt(Scale*Mathf.Min(y,Mathf.Min(v,q))));j<top;j++)
        for(int i=left;i<right;i++)
        {
            float a=(i+.5f)/Scale,b=(j+.5f)/Scale;
            float ab=(u-x)*(b-y)-(v-y)*(a-x);
            float bc=(p-u)*(b-v)-(q-v)*(a-u);
            float ca=(x-p)*(b-q)-(y-q)*(a-p);
            if((ab>=0 && bc>=0 && ca>=0)||(ab<=0 && bc<=0 && ca<=0))
                tile[j*Samples+i]=color;
        }
    }

    void Gleam(int x,int y,int radius,int c)
    {
        int diagonal=radius/3;
        for(int s=-1;s<=1;s+=2)
        {
            Facet(x,y+radius*s,x-diagonal,y,x+diagonal,y,c);
            Facet(x+radius*s,y,x,y-diagonal,x,y+diagonal,c);
        }
    }

    // The first twelve stickers follow GuideIcon. The final four are HUD accents.
    void Guide(int index)
    {
        const int Aqua=0x38E8DA, Lagoon=0x0DAEAA, Grape=0x8552CC, Lilac=0xCB9EFF,
            Raspberry=0xB63061, Sun=0xFFE968, Mint=0xB1FFEF;
        switch(index)
        {
            case 0: // Spotted sun egg
                Oval(32,28,21,22,Orange);
                Oval(32,34,19,24,Gold);
                Oval(32,30,21,19,Gold);
                Oval(30,38,16,18,Sun);
                Oval(21,25,5,6,Orange);
                Oval(40,39,5,5,Orange);
                Oval(38,17,3,3,Orange);
                Line(21,42,25,48,2.7f,White);
                Oval(30,51,2,2,White);
                break;
            case 1: // Cluster of faceted crystals
                Facet(26,10,5,35,19,41,Grape);
                Facet(26,10,19,41,35,19,Lilac);
                Facet(5,35,19,41,17,29,0xFFE4FF);
                Facet(33,8,42,35,58,40,Pine);
                Facet(33,8,58,40,55,20,Lagoon);
                Facet(42,35,58,40,48,27,Mint);
                Facet(17,39,33,59,46,39,Sky);
                Facet(17,39,46,39,32,7,Sea);
                Facet(17,39,33,59,28,34,White);
                Facet(17,39,28,34,32,7,Sky);
                Facet(33,59,28,34,46,39,Aqua);
                Facet(28,34,46,39,32,7,0x2BAEDE);
                Gleam(41,44,7,White);
                break;
            case 2: // Collection basket
                Oval(32,35,21,22,Cocoa);
                Oval(32,35,18,19,Gold);
                Oval(32,35,15,16,0);
                Oval(32,29,25,10,Cocoa);
                Oval(21,32,9,12,Tea);
                Oval(43,32,9,12,Red);
                Oval(32,35,10,14,Gold);
                Oval(29,41,3,4,Cream);
                for(int j=0;j<3;j++)
                    Line(18-j*2,13+7*j,46+j*2,13+7*j,5,j==0?Cocoa:Wood);
                for(int j=-1;j<=1;j++)
                    Line(32+12*j,12,32+15*j,27,2.5f,Orange);
                Line(10,29,54,29,4,Gold);
                Line(11,31,32,31,1.3f,Cream);
                break;
            case 3: // Red-striped ferry
                Line(18,24,18,43,2,Cocoa);
                Line(46,24,46,43,2,Cocoa);
                for(int j=-2;j<=2;j++)
                    Line(32+j*8,48,32+j*9,40,4.6f,(j&1)==0?Red:Cream);
                Line(9,26,55,26,3,Cocoa);
                for(int j=0;j<10;j++)
                    Line(20-j,14+j,44+j,14+j,2,Sea);
                Line(9,26,55,26,2,Gold);
                Oval(32,25,8,8,Red);
                Oval(32,25,4,4,Cream);
                for(int j=-1;j<=1;j++)
                    Oval(32+16*j,11,10,4,Sky);
                break;
            case 4: // Kingfisher feather
                Line(27,30,45,48,11,Sea);
                Facet(16,31,20,17,36,21,Sea);
                Facet(16,28,27,21,55,57,Aqua);
                Facet(16,28,19,42,55,57,Aqua);
                Facet(20,42,38,55,55,57,Sky);
                Facet(27,47,32,43,23,45,0);
                Facet(45,27,37,28,49,33,0);
                Line(10,8,45,46,2,Cream);
                Line(24,24,25,33,1.4f,Cream);
                Line(31,31,39,33,1.4f,Cream);
                break;
            case 5: // Fan shell
                Line(22,12,42,12,4,Raspberry);
                for(int j=-2;j<=2;j++)
                {
                    int x=32+j*9,y=47-j*j*3;
                    Line(32+j*2,16,x,y,8,Red);
                    Line(32+j*2,16,x,y,6,Peach);
                    Oval(x-1,y+2,3,2,Cream);
                }
                Oval(32,15,9,6,Gold);
                Oval(31,17,6,3,Sun);
                break;
            case 6: // Arrow points up before camera-relative rotation
                Line(32,13,32,41,8,0x095B67);
                Line(12,34,32,53,6,0x095B67);
                Line(52,34,32,53,6,0x095B67);
                Line(32,16,32,42,7,Lagoon);
                Line(12,36,32,55,5,Aqua);
                Line(52,36,32,55,5,Aqua);
                Line(29,19,29,41,2,Aqua);
                Line(12,38,30,55,1.6f,White);
                break;
            case 7: Hud(55); break;
            case 8: // Iridescent pearl
                Oval(32,31,24,24,Grape);
                Oval(32,33,23,22,Lilac);
                Oval(29,35,20,19,Sky);
                Oval(30,37,18,17,0xE2FFFF);
                Oval(27,41,13,12,White);
                Oval(35,29,10,7,0xD0C7FF);
                Oval(18,23,3,2,White);
                Gleam(48,49,10,Sun);
                break;
            case 9: // Ammonite fossil
                Oval(32,31,25,24,Cocoa);
                Oval(31,34,23,22,Wood);
                Oval(31,34,20,19,0xEBAC62);
                for(int i=0;i<56;i++)
                {
                    float a=i*.178f-1.1f,r=20-i*.332f;
                    Oval(31+r*Mathf.Cos(a),34+r*Mathf.Sin(a),2.5f,2.5f,Cocoa);
                }
                Line(15,43,20,48,2,Cream);
                Line(46,46,50,41,1.8f,Cream);
                break;
            case 10: // Compass
                Oval(32,53,7,6,Orange);
                Oval(32,54,3,3,0);
                Oval(32,30,25,25,Orange);
                Oval(32,32,24,23,Gold);
                Oval(32,32,20,20,Ink);
                Oval(32,32,18,18,Cream);
                Facet(42,49,25,35,39,29,Red);
                Facet(22,15,25,35,39,29,Sea);
                Facet(22,15,25,35,31,32,Sky);
                Oval(32,32,4,4,Ink);
                Oval(32,32,2,2,White);
                break;
            case 11: // Sand timer
                for(int d=-1;d<=1;d+=2)
                {
                    Facet(12,32+d*20,52,32+d*20,32,32-d*3,Sea);
                    Facet(17,32+d*19,47,32+d*19,32,32,Sky);
                    Line(13,32+d*21,51,32+d*21,4,Wood);
                    Line(13,33+d*21,51,33+d*21,3,Gold);
                    Line(14,34+d*21,24,34+d*21,1,Cream);
                }
                Facet(22,44,42,44,32,32,Gold);
                Facet(19,15,45,15,32,24,Gold);
                Line(32,22,32,34,1.5f,Orange);
                break;
            case 12: // Thumb pad
                Oval(32,32,27,27,0x096779);
                Oval(32,34,26,25,Lagoon);
                Oval(32,37,24,22,Aqua);
                Oval(32,35,21,19,0x2ED6C2);
                Line(16,45,23,51,2.6f,Mint);
                Oval(29,53,2,2,White);
                break;
            case 13: Gleam(32,32,25,White); break;
            case 14:
                for(int i=0;i<5;i++)
                {
                    float a=i*Mathf.PI*.4f;
                    int x=32+Mathf.RoundToInt(24*Mathf.Sin(a));
                    int y=31+Mathf.RoundToInt(24*Mathf.Cos(a));
                    Facet(x,y,32+Mathf.RoundToInt(13*Mathf.Sin(a-.628f)),31+Mathf.RoundToInt(13*Mathf.Cos(a-.628f)),
                        32+Mathf.RoundToInt(13*Mathf.Sin(a+.628f)),31+Mathf.RoundToInt(13*Mathf.Cos(a+.628f)),Gold);
                    Oval(x,y,2.4f,2.4f,Gold);
                }
                Oval(32,31,13,13,Gold);
                Gleam(28,37,8,Cream);
                break;
            case 15:
                for(int s=-1;s<=1;s+=2)
                    Oval(32+s*12,40,14,15,Raspberry);
                Facet(7,36,57,36,32,7,Raspberry);
                for(int s=-1;s<=1;s+=2)
                    Oval(32+s*12,42,13,13,Red);
                Facet(8,39,56,39,32,12,Red);
                Line(13,44,18,49,2.5f,0xFFB4BF);
                break;
        }
    }
}
#endif
