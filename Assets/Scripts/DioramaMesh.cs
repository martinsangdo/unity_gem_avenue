using System.Collections.Generic;
using UnityEngine;

// Each prop group shares one vertex-colored mesh, including its small details.
internal sealed class DioramaMesh
{
    readonly List<Vector3> vertices = new();
    readonly List<Color32> colors = new();
    readonly List<int> triangles = new();

    public static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    public static Color Ink(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out var c) ? c : Color.magenta;

    public void Block(Vector3 center, Vector3 size, Color color, Quaternion rotation = default)
    {
        if (rotation == default) rotation = Quaternion.identity;
        Vector3 Corner(float x, float y, float z) =>
            center + rotation * Vector3.Scale(size * .5f, V(x,y,z));

        void Side(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Face(a,b,c,color);
            Face(a,c,d,color);
        }

        var a = Corner(-1,-1,-1); var b = Corner(1,-1,-1);
        var c = Corner(1,1,-1);    var d = Corner(-1,1,-1);
        var e = Corner(-1,-1,1);   var f = Corner(1,-1,1);
        var g = Corner(1,1,1);     var h = Corner(-1,1,1);
        Side(a,d,c,b); Side(e,f,g,h);
        Side(a,e,h,d); Side(b,c,g,f);
        Side(d,h,g,c); Side(a,b,f,e);
    }

    public void Face(Vector3 a, Vector3 b, Vector3 c, Color tint)=>Face(a,b,c,tint,tint,tint);

    public void Face(Vector3 a,Vector3 b,Vector3 c,Color ca,Color cb,Color cc)
    {
        int i = vertices.Count;
        vertices.Add(a); vertices.Add(b); vertices.Add(c);
        colors.Add(ca); colors.Add(cb); colors.Add(cc);
        triangles.Add(i); triangles.Add(i+1); triangles.Add(i+2);
    }

    // Stacked elliptical rings can form cliffs, pointed ears, feathers or rounded bodies.
    public void Rings(Vector3 center, Vector3 size, float[] heights, float[] widths, int sides,
                      Color tint, Quaternion rotation = default)
    {
        if (rotation == default) rotation = Quaternion.identity;
        Vector3 Point(int layer, int side)
        {
            float a = (side + .5f) * 2 * Mathf.PI / sides;
            return center + rotation * Vector3.Scale(size, V(widths[layer]*Mathf.Cos(a), heights[layer], widths[layer]*Mathf.Sin(a)));
        }
        for (int j=0; j<heights.Length-1; j++)
        for (int i=0; i<sides; i++)
        {
            var a=Point(j,i); var b=Point(j,i+1); var c=Point(j+1,i); var d=Point(j+1,i+1);
            if(widths[j]>0) Face(a,c,b,tint);
            if(widths[j+1]>0) Face(b,c,d,tint);
        }
        for(int i=1;i<sides-1;i++)
        {
            int top=heights.Length-1;
            if(widths[0]>0) Face(Point(0,0),Point(0,i),Point(0,i+1),tint);
            if(widths[top]>0) Face(Point(top,0),Point(top,i+1),Point(top,i),tint);
        }
    }

    static readonly float[] RoundY={-1,-.72f,-.22f,.37f,.8f,1};
    static readonly float[] RoundR={0,.72f,1,.95f,.6f,0};
    static readonly float[] Ends={-1,1}, Cylinder={1,1}, Cone={1,0};

    public void Oval(Vector3 at, Vector3 radii, Color c, float tilt=0, int sides=12)
        => Rings(at,radii,RoundY,RoundR,sides,c,Quaternion.Euler(0,0,tilt));
    public void Disc(Vector3 at, Vector3 radii, Color c, int sides=24)
        => Rings(at,radii,Ends,Cylinder,sides,c);
    public void Point(Vector3 at, Vector3 radii, Color c, float tilt=0, int sides=8)
        => Rings(at,radii,Ends,Cone,sides,c,Quaternion.Euler(0,0,tilt));
    public void Beam(Vector3 a,Vector3 b,float radius,Color c,int sides=8)
        => Rings((a+b)*.5f,V(radius,(a-b).magnitude*.5f,radius),Ends,Cylinder,sides,c,Quaternion.FromToRotation(Vector3.up,b-a));

    public Transform Finish(string name, Material material, Transform parent)
    {
        var obj=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
        obj.transform.SetParent(parent,false);
        var mesh=new Mesh { name=name };
        if(vertices.Count>65535) mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(vertices); mesh.SetColors(colors); mesh.SetTriangles(triangles,0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        obj.GetComponent<MeshFilter>().sharedMesh=mesh;
        obj.AddComponent<DioramaMeshLifetime>().owned=mesh;
        obj.GetComponent<MeshRenderer>().sharedMaterial=material;
        return obj.transform;
    }
}
