using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class VFener
{
    const string D = @"D:\AkinOs\scratch\kopru2\";
    public static string ModelOku()
    {
        var sb = new System.Text.StringBuilder();
        var go = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Orman/flashlight.glb");
        if (!go) return "model yuklenemedi: " + string.Join(",", AssetDatabase.LoadAllAssetsAtPath("Assets/Orman/flashlight.glb").Select(a => a.GetType().Name + ":" + a.name));
        var g = Object.Instantiate(go); g.transform.position = Vector3.zero; g.transform.rotation = Quaternion.identity;
        try
        {
            var rs = g.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            sb.AppendLine($"kok olcek={g.transform.localScale} sinir merkez={b.center:F3} boyut={b.size:F3}");
            foreach (var t in g.GetComponentsInChildren<Transform>()) sb.AppendLine($"  {t.name} lp={t.localPosition:F3} lr={t.localEulerAngles:F0} ls={t.localScale:F3}");
            foreach (var r in rs) { var mf = r.GetComponent<MeshFilter>(); sb.AppendLine($"  R {r.name} sinir={r.bounds.center:F3}/{r.bounds.size:F3} ucgen={(mf ? mf.sharedMesh.triangles.Length / 3 : 0)} mat={string.Join(",", r.sharedMaterials.Select(m => m ? m.name + "/" + m.shader.name : "-"))}"); }
            foreach (var l in g.GetComponentsInChildren<Light>()) sb.AppendLine("  isik " + l.name);
            foreach (var m in rs.SelectMany(r => r.sharedMaterials).Distinct()) foreach (var p in new[] { "baseColorTexture", "_BaseMap", "emissiveTexture", "_EmissionMap" }) if (m.HasProperty(p) && m.GetTexture(p)) { var tx = m.GetTexture(p); sb.AppendLine($"  doku {m.name}.{p} {tx.width}x{tx.height}"); }
        }
        finally { Object.DestroyImmediate(g); }
        return sb.ToString();
    }

    // glb'den düzgün prefab: lens +Z'ye bakar, merkez orijinde, boy 0.2 m
    public static string Prefab()
    {
        var go = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Orman/flashlight.glb");
        var kok = new GameObject("FenerModel"); var m = (GameObject)PrefabUtility.InstantiatePrefab(go); m.transform.SetParent(kok.transform, false);
        try
        {
            var mf = m.GetComponentInChildren<MeshFilter>(); var v = mf.sharedMesh.vertices.Select(x => kok.transform.InverseTransformPoint(mf.transform.TransformPoint(x))).ToArray();
            var c = Vector3.zero; foreach (var x in v) c += x; c /= v.Length;
            // PCA: güç yinelemesi ile en uzun eksen
            var e = Vector3.one.normalized;
            for (int it = 0; it < 50; it++) { var n = Vector3.zero; foreach (var x in v) { var d = x - c; n += d * Vector3.Dot(d, e); } e = n.normalized; }
            float mn = v.Min(x => Vector3.Dot(x - c, e)), mx = v.Max(x => Vector3.Dot(x - c, e)), L = mx - mn;
            // iki uçtaki yarıçap: geniş uç = kafa (lens)
            float R(bool ust) { var uc = v.Where(x => { float t = Vector3.Dot(x - c, e); return ust ? t > mx - L * .12f : t < mn + L * .12f; }).ToArray(); return uc.Max(x => Vector3.Cross(x - c, e).magnitude); }
            float ru = R(true), ra = R(false); if (ra > ru) e = -e;
            // uç merkezini eksen üzerine ortala
            m.transform.localRotation = Quaternion.FromToRotation(e, Vector3.forward) * m.transform.localRotation;
            var rs = m.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            float olc = .2f / Mathf.Max(b.size.x, b.size.y, b.size.z); m.transform.localScale *= olc;
            b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); m.transform.localPosition -= b.center;
            foreach (var r in rs) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            Directory.CreateDirectory("Assets/Orman/Fener");
            PrefabUtility.SaveAsPrefabAsset(kok, "Assets/Orman/Fener/FenerModel.prefab");
            b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            return $"eksen={e:F2} boy={L:F3} uc yaricap ust={ru:F3} alt={ra:F3}; prefab boyut={b.size:F3}";
        }
        finally { Object.DestroyImmediate(kok); }
    }
}
