using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class VModel
{
    const string Yol = "Assets/PickupModel/ford-f-150-raptor/source/Sketchfab_2026_11_09_21_07_40.glb";
    const string Cikti = @"D:\AkinOs\scratch\kopru2\model.txt";
    public static string Incele()
    {
        AssetDatabase.ImportAsset(Yol, ImportAssetOptions.ForceSynchronousImport);
        var hepsi = AssetDatabase.LoadAllAssetsAtPath(Yol);
        var kok = AssetDatabase.LoadMainAssetAtPath(Yol) as GameObject;
        var sb = new StringBuilder();
        sb.AppendLine("alt varliklar: " + string.Join(", ", hepsi.GroupBy(a => a.GetType().Name).Select(g => g.Key + "=" + g.Count())));
        foreach (var c in hepsi.OfType<AnimationClip>()) sb.AppendLine($"ANIM {c.name} {c.length:F2}s legacy={c.legacy} egriler={AnimationUtility.GetCurveBindings(c).Length} hedefler={string.Join(",", AnimationUtility.GetCurveBindings(c).Select(b => b.path.Split('/').Last()).Distinct().Take(6))}");
        foreach (var t in hepsi.OfType<Texture2D>().OrderByDescending(t => t.width).Take(12)) sb.AppendLine($"DOKU {t.name} {t.width}x{t.height}");
        sb.AppendLine($"doku boyutlari: {string.Join(" ", hepsi.OfType<Texture2D>().GroupBy(t => t.width).OrderByDescending(g => g.Key).Select(g => g.Key + "px x" + g.Count()))}");
        if (kok == null) return sb.Append("KOK YOK").ToString();
        long top = 0;
        void Gez(Transform t, int d)
        {
            var mf = t.GetComponent<MeshFilter>(); var smr = t.GetComponent<SkinnedMeshRenderer>();
            var m = mf ? mf.sharedMesh : smr ? smr.sharedMesh : null;
            long tri = m ? m.triangles.LongLength / 3 : 0; top += tri;
            if (d <= 6) sb.AppendLine(new string(' ', d * 2) + t.name + (tri > 0 ? $" [{tri} ucgen]" : "") + (smr ? " (skinned)" : ""));
            foreach (Transform c in t) Gez(c, d + 1);
        }
        Gez(kok.transform, 0);
        var b = new Bounds(); bool ilk = true; foreach (var r in kok.GetComponentsInChildren<Renderer>()) { if (ilk) { b = r.bounds; ilk = false; } else b.Encapsulate(r.bounds); }
        sb.AppendLine($"TOPLAM ucgen={top} boyut={b.size} merkez={b.center} bilesen={string.Join(",", kok.GetComponents<Component>().Select(x => x.GetType().Name))}");
        System.IO.File.WriteAllText(Cikti, sb.ToString());
        return "yazildi " + top;
    }

    static void Cek(Camera sablon, Vector3 poz, Vector3 bak, float fov, string ad)
    {
        var c = Object.Instantiate(sablon.gameObject).GetComponent<Camera>(); c.transform.position = poz; c.transform.LookAt(bak); c.fieldOfView = fov; c.nearClipPlane = 0.02f;
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32); c.targetTexture = rt; for (int i = 0; i < 4; i++) c.Render();
        RenderTexture.active = rt; var tx = new Texture2D(1280, 720, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); RenderTexture.active = null;
        System.IO.File.WriteAllBytes(@"D:\AkinOs\scratch\kopru2\" + ad + ".png", tx.EncodeToPNG()); rt.Release(); Object.DestroyImmediate(c.gameObject);
    }
    public static string BobResim()
    {
        var p = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FlipGameDev/BobCharacterFramework/Art/Meshes/Bob.fbx");
        var g = (GameObject)PrefabUtility.InstantiatePrefab(p); g.transform.position = new Vector3(3.2f, 0, 0); g.transform.rotation = Quaternion.Euler(0, -90, 0);
        var arac = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadMainAssetAtPath(Yol)); arac.transform.position = new Vector3(0, 0.6f, 0);
        var b = new Bounds(g.transform.position, Vector3.zero); foreach (var r in g.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
        var mats = string.Join(",", g.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).Where(m => m).Select(m => m.shader.name).Distinct());
        Cek(Camera.main, new Vector3(7.5f, 1.6f, 6f), new Vector3(1.5f, 0.9f, 0), 40, "bob_arac");
        Cek(Camera.main, b.center + new Vector3(-0.4f, 0.3f, 2.2f) + Vector3.left * 0, b.center + Vector3.up * 0.3f, 35, "bob_yakin");
        Object.DestroyImmediate(g); Object.DestroyImmediate(arac);
        return $"bob boy={b.size.y:F2} shader={mats}";
    }
    public static string Resim()
    {
        var kok = AssetDatabase.LoadMainAssetAtPath(Yol) as GameObject;
        var geo = GameObject.Find("Geometry"); if (geo) geo.SetActive(false);
        var g = (GameObject)PrefabUtility.InstantiatePrefab(kok); g.transform.position = new Vector3(0, 0.6f, 0);
        var sb = new StringBuilder();
        foreach (var r in g.GetComponentsInChildren<Renderer>()) { var n = r.transform.parent ? r.transform.parent.name : r.name; if (n.Contains("wheel") || n.Contains("steering") || n.Contains("pulme") || r.name == "pulme" || r.name == "vitesse" || n.Contains("seat")) sb.Append($"{n}/{r.name}@{r.bounds.center.ToString("F2")} "); }
        var b = new Bounds(g.transform.position, Vector3.zero); foreach (var r in g.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
        var cam = Camera.main;
        var m = b.center;
        Cek(cam, m + new Vector3(4.5f, 1.2f, 6.5f), m, 40, "arac_on");
        Cek(cam, m + new Vector3(-8.5f, 0.6f, 0), m, 40, "arac_yan");
        Cek(cam, m + new Vector3(-3.5f, 2.2f, -6f), m, 40, "arac_arka");
        // sürücü gözü: tahmini (sol koltuk); direksiyon konumuna göre aşağıda yazdırılır
        var dir = g.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name.StartsWith("steeringwheel"));
        if (dir) { var dr = dir.GetComponentsInChildren<Renderer>(); var db = dr[0].bounds; foreach (var r in dr) db.Encapsulate(r.bounds); sb.Append(" DIREKSIYON=" + db.center.ToString("F2"));
            var goz = new Vector3(db.center.x, db.center.y + 0.42f, db.center.z + 0.62f);   // önü -Z: sürücü direksiyonun arkasında (+Z)
            Cek(cam, goz, goz + new Vector3(0, -0.18f, -1f), 70, "arac_ic");
            Cek(cam, goz + new Vector3(-0.1f, 0, 0), goz + new Vector3(-1f, -0.3f, -0.6f), 70, "arac_ic2");
            sb.Append(" GOZ=" + goz.ToString("F2")); }
        sb.Append(" BOUNDS=" + b.center.ToString("F2") + "/" + b.size.ToString("F2"));
        Object.DestroyImmediate(g); if (geo) geo.SetActive(true);
        return sb.ToString();
    }
}
public static class VSahne
{
    public static string Aktif()
    {
        var s = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
        var sb = new System.Text.StringBuilder(s.path + " kokler: ");
        foreach (var g in s.GetRootGameObjects()) sb.Append(g.name + " ");
        // pembe (shader hatalı) malzemeler
        var kotu = new System.Collections.Generic.HashSet<string>();
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) foreach (var m in r.sharedMaterials) if (m && (m.shader == null || m.shader.name.Contains("InternalErrorShader") || !m.shader.isSupported || m.shader.name.StartsWith("Universal") || m.shader.name.StartsWith("Standard"))) kotu.Add(r.name + ":" + m.shader?.name);
        sb.Append(" | KOTU: " + string.Join(", ", kotu.Take(15)));
        return sb.ToString();
    }
}
