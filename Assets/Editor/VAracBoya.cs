using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class VAracBoya
{
    const string D = @"D:\AkinOs\scratch\kopru2\";
    public static void Listele()
    {
        var sb = new StringBuilder();
        var go = PrefabUtility.LoadPrefabContents("Assets/Orman/Arac/Raptor.prefab");
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var mf = r.GetComponent<MeshFilter>(); var mesh = mf ? mf.sharedMesh : (r as SkinnedMeshRenderer)?.sharedMesh;
            for (int i = 0; i < r.sharedMaterials.Length; i++)
            {
                var m = r.sharedMaterials[i]; if (!m) continue;
                var c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.clear; var tx = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null;
                sb.AppendLine($"{r.name}#{i} mat={m.name} renk={c} doku={(tx ? tx.name : "-")} ucgen={(mesh && i < mesh.subMeshCount ? mesh.GetSubMesh(i).indexCount / 3 : 0)} boyut={r.bounds.size}");
            }
        }
        PrefabUtility.UnloadPrefabContents(go);
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
public static class VAracBoya2
{
    const string D = @"D:\AkinOs\scratch\kopru2\";
    static readonly string[] Aday = { "PAİNT HUH", "b55.004", "crome.011", "chrome", "dinghyblack.012", "bw00a.002" };
    static readonly Color[] Renk = { Color.magenta, Color.cyan, Color.yellow, Color.green, Color.red, Color.blue };
    public static void Bak()
    {
        var sb = new StringBuilder();
        var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
        var kaynak = Object.FindObjectsByType<AracIsik>(FindObjectsInactive.Include, FindObjectsSortMode.None).First().gameObject;
        var go = Object.Instantiate(kaynak); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene); go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity;
        bool boya = File.Exists(D + "boya_renkli.txt");
        foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false;
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
            {
                if (!ms[i]) continue; int k = System.Array.IndexOf(Aday, ms[i].name); if (k < 0) continue;
                if (!sb.ToString().Contains(ms[i].name)) sb.AppendLine($"{ms[i].name} shader={ms[i].shader.name} props={string.Join(",", Enumerable.Range(0, ms[i].shader.GetPropertyCount()).Select(j => ms[i].shader.GetPropertyName(j)).Take(12))}");
                if (File.Exists(D + "boya_onizle.txt")) { if (ms[i].name == "b55.004") { var kopya = new Material(ms[i]); sb.AppendLine("b55 renk=" + ms[i].GetColor("baseColorFactor") + " doku=" + (ms[i].GetTexture("baseColorTexture") ? ms[i].GetTexture("baseColorTexture").name : "-")); kopya.SetColor("baseColorFactor", new Color(.07f, .075f, .08f)); ms[i] = kopya; } continue; }
                if (boya) { var u = new Material(Shader.Find("Universal Render Pipeline/Unlit")); u.SetColor("_BaseColor", Renk[k]); ms[i] = u; }
            }
            r.sharedMaterials = ms;
        }
        var lg = new GameObject("I"); SceneManagerMove(lg, scene); var l = lg.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 2; lg.transform.rotation = Quaternion.Euler(40, 30, 0);
        var cg = new GameObject("K"); SceneManagerMove(cg, scene); var cam = cg.AddComponent<Camera>(); cam.scene = scene; cam.backgroundColor = Color.gray; cam.clearFlags = CameraClearFlags.SolidColor; cam.fieldOfView = 35;
        var rt = new RenderTexture(1200, 800, 24); cam.targetTexture = rt; var tex = new Texture2D(1200, 800, TextureFormat.RGB24, false);
        var b = new Bounds(go.transform.position, Vector3.zero); foreach (var r in go.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
        var f = go.transform.forward; int n = 0;
        foreach (var yon in new[] { f, -f, go.transform.right })
        {
            cg.transform.position = b.center + yon * 5.2f + Vector3.up * 0.4f; cg.transform.LookAt(b.center);
            cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1200, 800), 0, 0); tex.Apply(); RenderTexture.active = null;
            File.WriteAllBytes(D + $"boya_{n++}.png", tex.EncodeToPNG());
        }
        UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
    static void SceneManagerMove(GameObject g, UnityEngine.SceneManagement.Scene s) => UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(g, s);
}
public static class VAracBoya3
{
    public static void Incele()
    {
        var sb = new StringBuilder();
        var kaynak = Object.FindObjectsByType<AracIsik>(FindObjectsInactive.Include, FindObjectsSortMode.None).First().gameObject;
        foreach (var r in kaynak.GetComponentsInChildren<Renderer>(true))
            foreach (var m in r.sharedMaterials)
                if (m && (m.name.StartsWith("b55") || m.name.StartsWith("PA")))
                    sb.AppendLine($"{r.name} {m.name} yol={AssetDatabase.GetAssetPath(m)} renk={m.GetColor("baseColorFactor")} blok={r.HasPropertyBlock()}");
        sb.AppendLine(string.Join(",", kaynak.GetComponentsInChildren<MonoBehaviour>(true).Select(x => x.GetType().Name).Distinct()));
        File.WriteAllText(@"D:\AkinOs\scratch\kopru2\orman.txt", sb.ToString());
    }
}
public static class VAracBoya4
{
    // b55 (ızgara çerçevesi, tamponlar, ön FORD) gövde boyasından ayrılır, koyu trim listesine geçer
    public static void TrimAyir()
    {
        var sb = new StringBuilder();
        var b55 = AssetDatabase.LoadAssetAtPath<Material>("Assets/Orman/Arac/Malzeme/b55.004.mat");
        void Ayarla(AracRenk ar, string nerede)
        {
            var eski = ar.boyaMalzemeleri ?? new Material[0];
            sb.AppendLine($"{nerede} once boya=[{string.Join(",", eski.Select(m => m ? m.name : "-"))}] renk={ar.govdeRengi}");
            ar.boyaMalzemeleri = eski.Where(m => m != b55).ToArray(); ar.trimMalzemeleri = new[] { b55 };
            EditorUtility.SetDirty(ar); ar.Uygula();
        }
        var go = PrefabUtility.LoadPrefabContents("Assets/Orman/Arac/Raptor.prefab");
        Ayarla(go.GetComponent<AracRenk>(), "prefab"); PrefabUtility.SaveAsPrefabAsset(go, "Assets/Orman/Arac/Raptor.prefab"); PrefabUtility.UnloadPrefabContents(go);
        foreach (var ar in Object.FindObjectsByType<AracRenk>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { Ayarla(ar, "sahne"); PrefabUtility.RecordPrefabInstancePropertyModifications(ar); }
        UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes(); AssetDatabase.SaveAssets();
        File.WriteAllText(@"D:\AkinOs\scratch\kopru2\orman.txt", sb.ToString());
    }
}
