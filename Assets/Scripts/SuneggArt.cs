using UnityEngine;
using static DioramaMesh;

internal static class SuneggArt
{
    static readonly Color Orange = Ink("FF943F"), Copper = Ink("C35A26"), Cream = Ink("FFF1CE"),
        InkBlack = Ink("292838"), Teal = Ink("0AB9AD"), Fir = Ink("13846E"), Lime = Ink("97D655"),
        Lawn = Ink("76CC54"), Wood = Ink("986044"), Bark = Ink("674335"), Sand = Ink("F6D186"),
        Gold = Ink("FFC53D"), Red = Ink("ED5347"), White = Ink("FFF9ED"), Slate = Ink("647186");

    internal sealed class RunnerAvatar
    {
        readonly Transform[] arms = new Transform[2], legs = new Transform[2];
        readonly Transform body, scarf, cap, head, eyes;
        readonly Transform[] boots=new Transform[2];
        static readonly Vector3 Neck=V(0,1.42f,0);
        readonly CourierClothes[] clothes=new CourierClothes[3];
        int worn;
        float stride, drive;

        public void Wear(int outfit)
        {
            worn=outfit;
            cap.gameObject.SetActive(outfit!=1 && outfit!=2);
            for(int i=0;i<clothes.Length;i++) clothes[i].Show(i+1==worn);
        }

