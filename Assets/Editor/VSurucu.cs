using System.IO; using System.Linq; using UnityEditor; using UnityEditor.Animations; using UnityEngine;
public static partial class VOrman
{
    const string SurucuKlas = "Assets/DriveAnimation/";
    public static void SurucuAnimAyar()
    {
        var sb = new System.Text.StringBuilder();
        foreach (var ad in new[] { "Driving", "Entering Car", "Exiting Car" })
        {
            var yol = SurucuKlas + "Ch18_nonPBR@" + ad + ".fbx"; var mi = (ModelImporter)AssetImporter.GetAtPath(yol);
            mi.animationType = ModelImporterAnimationType.Human; mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; mi.materialImportMode = ModelImporterMaterialImportMode.None;
            var cl = mi.defaultClipAnimations; foreach (var c in cl) { c.loopTime = ad == "Driving"; c.lockRootRotation = true; c.lockRootHeightY = true; c.lockRootPositionXZ = true; c.keepOriginalOrientation = true; c.keepOriginalPositionY = true; c.keepOriginalPositionXZ = true; c.name = ad.Replace(" ", ""); }
            mi.clipAnimations = cl; mi.SaveAndReimport();
            var klip = AssetDatabase.LoadAllAssetsAtPath(yol).OfType<AnimationClip>().FirstOrDefault(k => !k.name.StartsWith("__preview"));
            sb.AppendLine($"{ad}: insan={mi.animationType} klip={klip?.name} {klip?.length:F2}s");
        }
        var kyol = "Assets/Orman/Arac/Surucu.controller"; AssetDatabase.DeleteAsset(kyol);
        var ac = AnimatorController.CreateAnimatorControllerAtPath(kyol);
        var surus = AssetDatabase.LoadAllAssetsAtPath(SurucuKlas + "Ch18_nonPBR@Driving.fbx").OfType<AnimationClip>().First(k => !k.name.StartsWith("__preview"));
        var sm = ac.layers[0].stateMachine; sm.AddState("Surus").motion = surus;
        sm.AddState("Binis").motion = AssetDatabase.LoadAllAssetsAtPath(SurucuKlas + "Ch18_nonPBR@Entering Car.fbx").OfType<AnimationClip>().First(k => !k.name.StartsWith("__preview"));
        sm.AddState("Inis").motion = AssetDatabase.LoadAllAssetsAtPath(SurucuKlas + "Ch18_nonPBR@Exiting Car.fbx").OfType<AnimationClip>().First(k => !k.name.StartsWith("__preview"));
        sm.defaultState = sm.states.First(x => x.state.name == "Surus").state;
        var ly = ac.layers; ly[0].iKPass = true; ac.layers = ly;
        sb.AppendLine("controller tamam");
        File.WriteAllText(D + "orman.txt", sb.ToString());
    }

