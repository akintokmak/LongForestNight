using UnityEditor;
using UnityEditor.PackageManager;
public static class VPaket
{
    public static string Coz() { Client.Resolve(); return "resolve istendi"; }
    public static string GltfEkle()
    {
        var r = Client.Add("com.unity.cloud.gltfast"); while (!r.IsCompleted) System.Threading.Thread.Sleep(100);
        return r.Status == StatusCode.Success ? "eklendi " + r.Result.version : "HATA " + r.Error?.message;
    }
    public static string Liste()
    {
        var r = Client.List(true); while (!r.IsCompleted) System.Threading.Thread.Sleep(50);
        var sb = new System.Text.StringBuilder(); foreach (var p in r.Result) if (p.name.Contains("render-pipelines") || p.name.Contains("shadergraph") || p.name.Contains("visualeffect")) sb.Append(p.name + "@" + p.version + " ");
        return sb.ToString();
    }
}
