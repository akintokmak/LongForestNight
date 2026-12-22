using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class VOrman
{
    // Rota üzerinden göz hizası ve kuşbakışı kareler
    public static void Cek()
    {
        var sb = new StringBuilder(); var sc = AcOrman(); var eskiAktif = SceneManager.GetActiveScene();
        GameObject go = null; RenderTexture rt = null;
        try
        {
            SceneManager.SetActiveScene(sc);
            var ts = MerkezAraziler(sc); var r = Rota(); var yy = YolYukseklik(ts, r, out int ci);
            foreach (var t in sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Terrain>())) t.Flush();
            go = new GameObject("VCekKamera"); SceneManager.MoveGameObjectToScene(go, sc);
            var cam = go.AddComponent<Camera>(); cam.fieldOfView = 60; cam.farClipPlane = 3000; cam.nearClipPlane = 0.1f;
            var ana = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Camera>()).FirstOrDefault(c => c != cam);
            if (ana) { var ek = ana.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); var ek2 = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); ek2.renderPostProcessing = true; }
            rt = new RenderTexture(1280, 720, 24); cam.targetTexture = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            void Kaydet(string ad)
            {
                for (int k = 0; k < 3; k++) cam.Render();
                RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply(); RenderTexture.active = null;
                File.WriteAllBytes(D + "cek_" + ad + ".png", tex.EncodeToPNG());
            }
            void Bak0(string ad, Vector2 g, float gy, Vector2 h, float hy) { go.transform.position = new Vector3(g.x, gy, g.y); go.transform.LookAt(new Vector3(h.x, hy, h.y)); Kaydet(ad); }
            void Goz(int i, string ad, float boy = 1.8f, int ileri = 12, float yan = 0)
            {
                i = Mathf.Clamp(i, 0, r.Length - 1); int j = Mathf.Clamp(i + ileri, 0, r.Length - 1);
                var yon = (r[j] - r[i]).normalized; var dik = new Vector2(-yon.y, yon.x);
                var p = r[i] + dik * yan;
                go.transform.position = new Vector3(p.x, yy[i] + boy, p.y);
                go.transform.LookAt(new Vector3(r[j].x, yy[j] + boy * 0.7f, r[j].y));
                Kaydet(ad);
            }
            var KK = KampNokta(); float ky = ZeminY(ts, KK);
            Bak0("0_kamp_gole", KK + new Vector2(8, -6), ky + 1.7f, new Vector2(-150, 380), ky - 3);
            Bak0("1_kamp_araca", KK + new Vector2(-10, 6), ky + 1.7f, r[3], ky + 0.5f);
            Goz(110, "2_orman", 1.8f, 12);
            Goz(ci - 18, "3_camura_yaklasim", 2.0f, 14);
            var cc = r[ci]; var ff = (r[ci + 3] - r[ci - 3]).normalized; var ss = new Vector2(ff.y, -ff.x);
            void Bak(string ad, Vector2 g, float gy, Vector2 h, float hy) { go.transform.position = new Vector3(g.x, gy, g.y); go.transform.LookAt(new Vector3(h.x, hy, h.y)); Kaydet(ad); }
            Bak("4_camurdan_vince", cc - ff * 2 - ss * 2, yy[ci] + 1.7f, cc + ff * 19 + ss * 8.5f, yy[ci] + 2.5f);
            Bak("5_camurdan_tas_obegine", cc + ff * 3 + ss * 2, yy[ci] + 1.7f, cc - ff * 15 - ss * 10, yy[ci] + 0.3f);
            Bak("6_tas_obegi_yakin", cc - ff * 9 - ss * 5, yy[ci] + 2.2f, cc - ff * 15 - ss * 10, yy[ci] - 0.2f);
            Bak("7_camur_alcak", cc - ff * 7 + ss * 2.5f, yy[ci] + 0.6f, cc + ff * 4, yy[ci] - 0.2f);
            Bak("8_camur_ustten", cc - ff * 35 - ss * 25, yy[ci] + 48, cc, yy[ci]);
            sb.AppendLine("tamam");
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally
        {
            if (go) Object.DestroyImmediate(go); if (rt) rt.Release();
            if (eskiAktif.IsValid() && eskiAktif.isLoaded) SceneManager.SetActiveScene(eskiAktif);
            File.WriteAllText(D + "orman.txt", sb.ToString());
        }
    }
}
