using System.Collections.Generic;
using UnityEngine;
using static DioramaMesh;

internal static class MangroveAnimals
{
    static readonly Color ShellEdge=Ink("615337"), ScuteRidge=Ink("B89C65"), Iris=Ink("EFC87D"),
        Pupil=Ink("252B24"), TurtleSkin=Ink("5AAE8B"), Stripe=Ink("D9BB77"), CrocBack=Ink("418D70"),
        CrocSide=Ink("8BC271"), Belly=Ink("FFDA99");

    // Elliptical cross-sections along the snout-to-tail axis. Offset sections let tails curl
    // and narrow snouts flatten naturally without adding transforms to the animated model.
    static void Body(DioramaMesh m,Vector3[] centers,Vector2[] radii,Color upper,Color lower,int sides=14)
    {
        Vector3 Point(int row,int index)
        {
            float a=2*Mathf.PI*(index%sides)/sides;
            return centers[row]+V(Mathf.Cos(a)*radii[row].x,Mathf.Sin(a)*radii[row].y,0);
        }
        for(int j=0;j<centers.Length-1;j++)
        for(int i=0;i<sides;i++)
        {
            var a=Point(j,i); var b=Point(j,i+1); var c=Point(j+1,i); var d=Point(j+1,i+1);
            float band=Mathf.Clamp01(.52f+1.15f*Mathf.Sin(2*Mathf.PI*(i+.5f)/sides));
            Color color=Color.Lerp(lower,upper,band);
            m.SmoothFace(a,b,c,color); m.SmoothFace(b,d,c,color);
        }
        int last=centers.Length-1;
        for(int i=0;i<sides;i++)
        {
            m.Face(centers[0],Point(0,i+1),Point(0,i),lower);
            m.Face(centers[last],Point(last,i),Point(last,i+1),upper);
        }
    }

    static float Dome(Vector2 uv)=>-.32f+.38f*(1-uv.sqrMagnitude);
    static Vector3 ShellPoint(Vector2 uv,float lift=0)=>V(uv.x*3.18f,Dome(uv)+lift,uv.y*2.07f);

    static void Shell(DioramaMesh m)
    {
        // Vertebral, costal and marginal scutes tessellate one continuous carapace.
        var seeds=new List<Vector2>();
        for(int j=-2;j<=2;j++) seeds.Add(new Vector2(.015f*Mathf.Sin(j),j*.322f));
        for(int j=-1;j<=1;j++)
        for(int side=-1;side<=1;side+=2)
            seeds.Add(new Vector2(side*(.42f-.025f*Mathf.Abs(j)),j*.43f+.035f));
        const int rim=20;
        for(int i=0;i<rim;i++)
        {
            float angle=2*Mathf.PI*i/rim;
            seeds.Add(new Vector2(.88f*Mathf.Cos(angle),.91f*Mathf.Sin(angle)));
        }
        var boundary=new List<Vector2>();
        for(int i=0;i<48;i++)
        {
            float a=-2*Mathf.PI*i/48;
            boundary.Add(new Vector2(Mathf.Cos(a),Mathf.Sin(a)));
        }
        var cell=new List<Vector2>(boundary.Count+4);
        var clipped=new List<Vector2>(boundary.Count+4);
        for(int n=0;n<seeds.Count;n++)
        {
            cell.Clear();
            cell.AddRange(boundary);
            var seed=seeds[n];
            for(int j=0;j<seeds.Count;j++)
            {
                if(j==n) continue;
                Vector2 normal=seeds[j]-seed, middle=(seeds[j]+seed)*.5f;
                clipped.Clear();
                for(int k=0;k<cell.Count;k++)
                {
                    Vector2 a=cell[k],b=cell[(k+1)%cell.Count];
                    float da=Vector2.Dot(a-middle,normal),db=Vector2.Dot(b-middle,normal);
                    if(da<=0) clipped.Add(a);
                    if((da<0 && db>0) || (da>0 && db<0)) clipped.Add(Vector2.Lerp(a,b,da/(da-db)));
                }
                var previous=cell;
                cell=clipped;
                clipped=previous;
            }
            Color scute=Color.Lerp(Ink("629555"),Ink("49A284"),.48f+.38f*Mathf.Sin(n*2.7f));
            for(int k=0;k<cell.Count;k++)
            {
                Vector2 a=cell[k], b=cell[(k+1)%cell.Count];
                Vector3 va=ShellPoint(a),vb=ShellPoint(b);
                Vector3 edgeA=ShellPoint(Vector2.Lerp(a,seed,.11f),.018f);
                Vector3 edgeB=ShellPoint(Vector2.Lerp(b,seed,.11f),.018f);
                Vector3 coreA=ShellPoint(Vector2.Lerp(a,seed,.39f),.027f);
                Vector3 coreB=ShellPoint(Vector2.Lerp(b,seed,.39f),.027f);
                m.Face(va,vb,edgeA,ShellEdge); m.Face(vb,edgeB,edgeA,ShellEdge);
                Color band=Color.Lerp(scute,ScuteRidge,.36f);
                m.SmoothFace(edgeA,edgeB,coreA,band); m.SmoothFace(edgeB,coreB,coreA,band);
                m.SmoothFace(coreA,coreB,ShellPoint(seed,.034f),scute);
            }
        }
        for(int i=0;i<boundary.Count;i++)
        {
            Vector3 a=ShellPoint(boundary[i]),b=ShellPoint(boundary[(i+1)%boundary.Count]);
            Vector3 c=V(a.x*.97f,-.51f,a.z*.97f),d=V(b.x*.97f,-.51f,b.z*.97f);
            m.Face(a,c,b,ScuteRidge); m.Face(b,c,d,ScuteRidge);
            m.Face(c,V(0,-.65f,0),d,ShellEdge);
        }
    }

