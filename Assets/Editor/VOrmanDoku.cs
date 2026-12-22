using System.Linq;
using System.IO;
using UnityEditor;
using UnityEngine;

public static partial class VOrman
{
    const string Dok = "Assets/Orman/Dokular/";

    // Poly Haven çamur dokularından URP arazi katmanı: diff + normal + maske (G=AO 1, B=yükseklik, A=1-pürüz)
    public static void CamurKatman()
    {
        var sb = new System.Text.StringBuilder();
        try
        {
            foreach (var (ad, katman, tile) in new[] { ("aerial_mud_1", "Camur_Izli", 7f), ("brown_mud_03", "Camur_Islak", 4f) })
            {
                string diff = Dok + ad + "_diff_2k.jpg", nor = Dok + ad + "_nor_gl_2k.jpg", rough = Dok + ad + "_rough_2k.jpg", disp = Dok + ad + "_disp_2k.jpg", mask = Dok + ad + "_maske.png";
                var ni = (TextureImporter)AssetImporter.GetAtPath(nor); if (ni.textureType != TextureImporterType.NormalMap) { ni.textureType = TextureImporterType.NormalMap; ni.SaveAndReimport(); }
                foreach (var p in new[] { rough, disp }) { var ti = (TextureImporter)AssetImporter.GetAtPath(p); if (!ti.isReadable || ti.sRGBTexture) { ti.isReadable = true; ti.sRGBTexture = false; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.SaveAndReimport(); } }
                var rt = AssetDatabase.LoadAssetAtPath<Texture2D>(rough); var dt = AssetDatabase.LoadAssetAtPath<Texture2D>(disp);
                int w = rt.width, h = rt.height; var rp = rt.GetPixels(); var dp = dt.width == w ? dt.GetPixels() : null;
                var m = new Texture2D(w, h, TextureFormat.RGBA32, false, true); var px = new Color[w * h];
                for (int i = 0; i < px.Length; i++) px[i] = new Color(0, 1, dp != null ? dp[i].r : 0.5f, 1 - rp[i].r);
                m.SetPixels(px); m.Apply(); File.WriteAllBytes(mask, m.EncodeToPNG()); Object.DestroyImmediate(m);
                AssetDatabase.ImportAsset(mask); var mi = (TextureImporter)AssetImporter.GetAtPath(mask); mi.sRGBTexture = false; mi.SaveAndReimport();
                string yol = "Assets/Orman/" + katman + ".terrainlayer";
                var tl = AssetDatabase.LoadAssetAtPath<TerrainLayer>(yol); bool yeni = tl == null; if (yeni) tl = new TerrainLayer();
                tl.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(diff);
                tl.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(nor); tl.normalScale = 1.2f;
                tl.maskMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(mask);
                tl.tileSize = new Vector2(tile, tile); tl.smoothness = 0.6f; tl.metallic = 0;
                tl.diffuseRemapMax = ad == "aerial_mud_1" ? new Vector4(1f, 0.78f, 0.55f, 1) : new Vector4(0.8f, 0.7f, 0.58f, 1);   // sıcak kahve, koyu
                tl.maskMapRemapMin = new Vector4(0, 0, 0, ad == "aerial_mud_1" ? 0.25f : 0.1f); tl.maskMapRemapMax = new Vector4(0, 1, 1, ad == "aerial_mud_1" ? 0.7f : 0.5f);
                if (yeni) AssetDatabase.CreateAsset(tl, yol); else EditorUtility.SetDirty(tl);
                sb.AppendLine($"{katman}: {w}x{h} maske, tile {tile}");
            }
            foreach (var p in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Orman/Kutuk" }).Select(AssetDatabase.GUIDToAssetPath)) { var ti = (TextureImporter)AssetImporter.GetAtPath(p); if (ti.maxTextureSize != 2048) { ti.maxTextureSize = 2048; ti.SaveAndReimport(); } }
            AssetDatabase.SaveAssets();
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
