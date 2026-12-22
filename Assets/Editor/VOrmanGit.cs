using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class VOrman
{
    // Sahne penceresini rotadaki bir noktaya götürür: git.txt = rota indeksi (ya da "camur")
    public static void Git()
    {
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < SceneManager.sceneCount; i++) { var s = SceneManager.GetSceneAt(i); sb.AppendLine($"acik {s.path} yuklu={s.isLoaded} kirli={s.isDirty}"); }
        var sc = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).FirstOrDefault(s => s.path == Hedef && s.isLoaded);
        if (!sc.IsValid()) { sb.AppendLine("Orman acik degil"); File.WriteAllText(D + "orman.txt", sb.ToString()); return; }
        var ts = MerkezAraziler(sc); var r = Rota(); var yy = YolYukseklik(ts, r, out int ci);
        string a = File.Exists(D + "git.txt") ? File.ReadAllText(D + "git.txt").Trim() : "0";
        int idx = a == "camur" ? ci - 10 : int.Parse(a); idx = Mathf.Clamp(idx, 0, r.Length - 2);
        int j = Mathf.Min(idx + 12, r.Length - 1);
        var poz = new Vector3(r[idx].x, yy[idx] + 2.2f, r[idx].y);
        var hedef = new Vector3(r[j].x, yy[j] + 1.2f, r[j].y);
        var sv = SceneView.lastActiveSceneView ?? SceneView.sceneViews.Cast<SceneView>().FirstOrDefault();
        if (sv == null) { sb.AppendLine("sahne penceresi yok"); File.WriteAllText(D + "orman.txt", sb.ToString()); return; }
        var rot = Quaternion.LookRotation(hedef - poz);
        sv.cameraSettings.nearClip = 0.1f;
        sv.LookAt(poz + rot * Vector3.forward * 2f, rot, 2f, false, true);
        sv.Repaint(); sv.Focus();
        sb.AppendLine($"gidildi indeks {idx} poz {poz}");
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