    public static Transform Turtle(Material material,Transform root,Transform[] paddles)
    {
        var m=new DioramaMesh();
        Shell(m);
        var turtle=m.Finish("Giant river turtle",material,root);
        var head=new DioramaMesh();
        int limb=0;
        Body(head,new[]{V(0,-.41f,1.20f),V(0,-.33f,1.68f),V(0,-.12f,2.05f),V(0,-.07f,2.48f),V(0,-.15f,2.80f)},
            new[]{new Vector2(.48f,.24f),new Vector2(.36f,.24f),new Vector2(.43f,.30f),new Vector2(.38f,.27f),new Vector2(.19f,.11f)},TurtleSkin,Belly);
        for(int side=-1;side<=1;side+=2)
        {
            head.Oval(V(side*.33f,.035f,2.44f),V(.124f,.123f,.119f),Iris);
            AnimalArt.Eye(head,V(side*.392f,.057f,2.499f),V(side,.2f,.7f),.084f);
            head.Oval(V(side*.108f,-.062f,2.79f),V(.032f,.025f,.024f),ShellEdge,0,9);
            head.Oval(V(side*.247f,.113f,2.22f),V(.098f,.046f,.174f),Ink("F29A61"),side*10,9);
            head.Beam(V(side*.37f,-.08f,2.39f),V(side*.28f,-.14f,2.69f),.037f,Stripe);
            for(int end=-1;end<=1;end+=2)
            {
                float scale=end>0?1:.78f;
                Vector3 shoulder=V(side*(end>0?1.85f:1.53f),-.36f,end*1.22f);
                var paddle=new DioramaMesh();
                Vector3 elbow=V(side*.53f,-.031f,end*.20f)*scale;
                Vector3 wrist=elbow+V(side*.53f,-.045f,-.27f)*scale;
                paddle.Beam(Vector3.zero,elbow,.235f*scale,TurtleSkin);
                paddle.Beam(elbow,wrist,.175f*scale,TurtleSkin);
                paddle.Oval(wrist,V(.34f,.135f,.27f)*scale,TurtleSkin,side*7);
                // Flecks on the tops of the paddles surface with every stroke.
                for(int spot=-1;spot<=1;spot++)
                {
                    float size=spot==0?.087f:.059f;
                    paddle.Oval(wrist+V(side*.087f,.123f-.02f*Mathf.Abs(spot),spot*.139f)*scale,
                        V(size,.024f,size*.8f)*scale,Stripe,0,7);
                }
                for(int claw=-1;claw<=1;claw++)
                    paddle.Beam(wrist+V(side*.18f,-.02f,claw*.12f)*scale,
                        wrist+V(side*(.4f-.045f*Mathf.Abs(claw)),-.075f,claw*.15f)*scale,.042f,Belly,6);
                paddles[limb]=paddle.Finish("Turtle paddle",material,turtle);
                paddles[limb++].localPosition=shoulder;
            }
        }
        paddles[4]=head.Finish("River turtle neck",material,turtle);
        return turtle;
    }

