using UnityEngine;

internal static class BakeStickers
{
    [UnityEditor.MenuItem("Sunegg/Bake UI stickers")]
    public static void Run()
    {
        var atlas=PocketArt.Bake();
        const string path="Assets/Resources/PocketStickers.png";
        System.IO.File.WriteAllBytes(path,atlas.EncodeToPNG());
        Object.DestroyImmediate(atlas);
        UnityEditor.AssetDatabase.ImportAsset(path);
        var importer=(UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path);
        importer.npotScale=UnityEditor.TextureImporterNPOTScale.None;
        importer.mipmapEnabled=true;
        importer.alphaIsTransparency=true;
        importer.wrapMode=TextureWrapMode.Clamp;
        importer.filterMode=FilterMode.Bilinear;
        importer.textureCompression=UnityEditor.TextureImporterCompression.Uncompressed;
        void Mobile(string platform,UnityEditor.TextureImporterFormat format)
        {
            var settings=importer.GetPlatformTextureSettings(platform);
            settings.overridden=true;
            settings.format=format;
            settings.maxTextureSize=1024;
            importer.SetPlatformTextureSettings(settings);
        }
        Mobile("Android",UnityEditor.TextureImporterFormat.ETC2_RGBA8);
        Mobile("iPhone",UnityEditor.TextureImporterFormat.ASTC_4x4);
        importer.SaveAndReimport();
    }
}
