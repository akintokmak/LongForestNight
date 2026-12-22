using System.Linq;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

// Akşamdan geceye geçiş, sis, yağmur ve şimşek. karanlik: 0 gün batımı, 1 gece. yagmur: 0-1.
[ExecuteAlways]
public class HavaKontrol : MonoBehaviour
{
    [Range(0, 1)] public float karanlik = 0;
    [Range(0, 1)] public float yagmur = 0;
    public Light gunes, simsekIsigi;
    public Volume geceVolume;
    public ParticleSystem yagmurPS;
    public Material gokyuzu;
    public AudioSource gokGurultusu, yagmurSes, ormanSes;
    public bool icerde;
    [HideInInspector] public float disKameraKat = 1;   // araç dış kamerasında yağmur biraz öne çıkar (motor bastırmasın)                       // oyuncu araçta: dış sesler boğuk
    public float ormanSesMaks = .55f;
    float icKat = 1; AudioLowPassFilter[] filtreler;
    public float yagmurSesMaks = .75f;
    public bool simsekAcik = true;
    public float simsekMin = 7, simsekMax = 18;

    [Header("Akşam")] public Color aksamIsik = new Color(1f, .7f, .5f); public float aksamYogunluk = 1.3f; public Vector3 aksamYon = new Vector3(9, 95, 0);
    public Color aksamGok = new Color(1.1f, .95f, 1.05f), aksamUfuk = new Color(1f, .75f, .62f), aksamYer = new Color(.3f, .25f, .2f), aksamSis = new Color(.5f, .4f, .38f);
    public float aksamSisYog = .006f, aksamGokPozlama = .0009f; public Color aksamGokTon = new Color(.62f, .46f, .42f);
    [Header("Gece")] public Color geceIsik = new Color(.55f, .65f, 1f); public float geceYogunluk = .22f; public Vector3 geceYon = new Vector3(40, 200, 0);
    public Color geceGok = new Color(.55f, .65f, .95f), geceUfuk = new Color(.32f, .4f, .58f), geceYer = new Color(.08f, .09f, .12f), geceSis = new Color(.07f, .085f, .115f);
    public float geceSisYog = .013f, geceGokPozlama = .00006f; public Color geceGokTon = new Color(.3f, .36f, .52f);
    public float gunPozlama = .0035f, aksamOrtam = .42f, geceOrtam = .035f;
    public float yagmurSisEk = .007f; public int yagmurMaks = 4500; public float yagmurYogunlukKat = 2.4f; Vector3? oncekiKam; Vector3 kamHiz; bool yagmurAyarli;

    float flas; Coroutine simsekRutin;
    public float Flas => flas;