    public static Transform Crocodile(Material material,Transform root,out Transform tailFin)
    {
        var m=new DioramaMesh();
        var fin=new DioramaMesh();
        Body(fin,new[]{V(.57f,.06f,-2.34f),V(.50f,.12f,-1.96f),V(.22f,.16f,-1.45f),
            V(.05f,.19f,-.96f),V(0,.22f,-.75f)},new[]{new Vector2(.021f,.025f),new Vector2(.095f,.10f),
            new Vector2(.18f,.14f),new Vector2(.33f,.20f),new Vector2(.36f,.218f)},CrocBack,Belly,18);
        Body(m,new[]{V(.05f,.19f,-.96f),
            V(0,.22f,-.50f),V(0,.22f,.05f),V(0,.25f,.48f),V(0,.24f,.72f),V(0,.25f,.89f),
            V(0,.21f,1.13f),V(0,.17f,1.43f),V(0,.18f,1.64f)},
            new[]{new Vector2(.33f,.20f),
            new Vector2(.57f,.29f),new Vector2(.70f,.28f),new Vector2(.54f,.23f),new Vector2(.49f,.23f),
            new Vector2(.51f,.22f),new Vector2(.35f,.13f),new Vector2(.26f,.085f),new Vector2(.27f,.075f)},CrocBack,Belly,16);
        for(int i=0;i<10;i++)
        {
            float z=-1.74f+i*.245f;
            float relative=Mathf.InverseLerp(-1.74f,-.32f,z);
            float ridgeX=Mathf.Lerp(.06f,.27f,relative);
            float tail=Mathf.Max(0,-z-.72f)*.35f;
            for(int side=-1;side<=1;side+=2)
                (z<-.82f?fin:m).Oval(V(tail+side*ridgeX,.24f+.19f*relative,z),V(.091f,.106f,.143f),CrocSide,side*9,10);
        }
        for(int side=-1;side<=1;side+=2)
        {
            m.Oval(V(side*.31f,.405f,.90f),V(.115f,.11f,.18f),CrocBack);
            m.Oval(V(side*.36f,.437f,.985f),V(.101f,.096f,.088f),Iris);
            AnimalArt.Eye(m,V(side*.397f,.448f,1.039f),V(side*.62f,.24f,1),.067f);
            m.Oval(V(side*.135f,.235f,1.565f),V(.056f,.021f,.058f),Pupil);
            m.Beam(V(side*.34f,.17f,1.14f),V(side*.25f,.145f,1.58f),.018f,ShellEdge,5);
            for(int end=-1;end<=1;end+=2)
            {
                Vector3 hip=V(side*.38f,.21f,end*.48f);
                Vector3 knee=hip+V(side*.28f,-.07f,-.19f);
                Vector3 foot=knee+V(side*.12f,-.105f,.28f);
                m.Beam(hip,knee,.136f,CrocBack);
                m.Beam(knee,foot,.09f,CrocSide);
                for(int toe=-1;toe<=1;toe++)
                    m.Beam(foot,foot+V(side*(.09f+toe*.075f),-.012f,.12f-.025f*Mathf.Abs(toe)),.032f,Belly,5);
            }
        }
        var croc=m.Finish("Mud crocodile",material,root);
        tailFin=fin.Finish("Rudder tail",material,croc);
        return croc;
    }
}