        public RunnerAvatar(Material mat, Transform parent)
        {
            var skin = Ink("D99768");
            var hair = Ink("473538");
            var denim = Ink("28496B");
            var jacket = Ink("259BC1");
            var m = new DioramaMesh();
            m.Profile(jacket,20,
                (.73f,.27f,.17f,0),(.78f,.352f,.231f,0),(.95f,.322f,.229f,0),
                (1.19f,.356f,.224f,0),(1.30f,.317f,.189f,0),(1.36f,.17f,.14f,0));
            m.Beam(V(0,.81f,.229f),V(0,1.27f,.212f),.014f,Cream);
            m.SoftBox(V(0,1.03f,-.245f),V(.46f,.43f,.183f),Copper,.081f);
            m.SoftBox(V(0,1.18f,-.32f),V(.48f,.166f,.086f),Sand,.042f);
            m.Oval(V(0,1.18f,-.363f),V(.048f,.057f,.014f),Gold);
            m.Disc(V(0,1.43f,0),V(.128f,.128f,.126f),skin,16);
            var face=new DioramaMesh();
            var gaze=new DioramaMesh();
            // A broad cheek line and short chin leave room above the scarf for a smile.
            face.Profile(skin,32,
                (1.434f,.09f,.11f,.05f),(1.465f,.197f,.19f,.065f),
                (1.516f,.297f,.268f,.065f),(1.584f,.372f,.322f,.049f),
                (1.665f,.416f,.363f,.027f),(1.75f,.424f,.383f,.017f),
                (1.858f,.412f,.377f,.013f),(1.975f,.381f,.337f,0),
                (2.053f,.312f,.276f,0),(2.115f,.176f,.151f,0));
            face.Oval(V(0,1.99f,-.027f),V(.448f,.215f,.394f),hair,0,24);
            for(int i=-3;i<=3;i++)
            {
                float edge=i*i/9f;
                face.Oval(V(i*.105f,1.847f,-.281f+.126f*edge),
                    V(.144f,.281f-.053f*edge,.153f),hair,i*6,16);
            }
            face.Oval(V(-.151f,1.969f,.301f),V(.207f,.097f,.089f),hair,21,18);
            face.Oval(V(.177f,1.981f,.29f),V(.156f,.095f,.086f),hair,-26,18);
            for(int side=-1;side<=1;side+=2)
            {
                face.Oval(V(side*.41f,1.707f,.012f),V(.085f,.103f,.079f),skin);
                face.Oval(V(side*.37f,1.9f,.145f),V(.069f,.139f,.07f),hair,side*14);
                face.Beam(V(side*.107f,1.897f,.373f),V(side*.222f,1.883f,.329f),.019f,hair,7);
                face.Oval(V(side*.45f,1.709f,.065f),V(.036f,.055f,.027f),Ink("BC674D"),0,9);
                var eye=V(side*.161f,0,.363f);
                gaze.Oval(eye,V(.077f,.098f,.043f),InkBlack,0,18);
                gaze.Oval(eye+V(-.018f,.033f,.037f),Vector3.one*.024f,White,0,10);
                gaze.Oval(eye+V(.023f,-.021f,.038f),Vector3.one*.01f,White,0,8);
                face.Oval(V(side*.245f,1.661f,.309f),V(.067f,.033f,.035f),Ink("F48679"));
                Vector3 previous=V(0,1.572f,.37f);
                for(int i=1;i<=4;i++)
                {
                    float t=i*.25f;
                    var next=V(side*.093f*t,1.572f+.044f*t*t,.37f+.009f*t*t);
                    face.Beam(previous,next,.014f,InkBlack);
                    previous=next;
                }
                face.Oval(previous,Vector3.one*.014f,InkBlack,0,8);
            }
            face.Oval(V(0,1.671f,.389f),V(.04f,.031f,.026f),Ink("D68958"));
            // Hide the cap beneath full replacement hats, keeping the antenna outfit compatible.
            var hat=new DioramaMesh();
            hat.Profile(Teal,32,(2.013f,.442f,.416f,0),(2.07f,.471f,.436f,0),
                (2.151f,.453f,.42f,-.009f),(2.23f,.391f,.364f,-.017f),
                (2.288f,.287f,.262f,-.021f),(2.318f,.171f,.154f,-.024f),(2.33f,.052f,.051f,-.024f));
            hat.Profile(Fir,32,(1.997f,.44f,.414f,0),(2.013f,.46f,.43f,0),(2.049f,.468f,.437f,0));
            hat.Oval(V(0,2.33f,-.024f),V(.061f,.029f,.061f),Gold);
            hat.Oval(V(0,2.03f,.294f),V(.423f,.047f,.291f),Fir,0,24);
            hat.Oval(V(0,2.14f,.419f),V(.083f,.092f,.029f),Gold,0,16);
            hat.Oval(V(0,2.135f,.447f),V(.045f,.056f,.012f),Cream);
            // A cream wing on each cap panel reads from above and behind the courier.
            for(int side=-1;side<=1;side+=2)
            {
                for(int j=0;j<3;j++)
                {
                    var from=V(side*(.456f-.01f*j),2.104f+.038f*j,.044f);
                    var to=V(side*(.438f-.024f*j),from.y+.009f+j*.026f,-.092f-j*.042f);
                    hat.Beam(from,to,.024f,Cream,8);
                }
                hat.Oval(V(side*.465f,2.147f,.067f),V(.035f,.066f,.054f),Gold,0,10);
                m.Beam(V(side*.097f,.916f,.224f),V(side*.242f,1.001f,.161f),.022f,Teal,7);
            }
            hat.Beam(V(-.22f,2.048f,-.389f),V(.22f,2.048f,-.389f),.032f,Fir,10);
            hat.SoftBox(V(0,2.048f,-.422f),V(.115f,.081f,.041f),Gold,.014f);
            m.Oval(V(0,1.343f,0),V(.356f,.109f,.252f),Red,0,18);
            m.Oval(V(-.226f,1.326f,-.166f),V(.098f,.081f,.092f),Red);
            m.Disc(V(0,.787f,0),V(.355f,.039f,.237f),Bark,20);
            for(int side=-1;side<=1;side+=2)
            {
                m.SoftBox(V(side*.15f,1.05f,-.334f),V(.055f,.25f,.025f),Bark,.01f);
                m.SoftBox(V(side*.15f,1.10f,-.353f),V(.083f,.058f,.021f),Gold,.009f);
                m.Beam(V(side*.227f,1.276f,.126f),V(side*.176f,.84f,.194f),.036f,Wood);
            }
            body = m.Finish("Egg courier", mat, parent);
            head=face.Finish("Courier head",mat,body);
            eyes=gaze.Finish("Courier eyes",mat,head);
            eyes.localPosition=V(0,1.77f,0);
            eyes.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            cap=hat.Finish("Courier cap",mat,head);
            var ribbon=new DioramaMesh();
            ribbon.Profile(Red,10,(-.59f,.09f,.018f,-.07f),(-.47f,.094f,.031f,-.045f),
                (-.29f,.081f,.035f,.02f),(-.12f,.088f,.036f,0),(0,.053f,.03f,0));
            ribbon.Profile(Gold,10,(-.53f,.095f,.03f,-.06f),(-.49f,.097f,.033f,-.051f));
            ribbon.Oval(V(-.147f,-.122f,0),V(.062f,.185f,.029f),Ink("CA3842"),-44);
            scarf=ribbon.Finish("Scarf tails",mat,body);
            scarf.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            scarf.localPosition=V(-.24f,1.326f,-.195f);
            for (int i=0; i<2; i++)
            {
                int side = i*2-1;
                var arm = new DioramaMesh();
                arm.Profile(jacket,16,(-.27f,.118f,.135f,0),(-.202f,.154f,.16f,0),
                    (-.12f,.16f,.168f,0),(-.043f,.138f,.146f,0),(.018f,.092f,.098f,0),(.036f,.04f,.047f,0));
                arm.Oval(V(0,-.38f,0),V(.116f,.181f,.125f),skin);
                arm.Oval(V(-side*.051f,-.414f,.103f),V(.053f,.074f,.05f),skin,side*19);
                arm.Oval(V(0,-.256f,0),V(.145f,.045f,.154f),Cream,0,16);
                arms[i] = arm.Finish(side<0?"Left arm":"Right arm",mat,body);
                arms[i].localPosition=V(side*.409f,1.32f,0);

                var leg = new DioramaMesh();
                leg.Profile(denim,16,(-.53f,.123f,.147f,0),(-.42f,.149f,.16f,0),
                    (-.14f,.159f,.177f,0),(-.05f,.161f,.176f,0),(.098f,.125f,.146f,0));

                // Separate soles keep the planted boot flat as the shin swings over it.
                var boot=new DioramaMesh();
                boot.Profile(Cream,18,(.032f,.157f,.232f,.068f),(.076f,.17f,.25f,.074f),
                    (.132f,.166f,.244f,.072f),(.178f,.153f,.196f,.033f),(.222f,.138f,.157f,0));
                boot.Oval(V(0,.203f,0),V(.162f,.046f,.185f),Copper,0,14);
                boot.Profile(InkBlack,18,(0,.131f,.206f,.072f),(.012f,.164f,.242f,.072f),
                    (.03f,.17f,.249f,.072f),(.049f,.158f,.237f,.072f));
                boot.Beam(V(-.087f,.163f,.238f),V(0,.184f,.226f),.017f,Teal,7);
                boot.Beam(V(0,.184f,.226f),V(.087f,.163f,.238f),.017f,Teal,7);
                boots[i]=boot.Finish("Courier boot",mat,parent);
                boots[i].GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                legs[i] = leg.Finish(side<0?"Left leg":"Right leg",mat,body);
                legs[i].localPosition=V(side*.175f,.72f,0);
            }
            for(int i=0;i<clothes.Length;i++) clothes[i]=new CourierClothes(i+1,mat,body,legs,head);
            Wear(0);
            Animate(0,0,false,.144f);
        }

