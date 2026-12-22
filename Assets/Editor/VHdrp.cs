using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class VHdrp
{
    static Type Tip(string ad) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(ad)).FirstOrDefault(t => t != null);
    // HDRP Wizard penceresini açar ve "Fix All" (HDRP kapsamı) çalıştırır
    public static string DuzeltHepsi()
    {
        var wt = Tip("UnityEditor.Rendering.HighDefinition.HDWizard");
        var w = EditorWindow.GetWindow(wt);
        var mod = Enum.ToObject(Tip("UnityEditor.Rendering.HighDefinition.InclusiveMode"), 1);
        wt.GetMethod("FixAllEntryInScope", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(w, new[] { mod });
        return "fix all kuyruga alindi";
    }
    public static string Kontrol()
    {
        var wt = Tip("UnityEditor.Rendering.HighDefinition.HDWizard"); var w = EditorWindow.GetWindow(wt);
        var f = wt.GetField("m_Entries", BindingFlags.Instance | BindingFlags.NonPublic) ?? wt.GetFields(BindingFlags.Instance | BindingFlags.NonPublic).FirstOrDefault(x => x.Name.ToLower().Contains("entries"));
        var p = f == null ? wt.GetProperty("entries", BindingFlags.Instance | BindingFlags.NonPublic) : null;
        var liste = (System.Collections.IEnumerable)(f != null ? f.GetValue(w) : p.GetValue(w));
        var sb = new System.Text.StringBuilder(); int iyi = 0, kotu = 0;
        foreach (var e in liste)
        {
            var et = e.GetType(); var scope = et.GetField("inclusiveScope").GetValue(e).ToString(); if (scope != "HDRP") continue;
            var chk = (Delegate)et.GetField("check").GetValue(e); if (chk == null) continue;
            var r = chk.DynamicInvoke().ToString(); if (r == "OK") iyi++; else { kotu++; sb.Append(et.GetField("configStyle").GetValue(e)?.GetType().GetField("label")?.GetValue(et.GetField("configStyle").GetValue(e)) + "=" + r + "; "); }
        }
        return $"hdrp kontrol iyi={iyi} kotu={kotu} {sb}";
    }
    public static string KaliteBagla()
    {
        var hd = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/HDRPDefaultResources/HDRenderPipelineAsset.asset");
        GraphicsSettings.defaultRenderPipeline = hd;
        int eski = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = hd; }
        QualitySettings.SetQualityLevel(QualitySettings.names.Length - 1, true);
        AssetDatabase.SaveAssets();
        foreach (var o in Resources.FindObjectsOfTypeAll<QualitySettings>()) EditorUtility.SetDirty(o);
        AssetDatabase.SaveAssets();
        return "baglandi " + Durum();
    }
    public static string SahneKur()
    {
        var t = AssetDatabase.LoadAssetAtPath<UnityEditor.SceneTemplate.SceneTemplateAsset>("Packages/com.unity.render-pipelines.high-definition/Editor/SceneTemplates/Outdoors/OutdoorsSceneTemplate.scenetemplate");
        if (t == null) return "sablon yok";
        var r = UnityEditor.SceneTemplate.SceneTemplateService.Instantiate(t, false, "Assets/Scenes/Orman.unity");
        var sc = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Orman.unity");
        var l = new System.Collections.Generic.List<EditorBuildSettingsScene> { new EditorBuildSettingsScene("Assets/Scenes/Orman.unity", true) };
        EditorBuildSettings.scenes = l.ToArray();
        var sb = new System.Text.StringBuilder("sahne: ");
        foreach (var g in sc.GetRootGameObjects()) sb.Append(g.name + " ");
        return sb.ToString();
    }
    public static string Goruntu()
    {
        var cam = Camera.main; if (!cam) return "kamera yok";
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt; cam.Render(); cam.Render(); cam.Render();
        RenderTexture.active = rt; var tx = new Texture2D(1280, 720, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); RenderTexture.active = null; cam.targetTexture = null;
        System.IO.File.WriteAllBytes(@"D:\AkinOs\scratch\kopru2\sahne.png", tx.EncodeToPNG()); rt.Release(); return "goruntu";
    }
    // Kalite seviyeleri: Düşük/Orta/Yüksek, demo'nun HDRP ayarlarıyla
    public static string KaliteKur()
    {
        const string K = "Assets/TerrainDemoScene_HDRP/Settings/HDRP/";
        var adlar = new[] { "Dusuk", "Orta", "Yuksek" };
        var dosya = new[] { "HDRP-LowQuality Pipeline Asset.asset", "HDRP-MediumQuality Pipeline Asset.asset", "HDRP-HighQuality Pipeline Asset.asset" };
        var qs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
        var dizi = qs.FindProperty("m_QualitySettings");
        while (dizi.arraySize < 3) dizi.InsertArrayElementAtIndex(dizi.arraySize - 1);
        while (dizi.arraySize > 3) dizi.DeleteArrayElementAtIndex(dizi.arraySize - 1);
        for (int i = 0; i < 3; i++)
        {
            var e = dizi.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("name").stringValue = adlar[i];
            var a = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(K + dosya[i]);
            if (a == null) return "YOK " + dosya[i];
            e.FindPropertyRelative("customRenderPipeline").objectReferenceValue = a;
        }
        qs.FindProperty("m_CurrentQuality").intValue = 2;
        var vars = qs.FindProperty("m_PerPlatformDefaultQuality");
        for (int i = 0; i < vars.arraySize; i++) vars.GetArrayElementAtIndex(i).FindPropertyRelative("second").intValue = 2;
        qs.ApplyModifiedProperties();
        GraphicsSettings.defaultRenderPipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(K + dosya[2]);
        AssetDatabase.SaveAssets();
        return Durum();
    }
    public static string Durum()
    {
        var sb = new System.Text.StringBuilder();
        sb.Append("graphics=" + (GraphicsSettings.defaultRenderPipeline ? GraphicsSettings.defaultRenderPipeline.name + ":" + GraphicsSettings.defaultRenderPipeline.GetType().Name : "YOK"));
        for (int i = 0; i < QualitySettings.names.Length; i++) { var a = QualitySettings.GetRenderPipelineAssetAt(i); sb.Append($" | q{i} {QualitySettings.names[i]}={(a ? a.name : "-")}"); }
        sb.Append(" | renk=" + PlayerSettings.colorSpace);
        sb.Append(" | aktif=" + (GraphicsSettings.currentRenderPipeline ? GraphicsSettings.currentRenderPipeline.GetType().Name : "builtin"));
        return sb.ToString();
    }
}
public static class VTemizle
{
    public static string HdrpSil()
    {
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
        var sb = new System.Text.StringBuilder();
        foreach (var p in new[] { "Assets/TerrainDemoScene_HDRP", "Assets/HDRPDefaultResources", "Assets/Scenes/Orman.unity", "Assets/Scenes/Orman" })
            sb.Append(p + "=" + UnityEditor.AssetDatabase.MoveAssetToTrash(p) + " ");
        return sb.ToString();
    }
    public static string UrpSil()
    {
        var sb = new System.Text.StringBuilder();
        foreach (var p in new[] { "Assets/Settings", "Assets/Scenes/SampleScene.unity" })
            sb.Append(p + "=" + UnityEditor.AssetDatabase.MoveAssetToTrash(p) + " ");
        return sb.ToString();
    }
}
