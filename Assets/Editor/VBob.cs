using System.IO; using System.Linq; using UnityEditor; using UnityEngine;
public static partial class VOrman
{
    const string BobPrefab = "Assets/FlipGameDev/BobCharacterFramework/Prefabs/ScenePlaced/Player.prefab";
    public static void BobIncele()
    {
        var sb = new System.Text.StringBuilder(); var go = AssetDatabase.LoadAssetAtPath<GameObject>(BobPrefab);
        void Dal(Transform t, int d) { if (d > 4) return; sb.AppendLine(new string(' ', d * 2) + t.name + (t.gameObject.activeSelf ? "" : " [kapali]") + " [" + string.Join(",", t.GetComponents<Component>().Select(c => c ? c.GetType().Name : "null").Where(n => n != "Transform")) + "]"); foreach (Transform c in t) Dal(c, d + 1); }
        Dal(go.transform, 0);
        foreach (var r in go.GetComponentsInChildren<Renderer>(true)) sb.AppendLine($"r {r.name} b={r.bounds.size:F2}");
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }
}