        // Widen the grip for larger eggs without changing their pickup or collision size.
        public void HoldEgg(Transform egg)
        {
            float size=Mathf.InverseLerp(1,1.51f,egg.localScale.x);
            float angle=4+24*size;
            arms[0].localRotation=Quaternion.Euler(-62,-angle,0);
            arms[1].localRotation=Quaternion.Euler(-62,angle,0);
            egg.SetPositionAndRotation(body.TransformPoint(V(0,1.09f-.13f*size,.62f+.16f*size)),body.rotation);
        }

        public void Hold(Transform item)
        {
            item.SetPositionAndRotation(body.TransformPoint(V(0,1.16f,.56f)),body.rotation);
        }

        public void Animate(float distance, float effort, bool carrying, float floor)
        {
            // A full cycle covers four half-strides. Scale reach with stick deflection.
            float reach=Mathf.Lerp(.215f,.37f,effort);
            if(distance<1) stride=Mathf.Repeat(stride+distance/(4*reach),1);
            drive=Mathf.MoveTowards(drive,Mathf.Clamp01(effort*3),Time.deltaTime*12);
            float phase=stride*Mathf.PI*2;
            float swing=Mathf.Cos(phase)*drive;
            float lift=Mathf.Sin(phase);
            float clock=Time.time;
            float breath=Mathf.Sin(clock*2.9f);
            float idle=(1-drive)*Mathf.Sin(clock*1.52f);
            if(worn>0) clothes[worn-1].Animate(effort,phase);
            AnimalArt.Blink(eyes,clock+1.1f,3.85f);
            head.localRotation=Quaternion.Euler((carrying?4:-2)+2*breath-3*effort,12*idle-3*swing,3*idle);
            head.localPosition=Neck-head.localRotation*Neck;
            scarf.localRotation=Quaternion.Euler(32+46*effort+7*breath+9*lift*drive,12*swing,-18+6*idle);
            body.localRotation=Quaternion.Euler(carrying?-3:5*effort,carrying?0:5*swing,-2*idle-2*lift*drive);
            body.localPosition=V(.024f*idle,floor+.014f*breath*(1-drive)+.058f*lift*lift*effort,0);
            for(int i=0;i<2;i++)
            {
                float side=i==0?-1:1;
                arms[i].localRotation=carrying ? Quaternion.Euler(-70,-side*18,0) :
                    Quaternion.Euler(-side*38*swing+4*breath,0,side*(5+3*effort));
                float cycle=Mathf.Repeat(stride+i*.5f,1);
                float flight=Mathf.Clamp01(2*cycle-1);
                float z=cycle<.5f ? reach*(1-4*cycle) : Mathf.SmoothStep(-reach,reach,flight);
                float airborne=Mathf.Sin(flight*Mathf.PI)*drive;
                var sole=V(side*.175f,floor+airborne*(.09f+.11f*effort),z*drive);
                boots[i].localPosition=sole;
                boots[i].localRotation=Quaternion.Euler(airborne*(24-42*flight),0,0);
                var ankle=sole+boots[i].localRotation*V(0,.19f,0);
                var shin=Quaternion.Inverse(body.localRotation)*(ankle-body.localPosition)-legs[i].localPosition;
                legs[i].localRotation=Quaternion.FromToRotation(Vector3.down,shin);
                legs[i].localScale=V(1,shin.magnitude/.53f,1);
            }
        }
    }

