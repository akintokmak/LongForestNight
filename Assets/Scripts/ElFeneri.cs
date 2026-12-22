using UnityEngine;
using UnityEngine.InputSystem;

// El feneri: aracın yolcu koltuğunda durur, araçtayken G ile alınır. G ile ele al / kaldır, F ile aç / kapa.
// Eldeyken sağda, bakılan yöne gecikmeli döner (el sallantısı).
public class ElFeneri : MonoBehaviour
{
    public Transform kamera;
    public AudioClip klik;
    public Vector3 elKonum = new Vector3(.2f, -.19f, .42f);
    public float yogunluk = 170, menzil = 40, aci = 45, takip = 14;
    public bool alindi, elde, acik;
    public Transform yerdeki;              // araçta duran fener
    public GameObject modelPrefab;         // Assets/Orman/Fener/FenerModel.prefab (lens +Z)
    [Header("Araçta dururken dikkat çekme")] [Range(0, 1)] public float vurgu;   // 0 sakin ışıltı, 1 nefes alır gibi parlar (çamura saplanınca)
    public float isiltiTaban = .15f, isiltiTepe = 1.4f;
    Light isilti; float vurguYumusak;
    public Light Isik => isik && isik.enabled && elde && acik ? isik : null;
    Transform tutucu; Light isik; Renderer cam; AudioSource ses; Quaternion yon;

