using UnityEngine;
using UnityEngine.InputSystem;

// Farlar: L ile kapalı → kısa → uzun → kapalı. Stop lambaları: farla kısık, frende parlak.
// Gösterge paneli motor çalışınca parlar.
public class AracIsik : MonoBehaviour
{
    public enum Far { Kapali, Kisa, Uzun }
    public AracKontrol arac;
    public Light farSol, farSag, stopSol, stopSag, gostergeIsik;
    public Renderer[] stopLambalar, gostergeler, sinyaller, farLambalar;
    public float farLambaKisa = 6, farLambaUzun = 12;
    public Light[] dortluIsiklar; public AudioSource dortluSes; public Renderer dortluDugme;
    public bool dortlu; public float dortluHiz = 1.35f; [Range(0, 1)] public float dortluSesDuzey = .25f;
    public Far far;
    [Header("Kısa far")] public float kisaYogunluk = 2800, kisaMenzil = 70, kisaAci = 74, kisaEgim = 3; [Range(.05f, 1)] public float icOran = .2f;
    [Header("Uzun far")] public float uzunYogunluk = 9000, uzunMenzil = 160, uzunAci = 52, uzunEgim = .8f;
    [Header("Stop")] public float stopKisik = .5f, stopParlak = 2.2f, stopIsikKisik = .15f, stopIsikParlak = .6f;
    [Header("Gösterge")] public Color gostergeRenk = new Color(1f, .95f, .9f); public float gostergeParlak = 1.4f;
    [Header("Parlama hâlesi (12-17)")]
    public Material haleMat;
    public float haleFar = 1.3f, haleStop = .9f, haleSinyal = .8f;          // hâle çapı (m)
    public float haleFarParlak = 1.6f, haleStopParlak = 1.2f, haleSinyalParlak = 1.3f;
    [Header("Geri vites lambası")] public Light geriSol, geriSag; public float geriYog = 25;
    [Header("İç aydınlatma (I)")] public Light icIsik; public Renderer icLamba; public bool icAcik; public float icYog = 1.6f;
    public SurucuAnim surucu; AracCamur camur;
    [Header("Dörtlü ışığı")] public float dortluIsikYog = 9, dortluMenzil = 6;
    public bool acik => far != Far.Kapali;
    class Hale { public Transform t; public Renderer r; public Vector3 yon; public float olcu; public int tur; }   // tur: 0 far, 1 stop, 2 sinyal
    readonly System.Collections.Generic.List<Hale> haleler = new System.Collections.Generic.List<Hale>();
    float haleFarK, haleStopK, haleSinyalK, haleGeriK, icDurum;
    MaterialPropertyBlock mpb; float gost, dortluFaz; bool sonYanik;

    void Start() { if (!arac) arac = GetComponent<AracKontrol>(); mpb = new MaterialPropertyBlock(); HaleKur(); Uygula(); }

