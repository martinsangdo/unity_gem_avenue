using System.Collections.Generic;
using UnityEngine;

// Each prop group shares one vertex-colored mesh, including its small details.
internal sealed class DioramaMesh
{
    readonly List<Vector3> vertices = new();
    readonly List<Color32> colors = new();
    readonly List<int> triangles = new();
    // Closed cross sections with a single vertex at each pole. Each section
    // can lean, scallop and change colour without a hard seam in its normals.
    public void Sculpt(int sides,int rows,System.Func<int,float,(Vector3 point,Color tint)> sample)
    {
        int previous=vertices.Count;
        for(int j=0;j<rows;j++)
        {
            int current=vertices.Count;
            bool tip=j==rows-1;
            for(int i=0;i<(j==0 || tip?1:sides);i++)
            {
                var v=sample(j,i*2*Mathf.PI/sides);
                Vertex(v.point,v.tint);
            }
            if(j>0)
            for(int i=0;i<sides;i++)
            {
                int next=(i+1)%sides;
                if(j>1) Triangle(previous+i,tip?current:current+i,previous+next);
                if(!tip) Triangle(j==1?previous:previous+next,current+i,current+next);
            }
            previous=current;
        }
    }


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

    // Only continuous surfaces share vertices. Keep leaves, caps and hard edges
    // separate so opposing faces never cancel each other's normals.
    Dictionary<Vector3,int> surface;
    int SurfaceVertex(Vector3 point,Color color)
    {
        surface??=new Dictionary<Vector3,int>();
        if(surface.TryGetValue(point,out int index)) return index;
        index=Vertex(point,color);
        surface.Add(point,index);
        return index;
    }

    public void SmoothFace(Vector3 a,Vector3 b,Vector3 c,Color color)
        => SmoothFace(a,b,c,color,color,color);

    public void SmoothFace(Vector3 a,Vector3 b,Vector3 c,Color ca,Color cb,Color cc)
        => Triangle(SurfaceVertex(a,ca),SurfaceVertex(b,cb),SurfaceVertex(c,cc));

    // Share side normals across each ring, with independent flat end caps.
    public void Rings(Vector3 center, Vector3 size, float[] heights, float[] widths, int sides,
                      Color tint, Quaternion rotation = default)
    {
        if(rotation==default) rotation=Quaternion.identity;
        int previous=0;
        for(int j=0;j<heights.Length;j++)
        {
            int start=vertices.Count;
            bool pole=widths[j]==0;
            for(int i=0;i<(pole?1:sides);i++)
            {
                float angle=(i+.5f)*2*Mathf.PI/sides;
                var unit=V(widths[j]*Mathf.Cos(angle),heights[j],widths[j]*Mathf.Sin(angle));
                Vertex(center+rotation*Vector3.Scale(size,unit),tint);
            }
            if(j>0)
            {
                bool lastPole=widths[j-1]==0;
                for(int i=0;i<sides;i++)
                {
                    int next=(i+1)%sides;
                    if(!lastPole) Triangle(previous+i,pole?start:start+i,previous+next);
                    if(!pole) Triangle(lastPole?previous:previous+next,start+i,start+next);
                }
            }
            if(!pole && (j==0 || j==heights.Length-1))
            {
                int cap=vertices.Count;
                for(int i=0;i<sides;i++) Vertex(vertices[start+i],tint);
                for(int i=1;i<sides-1;i++)
                {
                    if(j==0) Triangle(cap,cap+i,cap+i+1);
                    else Triangle(cap,cap+i+1,cap+i);
                }
            }
            previous=start;
        }
    }

    static readonly float[] RoundY={-1,-.924f,-.707f,-.383f,0,.383f,.707f,.924f,1};
    static readonly float[] RoundR={0,.383f,.707f,.924f,1,.924f,.707f,.383f,0};
    static readonly float[] SmallY={-1,-.809f,-.309f,.309f,.809f,1};
    static readonly float[] SmallR={0,.588f,.951f,.951f,.588f,0};
    static readonly float[] Ends={-1,1}, Cylinder={1,1}, Cone={1,0};

    int Vertex(Vector3 position, Color tint)
    {
        vertices.Add(position);
        colors.Add(tint);
        return vertices.Count-1;
    }

    void Triangle(int a,int b,int c)
    {
        triangles.Add(a); triangles.Add(b); triangles.Add(c);
    }

    // Share vertices around the seam and at both poles for smooth lighting.
    public void Oval(Vector3 at, Vector3 radii, Color c, float tilt=0, int sides=12)
    {
        bool detailed=sides>=12;
        Rings(at,radii,detailed?RoundY:SmallY,detailed?RoundR:SmallR,
            detailed?Mathf.Max(16,sides):Mathf.Max(8,sides),c,Quaternion.Euler(0,0,tilt));
    }

