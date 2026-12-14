using UnityEngine;
using static DioramaMesh;

// Long, tree-lined promontories break the open sea into bays. Keep their high
// shoulders outside the camera orbit, even from the outermost playable shore.
internal static class CoastalHorizon
{
    public enum Habitat { Orchard, Reef, Estuary }

    public static void Build(DioramaMesh mesh,Habitat habitat)
    {
        bool reef=habitat==Habitat.Reef, estuary=habitat==Habitat.Estuary;
        float sea=reef ? TidalCoast.WaterY : estuary ? -.71f : -1.7f;
        float west=reef?-78:estuary?-53:-72;
        float east=reef?118:estuary?89:72;
        float breadth=reef?69:estuary?56:55;
        var forest=Ink(reef?"357769":estuary?"245642":"397054");
        var leaves=Ink(reef?"81AD62":estuary?"65914D":"97B14C");
        var cliff=Ink(reef?"535B77":estuary?"564D56":"696570");
        var strand=Ink(reef?"E0C588":estuary?"937F55":"D7B682");
        var random=new System.Random(195+(int)habitat);
        float Range(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());

        void Bluff(Vector3 center,Vector3 along,float length,float depth,float height,int seed)
        {
            var outward=Vector3.Cross(along,Vector3.up);
            // The shore, eroded rock band, moss border and ridge share a profile.
            const int sides=40;
            Vector3 foot=default,ledge=default,cap=default,crest=default,shoulder=default;
            Vector3 peak=center+along*(length*.19f)+Vector3.up*height;
            for(int i=0;i<=sides;i++)
            {
                float a=(i%sides)*Mathf.PI*2/sides;
                float bend=1+.13f*Mathf.Sin(a*3+seed)+.055f*Mathf.Sin(a*7);
                Vector3 offset=(along*(length*Mathf.Cos(a))+outward*(depth*Mathf.Sin(a)))*bend;
                float rise=height*(.42f+.15f*Mathf.Sin(3*a+seed)+.13f*Mathf.Cos(a));
                var basePoint=center+offset-Vector3.up*.65f;
                var shelf=center+offset*.87f+Vector3.up*.41f;
                var lip=center+offset*(reef?.78f:.69f)+Vector3.up*rise;
                var ridge=center+offset*.4f+Vector3.up*(rise*.72f+.39f*height);
                // Roll each shoulder into a broad summit instead of fanning straight to a point.
                var crown=Vector3.Lerp(peak,ridge,.52f);
                crown.y=Mathf.Lerp(peak.y,ridge.y,.23f);
                if(i>0)
                {
                    mesh.SmoothFace(foot,ledge,basePoint,cliff,strand,cliff);
                    mesh.SmoothFace(basePoint,ledge,shelf,cliff,strand,strand);
                    mesh.SmoothFace(ledge,cap,shelf,cliff,forest,cliff);
                    mesh.SmoothFace(shelf,cap,lip,cliff,forest,forest);
                    mesh.SmoothFace(cap,crest,lip,leaves,forest,leaves);
                    mesh.SmoothFace(lip,crest,ridge,leaves,forest,forest);
                    mesh.SmoothFace(crest,shoulder,ridge,forest,leaves,forest);
                    mesh.SmoothFace(ridge,shoulder,crown,forest,leaves,leaves);
                    mesh.SmoothFace(shoulder,peak,crown,leaves);
                }
                if(i<sides && i%4==0)
                {
                    float size=Range(.63f,1.84f);
                    var pos=i%8==0?ridge:lip;
                    mesh.Oval(pos,V(size*1.35f,size*.83f,size),Color.Lerp(forest,leaves,Range(.05f,.7f)),seed%3*8,10);
                    mesh.Oval(pos+along*size*.52f+Vector3.up*size*.52f,V(size*.85f,size*.74f,size*.91f),leaves,0,10);
                }
                foot=basePoint;ledge=shelf;cap=lip;crest=ridge;shoulder=crown;
            }
            if(habitat==Habitat.Orchard && seed%3==0)
            {
                // Gabled fishing cottages cluster along the crest above the orchard.
                for(int k=-1;k<=1;k++)
                {
                    var basePoint=peak+along*(k*3.05f)-Vector3.up*(1.6f*Mathf.Abs(k)+.75f);
                    var wall=Ink(k==0?"FFE7B9":"EBB075");
                    var roof=Ink(k==1?"327473":"BB5446");
                    var facing=Quaternion.LookRotation(outward);
                    mesh.SoftBox(basePoint+Vector3.up*1.14f,V(2.65f,3.35f,2.72f),wall,.23f,facing);
                    for(int s=-1;s<=1;s+=2)
                    {
                        mesh.SoftBox(basePoint+facing*V(s*.8f,3.19f,0),V(2.1f,.42f,3.35f),roof,.195f,
                            facing*Quaternion.Euler(0,0,-s*34));
                        var pane=basePoint+outward*(s*1.38f)+Vector3.up*1.94f;
                        mesh.Oval(pane,Vector3.one*.49f,Ink("356875"),0,10);
                        mesh.Oval(pane+outward*(s*.18f),Vector3.one*.39f,Ink("FFE49E"),0,10);
                        var gable=basePoint+outward*(s*1.36f)+Vector3.up*2.81f;
                        mesh.Face(gable-along*s*1.325f,gable+along*s*1.325f,gable+Vector3.up*.88f,wall);
                    }
                    var ridgeTile=basePoint+Vector3.up*3.72f;
                    mesh.Beam(ridgeTile-outward*1.68f,ridgeTile+outward*1.68f,.235f,roof,10);
                    for(int beam=-1;beam<=1;beam+=2)
                    {
                        var sill=basePoint+outward*(beam*1.47f)+Vector3.up*1.4f;
                        mesh.Beam(sill-along*.73f,sill+along*.73f,.117f,roof);
                        mesh.Oval(sill+along*.65f+Vector3.up*.22f,V(.25f,.27f,.25f),leaves,0,9);
                    }
                    mesh.Disc(basePoint+along*.84f+Vector3.up*3.78f,V(.29f,.79f,.29f),Ink("80504B"),10);
                    mesh.Oval(basePoint+along*.84f+Vector3.up*4.55f,V(.4f,.17f,.4f),roof,0,10);
                }
                return;
            }
            // Sparse emergent trees separate the skyline from the lower scrub.
            for(int i=-1;i<=seed%2+1;i++)
            {
                var root=peak+along*(i*1.9f)-Vector3.up*(1.6f*Mathf.Abs(i)+.32f);
                float size=Range(.76f,1.36f);
                var fork=root+(along*.65f+Vector3.up*2.4f)*size;
                mesh.Beam(root-Vector3.up,fork,.24f*size,Ink("514846"),5);
                for(int j=-1;j<=1;j++)
                {
                    var end=fork+(along*(j*1.5f)+Vector3.up*(j==0?1.64f:.6f))*size;
                    mesh.Beam(fork,end,.14f*size,Ink("514846"),5);
                    var tint=j==0?leaves:forest;
                    mesh.Sculpt(12,7,(ring,a)=>
                    {
                        float y=-Mathf.Cos(ring*Mathf.PI/6);
                        float lobe=Mathf.Sin(3*a+seed+j);
                        float radius=Mathf.Sin(ring*Mathf.PI/6)*(1+.105f*lobe);
                        var local=V(Mathf.Cos(a)*1.58f*radius+.34f*y,
                            (estuary?.85f:1.33f)*y+.22f*radius*lobe,1.38f*Mathf.Sin(a)*radius);
                        return (end+local*size,Color.Lerp(forest,tint,.55f+.45f*y));
                    });
                }
            }
        }

        int count=reef?6:5;
        for(int sign=-1;sign<=1;sign+=2)
        {
            for(int i=0;i<count;i++)
            {
                float x=Mathf.Lerp(west+12,east-12,(i+Range(-.16f,.16f))/(count-1));
                var p=V(x,sea,sign*(breadth+Range(-1,6)));
                Bluff(p,Vector3.right,Range(14,29),Range(7,12),Range(3,estuary?8:13),i+sign);
            }
            for(int i=-1;i<=1;i++)
            {
                var p=V((sign<0?west:east)+Range(-3,3),sea,i*32+Range(-10,10));
                Bluff(p,Vector3.forward,Range(16,28),Range(7,13),Range(3,11),i+sign*3);
            }
        }
    }
}