    public static Transform Rooster(Material mat, Transform parent, Color crest)
    {
        var rig=new GameObject("Nest rooster").transform;
        rig.SetParent(parent,false);
        var m = new DioramaMesh();
        var neck = new DioramaMesh();
        var wings=new Transform[2];
        var tail=new DioramaMesh();
        var eyes=new DioramaMesh();
        var legs=new Transform[2];
        var toes=new Transform[2];
        for(int i=0;i<2;i++)
        {
            var shin=new DioramaMesh();
            shin.Rings(Vector3.zero,V(.084f,.5f,.084f),
                new[]{-1f,-.88f,-.57f,.57f,.95f,1f},new[]{.66f,1,.86f,.91f,1,.75f},12,Gold);
            legs[i]=shin.Finish("Shank",mat,rig);
            var foot=new DioramaMesh();
            foot.Oval(V(0,0,.05f),V(.112f,.063f,.132f),Orange);
            for(int toe=-1;toe<=1;toe++)
                foot.Oval(V(toe*.075f,-.035f,.16f),V(.042f,.038f,.135f),Orange,0,9);
            toes[i]=foot.Finish("Foot",mat,rig);
        }
        Color plumage=Color.Lerp(Orange,crest,.64f);
        Color bib=Color.Lerp(Sand,crest,.22f);
        m.Profile(plumage,24,(.385f,.13f,.19f,0),(.51f,.344f,.423f,-.034f),
            (.795f,.467f,.631f,-.085f),(.994f,.436f,.58f,-.095f),
            (1.184f,.339f,.431f,-.056f),(1.271f,.12f,.181f,.071f));
        m.Oval(V(0,.80f,.19f),V(.39f,.40f,.39f),bib,0,20);
        var torso=m.Finish("Feathers",mat,rig);
        neck.Oval(V(0,1.16f,.21f),V(.33f,.47f,.31f),Cream);
        neck.Oval(V(0,1.48f,.33f),V(.408f,.377f,.377f),Cream,0,22);
        for(int s=-1;s<=1;s+=2)
        {
            // Feather layers fan from a real shoulder pivot. The inner row
            // overlaps the body even in the wide charge pose.
            var wing=new DioramaMesh();
            wing.Oval(V(s*.045f,-.135f,-.13f),V(.175f,.291f,.447f),plumage,s*10,18);
            for(int j=0;j<4;j++)
            {
                var feather=V(s*(.145f-.015f*j),-.18f-j*.046f,-.37f+j*.115f);
                var shade=Color.Lerp(crest,Orange,.15f+.18f*j);
                wing.Rings(feather,V(.081f,.299f-.021f*j,.103f),StrawY,StrawR,12,
                    shade,Quaternion.Euler(59-j*9,0,s*13));
            }
            // Pale tips across the folded wing open into a fan during Coral's warning.
            for(int row=0;row<3;row++)
            {
                var tip=V(s*.195f,-.124f-row*.047f,.064f-row*.132f);
                wing.Rings(tip,V(.057f,.158f,.069f),StrawY,StrawR,9,
                    row==0?Cream:bib,Quaternion.Euler(37+row*11,0,s*12));
            }
            var shoulder=wing.Finish("Layered wing",mat,torso);
            wings[(s+1)/2]=shoulder;
            shoulder.localPosition=V(s*.333f,1.036f,-.008f);
            for(int j=0;j<3;j++)
                neck.Oval(V(s*.235f,1.16f,.354f-j*.143f),V(.112f,.252f,.125f),j==1?bib:Cream,s*16);
            AnimalArt.Eye(eyes,V(s*.254f,0,.598f),V(s*.65f,0,.76f),.092f);
            neck.Oval(V(s*.302f,1.414f,.558f),V(.073f,.046f,.053f),Ink("FB9480"));
            neck.Oval(V(s*.075f,1.287f,.591f),V(.078f,.135f,.094f),Red);
        }
        neck.Oval(V(0,1.369f,.728f),V(.128f,.059f,.116f),Orange);
        neck.Profile(Gold,20,(1.36f,.055f,.047f,.77f),(1.412f,.148f,.149f,.719f),
            (1.48f,.146f,.136f,.676f),(1.534f,.077f,.059f,.628f));
        neck.Oval(V(0,1.781f,.31f),V(.103f,.133f,.266f),crest);
        for(int i=0;i<4;i++)
            neck.Oval(V(0,1.872f+.061f*Mathf.Sin(i),.533f-i*.144f),V(.088f,.144f,.105f),crest,i*4,14);
        // Curved sickle feathers give the rooster a tall, swept tail in profile.
        for(int feather=-2;feather<=2;feather++)
        {
            float side=feather*.11f;
            Color tint=Color.Lerp(feather%2==0?Ink("198979"):Ink("32667C"),crest,.19f);
            Vector3 Curve(float t)=>V(side*(1+.88f*t),
                .84f+Mathf.Sin(t*2.36f)*(1.13f-.13f*Mathf.Abs(feather)),
                -.44f-.89f*t+.15f*Mathf.Sin(t*Mathf.PI));
            tail.Sculpt(12,17,(row,a)=>{
                float t=row/16f;
                var tangent=(Curve(t+.01f)-Curve(t-.01f)).normalized;
                var normal=Vector3.Cross(Vector3.right,tangent).normalized;
                float width=row==0 || row==16?0:.06f*(1-t)+.104f*Mathf.Sin(t*Mathf.PI);
                var point=Curve(t)-V(0,.84f,-.44f)+width*(Vector3.right*Mathf.Cos(a)+normal*(.58f*Mathf.Sin(a)));
                var shade=Color.Lerp(tint,Teal,t*t*.69f);
                if(row>=14) shade=Color.Lerp(shade,bib,.8f);
                else if(row==12) shade=Color.Lerp(shade,InkBlack,.44f);
                return (point,shade);
            });
        }
        var plumes=tail.Finish("Tail fan",mat,torso);
        plumes.localPosition=V(0,.84f,-.44f);
        var head=neck.Finish("Head",mat,torso);
        var gaze=eyes.Finish("Bright eyes",mat,head);
        gaze.localPosition=V(0,1.548f,0);
        rig.gameObject.AddComponent<RoosterMotion>().Bind(torso,head,legs,toes,wings,plumes,gaze);
        return rig;
    }

