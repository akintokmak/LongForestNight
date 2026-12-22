// Gecici kopru: V'nin komutlarini dosyadan okur. Is bitince silinecek.
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Compilation;

[InitializeOnLoad]
static class VKopru
{
    const string D = @"D:\AkinOs\scratch\kopru2\";
    static VKopru()
    {
        EditorApplication.update += Tik;
        CompilationPipeline.compilationStarted += _ => File.WriteAllText(D + "derleme.txt", "");
        CompilationPipeline.assemblyCompilationFinished += (a, m) =>
        { foreach (var x in m.Where(x => x.type == CompilerMessageType.Error)) File.AppendAllText(D + "derleme.txt", x.message + "\n"); };
        File.WriteAllText(D + "hazir.txt", DateTime.Now.ToString("HH:mm:ss"));
    }
    static void Tik()
    {
        if (!File.Exists(D + "komut.txt") || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        string k; try { k = File.ReadAllText(D + "komut.txt").Trim(); File.Delete(D + "komut.txt"); } catch { return; }
        string s;
        try
        {
            if (k == "refresh") { AssetDatabase.Refresh(); s = "refresh tamam"; }
            else
            {
                var p = k.Split('.');
                var t = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(p[0])).FirstOrDefault(x => x != null);
                s = t == null ? "TIP YOK " + p[0] : (t.GetMethod(p[1], (System.Reflection.BindingFlags)60).Invoke(null, null) ?? "tamam").ToString();
            }
        }
        catch (Exception e) { s = "HATA " + e; }
        File.WriteAllText(D + "sonuc.tmp", s); if (File.Exists(D + "sonuc.txt")) File.Delete(D + "sonuc.txt"); File.Move(D + "sonuc.tmp", D + "sonuc.txt");
    }
}
