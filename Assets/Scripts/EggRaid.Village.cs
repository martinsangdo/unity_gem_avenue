using UnityEngine;
using static DioramaMesh;

public sealed partial class EggRaid
{
    // Behind the hatchery, clear of the display deck, orchard path and ferry.
    static readonly Vector3 VillageCenter=V(-21.4f,0,5.12f);
    static bool VillageBlocked(Vector3 p)=>p.x<VillageCenter.x+3 && Mathf.Abs(p.z-VillageCenter.z)<2.43f;
    static Vector3 PlotCenter(int i)=>V((i%3-1)*1.84f,.18f,i<3?1.05f:-1.05f);

    Transform village, villageBuildings;
    readonly Transform[] villageToys=new Transform[6], residents=new Transform[6];
    readonly int[] builtPlots=new int[6], residentSpecies=new int[6];

    void RefreshVillage()
    {
        if(CurrentLevel!=1) return;
        if(!village)
        {
            village=Root("Animal village",VillageCenter);
            village.SetParent(harbor,true);
        }
        bool changed=!villageBuildings;
        for(int i=0;i<builtPlots.Length;i++)
            if(builtPlots[i]!=villagePlots[i]) changed=true;
        if(changed)
        {
            if(villageBuildings)
            {
                villageBuildings.gameObject.SetActive(false);
                Destroy(villageBuildings.gameObject);
            }
            villageBuildings=new GameObject("Garden plots").transform;
            villageBuildings.SetParent(village,false);
            var scenery=new DioramaMesh();
            VillageArt.Green(scenery);
            for(int i=0;i<builtPlots.Length;i++)
            {
                builtPlots[i]=villagePlots[i];
                villageToys[i]=VillageArt.Build(scenery,PlotCenter(i),builtPlots[i],islandMaterial,villageBuildings);
            }
            scenery.Finish("Village gardens",Resources.Load<Material>("BiomeGround"),villageBuildings);
        }

        AssignResidents();
        for(int i=0;i<builtPlots.Length;i++)
        {
            int kind=plotSpecies[i];
            if(kind<0)
            {
                if(residents[i]) Destroy(residents[i].gameObject);
                residents[i]=null;
                continue;
            }
            if(residents[i] && residentSpecies[i]==kind) continue;
            if(residents[i]) Destroy(residents[i].gameObject);
            var pet=new GameObject(PetName(kind)+" villager").transform;
            pet.SetParent(village,false);
            pet.localScale=Vector3.one*.64f;
            if(kind<4) SuneggArt.Chick(characterMaterial,pet,kind,kind,nests[kind].color);
            else Treasures.Model(kind-4,true,characterMaterial,pet);
            residents[i]=pet;
            residentSpecies[i]=kind;
        }
        TickVillage();
    }

    readonly int[] plotSpecies=new int[6];

    void AssignResidents()
    {
        // One resident for each kind collected, up to the number of furnished lots.
        // Settle swimmers first so a turtle can enjoy the pond even in a full village.
        int placed=0;
        for(int pass=0;pass<2;pass++)
        for(int i=0;i<villagePlots.Length;i++)
        {
            if((villagePlots[i]==4)!=(pass==0)) continue;
            int kind=-1;
            for(int j=0;villagePlots[i]!=0 && j<tierCounts.Length;j++)
            {
                int k=pass==0 ? (j+5)%tierCounts.Length : j;
                if(tierCounts[k]==0 || (placed&(1<<k))!=0) continue;
                kind=k;
                break;
            }
            plotSpecies[i]=kind;
            if(kind>=0) placed|=1<<kind;
        }
    }

    void TickVillage()
    {
        if(CurrentLevel!=1 || !village) return;
        for(int i=0;i<builtPlots.Length;i++)
        {
            float t=Time.time+i*1.84f;
            int item=builtPlots[i];
            var toy=villageToys[i];
            if(item==8) toy.localRotation=Quaternion.Euler(0,0,t*42);
            if(item==5) toy.localRotation=Quaternion.Euler(24*Mathf.Sin(2.5f*t),0,0);
            var pet=residents[i];
            if(!pet) continue;
            float wave=Mathf.Sin(t*1.5f);
            float turn=wave*24;
            float lean=0;
            var offset=V(.35f*wave,0,-.71f);
            switch(item)
            {
                case 2: // Look up at the apples.
                    offset=V(.36f,0,-.33f);
                    turn=125+wave*17;
                    lean=-14-8*wave;
                    break;
                case 3: // Sniff the flowers.
                    offset=V(.14f*wave,0,-.51f);
                    turn=156+wave*16;
                    lean=10+wave*10;
                    break;
                case 4:
                    offset=V(.36f*Mathf.Sin(t),.064f+.018f*Mathf.Sin(t*4),.26f*Mathf.Cos(t));
                    turn=-90+t*Mathf.Rad2Deg;
                    break;
                case 5:
                    offset=toy.localPosition-PlotCenter(i)+toy.localRotation*V(0,-.78f,0);
                    lean=-24*Mathf.Sin(2.5f*t);
                    turn=0;
                    break;
                case 6:
                    offset=V(.56f*wave,.347f-.105f*wave*wave,0);
                    turn=-86*Mathf.Clamp(4*Mathf.Cos(1.5f*t),-1,1);
                    break;
                case 7:
                    offset=V(.59f*wave,0,-.28f);
                    break;
            }
            pet.localPosition=PlotCenter(i)+offset;
            pet.localRotation=Quaternion.Euler(0,turn,0)*Quaternion.Euler(-lean,0,0)*
                Quaternion.Euler(0,residentSpecies[i]<4?0:180,0);
        }
    }
}