    Renderer ModelYap(Transform ust)
    {
        if (modelPrefab)
        {
            var m = Instantiate(modelPrefab, ust, false); m.name = "Model";
            foreach (var c in m.GetComponentsInChildren<Collider>()) Destroy(c);
            foreach (var r in m.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // lens önünde küçük ışıyan disk (açıkken parlar)
            var d = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(d.GetComponent<Collider>()); d.transform.SetParent(ust, false);
            d.transform.localPosition = new Vector3(0, 0, .101f); d.transform.localRotation = Quaternion.Euler(90, 0, 0); d.transform.localScale = new Vector3(.034f, .0008f, .034f);
            var dr = d.GetComponent<Renderer>(); dr.material = new Material(Shader.Find("Universal Render Pipeline/Unlit")); dr.material.SetColor("_BaseColor", new Color(0, 0, 0, 1)); dr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            dr.enabled = false; return dr;
        }
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        Transform Parca(PrimitiveType t, Vector3 p, Vector3 o, Color c, float sm)
        {
            var g = GameObject.CreatePrimitive(t); Object.Destroy(g.GetComponent<Collider>()); g.transform.SetParent(ust, false);
            g.transform.localPosition = p; g.transform.localRotation = Quaternion.Euler(90, 0, 0); g.transform.localScale = o;
            var r = g.GetComponent<Renderer>(); r.material = new Material(lit); r.material.SetColor("_BaseColor", c); r.material.SetFloat("_Smoothness", sm); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g.transform;
        }
        Parca(PrimitiveType.Cylinder, new Vector3(0, 0, -.06f), new Vector3(.035f, .09f, .035f), new Color(.08f, .08f, .09f), .35f);
        Parca(PrimitiveType.Cylinder, new Vector3(0, 0, .05f), new Vector3(.05f, .025f, .05f), new Color(.12f, .12f, .13f), .6f);
        var lens = Parca(PrimitiveType.Cylinder, new Vector3(0, 0, .076f), new Vector3(.042f, .002f, .042f), Color.white, .9f);
        var r2 = lens.GetComponent<Renderer>(); r2.material.EnableKeyword("_EMISSION"); r2.material.SetColor("_EmissionColor", Color.black); return r2;
    }

    // fener aracın sağ yolcu koltuğunda durur (araçla birlikte hareket eder)
    public void KoltugaKoy(Transform arac, Vector3 yerel) => KoltugaKoy(arac, yerel, new Vector3(0, -35, 90));
    public void KoltugaKoy(Transform arac, Vector3 yerel, Vector3 aci)
    {
        if (yerdeki) Destroy(yerdeki.gameObject);
        yerdeki = new GameObject("FenerKoltukta").transform; yerdeki.SetParent(arac, false); yerdeki.localPosition = yerel; yerdeki.localRotation = Quaternion.Euler(aci);
        ModelYap(yerdeki); if (!modelPrefab) yerdeki.localScale = Vector3.one * 1.3f;
        // girintide sarımsı ışıltı: fenerin "orada bir şey var" dedirtmesi
        var ig = new GameObject("Isilti"); ig.transform.SetParent(yerdeki, false); ig.transform.localPosition = new Vector3(0, .06f, 0);
        isilti = ig.AddComponent<Light>(); isilti.type = LightType.Point; isilti.color = new Color(1f, .78f, .42f); isilti.range = .55f; isilti.shadows = LightShadows.None; isilti.renderMode = LightRenderMode.ForcePixel; isilti.intensity = isiltiTaban;
    }

    public void Kur(Transform k)
    {
        kamera = k; if (tutucu) Destroy(tutucu.gameObject);
        tutucu = new GameObject("ElFeneri").transform; tutucu.SetParent(kamera, false); tutucu.localPosition = elKonum; yon = kamera.rotation;
        cam = ModelYap(tutucu);
        var lg = new GameObject("Isik"); lg.transform.SetParent(tutucu, false); lg.transform.localPosition = new Vector3(0, 0, .105f);
        isik = lg.AddComponent<Light>(); isik.type = LightType.Spot; isik.color = new Color(1f, .93f, .8f); isik.renderMode = LightRenderMode.ForcePixel; isik.shadows = LightShadows.None;
        ses = tutucu.gameObject.AddComponent<AudioSource>(); ses.spatialBlend = 0; ses.playOnAwake = false;
        Uygula();
    }

    public void Al() { alindi = true; elde = true; if (yerdeki) Destroy(yerdeki.gameObject); Klik(); Uygula(); }
    public void EleAlKaldir() { if (!alindi) return; elde = !elde; if (!elde) acik = false; Uygula(); }
    public void Degistir() { if (!alindi) return; if (!elde) elde = true; acik = !acik; Klik(); Uygula(); }
    void Klik() { if (ses && klik) ses.PlayOneShot(klik, .5f); }

    void Uygula()
    {
        if (!tutucu) return;
        tutucu.gameObject.SetActive(alindi && elde);
        isik.enabled = acik; isik.intensity = yogunluk; isik.range = menzil; isik.spotAngle = aci; isik.innerSpotAngle = aci * .45f;
        if (modelPrefab) { cam.enabled = acik; cam.material.SetColor("_BaseColor", new Color(1f, .96f, .88f) * 4); }
        else cam.material.SetColor("_EmissionColor", acik ? new Color(1f, .95f, .85f) * 3 : Color.black);
    }

    void LateUpdate()
    {
        if (isilti)
        {   // sakinken sabit hafif ışıltı; vurguda yavaş nefes (1,1 sn) ile parlar
            vurguYumusak = Mathf.MoveTowards(vurguYumusak, vurgu, Time.deltaTime * .5f);
            float nefes = .5f - .5f * Mathf.Cos(Time.time * Mathf.PI * 2 / 2.2f);
            isilti.intensity = Mathf.Lerp(isiltiTaban, isiltiTaban + (isiltiTepe - isiltiTaban) * nefes, vurguYumusak);
            isilti.range = Mathf.Lerp(.55f, .95f, vurguYumusak * nefes);
        }
        if (!tutucu || !kamera || !tutucu.gameObject.activeSelf) return;
        yon = Quaternion.Slerp(yon, kamera.rotation, 1 - Mathf.Exp(-takip * Time.deltaTime));
        tutucu.rotation = yon * Quaternion.Euler(-2, -3, 0);
        tutucu.localPosition = elKonum + new Vector3(0, Mathf.Sin(Time.time * 1.7f) * .004f, 0);
    }
}