    // lamba camlarının önüne kameraya dönük hâle: önden far, arkadan stop, iki yandan sinyal
    void HaleKur()
    {
        if (!haleMat) return;
        void Ekle(Vector3 yerel, Vector3 yon, float olcu, int tur)
        {
            foreach (var h0 in haleler) if (h0.tur == tur && (h0.t.localPosition - yerel).sqrMagnitude < .04f) return;   // aynı köşede tek hâle
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>()); q.name = "Hale" + tur;
            q.transform.SetParent(transform, false); q.transform.localPosition = yerel + yon * .06f; q.transform.localScale = Vector3.one * olcu;
            var r = q.GetComponent<MeshRenderer>(); r.sharedMaterial = haleMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off; r.enabled = false;
            haleler.Add(new Hale { t = q.transform, r = r, yon = yon, olcu = olcu, tur = tur });
        }
        Vector3 Mrk(Renderer r) => transform.InverseTransformPoint(r.bounds.center);
        if (farLambalar != null) foreach (var r in farLambalar) if (r) Ekle(Mrk(r), Vector3.forward, haleFar, 0);
        if (stopLambalar != null) foreach (var r in stopLambalar) if (r) Ekle(Mrk(r), Vector3.back, haleStop, 1);
        if (sinyaller != null) foreach (var r in sinyaller) if (r) { var m = Mrk(r); Ekle(m, m.z > 0 ? Vector3.forward : Vector3.back, haleSinyal, 2); }
        if (stopLambalar != null) foreach (var r in stopLambalar) if (r) Ekle(Mrk(r) + new Vector3(0, .1f, 0), Vector3.back, haleStop * .8f, 3);   // geri vites: stop grubunun üst kısmı
    }

    void LateUpdate()
    {
        var cam = Camera.main; if (!cam || haleler.Count == 0) return;
        var cp = cam.transform.position;
        foreach (var h in haleler)
        {
            float k = h.tur == 0 ? haleFarK : h.tur == 1 ? haleStopK : h.tur == 2 ? haleSinyalK : haleGeriK;
            var yonD = transform.TransformDirection(h.yon); var fark = cp - h.t.position; float d = fark.magnitude;
            float bakis = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.05f, .6f, Vector3.Dot(yonD, fark / Mathf.Max(d, .01f))));   // lambanın baktığı yönden görünür
            float g = k * bakis; h.r.enabled = g > .005f; if (!h.r.enabled) continue;
            h.t.rotation = Quaternion.LookRotation(-fark, cam.transform.up);
            h.t.localScale = Vector3.one * h.olcu * (1 + Mathf.Clamp(d, 0, 60) * .02f);   // uzakta da seçilsin
            var c = h.tur == 3 ? new Color(1f, 1f, 1f) * 1.3f : h.tur == 0 ? new Color(1f, .93f, .82f) * haleFarParlak : h.tur == 1 ? new Color(1f, .08f, .03f) * haleStopParlak : new Color(1f, .5f, .05f) * haleSinyalParlak;
            h.r.GetPropertyBlock(mpb); mpb.SetColor("_BaseColor", c * g); h.r.SetPropertyBlock(mpb);
        }
    }

    void Update()
    {
        var k = Keyboard.current;
        if (arac.kontrolde && k != null && k.lKey.wasPressedThisFrame && arac.motorAcik) far = (Far)(((int)far + 1) % 3);
        if (!arac.motorAcik) far = Far.Kapali;   // motor kapanınca farlar söner (dörtlü kalır)
        if (arac.kontrolde && k != null && k.qKey.wasPressedThisFrame) { dortlu = !dortlu; dortluFaz = 0; }
        if (arac.kontrolde && k != null && k.iKey.wasPressedThisFrame) icAcik = !icAcik;
        Uygula();
    }

    void Uygula()
    {
        bool uzun = far == Far.Uzun;
        foreach (var l in new[] { farSol, farSag })
        {
            if (!l) continue; l.enabled = acik; l.renderMode = LightRenderMode.ForcePixel;
            l.intensity = uzun ? uzunYogunluk : kisaYogunluk; l.range = uzun ? uzunMenzil : kisaMenzil; l.spotAngle = uzun ? uzunAci : kisaAci; l.innerSpotAngle = l.spotAngle * icOran;
            l.transform.localRotation = Quaternion.Euler(uzun ? uzunEgim : kisaEgim, 0, 0);
        }
        // çamurda patinaj: sürücü gaz-fren arasında gidip gelir -> stop lambası düzensiz yanar, arka tekerleri kırmızıya boyar
        if (!camur && arac) camur = arac.GetComponent<AracCamur>();
        bool pompa = camur && camur.Patinaj > .3f && Mathf.PerlinNoise(Time.time * 1.3f, 3.7f) > .42f;
        bool fren = arac && (arac.Frenliyor || pompa);
        float s = fren ? stopParlak : (acik ? stopKisik : 0);
        foreach (var l in new[] { stopSol, stopSag }) if (l) { l.enabled = s > 0; l.intensity = fren ? stopIsikParlak : stopIsikKisik; }
        if (mpb == null) mpb = new MaterialPropertyBlock();
        haleFarK = far == Far.Kapali ? 0 : far == Far.Kisa ? .75f : 1f;
        haleStopK = fren ? 1.4f : (acik ? .8f : 0);
        bool geri = arac && arac.GeriViteste; haleGeriK = geri ? 1 : 0;
        foreach (var l in new[] { geriSol, geriSag }) if (l) { l.enabled = geri; l.intensity = geriYog; }
        // iç ışık: düğmeyle ya da kapı açıkken; yumuşak yanıp söner
        bool icYan = icAcik || (surucu && !surucu.KapiKapali);
        icDurum = Mathf.MoveTowards(icDurum, icYan ? 1 : 0, Time.deltaTime * (icYan ? 4 : 1.5f));
        if (icIsik) { icIsik.enabled = icDurum > .01f; icIsik.intensity = icYog * icDurum; }
        if (icLamba) { icLamba.GetPropertyBlock(mpb); mpb.SetColor("_BaseColor", Color.Lerp(new Color(.25f, .24f, .22f), new Color(1f, .93f, .8f) * 3, icDurum)); icLamba.SetPropertyBlock(mpb); }
        if (farLambalar != null) { float fl = far == Far.Kapali ? 0 : far == Far.Kisa ? farLambaKisa : farLambaUzun; foreach (var r in farLambalar) if (r) { r.GetPropertyBlock(mpb); mpb.SetColor("_EmissionColor", new Color(1f, .95f, .88f) * fl); r.SetPropertyBlock(mpb); } }
        if (stopLambalar != null) foreach (var r in stopLambalar) if (r) { r.GetPropertyBlock(mpb); mpb.SetColor("_EmissionColor", new Color(1f, .05f, .02f) * s); r.SetPropertyBlock(mpb); }
        gost = Mathf.MoveTowards(gost, arac && arac.motorAcik ? 1 : 0, Time.deltaTime * 1.5f);
        if (gostergeler != null) foreach (var r in gostergeler) if (r) { r.GetPropertyBlock(mpb); mpb.SetColor("_EmissionColor", gostergeRenk * gostergeParlak * gost); r.SetPropertyBlock(mpb); }
        // dörtlü: yarım periyot yanık, yarım sönük; her yanışta tık sesi (kabinde duyulur)
        bool yanik = false;
        if (dortlu) { dortluFaz += Time.deltaTime * dortluHiz; yanik = (dortluFaz % 1) < .5f; }
        if (yanik != sonYanik && dortluSes && dortluSes.clip) { if (yanik) dortluSes.PlayOneShot(dortluSes.clip, arac.kontrolde ? dortluSesDuzey : dortluSesDuzey * .55f); }   // dışarıda daha kısık, uzaklaştıkça söner (3B ses)
        if (dortluDugme) { dortluDugme.GetPropertyBlock(mpb); mpb.SetColor("_EmissionColor", dortlu && yanik ? new Color(1f, .04f, .02f) * 6 : new Color(1f, .04f, .02f) * (arac.motorAcik ? .25f : 0)); dortluDugme.SetPropertyBlock(mpb); }
        sonYanik = yanik;
        float sy = yanik ? 4f : 0;
        if (sinyaller != null) foreach (var r in sinyaller) if (r) { r.GetPropertyBlock(mpb); mpb.SetColor("_EmissionColor", new Color(1f, .45f, .02f) * sy); r.SetPropertyBlock(mpb); }
        if (dortluIsiklar != null) foreach (var l in dortluIsiklar) if (l) { l.enabled = yanik; l.intensity = dortluIsikYog; l.range = dortluMenzil; l.renderMode = LightRenderMode.ForcePixel; }
        haleSinyalK = yanik ? 1 : 0;
        if (gostergeIsik) { gostergeIsik.enabled = gost > .01f; gostergeIsik.intensity = .25f * gost; }
    }
}