    void Awake()
    {
        if (!Application.isPlaying) return;
        var a = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++)
        {
            if (a[i] == "-karanlik") karanlik = float.Parse(a[i + 1], System.Globalization.CultureInfo.InvariantCulture);
            if (a[i] == "-yagmur") yagmur = float.Parse(a[i + 1], System.Globalization.CultureInfo.InvariantCulture);
        }
    }
    public bool probOnHesap = true;
    SphericalHarmonicsL2[] anahtarProbe;
    IEnumerator Start()
    {
        if (!probOnHesap || !Application.isPlaying || !gokyuzu) yield break;
        // Yükleme sırasında 5 ara karanlık için ortam probunu bir kez hesapla (hesap GPU'da, sonucu birkaç kare sonra okunur)
        var p = new SphericalHarmonicsL2[5];
        for (int i = 0; i < 5; i++)
        {
            float k = i / 4f, poz = Mathf.Lerp(aksamGokPozlama, geceGokPozlama, Mathf.SmoothStep(0, 1, k));
            gokyuzu.SetFloat("_Exposure", poz); gokyuzu.SetColor("_Tint", Color.Lerp(aksamGokTon, geceGokTon, k));
            RenderSettings.ambientMode = AmbientMode.Skybox; RenderSettings.ambientIntensity = 1;
            DynamicGI.UpdateEnvironment();
            for (int f = 0; f < 3; f++) yield return null;
            p[i] = RenderSettings.ambientProbe * (gunPozlama / Mathf.Max(1e-6f, poz));
            Debug.Log($"[Hava] prob {i} k={k} ham={RenderSettings.ambientProbe[0, 0]:F4} olcekli={p[i][0, 0]:F3}");
        }
        anahtarProbe = p; sonDurum = new Vector3(-1, -1, -1); Uygula();
    }
    void OnEnable() { if (Application.isPlaying) simsekRutin = StartCoroutine(Simsekler()); Uygula(); }
    void OnDisable() { if (simsekRutin != null) StopCoroutine(simsekRutin); }
    void OnValidate() => Uygula();
    void Update() { Uygula(); }

    void LateUpdate() => LateUpdateDisi();
    public void LateUpdateDisi()
    {
        var cam = Camera.main; if (!cam || !yagmurPS) return;
        // yağmur kutusu kameranın önüne ve gidiş yönüne kayar: araçla hızlı giderken de yağmurun içinde kalınır
        var cp = cam.transform.position; float dt = Application.isPlaying ? Time.deltaTime : 0;
        if (dt > 0 && oncekiKam.HasValue) kamHiz = Vector3.Lerp(kamHiz, (cp - oncekiKam.Value) / dt, 1 - Mathf.Exp(-4 * dt));
        oncekiKam = cp; var hz = Vector3.ClampMagnitude(new Vector3(kamHiz.x, 0, kamHiz.z), 30);
        var ileri = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
        yagmurPS.transform.position = cp + ileri * 7 + hz * .75f + Vector3.up * 11;
        if (!yagmurAyarli) { yagmurAyarli = true; var m = yagmurPS.main; m.maxParticles = 12000; var sh = yagmurPS.shape; sh.scale = new Vector3(48, 48, 1); }
    }

    Vector3 sonDurum = new Vector3(-1, -1, -1);
    public void Uygula()
    {
        float k = Mathf.Clamp01(karanlik), y = Mathf.Clamp01(yagmur);
        // Ortam ışığı hesabı (UpdateEnvironment) pahalı: yalnızca ayar değişince yap
        var durum = new Vector3(Mathf.Round(k * 40) / 40, Mathf.Round(y * 20) / 20, Mathf.Round(flas * 50) / 50);
        bool degisti = durum != sonDurum; sonDurum = durum;
        if (gunes)
        {
            gunes.color = Color.Lerp(aksamIsik, geceIsik, k);
            gunes.intensity = Mathf.Lerp(aksamYogunluk, geceYogunluk, Mathf.SmoothStep(0, 1, k)) * (1 - .55f * y);
            gunes.transform.rotation = Quaternion.Slerp(Quaternion.Euler(aksamYon), Quaternion.Euler(geceYon), k);
            gunes.useColorTemperature = false;
            gunes.shadows = k > .7f ? LightShadows.None : LightShadows.Soft;   // gece gölge yok (FPS)
        }
        float b = 1 + flas * 4;
        // Ortam ışığı gökyüzü küpünden hesaplanıyor; gök pozlaması değişse de ortam seviyesi bizim ayarımıza bağlı kalsın
        float poz = Mathf.Lerp(aksamGokPozlama, geceGokPozlama, Mathf.SmoothStep(0, 1, k)) * (1 - .6f * y) * (1 + flas * 30);
        RenderSettings.ambientMode = AmbientMode.Skybox;
        RenderSettings.ambientIntensity = Mathf.Lerp(aksamOrtam, geceOrtam, k) * (1 - .3f * y) * b * (gunPozlama / Mathf.Max(1e-6f, poz));
        RenderSettings.ambientSkyColor = Color.Lerp(aksamGok, geceGok, k);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = Color.Lerp(aksamSis, geceSis, k) * (1 + flas * 3) * (1 - .3f * y * (1 - k));
        RenderSettings.fogDensity = Mathf.Lerp(aksamSisYog, geceSisYog, k) + yagmurSisEk * y;
        if (gokyuzu)
        {
            gokyuzu.SetFloat("_Exposure", Mathf.Lerp(aksamGokPozlama, geceGokPozlama, Mathf.SmoothStep(0, 1, k)) * (1 - .6f * y) * (1 + flas * 30));
            gokyuzu.SetColor("_Tint", Color.Lerp(aksamGokTon, geceGokTon, k));
            if (Application.isPlaying && anahtarProbe != null)
            {
                // oyunda: önceden hesaplanmış ortam problarını karıştır (takılma yok)
                float f = k * (anahtarProbe.Length - 1); int i0 = Mathf.Min((int)f, anahtarProbe.Length - 2);
                var sh = anahtarProbe[i0] * (1 - (f - i0)) + anahtarProbe[i0 + 1] * (f - i0);
                RenderSettings.ambientIntensity = 1; RenderSettings.ambientProbe = sh * (Mathf.Lerp(aksamOrtam, geceOrtam, k) * (1 - .3f * y) * b);
            }
            else if (degisti) DynamicGI.UpdateEnvironment();
        }
        if (geceVolume) geceVolume.weight = Mathf.Clamp01(k * 1.1f);
        if (yagmurPS)
        {
            var em = yagmurPS.emission; em.rateOverTime = yagmurMaks * yagmurYogunlukKat * y;
            if (y > 0.01f && !yagmurPS.isPlaying && Application.isPlaying) yagmurPS.Play();
        }
        // araç içi / dışı geçişi (yumuşak)
        icKat = Mathf.MoveTowards(icKat, icerde ? 0 : 1, (Application.isPlaying ? Time.deltaTime : 1) * 2.5f);
        if (filtreler == null) filtreler = new[] { yagmurSes, ormanSes, gokGurultusu }.Where(a => a).Select(a => { var f = a.GetComponent<AudioLowPassFilter>(); return f ? f : a.gameObject.AddComponent<AudioLowPassFilter>(); }).ToArray();
        foreach (var f in filtreler) if (f) f.cutoffFrequency = Mathf.Lerp(900, 22000, icKat * icKat);
        float icSes = Mathf.Lerp(.45f, 1, icKat);
        if (ormanSes)
        {
            ormanSes.volume = ormanSesMaks * (1 - .75f * Mathf.SmoothStep(0, 1, y)) * Mathf.Lerp(.6f, 1, icKat);
            if (Application.isPlaying && !ormanSes.isPlaying) ormanSes.Play();
        }
        if (yagmurSes)
        {
            yagmurSes.volume = Mathf.Min(1, yagmurSesMaks * Mathf.SmoothStep(0, 1, y) * icSes * disKameraKat);
            if (Application.isPlaying) { if (y > .01f && !yagmurSes.isPlaying) yagmurSes.Play(); else if (y <= .01f && yagmurSes.isPlaying) yagmurSes.Stop(); }
        }
        if (simsekIsigi) { simsekIsigi.intensity = flas * 2.2f; simsekIsigi.enabled = flas > 0.001f; }
    }

    IEnumerator Simsekler()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(simsekMin, simsekMax));
            if (!simsekAcik || yagmur < .45f) continue;
            yield return Cak();
        }
    }

    public IEnumerator Cak()
    {
        int n = Random.Range(2, 4);
        for (int i = 0; i < n; i++)
        {
            flas = Random.Range(.6f, 1f); Uygula(); yield return new WaitForSeconds(Random.Range(.04f, .09f));
            flas = Random.Range(.05f, .2f); Uygula(); yield return new WaitForSeconds(Random.Range(.05f, .14f));
        }
        for (float t = 0; t < .35f; t += Time.deltaTime) { flas = Mathf.Lerp(.25f, 0, t / .35f); Uygula(); yield return null; }
        flas = 0; Uygula();
        if (gokGurultusu)
        {
            // yakın şimşek: hemen, sert çatırtı; uzak: gecikmeli, yalnızca gürleme
            bool yakin = Random.value < .4f;
            yield return new WaitForSeconds(yakin ? Random.Range(.3f, .9f) : Random.Range(1.5f, 3.5f));
            gokGurultusu.Stop(); gokGurultusu.time = yakin ? 0 : Random.Range(5f, 8f);
            gokGurultusu.volume = (yakin ? 1 : Random.Range(.45f, .7f)) * Mathf.Lerp(.7f, 1, icKat); gokGurultusu.pitch = Random.Range(.9f, 1.05f); gokGurultusu.Play();
        }
    }

    public void FlasAyarla(float f) { flas = f; Uygula(); }
}
