using UnityEngine;

// Araç sesleri: marş, ileri/geri motor döngüsü (perde hıza bağlı), çamur patinajı, kabinde yağmur + silecek.
public class AracSes : MonoBehaviour
{
    public AracKontrol arac; public AracKamera kamera;
    public AudioSource carpma, mars, rolanti, motorSeyir, motorIleri, motorGeri, camur, kabinYagmur;
    [Header("Ses düzeyleri")] [Range(0, 1)] public float motorSes = .5f;
    [Range(0, 1)] public float kabinMotorKat = .3f, rolantiSes = .35f, camurSes = .8f, kabinYagmurSes = .7f;
    [Header("Motor perdesi (rölanti → azami hız)")] public float perdeMin = .85f, perdeMax = 1.45f;
    AudioLowPassFilter[] motorFiltre;
    public string camurKatman = "Camur";
    public float[] vitesOran = { 115, 70, 48, 36, 29 };   // devir / (km/s)
    float devir = 800; int vites = 1;
    float geriW, oncekiGaz, ileriBekle, marsTaban = -1; AudioLowPassFilter marsFiltre;
    [Range(0, 1)] public float kabinMarsKat = .35f, disKameraMotorKat = .72f;   // dış takip kamerasında motor yağmuru bastırmasın
    HavaKontrol hava; bool calisiyor, oncekiKontrol; float marsBitis, camurW;
    Terrain ter; int[] camurIdx;
    [Header("Fren")] public AudioClip frenSes; [Range(0, 1)] public float frenSesSeviye = .8f;
    AudioSource frenK; AudioLowPassFilter frenF; bool frenOnce; float frenBekle;

    void Start()
    {
        hava = FindAnyObjectByType<HavaKontrol>(); if (!kamera) kamera = FindAnyObjectByType<AracKamera>(FindObjectsInactive.Include); if (!arac) arac = GetComponent<AracKontrol>();
        foreach (var a in new[] { rolanti, motorSeyir, motorGeri, camur, kabinYagmur }) if (a) { a.volume = 0; a.loop = true; }
        if (motorIleri) { motorIleri.loop = false; motorIleri.volume = 0; }
        motorFiltre = System.Array.ConvertAll(new[] { rolanti, motorSeyir, motorIleri, motorGeri, camur }, a => { if (!a) return null; var f = a.GetComponent<AudioLowPassFilter>(); return f ? f : a.gameObject.AddComponent<AudioLowPassFilter>(); });
    }

    float CamurAgirlik()
    {
        var p = transform.position; if (!ter || !ter.terrainData || !Bounds(ter).Contains(new Vector3(p.x, ter.transform.position.y, p.z))) { ter = null; foreach (var t in Terrain.activeTerrains) if (Bounds(t).Contains(new Vector3(p.x, t.transform.position.y, p.z))) { ter = t; break; } camurIdx = null; }
        if (!ter) return 0;
        var td = ter.terrainData;
        if (camurIdx == null) { var l = new System.Collections.Generic.List<int>(); for (int i = 0; i < td.terrainLayers.Length; i++) if (td.terrainLayers[i] && td.terrainLayers[i].name.Contains(camurKatman)) l.Add(i); camurIdx = l.ToArray(); }
        if (camurIdx.Length == 0) return 0;
        var y = p - ter.transform.position; int x = (int)(y.x / td.size.x * td.alphamapWidth), z = (int)(y.z / td.size.z * td.alphamapHeight);
        var a = td.GetAlphamaps(Mathf.Clamp(x, 0, td.alphamapWidth - 1), Mathf.Clamp(z, 0, td.alphamapHeight - 1), 1, 1); float w = 0; foreach (var i in camurIdx) w += a[0, 0, i]; return w;
    }
    // çarpma: hıza göre ses, yerle temas (tekerlek/zemin) sayılmaz
    float sonCarpma;
    void OnCollisionEnter(Collision c)
    {
        if (!carpma || Time.time - sonCarpma < .4f) return;
        float v = c.relativeVelocity.magnitude; if (v < 2.5f) return;
        var n = c.GetContact(0).normal; if (c.collider is TerrainCollider && Vector3.Dot(n, Vector3.up) > .6f) return;
        sonCarpma = Time.time; carpma.pitch = Random.Range(.85f, 1.05f) * Mathf.Lerp(1.1f, .9f, Mathf.InverseLerp(2.5f, 15, v));
        carpma.PlayOneShot(carpma.clip, Mathf.Clamp01(Mathf.InverseLerp(2, 14, v)) * .9f + .1f);
    }

