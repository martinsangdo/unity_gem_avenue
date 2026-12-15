using UnityEngine;

public sealed partial class EggRaid
{
    // Extents include the route detours and a clear border for clamped shadow samples.
    static Rect ShadeBounds(int level)=>level switch
    {
        1=>new Rect(-32,-24,64,48),
        2=>new Rect(-44,-32,128,64),
        3=>new Rect(-12,-16,64,40),
        4=>new Rect(-18,-10,56,72),
        5=>new Rect(-8,-36,128,72),
        _=>new Rect(-32,-16,64,64)
    };

    void LightRegion(int level)
    {
        // One directional light. The shader interpolates between skylight and sunlit faces.
        (Vector3 sky,Vector3 key,float strength)=level switch
        {
            1=>(new Vector3(.54f,.60f,.76f),new Vector3(1.19f,1.12f,1.00f),.54f),
            2=>(new Vector3(.48f,.65f,.79f),new Vector3(1.16f,1.12f,1.03f),.51f),
            3=>(new Vector3(.47f,.62f,.67f),new Vector3(1.20f,1.13f,.96f),.48f),
            4=>(new Vector3(.53f,.59f,.78f),new Vector3(1.19f,1.10f,.98f),.54f),
            5=>(new Vector3(.70f,.48f,.57f),new Vector3(1.23f,1.04f,.90f),.54f),
            6=>(new Vector3(.57f,.61f,.71f),new Vector3(1.21f,1.10f,.94f),.38f),
            7=>(new Vector3(.46f,.60f,.81f),new Vector3(1.09f,1.08f,1.10f),.49f),
            _=>(new Vector3(.52f,.45f,.73f),new Vector3(.97f,1.09f,1.19f),.46f)
        };
        sun.shadowStrength=strength;
        Shader.SetGlobalVector("_SkyFill",sky);
        Shader.SetGlobalVector("_KeyLight",key);
        var area=ShadeBounds(level);
        Shader.SetGlobalVector("_ShadeUV",new Vector4(1/area.width,1/area.height,-area.x/area.width,-area.y/area.height));
        var shade=Resources.Load<Texture2D>("Shade/Region"+level);
        if(!Application.isEditor && shade && shade.isReadable) shade.Apply(false,true);
        Shader.SetGlobalTexture("_GroundShade",shade ? shade : Texture2D.blackTexture);
    }
}
