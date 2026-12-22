using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class VUrp
{
    const string K = "Assets/Settings/";
    public static string Kur()
    {
        AssetDatabase.Refresh();
        if (!AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(K + "Orta_RPAsset.asset")) AssetDatabase.CopyAsset(K + "PC_RPAsset.asset", K + "Orta_RPAsset.asset");
        AssetDatabase.RenameAsset(K + "Mobile_RPAsset.asset", "Dusuk_RPAsset"); AssetDatabase.RenameAsset(K + "PC_RPAsset.asset", "Yuksek_RPAsset");
        var d = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(K + "Dusuk_RPAsset.asset");
        var o = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(K + "Orta_RPAsset.asset");
        var y = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(K + "Yuksek_RPAsset.asset");
        // Düşük: %70 çözünürlük, 1024 gölge, 40 m; Orta: %85, 2048, 70 m; Yüksek: %100, 2048, 120 m
        Ayarla(d, .7f, 1024, 40, 1); Ayarla(o, .85f, 2048, 70, 2); Ayarla(y, 1f, 2048, 120, 4);
        var qs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
        var dizi = qs.FindProperty("m_QualitySettings");
        while (dizi.arraySize < 3) dizi.InsertArrayElementAtIndex(dizi.arraySize - 1);
        while (dizi.arraySize > 3) dizi.DeleteArrayElementAtIndex(dizi.arraySize - 1);
        var adlar = new[] { "Dusuk", "Orta", "Yuksek" }; var a = new RenderPipelineAsset[] { d, o, y };
        for (int i = 0; i < 3; i++) { var e = dizi.GetArrayElementAtIndex(i); e.FindPropertyRelative("name").stringValue = adlar[i]; e.FindPropertyRelative("customRenderPipeline").objectReferenceValue = a[i]; }
        qs.FindProperty("m_CurrentQuality").intValue = 1;
        var vars = qs.FindProperty("m_PerPlatformDefaultQuality");
        for (int i = 0; i < vars.arraySize; i++) vars.GetArrayElementAtIndex(i).FindPropertyRelative("second").intValue = 1;
        qs.ApplyModifiedProperties();
        GraphicsSettings.defaultRenderPipeline = o;
        AssetDatabase.SaveAssets();
        return VHdrp.Durum();
    }
    static void Ayarla(UniversalRenderPipelineAsset a, float olcek, int golge, float mesafe, int kaskad)
    {
        a.renderScale = olcek; a.shadowDistance = mesafe; a.shadowCascadeCount = kaskad;
        var so = new SerializedObject(a); so.FindProperty("m_MainLightShadowmapResolution").intValue = golge; so.ApplyModifiedProperties();
        EditorUtility.SetDirty(a);
    }
    // Boş URP orman sahnesi: güneş, kamera, global volume
    public static string SahneKur()
    {
        var sc = UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.DefaultGameObjects, UnityEditor.SceneManagement.NewSceneMode.Single);
        var v = new GameObject("Global Volume").AddComponent<Volume>(); v.isGlobal = true;
        v.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/DefaultVolumeProfile.asset");
        var cam = Camera.main; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sc, "Assets/Scenes/Orman.unity");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Orman.unity", true) };
        return "orman sahnesi kuruldu";
    }
}