    // Bob gövdesini sürücü koltuğuna yerleştir: kalça koltuğa, eller direksiyona yakın
    public static void SurucuYerlestir()
    {
        var sb = new System.Text.StringBuilder(); var kok = PrefabUtility.LoadPrefabContents(AracPrefab);
        try
        {
            var eski = kok.transform.Find("Surucu"); if (eski) Object.DestroyImmediate(eski.gameObject);
            var bobFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FlipGameDev/BobCharacterFramework/Art/Meshes/Bob.fbx");
            var s = (GameObject)PrefabUtility.InstantiatePrefab(bobFbx); PrefabUtility.UnpackPrefabInstance(s, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            s.name = "Surucu"; s.transform.SetParent(kok.transform, false);
            var an = s.GetComponent<Animator>() ?? s.AddComponent<Animator>(); an.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Orman/Arac/Surucu.controller"); an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            var surus = AssetDatabase.LoadAllAssetsAtPath(SurucuKlas + "Ch18_nonPBR@Driving.fbx").OfType<AnimationClip>().First(k => !k.name.StartsWith("__preview"));
            float olcek = 0.9f; s.transform.localScale = Vector3.one * olcek; s.transform.localRotation = Quaternion.identity; s.transform.localPosition = Vector3.zero;
            AnimationMode.StartAnimationMode(); AnimationMode.BeginSampling(); AnimationMode.SampleAnimationClip(s, surus, .5f); AnimationMode.EndSampling();
            Vector3 L(HumanBodyBones b) => kok.transform.InverseTransformPoint(an.GetBoneTransform(b).position);
            var kalca = L(HumanBodyBones.Hips); var sol = L(HumanBodyBones.LeftHand); var sag = L(HumanBodyBones.RightHand); var bas = L(HumanBodyBones.Head);
            AnimationMode.StopAnimationMode();
            sb.AppendLine($"ornek (kok 0): kalca {kalca:F2} sol el {sol:F2} sag el {sag:F2} bas {bas:F2}");
            var dir = kok.transform.Find("DireksiyonPivot").localPosition; var kabin = kok.transform.Find("KabinNokta").localPosition;
            // hedef: ellerin ortası direksiyonun 6 cm önünde-arkasında, baş kabin noktasının biraz altında
            var eller = (sol + sag) * .5f; var hedefEller = dir + new Vector3(0, -.02f, -.08f);
            var kay = hedefEller - eller; kay.y = (kabin.y - .08f) - bas.y;   // yükseklik başa göre
            s.transform.localPosition = kay;
            sb.AppendLine($"surucu konum {kay:F2} -> bas {bas + kay:F2} kabin {kabin:F2} kalca {kalca + kay:F2} eller {eller + kay:F2} direksiyon {dir:F2}");
            var kn = kok.transform.Find("KabinNokta"); kn.localPosition = bas + kay + new Vector3(0, .09f, -.02f); sb.AppendLine($"kabin nokta {kn.localPosition:F2}");
            // kabin içi hafif ışık (kabin kamerasında açılır)
            var ki = kok.transform.Find("KabinIsik") ?? new GameObject("KabinIsik").transform; ki.SetParent(kok.transform, false); ki.localPosition = new Vector3(0, 1.3f, -.6f);
            var li = ki.GetComponent<Light>(); if (!li) li = ki.gameObject.AddComponent<Light>(); li.type = LightType.Point; li.range = 2.2f; li.intensity = .06f; li.color = new Color(1f, .85f, .7f); li.shadows = LightShadows.None; li.enabled = false;
            // --- binme / inme kökleri: klip sonu/başı kalçası sürüş kalçasına otursun ---
            Vector3 Kalca(AnimationClip k, float zaman) { AnimationMode.StartAnimationMode(); AnimationMode.BeginSampling(); AnimationMode.SampleAnimationClip(s, k, zaman); AnimationMode.EndSampling(); var h = s.transform.InverseTransformPoint(an.GetBoneTransform(HumanBodyBones.Hips).position); AnimationMode.StopAnimationMode(); return Vector3.Scale(h, s.transform.localScale); }
            var surusK = Kalca(surus, .5f); var gir = SurucuKlip("Entering Car"); var cik = SurucuKlip("Exiting Car");
            var girSon = Kalca(gir, gir.length); var cikBas = Kalca(cik, 0);
            var surusKalcaArac = kay + surusK; var rot = Quaternion.Euler(0, 90, 0);
            var binisPoz = surusKalcaArac - rot * girSon; var inisPoz = surusKalcaArac - cikBas;
            sb.AppendLine($"surus kalca {surusKalcaArac:F2} binis kok {binisPoz:F2} inis kok {inisPoz:F2}");
            // kapı menteşesi
            var kapi = kok.GetComponentsInChildren<Transform>(true).First(x => x.name == "door_dside_f_28");
            var men = kapi.parent.name == "KapiMentese" ? kapi.parent : null;
            if (!men)
            {
                var kb = kapi.GetComponentInChildren<MeshRenderer>().bounds; var kc = kok.transform.InverseTransformPoint(kb.center);
                men = new GameObject("KapiMentese").transform; men.SetParent(kapi.parent, false); men.position = kok.transform.TransformPoint(new Vector3(kc.x + .05f, kc.y, kc.z + kb.extents.z - .06f)); men.rotation = kok.transform.rotation;
                kapi.SetParent(men, true);
            }
            // direksiyon el hedefleri (10:10 değil 9:15 civarı)
            var dpv = kok.transform.Find("DireksiyonPivot"); foreach (var c in dpv.Cast<Transform>().Where(c => c.name.StartsWith("El")).ToArray()) Object.DestroyImmediate(c.gameObject);
            var dg = dpv.GetComponentsInChildren<MeshRenderer>().Select(r => r.bounds).Aggregate((a, b2) => { a.Encapsulate(b2); return a; });
            float yr = 0; foreach (var r in dpv.GetComponentsInChildren<MeshFilter>()) foreach (var v in r.sharedMesh.vertices) { var lp = dpv.InverseTransformPoint(r.transform.TransformPoint(v)); yr = Mathf.Max(yr, Mathf.Abs(lp.x)); }
            sb.AppendLine($"direksiyon yaricap {yr:F3}");
            Transform Hedef(string ad, float isaret)
            {
                var h = new GameObject(ad).transform; h.SetParent(dpv, false); float a = 18 * Mathf.Deg2Rad, rr = yr * .93f;
                h.localPosition = new Vector3(isaret * rr * Mathf.Cos(a), rr * Mathf.Sin(a), -.03f);
                // avuç içi direksiyona, parmaklar öne: humanoid el için yaklaşık dönüş
                h.localRotation = Quaternion.LookRotation(Vector3.forward, Vector3.up) * Quaternion.Euler(0, 0, isaret * -90) * Quaternion.Euler(0, isaret * 90, 0);
                return h;
            }
            var solH = Hedef("ElSol", -1); var sagH = Hedef("ElSag", 1);
            Transform Dirsek(string ad, Vector3 p) { var d = kok.transform.Find(ad) ?? new GameObject(ad).transform; d.SetParent(kok.transform, false); d.localPosition = p; return d; }
            var sd = Dirsek("DirsekSol", new Vector3(kay.x - .38f, .45f, .30f)); var gd = Dirsek("DirsekSag", new Vector3(kay.x + .38f, .45f, .30f));
            var sa = s.AddComponent<SurucuAnim>(); sa.arac = kok.transform; sa.solHedef = solH; sa.sagHedef = sagH; sa.solDirsek = sd; sa.sagDirsek = gd; sa.kapi = men;
            sa.surusPoz = kay; sa.binisPoz = binisPoz; sa.inisPoz = inisPoz; sa.binisDon = 90; sa.binisOturY = binisPoz.y; sa.inisOturY = inisPoz.y;
            foreach (var r in s.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; }
            PrefabUtility.SaveAsPrefabAsset(kok, AracPrefab);
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { PrefabUtility.UnloadPrefabContents(kok); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    public static void KapiBul()
    {
        var sb = new System.Text.StringBuilder(); var kok = PrefabUtility.LoadPrefabContents(AracPrefab);
        try
        {
            foreach (var t in kok.GetComponentsInChildren<Transform>(true))
            {
                var r = t.GetComponent<MeshRenderer>(); string ad = t.name.ToLower();
                Bounds b = default; bool var = false; foreach (var rr in t.GetComponentsInChildren<MeshRenderer>(true)) { var lb = rr.bounds; if (!var) { b = lb; var = true; } else b.Encapsulate(lb); }
                if (!var) continue; var c = kok.transform.InverseTransformPoint(b.center);
                bool isim = ad.Contains("door") || ad.Contains("porte") || ad.Contains("puert") || ad.Contains("kapi");
                bool sol = r && c.x < -.7f && c.z > -.05f && c.z < 1.15f && c.y > -.1f && c.y < 1.35f && b.size.z < 1.3f && !t.IsChildOf(kok.GetComponentsInChildren<Transform>(true).First(x => x.name == "door_dside_f_28"));
                if (isim || (sol && t.childCount < 40)) sb.AppendLine($"{(isim ? "ISIM " : "")}{t.name} ust={t.parent?.name} cocuk={t.childCount} merkez={c:F2} boy={b.size:F2} tri={(r && t.GetComponent<MeshFilter>()?.sharedMesh ? t.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3 : 0)}");
            }
        }
        finally { PrefabUtility.UnloadPrefabContents(kok); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    static AnimationClip SurucuKlip(string ad) => AssetDatabase.LoadAllAssetsAtPath(SurucuKlas + "Ch18_nonPBR@" + ad + ".fbx").OfType<AnimationClip>().First(k => !k.name.StartsWith("__preview"));
    public static void KlipIncele()
    {
        var sb = new System.Text.StringBuilder(); var bob = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FlipGameDev/BobCharacterFramework/Art/Meshes/Bob.fbx")); bob.transform.localScale = Vector3.one * .9f;
        var an = bob.GetComponent<Animator>();
        try
        {
            AnimationMode.StartAnimationMode();
            foreach (var ad in new[] { "Driving", "Entering Car", "Exiting Car" })
            {
                var k = SurucuKlip(ad); sb.AppendLine($"== {ad} {k.length:F2}s");
                for (float f = 0; f <= 1.001f; f += .125f)
                {
                    AnimationMode.BeginSampling(); AnimationMode.SampleAnimationClip(bob, k, f * k.length); AnimationMode.EndSampling();
                    var h = an.GetBoneTransform(HumanBodyBones.Hips); var bas = an.GetBoneTransform(HumanBodyBones.Head).position; var sl = an.GetBoneTransform(HumanBodyBones.LeftHand).position; var sg = an.GetBoneTransform(HumanBodyBones.RightHand).position;
                    var ay = an.GetBoneTransform(HumanBodyBones.LeftFoot).position;
                    var ileri = Vector3.ProjectOnPlane(Vector3.Cross(an.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position - an.GetBoneTransform(HumanBodyBones.RightUpperLeg).position, Vector3.up), Vector3.up).normalized;
                    sb.AppendLine($"  {f:F3} kalca {h.position:F2} yon {ileri:F2} bas {bas:F2} solEl {sl:F2} sagEl {sg:F2} solAyak {ay:F2}");
                }
            }
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { AnimationMode.StopAnimationMode(); Object.DestroyImmediate(bob); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    public static void SekansCek()
    {
        var sb = new System.Text.StringBuilder(); var sc = AcOrman(); GameObject go = null; RenderTexture rt = null; var dosyalar = new System.Collections.Generic.List<string>();
        try
        {
            var arac = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AracKontrol>(true)).First().transform;
            var su = arac.Find("Surucu"); var sa = su.GetComponent<SurucuAnim>(); var an = su.GetComponent<Animator>(); su.gameObject.SetActive(true);
            var yerY = arac.InverseTransformPoint(arac.Find("BinmeNoktasi").position).y - .1f;
            var kapiIlk = sa.kapi.localRotation;
            go = new GameObject("VCek"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, sc); var cam = go.AddComponent<Camera>(); cam.nearClipPlane = .05f; cam.farClipPlane = 300; cam.fieldOfView = 50; go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            rt = new RenderTexture(640, 400, 24); cam.targetTexture = rt; var tex = new Texture2D(640, 400, TextureFormat.RGB24, false);
            float Ara(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
            void Kare(string ad, string klip, float t)
            {
                var k = SurucuKlip(klip); bool binis = klip == "Entering Car";
                AnimationMode.StartAnimationMode(); AnimationMode.BeginSampling(); AnimationMode.SampleAnimationClip(su.gameObject, k, t * k.length); AnimationMode.EndSampling();
                if (binis) { su.localRotation = Quaternion.Euler(0, sa.binisDon, 0); float w = Mathf.SmoothStep(0, 1, Ara(t, .36f, .6f)); su.localPosition = new Vector3(sa.binisPoz.x, Mathf.Lerp(yerY, sa.binisOturY, w), sa.binisPoz.z); float kd = t < sa.binisKapiKapaBas ? Ara(t, sa.binisKapiAcBas, sa.binisKapiAcSon) : 1 - Ara(t, sa.binisKapiKapaBas, sa.binisKapiKapaSon); sa.kapi.localRotation = kapiIlk * Quaternion.Euler(0, sa.kapiAci * Mathf.SmoothStep(0, 1, kd), 0); }
                else { su.localRotation = Quaternion.identity; float w = Mathf.SmoothStep(0, 1, Ara(t, .3f, .56f)); su.localPosition = new Vector3(sa.inisPoz.x, Mathf.Lerp(sa.inisOturY, yerY, w), sa.inisPoz.z); float kd = t < sa.inisKapiKapaBas ? Ara(t, sa.inisKapiAcBas, sa.inisKapiAcSon) : 1 - Ara(t, sa.inisKapiKapaBas, sa.inisKapiKapaSon); sa.kapi.localRotation = kapiIlk * Quaternion.Euler(0, sa.kapiAci * Mathf.SmoothStep(0, 1, kd), 0); }
                var p = arac.TransformPoint(new Vector3(-3.4f, 1.5f, 3.2f)); go.transform.SetPositionAndRotation(p, Quaternion.LookRotation(arac.TransformPoint(new Vector3(-1.1f, .55f, .1f)) - p));
                cam.Render(); cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 640, 400), 0, 0); tex.Apply(); RenderTexture.active = null; var f = D + "sekans_" + ad + ".png"; File.WriteAllBytes(f, tex.EncodeToPNG()); dosyalar.Add(f);
                AnimationMode.StopAnimationMode();
            }
            foreach (var t in new[] { 0f, .15f, .3f, .45f, .6f, .85f, 1f }) Kare($"b{t:F2}", "Entering Car", t);
            foreach (var t in new[] { 0f, .2f, .4f, .55f, .75f, 1f }) Kare($"i{t:F2}", "Exiting Car", t);
            // oturuş + IK yok: sürüş pozu yakın plan
            AnimationMode.StartAnimationMode(); AnimationMode.BeginSampling(); AnimationMode.SampleAnimationClip(su.gameObject, SurucuKlip("Driving"), 1); AnimationMode.EndSampling();
            su.localPosition = sa.surusPoz; su.localRotation = Quaternion.identity; sa.kapi.localRotation = kapiIlk * Quaternion.Euler(0, 62, 0);
            sb.AppendLine($"sahne el sol {arac.InverseTransformPoint(an.GetBoneTransform(HumanBodyBones.LeftHand).position):F2} sag {arac.InverseTransformPoint(an.GetBoneTransform(HumanBodyBones.RightHand).position):F2} kalca {arac.InverseTransformPoint(an.GetBoneTransform(HumanBodyBones.Hips).position):F2} culling={an.cullingMode} avatar={an.avatar?.name} ctrl={an.runtimeAnimatorController?.name}");
            var smr = su.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.name == "Body"); var bm = new Mesh(); smr.BakeMesh(bm); var vs = bm.vertices; float mx = vs.Max(v => Mathf.Abs(v.x)); sb.AppendLine($"body bake genislik {mx:F2} kemik upper_arm.L {arac.InverseTransformPoint(smr.bones.First(x => x.name == "forearm.L").position):F2}");
            var pp = arac.TransformPoint(new Vector3(-1.9f, 1.2f, .6f)); go.transform.SetPositionAndRotation(pp, Quaternion.LookRotation(arac.TransformPoint(new Vector3(-.45f, .75f, .5f)) - pp));
            cam.Render(); cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 640, 400), 0, 0); tex.Apply(); RenderTexture.active = null; File.WriteAllBytes(D + "sekans_z_surus.png", tex.EncodeToPNG());
            AnimationMode.StopAnimationMode();
            sa.kapi.localRotation = kapiIlk; su.localPosition = sa.surusPoz; su.localRotation = Quaternion.identity;
            sb.AppendLine("tamam " + dosyalar.Count);
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        finally { if (AnimationMode.InAnimationMode()) AnimationMode.StopAnimationMode(); if (go) Object.DestroyImmediate(go); if (rt) rt.Release(); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
public static partial class VOrman
{
    public static void BobKemik()
    {
        var sb = new System.Text.StringBuilder(); var bob = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FlipGameDev/BobCharacterFramework/Art/Meshes/Bob.fbx"));
        try
        {
            var an = bob.GetComponent<Animator>();
            foreach (var b in new[] { HumanBodyBones.LeftShoulder, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest }) { var t = an.GetBoneTransform(b); sb.AppendLine($"{b} -> {(t ? t.name + " ust=" + t.parent.name : "YOK")}"); }
            foreach (var r in bob.GetComponentsInChildren<SkinnedMeshRenderer>()) sb.AppendLine($"smr {r.name} kok={r.rootBone?.name} kemik={r.bones.Length}: {string.Join(",", r.bones.Where(x => x && x.name.ToLower().Contains("arm")).Select(x => x.name))}");
            sb.AppendLine("hiyerarsi kol: " + string.Join(" | ", bob.GetComponentsInChildren<Transform>().Where(x => x.name.ToLower().Contains("arm") || x.name.ToLower().Contains("shoulder") || x.name.ToLower().Contains("clav")).Select(x => x.name + "<" + x.parent.name)));
        }
        finally { Object.DestroyImmediate(bob); File.WriteAllText(D + "orman.txt", sb.ToString()); }
    }
}
