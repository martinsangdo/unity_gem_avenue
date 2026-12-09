using UnityEngine;
using static DioramaMesh;

// Both pictures are built once. Each crossing changes the picture from its own hazard clock.
internal sealed class TrailSignal : MonoBehaviour
{
    Transform stop, walk, view;

    public static TrailSignal Create(string name, Material material, Transform map, Vector3 foot)
    {
        var sign=new GameObject(name).AddComponent<TrailSignal>();
        sign.transform.SetParent(map,false);
        sign.transform.localPosition=foot+Vector3.up*1.2f;
        var camera=map.root.GetComponentInChildren<Camera>();
        if(camera) sign.view=camera.transform;
        sign.stop=Picture(material,sign.transform,true);
        sign.walk=Picture(material,sign.transform,false);
        sign.Show(false);
        return sign;
    }

    static Transform Picture(Material material,Transform parent,bool wait)
    {
        var m=new DioramaMesh();
        // Draw each silhouette twice. The wider rear layer leaves a narrow rim around the symbol.
        Color rim=wait?Ink("782E21"):Ink("154D41");
        Color face=wait?Ink("FFE7C5"):Ink("EAFFE9");
        for(int layer=0;layer<2;layer++)
        {
            float edge=layer==0?.027f:0;
            float z=layer==0?0:-.105f;
            Color tint=layer==0?rim:face;
            if(wait)
            {
                m.Oval(V(.02f,-.09f,z),V(.25f+edge,.25f+edge,.035f),tint);
                for(int i=0;i<4;i++)
                {
                    float x=-.17f+i*.124f;
                    float tip=.39f-.065f*Mathf.Abs(i-1);
                    m.Beam(V(x,.015f,z),V(x,tip,z),.044f+edge,tint);
                    m.Oval(V(x,tip,z),V(.044f+edge,.044f+edge,.035f),tint);
                }
                m.Beam(V(-.15f,-.13f,z),V(-.34f,.075f,z),.066f+edge,tint);
            }
            else
            {
                for(int side=-1;side<=1;side+=2)
                {
                    Vector3 offset=V(side*.2f,side*.12f,z);
                    m.Oval(offset+V(0,.09f,0),V(.12f+edge,.19f+edge,.035f),tint,side*12);
                    m.Oval(offset+V(side*.05f,-.19f,0),V(.091f+edge,.075f+edge,.035f),tint);
                }
            }
        }
        return m.Finish(wait?"Wait hand":"Walk footprints",material,parent);
    }

    public void Show(bool clear)
    {
        if(stop.gameObject.activeSelf==clear) stop.gameObject.SetActive(!clear);
        if(walk.gameObject.activeSelf!=clear) walk.gameObject.SetActive(clear);
    }

    void LateUpdate()
    {
        if(view) transform.rotation=view.rotation;
    }
}
