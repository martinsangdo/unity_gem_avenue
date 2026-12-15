using System.Collections.Generic;
using UnityEngine;

internal sealed partial class DiscoveryTrail
{
    readonly List<Vector3> junctions=new();
    float[,] travel;
    float nextGuide;
    Vector3 cachedTarget,cachedTurn;
    bool cachedAboard;
    bool Straight(Vector3 a,Vector3 b,bool includeCuts=false)
    {
        int steps=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(a,b)*1.25f));
        for(int i=1;i<steps;i++) if(!OnFoot(Vector3.Lerp(a,b,(float)i/steps),includeCuts)) return false;
        return true;
    }
    void BuildGuidePaths()
    {
        int n=junctions.Count;
        travel=new float[n,n];
        for(int i=0;i<n;i++)
        for(int j=0;j<n;j++)
            travel[i,j]=Straight(junctions[i],junctions[j])?Vector3.Distance(junctions[i],junctions[j]):float.PositiveInfinity;
        for(int k=0;k<n;k++)
        for(int i=0;i<n;i++)
        for(int j=0;j<n;j++) travel[i,j]=Mathf.Min(travel[i,j],travel[i,k]+travel[k,j]);
    }
    public Vector3 Waypoint(Vector3 pos,Vector3 target)
    {
        if(level==6 && stage>=1)
        {
            bool south=target.z<4;
            if(aboard)
            {
                if(south) return mooring+Vector3.back*2;
                return P(target.x<0?-8:8,11.6f);
            }
            if(south!=(pos.z<8) || !south && pos.x*target.x<0) target=boat.position;
        }
        if((cachedTarget-target).sqrMagnitude<.01f && cachedAboard==aboard && clock<nextGuide &&
            (cachedTurn-pos).sqrMagnitude>.45f) return cachedTurn;
        cachedTarget=target;cachedAboard=aboard;nextGuide=clock+.25f;
        // A shortcut enters the guide only after the player steps off the wide path.
        bool inCut=Edge(pos,false)>0 && Edge(pos)<=0;
        if(Straight(pos,target,inCut)) return cachedTurn=target;
        int n=junctions.Count,goal=0;
        float near=float.MaxValue;
        for(int j=0;j<n;j++)
        {
            float distance=Vector3.Distance(target,junctions[j]);
            if(distance>=near || !Straight(junctions[j],target)) continue;
            near=distance;goal=j;
        }
        float best=float.PositiveInfinity;
        cachedTurn=target;
        for(int i=0;i<n;i++)
        {
            Vector3 corner=Ground(junctions[i]);
            float distance=Vector3.Distance(pos,corner);
            if(distance<.8f) continue;
            float cost=distance+travel[i,goal];
            if(cost>=best || !Straight(pos,corner,inCut)) continue;
            best=cost;cachedTurn=corner;
        }
        return cachedTurn;
    }
}
