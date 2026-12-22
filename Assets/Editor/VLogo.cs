using UnityEditor;
using UnityEngine;

// Oyun adı ve exe simgesi.
public static class VLogo
{
    public static string Kur()
    {
        const string yol = "Assets/Orman/Logo/Logo.png";
        AssetDatabase.ImportAsset(yol);
        var ti = (TextureImporter)AssetImporter.GetAtPath(yol);
        ti.textureType = TextureImporterType.Default; ti.alphaIsTransparency = true; ti.mipmapEnabled = false; ti.maxTextureSize = 1024; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.SaveAndReimport();
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(yol);
        PlayerSettings.productName = "Long Forest Night";
        PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { tex }, IconKind.Any);
        AssetDatabase.SaveAssets();
        return $"ad={PlayerSettings.productName} ikon={(PlayerSettings.GetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, IconKind.Any)[0] ? "tamam" : "yok")}";
    }
}
