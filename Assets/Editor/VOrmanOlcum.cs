using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class VOrman
{
    // Sahneye ölçüm kamerası rotası + Düşük kalitenin Windows'ta açılması
    public static void OlcumKur()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman();
        try
        {
            var ts = MerkezAraziler(sc); var r = Rota(); var yy = YolYukseklik(ts, r, out _);
            foreach (var g in sc.GetRootGameObjects()) if (g.name == "OlcumRota") Object.DestroyImmediate(g);
            var go = new GameObject("OlcumRota"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, sc);
            var rt = go.AddComponent<RotaTakip>(); rt.noktalar = r.Select((p, i) => new Vector3(p.x, yy[i], p.y)).ToArray();
            var cam = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Camera>(true)).FirstOrDefault();
            sb.AppendLine($"kamera {(cam ? cam.name + " tag=" + cam.tag + " far=" + cam.farClipPlane + " bil=[" + string.Join(",", cam.GetComponents<Component>().Select(c => c.GetType().Name)) + "]" : "YOK")}");
            EditorSceneManager.SaveScene(sc);
            // kalite seviyeleri: Standalone dışlamasını kaldır
            var qa = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0];
            var so = new SerializedObject(qa); var arr = so.FindProperty("m_QualitySettings");
            for (int i = 0; i < arr.arraySize; i++)
            {
                var e = arr.GetArrayElementAtIndex(i); var ex = e.FindPropertyRelative("excludedTargetPlatforms");
                sb.AppendLine($"kalite {e.FindPropertyRelative("name").stringValue}: dislanan=[{string.Join(",", Enumerable.Range(0, ex.arraySize).Select(k => ex.GetArrayElementAtIndex(k).stringValue))}]");
                ex.ClearArray();
            }
            so.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssets();
            sb.AppendLine("tamam");
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