    static Bounds Bounds(Terrain t) { var s = t.terrainData.size; return new Bounds(t.transform.position + s * .5f, new Vector3(s.x, 99999, s.z)); }

    void Update()
    {
        if (!arac) return;
        bool k = arac.motorAcik;
        if (k && !oncekiKontrol) { if (mars) { mars.Play(); marsBitis = Time.time + mars.clip.length * .8f; } calisiyor = false; }
        if (!k && oncekiKontrol) calisiyor = false;
        oncekiKontrol = k;
        if (k && !calisiyor && Time.time > marsBitis) { calisiyor = true; foreach (var a in new[] { rolanti, motorSeyir }) if (a && !a.isPlaying) a.Play(); if (motorGeri && !motorGeri.isPlaying) motorGeri.Play(); if (camur && !camur.isPlaying) camur.Play(); }
        float dt = Time.deltaTime, hiz = arac.IleriHiz, gaz = arac.GazGirdisi;
        bool geri = hiz < -1 || (gaz < 0 && hiz < 2);
        float yuk = Mathf.Clamp01(Mathf.Abs(hiz) / (geri ? arac.geriAzamiHiz : arac.AzamiHiz));
        // kabinde motor kısık ve boğuk
        bool kabinde = kamera && kamera.isActiveAndEnabled && kamera.kabin && !kamera.sekans;
        bool disKamera = kamera && kamera.isActiveAndEnabled && !kamera.kabin && !kamera.sekans;
        float kat = calisiyor ? motorSes * (kabinde ? kabinMotorKat : disKamera ? disKameraMotorKat : 1) : 0;
        // dışarıda tam 3B: araçtan uzaklaştıkça motor sesi azalır
        foreach (var a in new[] { rolanti, motorSeyir, motorIleri, motorGeri, camur, mars }) if (a) a.spatialBlend = kabinde ? .4f : 1;
        // marş: kabinde kısık ve boğuk, dışarıda tam
        if (mars)
        {
            if (marsTaban < 0) { marsTaban = mars.volume; marsFiltre = mars.GetComponent<AudioLowPassFilter>() ?? mars.gameObject.AddComponent<AudioLowPassFilter>(); }
            mars.volume = marsTaban * (kabinde ? kabinMarsKat : 1); marsFiltre.cutoffFrequency = kabinde ? 1600 : 22000;
        }
        foreach (var f in motorFiltre) if (f) f.cutoffFrequency = Mathf.Lerp(f.cutoffFrequency, kabinde ? 1400 : 22000, dt * 4);
        // fren: hızlıyken sert frende ya da el freninde lastik ciyaklaması (hıza göre güçlü)
        if (frenSes)
        {
            if (!frenK) { var fg = new GameObject("FrenSes"); fg.transform.SetParent(transform, false); frenK = fg.AddComponent<AudioSource>(); frenK.clip = frenSes; frenK.playOnAwake = false; frenK.minDistance = 4; frenK.maxDistance = 60; frenK.rolloffMode = AudioRolloffMode.Linear; frenF = fg.AddComponent<AudioLowPassFilter>(); }
            float fh = Mathf.Abs(hiz); bool fr = arac.Frenliyor && fh > 18;
            if (fr && !frenOnce && Time.time > frenBekle) { frenK.volume = frenSesSeviye * Mathf.Lerp(.35f, 1, Mathf.InverseLerp(18, 70, fh)) * (kabinde ? .5f : 1); frenK.pitch = Random.Range(.95f, 1.05f); frenK.Play(); frenBekle = Time.time + .6f; }
            if (frenK.isPlaying && (!arac.Frenliyor || fh < 4)) frenK.volume = Mathf.MoveTowards(frenK.volume, 0, dt * 3);
            frenOnce = fr; frenK.spatialBlend = kabinde ? .4f : 1; frenF.cutoffFrequency = kabinde ? 2200 : 22000;
        }
        // devir: hız + vites; W basılıyken yükselir, bırakınca düşer; araçtan inince sabit rölanti
        float g = arac.kontrolde ? Mathf.Abs(gaz) : 0, mh = Mathf.Abs(hiz);
        float vd = mh * vitesOran[vites - 1];
        if (vd > 4200 && vites < vitesOran.Length) vites++; else if (vites > 1 && mh * vitesOran[vites - 2] < 2500) vites--;
        vd = mh * vitesOran[vites - 1];
        float hedefDevir = Mathf.Min(5000, Mathf.Max(800, vd) + g * (mh < 4 ? 1500 : 500));
        devir = Mathf.MoveTowards(devir, hedefDevir, (hedefDevir > devir ? (g > .1f ? 3000 : 1200) : 1600) * dt);
        float dn = Mathf.InverseLerp(800, 5000, devir);
        // ana motor: sabit rölanti kaydı, tonu devirle yükselir
        // iki katman: düşük devirde rölanti kaydı, devir arttıkça sabit seyir kaydına geçiş (eşit güçte çapraz geçiş)
        // küçük rastgele devir dalgası: kayıt mekanik tekrar gibi duyulmasın
        float dalga = 1 + (Mathf.PerlinNoise(Time.time * .35f, 3.1f) - .5f) * .03f;
        float gec = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.08f, .45f, dn));
        float rv = Mathf.Cos(gec * Mathf.PI / 2), sv = Mathf.Sin(gec * Mathf.PI / 2);
        // geri viteste: Kangoo geri vites kaydı (uğultulu), ileri katmanlar kısılır
        float gw = Mathf.MoveTowards(geriW, geri && calisiyor && arac.kontrolde ? 1 : 0, dt * 3); geriW = gw;
        // duruştan gaza basınca: 1. vites çekiş kaydı bir kez (döngü değil)
        if (motorIleri && calisiyor && arac.kontrolde && gaz > .5f && oncekiGaz <= .5f && !geri && mh < 8 && Time.time > ileriBekle)
        { motorIleri.loop = false; motorIleri.pitch = Random.Range(.96f, 1.04f); motorIleri.volume = kat * .55f; motorIleri.Play(); ileriBekle = Time.time + 4; }
        oncekiGaz = gaz;
        if (motorIleri && motorIleri.isPlaying && (gaz < .2f || geri)) motorIleri.volume = Mathf.MoveTowards(motorIleri.volume, 0, dt * 2);
        float cek = motorIleri && motorIleri.isPlaying ? motorIleri.volume / Mathf.Max(.01f, kat * .55f) : 0;   // çekiş sesi çalarken döngüler biraz çekilir
        float ileriK = (1 - gw) * (1 - .45f * cek);
        if (rolanti) { rolanti.volume = Mathf.MoveTowards(rolanti.volume, kat * rv * (.42f + .12f * g) * Mathf.Lerp(1, .5f, gw), dt * 1.5f); rolanti.pitch = Mathf.Lerp(1f, 1.3f, dn) * dalga; }
        if (motorSeyir) { motorSeyir.volume = Mathf.MoveTowards(motorSeyir.volume, kat * (sv * (.32f + .25f * dn) + .12f * g * sv) * ileriK, dt * 1.5f); motorSeyir.pitch = Mathf.Lerp(.9f, 1.55f, dn) * dalga; }
        if (motorGeri) { motorGeri.volume = Mathf.MoveTowards(motorGeri.volume, kat * gw * (.35f + .3f * Mathf.Clamp01(-hiz / arac.geriAzamiHiz) + .1f * g), dt * 2); motorGeri.pitch = Mathf.Lerp(.85f, 1.35f, Mathf.Clamp01(-hiz / arac.geriAzamiHiz)) * dalga; }
        // çamur: çamur dokusunda + gaz basılı + tekerler kayıyor
        float cw = CamurAgirlik(); bool patinaj = calisiyor && cw > .4f && Mathf.Abs(gaz) > .3f;
        camurW = Mathf.MoveTowards(camurW, patinaj ? Mathf.Clamp01(.5f + arac.TekerKayma) : 0, dt * 2);
        if (camur) camur.volume = camurSes * camurW;
        // kabinde yağmur + silecek: yalnızca kabin görünümünde ve yağarken
        bool ic = kabinde;
        float y = hava ? hava.yagmur : 0;
        if (kabinYagmur)
        {
            float h = arac.kontrolde && ic ? kabinYagmurSes * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.15f, .7f, y)) : 0;
            kabinYagmur.volume = Mathf.MoveTowards(kabinYagmur.volume, h, dt * .8f);
            if (h > 0 && !kabinYagmur.isPlaying) kabinYagmur.Play(); else if (kabinYagmur.volume <= 0 && kabinYagmur.isPlaying) kabinYagmur.Stop();
        }
    }
}