    // Hand-shaped sections from bottom to top. Offsetting the centreline lets a
    // chin, chest, or beak flow forward without a seam between separate shapes.
    public void Profile(Color tint, int sides, params (float y,float width,float depth,float z)[] sections)
    {
        int start=vertices.Count;
        foreach(var ring in sections)
        {
            for(int i=0;i<sides;i++)
            {
                float angle=i*2*Mathf.PI/sides;
                Vertex(V(Mathf.Cos(angle)*ring.width,ring.y,ring.z+Mathf.Sin(angle)*ring.depth),tint);
            }
        }
        int last=start+(sections.Length-1)*sides;
        for(int row=start;row<last;row+=sides)
        for(int i=0;i<sides;i++)
        {
            int a=row+i,b=row+(i+1)%sides;
            Triangle(a,a+sides,b);
            Triangle(b,a+sides,b+sides);
        }
        for(int i=1;i<sides-1;i++)
        {
            Triangle(start,start+i,start+i+1);
            Triangle(last,last+i+1,last+i);
        }
    }

    // Project a shared 4x4 grid per face onto a rounded inner box.
    public void SoftBox(Vector3 center,Vector3 size,Color tint,float radius,Quaternion rotation=default)
    {
        if(rotation==default) rotation=Quaternion.identity;
        var half=size*.5f;
        radius=Mathf.Min(radius,.95f*Mathf.Min(half.x,Mathf.Min(half.y,half.z)));
        var inner=half-Vector3.one*radius;
        var indices=new int[64];
        for(int z=0;z<4;z++)
        for(int y=0;y<4;y++)
        for(int x=0;x<4;x++)
        {
            var direction=V(x==0?-1:x==3?1:0,y==0?-1:y==3?1:0,z==0?-1:z==3?1:0);
            if(direction==Vector3.zero) continue;
            var corner=Vector3.Scale(inner,V(x<2?-1:1,y<2?-1:1,z<2?-1:1));
            indices[x+4*y+16*z]=Vertex(center+rotation*(corner+direction.normalized*radius),tint);
        }
        void Panel(int origin,int u,int v)
        {
            for(int i=0;i<3;i++)
            for(int j=0;j<3;j++)
            {
                int k=origin+i*u+j*v;
                Triangle(indices[k],indices[k+u],indices[k+u+v]);
                Triangle(indices[k],indices[k+u+v],indices[k+v]);
            }
        }
        Panel(0,4,1); Panel(48,1,4);
        Panel(0,1,16); Panel(12,16,1);
        Panel(0,16,4); Panel(3,4,16);
    }

    public void Disc(Vector3 at, Vector3 radii, Color c, int sides=24)
        => Rings(at,radii,Ends,Cylinder,sides,c);
    public void Point(Vector3 at, Vector3 radii, Color c, float tilt=0, int sides=8)
        => Rings(at,radii,Ends,Cone,sides,c,Quaternion.Euler(0,0,tilt));
    public void Beam(Vector3 a,Vector3 b,float radius,Color c,int sides=8)
        => Rings((a+b)*.5f,V(radius,(a-b).magnitude*.5f,radius),Ends,Cylinder,sides,c,Quaternion.FromToRotation(Vector3.up,b-a));

    // Glazed petal tiles taper up the dome. The turned-down lip projects
    // slightly beyond the eaves so it reads from underneath as well.
    public void DomeTiles(Vector3 eaves,float radius,float height,Color glaze,Color trim)
    {
        const int petals=12;
        for(int j=0;j<petals;j++)
        {
            var radial=V(Mathf.Cos(j*Mathf.PI/6),0,Mathf.Sin(j*Mathf.PI/6));
            var across=Vector3.Cross(Vector3.up,radial);
            var tint=Color.Lerp(glaze,trim,j%2==0?.16f:.035f);
            Sculpt(12,10,(row,a)=>{
                float t=row/9f;
                float arc=t*1.45f;
                float bulge=row==0 || row==9?0:Mathf.Pow(Mathf.Sin(t*Mathf.PI),.36f);
                float width=.343f*bulge*(1-t*.87f);
                float y=height*(Mathf.Sin(arc)-.09f*(1-t));
                float reach=radius*(1.085f*Mathf.Cos(arc)-.09f*t);
                var normal=radial*Mathf.Cos(arc)+Vector3.up*Mathf.Sin(arc);
                var point=eaves+radial*reach+Vector3.up*y+across*(radius*width*Mathf.Cos(a))
                    +normal*(radius*.087f*bulge*Mathf.Sin(a));
                return (point,Color.Lerp(tint,trim,.22f*Mathf.Pow(1-t,5)));
            });
        }
    }


    public Transform Finish(string name, Material material, Transform parent)
    {
        surface=null;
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
