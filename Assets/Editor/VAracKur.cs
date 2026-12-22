using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static partial class VOrman
{
    const string AracPrefab = "Assets/Orman/Arac/Raptor.prefab";

    static Bounds YerelSinir(Transform kok, Transform t)
    {
        var b = new Bounds(); bool ilk = true;
        foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true))
        {
            if (!mf.sharedMesh) continue; var mb = mf.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, ((i & 4) >> 1) - 1));
                var p = kok.InverseTransformPoint(mf.transform.TransformPoint(c));
                if (ilk) { b = new Bounds(p, Vector3.zero); ilk = false; } else b.Encapsulate(p);
            }
        }
        return b;
    }

    public static void AracYap()
    {
        var sb = new System.Text.StringBuilder();
        try
        {
            Directory.CreateDirectory("Assets/Orman/Arac");
            for (int si = 0; si < UnityEngine.SceneManagement.SceneManager.sceneCount; si++) foreach (var g in UnityEngine.SceneManagement.SceneManager.GetSceneAt(si).GetRootGameObjects().Where(g => g.name == "Raptor")) Object.DestroyImmediate(g);
            var kok = new GameObject("Raptor");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(AracGlb));
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "Model"; model.transform.SetParent(kok.transform, false); model.transform.localRotation = Quaternion.Euler(0, 180, 0);   // modelin önü -Z idi
            foreach (var a in model.GetComponentsInChildren<Animation>(true)) Object.DestroyImmediate(a);
            foreach (var a in model.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
            int sil = 0;
            foreach (var t in model.GetComponentsInChildren<Transform>(true).ToArray())
            {
                if (!t) continue; var n = t.name.ToLower();
                if (n == "engine_new" || n.StartsWith("siren") || n.StartsWith("radar")) { sil += t.GetComponentsInChildren<MeshFilter>(true).Sum(m => m.sharedMesh ? m.sharedMesh.triangles.Length / 3 : 0); Object.DestroyImmediate(t.gameObject); }
            }
            sb.AppendLine($"silinen ucgen {sil}");
            Transform Bul(string ad) => model.GetComponentsInChildren<Transform>(true).First(t => t.name == ad);
            // tekerler: renderer → üst düğümü (wheel_*) pivot altına
            var teker = new[] { ("Object_242.001", "OnSol", true), ("Object_245", "OnSag", true), ("Object_221", "ArkaSol", false), ("Object_248", "ArkaSag", false) };
            var tk = kok.AddComponent<AracKontrol>(); var liste = new System.Collections.Generic.List<AracKontrol.Teker>();
            var wcKok = new GameObject("TekerCarpisma").transform; wcKok.SetParent(kok.transform, false);
            float yaricap = 0;
            foreach (var (ad, isim, on) in teker)
            {
                var r = Bul(ad); var dugum = r.parent;
                var b = YerelSinir(kok.transform, r); float ry = Mathf.Max(b.extents.z, b.extents.y); yaricap = yaricap == 0 ? ry : Mathf.Min(yaricap, ry);
                var pv = new GameObject("Teker_" + isim).transform; pv.SetParent(kok.transform, false); pv.localPosition = b.center;
                dugum.SetParent(pv, true);
                var wgo = new GameObject("WC_" + isim); wgo.transform.SetParent(wcKok, false);
                var wc = wgo.AddComponent<WheelCollider>(); wc.suspensionDistance = .32f; wgo.transform.localPosition = b.center + Vector3.up * wc.suspensionDistance * .5f;
                liste.Add(new AracKontrol.Teker { c = wc, gorsel = pv, on = on });
                sb.AppendLine($"teker {isim} merkez {b.center:F2} boyut {b.size:F2}");
            }
            
            foreach (var t in liste)
            {
                var wc = t.c; wc.radius = yaricap; wc.mass = 45;
                var y = wc.suspensionSpring; y.spring = 60000; y.damper = 5500; y.targetPosition = .45f; wc.suspensionSpring = y;
                var f = wc.forwardFriction; f.stiffness = 1.3f; wc.forwardFriction = f; var s = wc.sidewaysFriction; s.stiffness = 1.4f; wc.sidewaysFriction = s;
            }
            tk.tekerler = liste.ToArray(); sb.AppendLine($"yaricap {yaricap:F2}");
            // direksiyon pivotu
            var dr = Bul("steeringwheel_35"); var db = YerelSinir(kok.transform, dr);
            var dpv = new GameObject("DireksiyonPivot").transform; dpv.SetParent(kok.transform, false); dpv.localPosition = db.center; dpv.localRotation = Quaternion.Euler(22, 0, 0);
            dr.SetParent(dpv, true); tk.direksiyon = dpv; sb.AppendLine($"direksiyon {db.center:F2}");
            // gövde çarpıştırıcıları
            var gb = YerelSinir(kok.transform, model.transform);
            sb.AppendLine($"govde {gb.center:F2} {gb.size:F2}");
            float alt = liste.Min(t => t.gorsel.localPosition.y) + .05f;   // teker merkezinin biraz üstü
            var c1 = kok.AddComponent<BoxCollider>(); c1.center = new Vector3(0, (alt + gb.min.y + 1.05f) * .5f + .2f, gb.center.z); c1.size = new Vector3(gb.size.x * .9f, 1.0f, gb.size.z * .97f);
            c1.center = new Vector3(0, alt + .5f, gb.center.z);
            var c2 = kok.AddComponent<BoxCollider>(); c2.center = new Vector3(0, alt + 1.4f, db.center.z - .55f); c2.size = new Vector3(gb.size.x * .82f, .85f, 2.5f);
            var rb = kok.GetComponent<Rigidbody>() ?? kok.AddComponent<Rigidbody>(); rb.mass = 2500; rb.linearDamping = .05f; rb.angularDamping = .3f; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            tk.agirlikMerkezi = new Vector3(0, alt + .15f, gb.center.z + .2f);
            // noktalar
            var kabin = new GameObject("KabinNokta").transform; kabin.SetParent(kok.transform, false); kabin.localPosition = db.center + new Vector3(0, .42f, -.5f);
            var bin = new GameObject("BinmeNoktasi").transform; bin.SetParent(kok.transform, false); bin.localPosition = new Vector3(db.center.x + 1.4f * Mathf.Sign(db.center.x), alt - yaricap + .1f, db.center.z - .4f);
            sb.AppendLine($"kabin {kabin.localPosition:F2} binme {bin.localPosition:F2}");
            AssetDatabase.DeleteAsset(AracPrefab);
            PrefabUtility.SaveAsPrefabAsset(kok, AracPrefab); Object.DestroyImmediate(kok);
            sb.AppendLine("prefab tamam");
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }

    public static void BaslangicKur()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman();
        var onceki = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); UnityEngine.SceneManagement.SceneManager.SetActiveScene(sc);
        try
        {
            foreach (var g in sc.GetRootGameObjects().Where(g => g.name == "Oyun")) Object.DestroyImmediate(g);
            var oyun = new GameObject("Oyun"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(oyun, sc);
            var ts = MerkezAraziler(sc); var r = Rota(); var yy = YolYukseklik(ts, r, out int ci); var K = KampNokta();
            // araç: rotanın 8. noktasında, yol yönünde
            var arac = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(AracPrefab), sc); arac.transform.SetParent(oyun.transform, true);
            var ak = arac.GetComponent<AracKontrol>(); float alt = ak.tekerler.Min(t => t.gorsel.localPosition.y) - ak.tekerler[0].c.radius;
            var ap = new Vector3(r[8].x, ZeminY(ts, r[8]) - alt + .05f, r[8].y); var ileri = new Vector3(r[13].x - r[8].x, 0, r[13].y - r[8].y).normalized;
            arac.transform.SetPositionAndRotation(ap, Quaternion.LookRotation(ileri));
            // Bob: kampta, göle bakıyor
            var bp = new Vector2(K.x - 4, K.y - 2); var bob = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(BobPrefab), sc); bob.transform.SetParent(oyun.transform, true);
            bob.transform.SetPositionAndRotation(new Vector3(bp.x, ZeminY(ts, bp) + .05f, bp.y), Quaternion.LookRotation(new Vector3(-123, 0, -29)));
            foreach (var c in bob.GetComponentsInChildren<Camera>(true)) { c.farClipPlane = 300; }
            { var so = new SerializedObject(bob.GetComponent("PlayerCameraModeModule")); so.FindProperty("startMode").enumValueIndex = 0; so.ApplyModifiedPropertiesWithoutUndo(); sb.AppendLine("bob mod " + so.FindProperty("startMode").enumNames[0]); }
            { var ui = bob.GetComponent("UiSpawnerModule") as Behaviour; if (ui) Object.DestroyImmediate(ui); } foreach (var dm in bob.GetComponentsInChildren<FlipGameDev.BobCharacterFramework.Dialogue.DialogueManager>(true)) Object.DestroyImmediate(dm);   // Bob konuşmasın
            // araç kamerası
            var kgo = new GameObject("AracKamera"); kgo.transform.SetParent(oyun.transform, false); kgo.tag = "MainCamera";
            var kam = kgo.AddComponent<Camera>(); kam.farClipPlane = 300; kam.nearClipPlane = .05f; kam.fieldOfView = 62; kgo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true; kgo.AddComponent<AudioListener>();
            var akam = kgo.AddComponent<AracKamera>(); akam.arac = arac.transform; akam.kabinNokta = arac.transform.Find("KabinNokta");
            kgo.transform.position = ap - ileri * 8 + Vector3.up * 3;
            // arayüz
            var cv = new GameObject("Arayuz"); cv.transform.SetParent(oyun.transform, false); var canvas = cv.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
            var cs = cv.AddComponent<UnityEngine.UI.CanvasScaler>(); cs.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080);
            var tgo = new GameObject("Ipucu"); tgo.transform.SetParent(cv.transform, false); var tx = tgo.AddComponent<TextMeshProUGUI>(); tx.fontSize = 34; tx.alignment = TextAlignmentOptions.Center; tx.color = new Color(1, 1, 1, .92f);
            tx.outlineWidth = .2f; tx.outlineColor = new Color32(0, 0, 0, 200);
            var rt = tx.rectTransform; rt.anchorMin = new Vector2(.5f, 0); rt.anchorMax = new Vector2(.5f, 0); rt.pivot = new Vector2(.5f, 0); rt.anchoredPosition = new Vector2(0, 90); rt.sizeDelta = new Vector2(900, 60);
            // akış
            var ag = new GameObject("OyunAkisi"); ag.transform.SetParent(oyun.transform, false); var oa = ag.AddComponent<OyunAkisi>();
            oa.oyuncu = bob; oa.arac = ak; oa.aracKamera = kam; oa.sahneKamerasi = sc.GetRootGameObjects().FirstOrDefault(g => g.name == "Main Camera"); oa.binmeNoktasi = arac.transform.Find("BinmeNoktasi"); oa.inmeNoktasi = oa.binmeNoktasi; oa.ipucu = tx;
            kgo.SetActive(false);
            var ga = new GameObject("GrafikAyar"); ga.transform.SetParent(oyun.transform, false); ga.AddComponent<GrafikAyar>();
            EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc);
            sb.AppendLine($"arac {ap:F1} yon {ileri:F2}, bob {bob.transform.position:F1}, kamp {K}");
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { if (onceki.IsValid()) UnityEngine.SceneManagement.SceneManager.SetActiveScene(onceki); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
