using System.IO; using System.Linq; using UnityEditor; using UnityEngine;
public static partial class VOrman
{
    public static void AracMatListe()
    {
        var sb = new System.Text.StringBuilder(); var go = AssetDatabase.LoadAssetAtPath<GameObject>(AracPrefab);
        var kul = new System.Collections.Generic.Dictionary<Material, (int n, int tri, string ornek)>();
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
        {
            var m = r.GetComponent<MeshFilter>().sharedMesh; var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) { if (!mats[i]) continue; int t = m && i < m.subMeshCount ? (int)m.GetIndexCount(i) / 3 : 0; kul.TryGetValue(mats[i], out var v); kul[mats[i]] = (v.n + 1, v.tri + t, v.ornek ?? r.transform.parent?.name + "/" + r.name); }
        }
        foreach (var kv in kul.OrderByDescending(k => k.Value.tri))
        {
            var m = kv.Key; string tex(string p) => m.HasProperty(p) && m.GetTexture(p) ? m.GetTexture(p).name : "-";
            sb.AppendLine($"{kv.Value.tri,7} {m.name} sh={m.shader.name} renk={(m.HasProperty("baseColorFactor") ? m.GetColor("baseColorFactor").ToString() : m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString() : "?")} tex={tex("baseColorTexture")}{tex("_BaseMap")} metal={(m.HasProperty("metallicFactor") ? m.GetFloat("metallicFactor") : -1):F2} rough={(m.HasProperty("roughnessFactor") ? m.GetFloat("roughnessFactor") : -1):F2} alfa={(m.HasProperty("_Mode") ? m.GetFloat("_Mode") : -1)} kuyruk={m.renderQueue} ornek={kv.Value.ornek}");
        }
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static partial class VOrman
{
    public static void AracDoku()
    {
        var sb = new System.Text.StringBuilder(); var go = AssetDatabase.LoadAssetAtPath<GameObject>(AracPrefab); var gor = new System.Collections.Generic.HashSet<Texture>();
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true)) foreach (var m in r.sharedMaterials) { if (!m) continue; foreach (var p in m.GetTexturePropertyNames()) { var t = m.GetTexture(p); if (t && gor.Add(t)) sb.AppendLine($"{t.name} {t.width}x{t.height} mip={t.mipmapCount} filtre={t.filterMode} aniso={t.anisoLevel} yol={AssetDatabase.GetAssetPath(t)} ({m.name}.{p})"); } }
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static partial class VOrman
{
    public static void GlbMip()
    {
        var sb = new System.Text.StringBuilder(); var imp = AssetImporter.GetAtPath(AracGlb); sb.AppendLine("importer " + imp?.GetType().FullName);
        var so = new SerializedObject(imp); var it = so.GetIterator(); bool girdi = true;
        while (it.Next(girdi)) { girdi = true; if (it.propertyPath.ToLower().Contains("mip") || it.propertyPath.ToLower().Contains("aniso")) sb.AppendLine($"{it.propertyPath} {it.propertyType} {(it.propertyType == SerializedPropertyType.Boolean ? it.boolValue.ToString() : it.propertyType == SerializedPropertyType.Integer || it.propertyType == SerializedPropertyType.Enum ? it.intValue.ToString() : "")}"); }
        var p = so.FindProperty("importSettings.generateMipMaps");
        if (p != null) { p.boolValue = true; var a = so.FindProperty("importSettings.anisotropicFilterLevel"); if (a != null) a.intValue = 4; so.ApplyModifiedPropertiesWithoutUndo(); imp.SaveAndReimport(); sb.AppendLine("mip acildi, yeniden ice aktarildi"); }
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static partial class VOrman
{
    public static void CamBul()
    {
        var sb = new System.Text.StringBuilder(); var go = AssetDatabase.LoadAssetAtPath<GameObject>(AracPrefab); var gor = new System.Collections.Generic.HashSet<Material>();
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true)) foreach (var m in r.sharedMaterials) if (m && gor.Add(m))
        { var c = m.HasProperty("baseColorFactor") ? m.GetColor("baseColorFactor") : Color.clear; if (c.a < .99f || m.renderQueue > 2500 || m.name.ToLower().Contains("glass") || m.name.ToLower().Contains("cam") || m.name.ToLower().Contains("window")) sb.AppendLine($"{m.name} shader={m.shader.name} q={m.renderQueue} renk={c} kw={string.Join(" ", m.shaderKeywords)} yol={AssetDatabase.GetAssetPath(m)}"); }
        sb.AppendLine("always included: " + string.Join(", ", new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]).FindProperty("m_AlwaysIncludedShaders").arraySize));
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static partial class VOrman
{
    public static void AracCam()
    {
        var sb = new System.Text.StringBuilder(); const string k = "Assets/Orman/Arac/Malzeme/";
        Material Cam(string ad, Color c, float sm)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(k + ad + ".mat"); if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, k + ad + ".mat"); }
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_ZWrite", 0); m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_Cull", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000; m.SetOverrideTag("RenderType", "Transparent");
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", sm); m.SetFloat("_Metallic", 0); m.SetFloat("_EnvironmentReflections", 1); m.SetFloat("_SpecularHighlights", 1); EditorUtility.SetDirty(m); return m;
        }
        var cam = Cam("Cam", new Color(.05f, .07f, .08f, .32f), .95f); var gcam = Cam("GostergeCam", new Color(.1f, .1f, .1f, .06f), .9f);
        var kok = PrefabUtility.LoadPrefabContents(AracPrefab); int n = 0;
        try
        {
            foreach (var r in kok.GetComponentsInChildren<MeshRenderer>(true))
            {
                var ms = r.sharedMaterials; bool d = false;
                for (int i = 0; i < ms.Length; i++) { if (!ms[i]) continue; if (ms[i].name.StartsWith("glass")) { ms[i] = cam; d = true; } else if (ms[i].name.Contains("instrument glass")) { ms[i] = gcam; d = true; } }
                if (d) { r.sharedMaterials = ms; n++; }
            }
            PrefabUtility.SaveAsPrefabAsset(kok, AracPrefab); sb.AppendLine("cam degisen renderer " + n);
        }
        finally { PrefabUtility.UnloadPrefabContents(kok); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    public static void FarSilecekBul()
    {
        var sb = new System.Text.StringBuilder(); var kok = PrefabUtility.LoadPrefabContents(AracPrefab);
        try
        {
            foreach (var t in kok.GetComponentsInChildren<Transform>(true))
            {
                var n = t.name.ToLower(); var r = t.GetComponent<MeshRenderer>();
                bool isim = n.Contains("wip") || n.Contains("essui") || n.Contains("light") || n.Contains("lamp") || n.Contains("head") || n.Contains("tail");
                bool mat = r && r.sharedMaterials.Any(m => m && (m.name.ToLower().Contains("lamp") || m.name.ToLower().Contains("light") || m.name.ToLower().Contains("luces") || m.name.ToLower().Contains("wip")));
                if (isim || mat) { var b = r ? r.bounds : default; sb.AppendLine($"{t.name} ust={t.parent.name} {(r ? "merkez " + kok.transform.InverseTransformPoint(b.center).ToString("F2") + " boy " + b.size.ToString("F2") + " mat " + string.Join("|", r.sharedMaterials.Select(m => m ? m.name : "-")) : "")}"); }
            }
        }
        finally { PrefabUtility.UnloadPrefabContents(kok); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