    public static Transform Chick(Material mat, Transform parent, int slot,int tier,Color tint)
    {
        var body=new DioramaMesh();
        var head=new DioramaMesh();
        var gaze=new DioramaMesh();
        Color down=tier==0 ? new[]{Gold,Red,Lime,Orange}[slot%4] : tint;
        body.Oval(V(0,.367f,.045f),V(.34f,.259f,.312f),down,0,18);
        body.Oval(V(0,.329f,-.17f),V(.224f,.168f,.132f),Cream);
        for(int quill=-1;quill<=1;quill++)
            body.Rings(V(.076f*quill,.446f,.314f),V(.065f,.175f,.08f),StrawY,StrawR,9,
                quill==0?Cream:Color.Lerp(down,Cream,.32f),Quaternion.Euler(43,0,-24*quill));
        var bird=body.Finish("Pocket chick",mat,parent);
        var wings=new Transform[2];
        var feet=new Transform[2];
        head.Oval(V(0,.091f,-.036f),V(.382f,.311f,.343f),down,0,22);
        for(int i=0;i<tier;i++)
            head.Oval(V((i-(tier-1)*.5f)*.132f,.404f,.008f),V(.072f,.131f,.07f),Gold,19-i*19);
        head.Oval(V(.054f,.404f,-.057f),V(.072f,.114f,.077f),down,-28);
        head.Oval(V(-.059f,.39f,-.038f),V(.056f,.093f,.062f),Cream,32);
        for(int i=0;i<2;i++)
        {
            int s=i*2-1;
            AnimalArt.Eye(gaze,V(s*.164f,0,-.33f),V(s*.43f,0,-.9f),.069f);
            head.Oval(V(s*.227f,.024f,-.296f),V(.066f,.034f,.037f),Ink("FF887D"),s*8);
            var wing=new DioramaMesh();
            wing.Oval(V(s*.036f,-.056f,.053f),V(.094f,.121f,.166f),Cream,s*22);
            for(int j=0;j<3;j++)
                wing.Oval(V(s*.108f,-.097f+.039f*j,.044f+j*.067f),V(.047f,.061f,.085f),
                    Color.Lerp(down,Cream,.27f*j),s*18,8);
            wings[i]=wing.Finish("Downy wing",mat,bird);
            wings[i].localPosition=V(s*.29f,.446f,.015f);
            var foot=new DioramaMesh();
            foot.Oval(V(0,.083f,0),V(.101f,.076f,.128f),Orange);
            for(int toe=-1;toe<=1;toe++)
                foot.Oval(V(toe*.051f,.046f,-.08f),V(.041f,.038f,.07f),Gold,0,8);
            feet[i]=foot.Finish("Chick feet",mat,parent);
        }
        head.Oval(V(0,.016f,-.371f),V(.085f,.042f,.079f),Copper);
        head.Oval(V(0,.054f,-.373f),V(.102f,.053f,.089f),Orange);
        var face=head.Finish("Chick head",mat,bird);
        var eyes=gaze.Finish("Bright eyes",mat,face);
        eyes.localPosition=V(0,.119f,0);
        bird.gameObject.AddComponent<ChickMotion>().Bind(slot,tier,face,eyes,wings,feet);
        return bird;
    }

