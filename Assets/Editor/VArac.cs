using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static partial class VOrman
{
    const string AracGlb = "Assets/PickupModel/ford-f-150-raptor/source/Sketchfab_2026_11_09_21_07_40.glb";
    public static void AracIncele()
    {
        var sb = new System.Text.StringBuilder();
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(AracGlb);
        if (!go) { File.WriteAllText(D + "orman.txt", "model yok"); return; }
        var g = (GameObject)Object.Instantiate(go);
        try
        {
            var rs = g.GetComponentsInChildren<MeshRenderer>(true);
            var b = new Bounds(); bool ilk = true; foreach (var r in rs) { if (ilk) { b = r.bounds; ilk = false; } else b.Encapsulate(r.bounds); }
            sb.AppendLine($"kok olcek {g.transform.localScale} boyut {b.size} merkez {b.center} renderer {rs.Length}");
            int top = 0;
            foreach (var r in rs.OrderByDescending(r => r.GetComponent<MeshFilter>()?.sharedMesh ? r.GetComponent<MeshFilter>().sharedMesh.triangles.Length : 0))
            {
                var m = r.GetComponent<MeshFilter>()?.sharedMesh; int t = m ? m.triangles.Length / 3 : 0; top += t;
                sb.AppendLine($"{t,7} {Yol(r.transform)} mat={r.sharedMaterials.Length} b={r.bounds.center:F2}/{r.bounds.size:F2}");
            }
            sb.AppendLine("toplam ucgen " + top);
            foreach (var a in g.GetComponentsInChildren<Animation>(true)) foreach (AnimationState s in a) sb.AppendLine($"anim {Yol(a.transform)} {s.name} {s.length:F2}s");
            foreach (var a in g.GetComponentsInChildren<Animator>(true)) sb.AppendLine($"animator {Yol(a.transform)} {a.runtimeAnimatorController}");
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { Object.DestroyImmediate(g); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
