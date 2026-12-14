using UnityEngine;
using static DioramaMesh;

public sealed partial class EggRaid
{
    Transform scenicRoot,visitor,emberVisitor;
    Vector3 lookout;
    float emergence;

    void BuildScenicTrail()
    {
        if(scenicRoot)
        {
            scenicRoot.gameObject.SetActive(false);
            Destroy(scenicRoot.gameObject);
        }
        int level=CurrentLevel;
        var path=ScenicTrail.Points(level);
        scenicRoot=Root("Flower trail",Vector3.zero);
        var mesh=new DioramaMesh();
        var petal=TrailFlower(level);
        var leaf=Ink(level==7?"378598":level==8?"5883A8":"509E61");
        var pebble=Color.Lerp(petal,Ink("EBC99A"),.55f);
        // Pairs of blooms mark both entrances. Small stepping stones round the
        // bends, leaving the middle free for feet and the existing hazard cues.
        for(int i=1;i<path.Length;i++)
        {
            var a=path[i-1];var b=path[i];
            int steps=Mathf.CeilToInt((b-a).magnitude/1.15f);
            var side=Vector3.Cross(Vector3.up,(b-a).normalized);
            for(int j=0;j<steps;j++)
            {
                var at=Vector3.Lerp(a,b,(float)j/steps);
                var pad=ScenicTrail.Ground(level,at+side*(j%2==0?.23f:-.23f));
                float scale=.95f+.14f*Mathf.Sin(i+j*2.4f);
                StorybookStone.Build(mesh,pad,V(.32f,.072f,.24f)*scale,pebble);
                if(j%2!=0) continue;
                for(int s=-1;s<=1;s+=2)
                {
                    var offset=i==1 && j==0?(b-a).normalized*.54f:Vector3.zero;
                    var foot=ScenicTrail.Ground(level,at+offset+side*(s*1.02f));
                    float size=j==0?.34f:.19f;
                    var bud=foot+V(s*.04f,size+.055f,0);
                    mesh.Beam(foot-Vector3.up*.06f,bud,.033f,leaf,6);
                    var stem=Vector3.Lerp(foot,bud,.25f);
                    StorybookPlants.Blade(mesh,stem,stem+side*(s*.24f)+Vector3.up*.09f,.082f,leaf,Ink("A6DA72"));
                    StorybookPlants.Blade(mesh,stem,stem-side*(s*.17f)+Vector3.up*.14f,.075f,leaf,Ink("B8DB85"));
                    StorybookPlants.Blossom(mesh,bud,size,i+j+s,petal);
                }
            }
        }
        var end=path[^1];
        var across=Vector3.Cross(Vector3.up,(end-path[^2]).normalized);
        foreach(var entry in new[]{path[0],end})
        {
            var normal=entry==end?across:Vector3.Cross(Vector3.up,(path[1]-path[0]).normalized);
            for(int s=-1;s<=1;s+=2)
            {
                var post=ScenicTrail.Ground(level,entry+normal*(1.21f*s));
                mesh.Beam(post-Vector3.up*.1f,post+Vector3.up*1.09f,.082f,Ink("86503A"));
                // Turned collars and a flower finial repeat the paired bloom cue.
                mesh.Oval(post+Vector3.up*.94f,V(.137f,.074f,.137f),Ink("E4AD68"));
                mesh.Oval(post+Vector3.up*1.055f,V(.184f,.125f,.184f),leaf);
                StorybookPlants.Blossom(mesh,post+Vector3.up*1.16f,.32f,s,petal);
                var knot=post+Vector3.up*.76f;
                foreach(int wing in new[]{-1,1})
                    StorybookPlants.Blade(mesh,knot,knot+normal*(wing*.28f)+Vector3.up*.11f,.10f,leaf,Ink("BBE385"));
            }
        }
        mesh.Finish("Petal stepping stones",islandMaterial,scenicRoot);

        int mid=path.Length/2;
        Vector3 away=path[mid]-(path[0]+end)*.5f;
        lookout=ScenicTrail.Ground(level,path[mid]+away.normalized*.94f);
        visitor=Root("Hidden visitor",lookout);
        visitor.SetParent(scenicRoot,true);
        emberVisitor=null;
        if(level==1) SuneggArt.Chick(characterMaterial,visitor,0,1,Ink("FFBA55"));
        else if(level==5) emberVisitor=CalderaTrail.Bird(false).Finish("Ember chick",characterMaterial,visitor);
        else if(level>=6) Discovery.CreateVisitor(visitor);
        else Treasures.Model(level==2?0:level==3?2:3,true,characterMaterial,visitor);
        emergence=0;
        visitor.gameObject.SetActive(false);
    }

    void RevealVisitor()
    {
        if(!visitor) return;
        var toPlayer=runner.position-lookout;
        toPlayer.y=0;
        // Hysteresis prevents flicker when a child pauses on the edge of a clearing.
        bool near=toPlayer.sqrMagnitude<(emergence>0?49:25);
        bool justAppeared=emergence==0;
        emergence=Mathf.MoveTowards(emergence,near?1:0,Time.deltaTime*2.5f);
        if(visitor.gameObject.activeSelf!=(emergence>0)) visitor.gameObject.SetActive(emergence>0);
        if(emergence<=0) return;
        if(near) DiscoverFriend(CurrentLevel-1);
        visitor.localScale=Vector3.one*(1.3f*Mathf.SmoothStep(0,1,emergence));
        visitor.position=lookout+Vector3.up*(.33f*Mathf.Sin(emergence*Mathf.PI));
        if(toPlayer.sqrMagnitude>.16f)
        {
            var facing=Quaternion.LookRotation(CurrentLevel==1?-toPlayer:toPlayer);
            visitor.rotation=justAppeared?facing:Quaternion.RotateTowards(visitor.rotation,facing,270*Time.deltaTime);
        }
        if(emberVisitor)
        {
            float beat=Mathf.Repeat(Time.time,3.8f);
            float dip=beat<.85f?Mathf.Pow(Mathf.Sin(beat*2*Mathf.PI/.85f),2):0;
            emberVisitor.localRotation=Quaternion.Euler(14*dip,12*Mathf.Sin(beat*2*Mathf.PI/3.8f),0);
            emberVisitor.localScale=new Vector3(1+.04f*dip,1+.022f*Mathf.Sin(Time.time*3)-.08f*dip,1);
        }
    }
}