    public static Transform Egg(Material mat, Transform parent, Color shell)
    {
        const int slices=32, bands=24;
        int top=1+(bands-1)*slices;
        var vertices=new Vector3[top+1];
        var colors=new Color32[vertices.Length];
        var triangles=new int[6*slices*(bands-1)];
        vertices[0]=Vector3.down*.55f;
        vertices[top]=Vector3.up*.55f;
        colors[0]=colors[top]=shell;
        int Ring(int band,int side)=>1+(band-1)*slices+(side%slices);

        for(int band=1;band<bands;band++)
        {
            float latitude=Mathf.PI*band/bands;
            float y=-Mathf.Cos(latitude);
            // A fuller lower half and a gently tapered crown give the shell its egg profile.
            float radius=.4f*Mathf.Sin(latitude)*(1f-.19f*y);
            for(int side=0;side<slices;side++)
            {
                float angle=side*2*Mathf.PI/slices;
                int index=Ring(band,side);
                vertices[index]=V(radius*Mathf.Cos(angle),.55f*y,radius*Mathf.Sin(angle));
                float grain=Mathf.PerlinNoise(vertices[index].x*28+17,vertices[index].z*28+y*11);
                colors[index]=Color.Lerp(shell,shell*.68f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.57f,.82f,grain)));
            }
        }
        int cursor=0;
        void Triangle(int a,int b,int c)
        {
            triangles[cursor++]=a;
            triangles[cursor++]=b;
            triangles[cursor++]=c;
        }
        for(int side=0;side<slices;side++)
        {
            Triangle(0,Ring(1,side),Ring(1,side+1));
            for(int band=1;band<bands-1;band++)
            {
                int a=Ring(band,side), b=Ring(band,side+1);
                int c=Ring(band+1,side), d=Ring(band+1,side+1);
                Triangle(a,c,b); Triangle(b,c,d);
            }
            Triangle(Ring(bands-1,side),top,Ring(bands-1,side+1));
        }
        var mesh=new Mesh {name="Eggshell",vertices=vertices,colors32=colors,triangles=triangles};
        mesh.RecalculateNormals();
        var egg=new GameObject("Egg",typeof(MeshFilter),typeof(MeshRenderer));
        egg.transform.SetParent(parent,false);
        egg.GetComponent<MeshFilter>().sharedMesh=mesh;
        egg.GetComponent<MeshRenderer>().sharedMaterial=mat;
        egg.AddComponent<DioramaMeshLifetime>().owned=mesh;
        return egg.transform;
    }

    public static Transform Island(Material mat, Transform parent)
    {
        var m = new DioramaMesh();
        HarborLandscape.Build(mat,parent,m);
        for(int i=0;i<4;i++)
        {
            float x=-18+i*10;
            Vector3 at=V(x,HarborLandscape.Height(x,-13.1f),-13.1f);
            Color stripe=i%2==0?Red:Teal;
            // Painted cart with slatted sides, a turned axle and gold hubcaps.
            m.SoftBox(at+V(0,.52f,0),V(3.4f,.62f,1.4f),Wood,.18f);
            for(int side=-1;side<=1;side+=2)
            {
                for(int strip=-2;strip<=2;strip++)
                    m.SoftBox(at+V(strip*.58f,.54f,side*.697f),V(.56f,.44f,.084f),
                        Color.Lerp(stripe,Cream,.11f*(strip&1)),.04f);
                for(int end=-1;end<=1;end+=2)
                {
                    var wheel=at+V(end*1.27f,.372f,side*.77f);
                    m.Oval(wheel,V(.39f,.39f,.108f),Bark,0,16);
                    m.Oval(wheel+V(0,0,side*.038f),V(.312f,.312f,.11f),Sand);
                    m.Oval(wheel+V(0,0,side*.098f),V(.152f,.152f,.11f),Copper);
                }
                var lamp=at+V(side*1.56f,1.92f,.64f);
                m.Beam(lamp,lamp+V(0,.94f,0),.035f,Bark);
                m.Oval(lamp,V(.18f,.25f,.18f),Gold);
                m.Disc(lamp+V(0,.195f,0),V(.16f,.049f,.16f),Bark);
            }
            m.SoftBox(at+V(0,.86f,0),V(3.65f,.12f,1.62f),Sand,.054f);
            float peak=3.25f+(i%2)*.45f;
            for(int side=-1;side<=1;side+=2)
            {
                var mast=at+V(side*1.57f,peak,0);
                m.Beam(at+V(side*1.57f,.9f,0),mast,.108f,Bark);
                m.Oval(mast,V(.16f,.2f,.16f),Gold,0,7);
            }
            // A continuous arched canopy with soft seams and a scalloped hem.
            Vector3 Canvas(float xOffset,float t) =>
                at+V(xOffset,2.44f+(peak-2.44f)*Mathf.Cos(t*1.39f),1.16f*t);
            for(int j=-3;j<=3;j++)
            {
                Color cloth=j%2==0?Cream:stripe;
                float left=j*.54f-.27f,right=j*.54f+.27f;
                for(int k=-8;k<8;k++)
                {
                    float t=k/8f,next=(k+1)/8f;
                    var a=Canvas(left+.015f,t);var b=Canvas(left+.015f,next);
                    var seam=Canvas(left,t);var seamEnd=Canvas(left,next);
                    m.SmoothFace(seam,seamEnd,a,cloth);m.SmoothFace(a,seamEnd,b,cloth);
                    var c=Canvas(right,t);var d=Canvas(right,next);
                    m.SmoothFace(a,b,c,cloth);m.SmoothFace(c,b,d,cloth);
                    // Shade the underside separately so it stays visible from the path.
                    m.Face(seam,c,seamEnd,cloth);m.Face(c,d,seamEnd,cloth);
                }
                for(int side=-1;side<=1;side+=2)
                {
                    var end=Canvas(j*.54f,side);
                    m.Oval(end,V(.285f,.25f,.093f),cloth,0,12);
                }
                var fruit=at+V(j*.42f,1.12f,.20f);
                m.Oval(fruit,V(.23f,.24f,.24f),j%3==0?Lime:Orange,0,10);
                if(j%2==0) m.Oval(fruit+V(.07f,.24f,0),V(.135f,.057f,.07f),Fir,27,8);
            }
        }
        Vector3 beacon=V(24.8f,HarborLandscape.Height(24.8f,8.7f),8.7f);
        for(int tier=0;tier<5;tier++)
        {
            float r=1.16f-.108f*tier;
            m.Rings(beacon+V(0,tier,0),Vector3.one,new[]{0f,1f},new[]{r,r-.108f},28,tier%2==0?Cream:Red);
        }
        m.Oval(beacon+V(0,5.04f,0),V(1.08f,.18f,1.08f),Slate,0,24);
        m.Oval(beacon+V(0,4.37f,0),V(.77f,.245f,.77f),Teal,0,20);
        m.SoftBox(beacon+V(-1.09f,.57f,0),V(.18f,1.26f,.74f),Fir,.084f);
        m.Oval(beacon+V(-1.085f,1.16f,0),V(.1f,.37f,.37f),Fir);
        m.Oval(beacon+V(-1.19f,.64f,.19f),Vector3.one*.069f,Gold,0,8);
        for(int i=0;i<4;i++)
        {
            float angle=i*Mathf.PI*.5f;
            Vector3 dir=V(Mathf.Cos(angle),0,Mathf.Sin(angle));
            var pane=beacon+Vector3.up*2.5f+dir*.87f;
            m.Oval(pane,Vector3.one*.244f,Fir);
            m.Oval(pane+dir*.085f,Vector3.one*.194f,Ink("FFDB7E"));
        }
        m.Oval(beacon+V(0,5.62f,0),V(.56f,.55f,.56f),Gold,0,16);
        for(int i=0;i<8;i++)
        {
            var post=beacon+V(Mathf.Cos(i*Mathf.PI/4)*.60f,5.1f,Mathf.Sin(i*Mathf.PI/4)*.60f);
            m.Beam(post,post+Vector3.up,.078f,Slate,6);
        }
        m.Rings(beacon,V(1,1,1),new[]{6f,6.08f,6.19f,6.39f,6.57f,6.74f,6.84f},new[]{.88f,1f,.96f,.77f,.59f,.33f,.085f},28,Red);
        m.Oval(beacon+V(0,6.88f,0),V(.15f,.18f,.15f),Gold);
        // Paired pennants mark each end of the raid from across the meadow.
        for(int end=-1;end<=1;end+=2)
        for(int side=-1;side<=1;side+=2)
        {
            Vector3 at=V(end*17.2f,0,side*2.9f);
            m.Disc(at+V(0,1.7f,0),V(.079f,1.7f,.079f),Wood,12);
            Canvas(m,at+Vector3.up*2.29f,V(0,1.05f,0),V(0,0,.97f*side),end<0?Teal:Red,Cream);
            m.Oval(at+V(0,3.49f,0),V(.15f,.17f,.15f),Gold);
        }
        return m.Finish("Brick meadow",mat,parent);
    }

    // One bowed panel with rolled hems. Offset the reverse face so it can
    // share normals along the fabric without canceling the forward normals.
    public static void Canvas(DioramaMesh m,Vector3 anchor,Vector3 mast,Vector3 span,Color cloth,Color trim)
    {
        Vector3 normal=Vector3.Cross(mast,span).normalized;
        Vector3 Cloth(float u,float v,float side)
        {
            float billow=Mathf.Sin(u*Mathf.PI);
            return anchor+mast*(v+.063f*billow+.13f*u*(1-v))
                +span*(u*(1-.11f*v))+normal*(span.magnitude*.24f*billow*(1.14f-.57f*v)+side*.012f);
        }
        for(int i=0;i<10;i++)
        {
            float u=i*.1f,next=(i+1)*.1f;
            for(int j=0;j<4;j++)
            for(int side=-1;side<=1;side+=2)
            {
                float lo=j*.25f,hi=lo+.25f;
                var a=Cloth(u,lo,side);var b=Cloth(u,hi,side);
                var c=Cloth(next,hi,side);var d=Cloth(next,lo,side);
                var shade=Color.Lerp(cloth,trim,.24f*(1-lo));
                if(side<0) (b,d)=(d,b);
                m.SmoothFace(a,b,c,shade);m.SmoothFace(a,c,d,shade);
            }
            for(int j=0;j<2;j++)
                m.Beam(Cloth(u,j,0),Cloth(next,j,0),.025f,trim,6);
        }
        m.Beam(Cloth(1,0,0),Cloth(1,1,0),.026f,trim,8);
    }

    public static Vector3 DisplayPosition(int slot)
    {
        int row=slot/4;
        float side=row%2==0 ? -1 : 1;
        return V((slot%4-1.5f)*1.65f,.20f,side*(3.3f+1.55f*(row/2)));
    }

    public static Transform DisplayDeck(Material mat, Transform parent, int capacity)
    {
        var mesh=new DioramaMesh();
        // Rounded end-grain planks and inset brass pegs make home readable from overhead.
        for(int i=-6;i<=6;i++)
        {
            float half=2.61f-.18f*Mathf.Pow(Mathf.Abs(i/6f),6);
            mesh.SoftBox(V(i*.53f,-.03f,0),V(.526f,.15f,half*2),i%2==0?Wood:Ink("AD714A"),.069f);
            for(int side=-1;side<=1;side+=2)
                mesh.Disc(V(i*.53f,.047f,side*(half-.19f)),V(.053f,.009f,.053f),Sand,8);
        }
        for(int row=0; row<capacity/4; row++)
        {
            float z=DisplayPosition(row*4).z;
            mesh.SoftBox(V(0,.015f,z),V(6.9f,.18f,1.62f),Wood,.078f);
            for(int column=0;column<4;column++)
            {
                Vector3 center=DisplayPosition(row*4+column);
                mesh.Rings(V(center.x,.10f,z),V(.79f,.084f,.72f),
                    new[]{0f,.52f,.91f,1f},new[]{.94f,1f,.95f,.86f},20,Sand);
                mesh.Disc(V(center.x,.186f,z),V(.647f,.014f,.58f),Teal,24);
                // A tone-on-tone paw marks the place where each pet will sit.
                var print=V(center.x,.201f,z);
                var inlay=Ink("54D4BC");
                mesh.Oval(print-V(0,0,.079f),V(.246f,.009f,.154f),inlay,0,10);
                for(int toe=-1;toe<=1;toe++)
                    mesh.Oval(print+V(toe*.18f,0,.139f-.04f*toe*toe),V(.075f,.01f,.089f),inlay,0,9);
            }
            foreach(float x in new[]{-3.38f,3.38f})
            {
                mesh.SoftBox(V(x,.26f,z),V(.14f,.52f,.14f),Bark,.078f);
                mesh.SoftBox(V(x,.56f,z),V(.19f,.12f,.19f),Gold,.078f);
            }
        }
        return mesh.Finish("Hatchery display deck",mat,parent);
    }

    public static Transform Hatchery(Material mat, Transform parent)
    {
        var m = new DioramaMesh();
        m.Rings(Vector3.zero,V(1.86f,.11f,1.86f),
            new[]{0f,.64f,.91f,1f},new[]{.96f,1f,.98f,.95f},40,Cream);
        m.Disc(V(0,.12f,0),V(1.65f,.024f,1.65f),Teal,40);
        for(int i=0;i<12;i++)
        {
            float a=i*Mathf.PI/6;
            var ray=V(Mathf.Cos(a),0,Mathf.Sin(a));
            m.Beam(ray*1.24f+Vector3.up*.141f,ray*1.47f+Vector3.up*.141f,.034f,Cream);
            m.Oval(ray*1.5f+Vector3.up*.144f,V(.067f,.029f,.067f),Gold,0,8);
        }
        Vector3 tower=V(-.94f,0,2.13f);
        // Keep the original footprint, but lift the crown above the display pets.
        m.Rings(tower,Vector3.one,new[]{0f,.24f,1.63f,1.91f},new[]{.73f,.72f,.59f,.66f},24,Cream);
        m.Disc(tower+V(0,.13f,0),V(.76f,.13f,.76f),Bark,20);
        m.Disc(tower+V(0,.29f,0),V(.747f,.05f,.747f),Teal,20);
        m.SoftBox(tower+V(0,.54f,-.658f),V(.48f,.92f,.18f),Wood,.085f);
        m.Oval(tower+V(0,.99f,-.64f),V(.24f,.21f,.11f),Wood);
        m.Oval(tower+V(.13f,.54f,-.756f),Vector3.one*.048f,Gold,0,8);
        for(int i=0;i<4;i++)
        {
            float a=i*Mathf.PI/2;
            var ray=V(Mathf.Cos(a),0,Mathf.Sin(a));
            var across=Vector3.Cross(Vector3.up,ray);
            var beam=tower+(ray+across).normalized*.64f;
            m.Beam(beam+Vector3.up*.29f,beam+Vector3.up*1.87f,.063f,Wood,6);
            if(i==3) continue;
            var pane=tower+ray*.628f+Vector3.up*1.01f;
            m.Oval(pane,Vector3.one*.244f,Teal,0,11);
            m.Oval(pane+ray*.074f,Vector3.one*.197f,Gold,0,11);
            var cross=pane+ray*.261f;
            m.Beam(cross-Vector3.up*.18f,cross+Vector3.up*.18f,.025f,Fir,6);
            m.Beam(cross-across*.18f,cross+across*.18f,.025f,Fir,6);
            m.Beam(pane+ray*.12f-Vector3.up*.236f-across*.31f,
                pane+ray*.12f-Vector3.up*.236f+across*.31f,.065f,Copper,7);
        }
        m.Disc(tower+V(0,1.81f,0),V(.84f,.09f,.84f),Copper,24);
        m.Disc(tower+V(0,1.91f,0),V(.949f,.044f,.949f),Sand,24);
        m.Rings(tower,Vector3.one,new[]{1.94f,2.04f,2.37f,2.65f,2.87f},
            new[]{.99f,1.04f,.78f,.48f,.082f},24,Ink("C73834"));
        // Overlapping scalloped courses follow the pitch, leaving the pennant above.
        for(int row=0;row<3;row++)
        {
            float bottom=1.94f+.29f*row;
            float radius=1.07f-.272f*row;
            m.Sculpt(48,5,(ring,a)=>{
                float flute=Mathf.Cos(a*12+Mathf.PI*row);
                float r=ring switch {0=>0,1=>radius+.049f*flute,2=>radius-.017f,3=>radius-.31f,_=>0};
                float y=bottom+(ring switch {0=>0,1=>-.052f*flute,2=>.088f,3=>.36f,_=>.36f});
                return (tower+V(r*Mathf.Cos(a),y,r*Mathf.Sin(a)),Color.Lerp(Red,Orange,.13f+.115f*flute+.052f*row));
            });
        }
        m.Oval(tower+V(0,2.92f,0),V(.161f,.174f,.161f),Gold,0,10);
        // Face the starting camera. The existing local-Z spin still drives all four sails.
        var axis=Quaternion.Euler(0,38,0);
        var hub=tower+Vector3.up*2.03f;
        m.Beam(hub,hub+axis*Vector3.back*1.23f,.106f,Bark,10);
        m.Finish("Hatchery mill",mat,parent);
        var sails=new DioramaMesh();
        for(int i=0;i<4;i++)
        {
            Quaternion q=Quaternion.Euler(0,0,20+90*i);
            sails.Beam(Vector3.zero,q*V(0,1.37f,0),.048f,Wood,7);
            // Slim, solid panels keep the cream canvas readable from both sides of the deck.
            for(int panel=0;panel<4;panel++)
            {
                float width=.236f+.058f*panel;
                var center=q*V(width*.5f,.478f+.245f*panel,-.025f);
                sails.Block(center,V(width,.237f,.06f),panel==3?Teal:White,q);
                sails.Beam(q*V(0,.59f+.245f*panel,-.055f),q*V(width,.59f+.245f*panel,-.055f),.019f,Sand,5);
            }
        }
        sails.Oval(Vector3.zero,V(.226f,.226f,.121f),Copper,0,11);
        sails.Oval(Vector3.back*.094f,V(.166f,.166f,.107f),Gold,0,11);
        var blades=sails.Finish("Windmill sails",mat,parent);
        blades.localPosition=hub+axis*Vector3.back*1.23f;
        blades.localRotation=axis;
        return blades;
    }

    static readonly float[] StrawY={-1,-.84f,0,.84f,1},StrawR={0,.89f,1,.89f,0};

    public static void Nest(Material mat, Transform parent, Color trim)
    {
        var m = new DioramaMesh();
        m.Disc(V(0,.065f,0),V(1.04f,.12f,1.04f),Wood);
        m.Oval(V(0,.15f,0),V(.96f,.063f,.96f),Sand,0,24);
        // Stagger the two courses so the straw overlaps around the rim.
        for(int row=0;row<2;row++)
        for(int i=0;i<18;i++)
        {
            float angle=(i+row*.5f)*Mathf.PI/9;
            var outward=V(Mathf.Cos(angle),0,Mathf.Sin(angle));
            var along=Vector3.Cross(Vector3.up,outward);
            var center=outward*(1.01f+.052f*row)+Vector3.up*(.16f+.125f*row);
            var end=along*.31f+Vector3.up*(.047f+.017f*Mathf.Sin(i*4));
            m.Rings(center,V(.105f,end.magnitude+.067f,.105f),StrawY,StrawR,10,
                row==0?Bark:i%3==0?Sand:Copper,Quaternion.FromToRotation(Vector3.up,end));
            if(row==1 && i%4==0)
                m.Beam(center-outward*.13f,center+outward*.15f+Vector3.up*.09f,.065f,trim);
        }
        m.Disc(V(0,1.04f,1.35f),V(.057f,1.05f,.057f),Wood,12);
        Canvas(m,V(0,1.61f,1.35f),V(0,.43f,0),V(.69f,0,0),trim,Sand);
        m.Oval(V(0,2.1f,1.35f),V(.096f,.096f,.096f),Gold);
        m.Finish("Egg crate",mat,parent);
    }
}
