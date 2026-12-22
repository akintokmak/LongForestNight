using UnityEngine;
using UnityEngine.InputSystem;

// Silecekler: yağmur başlayınca kendiliğinden çalışır (yoğunlaşınca hızlanır), Y ile elle de değiştirilir.
// Kollar camın düzleminde döner (pivot yerel Z = cam normali).
// Ses: gerçek kayıttan kesilmiş tam bir tur; tur başında çalınır ve hızı tur süresine uydurulur,
// böylece klipteki "park tok"u kolun park yerine vardığı ana denk gelir.
public class Silecek : MonoBehaviour
{
    public Transform[] kollar;                 // pivotlar: yerel +X park yönü, yerel Z cam normali
    public float aci = 86;                     // süpürme açısı (derece)
    public float normalSure = 1.65f, normalBekle = .5f, hizliSure = 1.2f;   // bir tur (gidiş+dönüş) süresi
    [Range(0, 2)] public int mod;              // 0 kapalı, 1 normal, 2 hızlı
    public AudioSource ses;
    public AudioClip turSes;                   // tam tur kaydı (park -> tepe -> park)
    public float parkAni = 1.645f;             // klipte park tok'unun saniyesi
    public float sesSeviye = .2f;
    [Header("Otomatik")] public bool otomatik = true;
    public float yagmurNormal = .12f, yagmurHizli = .6f;
    public HavaKontrol hava;
    [Header("Cama yaslanma")] public float[] egimSurucu, egimYolcu;   // her 10° için kolun cama doğru eğimi (derece)
    public static float Tablo(float[] t, float a) { if (t == null || t.Length == 0) return 0; float f = Mathf.Clamp(a / 10f, 0, t.Length - 1); int i = Mathf.Min((int)f, t.Length - 2); return t.Length == 1 ? t[0] : Mathf.Lerp(t[i], t[i + 1], f - i); }

    AracKamera kam; float t;
    AracKontrol ak; bool calisiyor; int otoBant = -1;
    public float Aci { get; private set; }

    void Start()
    {
        ak = GetComponentInParent<AracKontrol>(); if (!hava) hava = FindAnyObjectByType<HavaKontrol>(); kam = FindAnyObjectByType<AracKamera>(FindObjectsInactive.Include);
        if (ses) { ses.rolloffMode = AudioRolloffMode.Linear; ses.minDistance = 1; ses.maxDistance = 10; }
    }

    public string ModAd => (mod == 0 ? "kapalı" : mod == 1 ? "normal" : "hızlı") + (otomatik && otoBant > 0 ? " (oto)" : "");

    void Update()
    {
        // kabinde yakın ve net; dışarıda tam 3B, araçtan uzaklaştıkça söner
        if (ses) { bool kabinde = kam && kam.isActiveAndEnabled && kam.kabin && !kam.sekans; ses.spatialBlend = kabinde ? .35f : 1; }
        var k = Keyboard.current;
        if (ak && ak.kontrolde && k != null && k.yKey.wasPressedThisFrame) mod = (mod + 1) % 3;
        // yağmur bandı değişince modu kendisi ayarlar; arada Y ile elle değiştirilebilir
        if (otomatik && hava)
        {
            int bant = hava.yagmur >= yagmurHizli ? 2 : hava.yagmur >= yagmurNormal ? 1 : 0;
            if (bant != otoBant) { otoBant = bant; mod = bant; }
        }
        if (ak && !ak.motorAcik) mod = 0;

        float sure = mod == 2 ? hizliSure : normalSure, bekle = mod == 1 ? normalBekle : 0;
        if (mod == 0 && !calisiyor) { Uygula(0); return; }

        if (!calisiyor) { calisiyor = true; t = 0; Cal(sure); }
        t += Time.deltaTime;
        float u = Mathf.Clamp01(t / sure);
        // kosinüs profili: uçlarda yavaşlar, ortada hızlı
        Uygula(aci * (1 - Mathf.Cos(u * Mathf.PI * 2)) * .5f);
        if (t >= sure + bekle)
        {
            t = 0;
            if (mod == 0) { calisiyor = false; Uygula(0); }
            else Cal(mod == 2 ? hizliSure : normalSure);
        }
    }

    void Cal(float sure)
    {
        if (!ses || !turSes) return;
        ses.pitch = Mathf.Clamp(parkAni / Mathf.Max(.3f, sure), .8f, 1.5f);
        ses.PlayOneShot(turSes, sesSeviye);
    }

    void Uygula(float a)
    {
        Aci = a; if (kollar == null) return;
        for (int i = 0; i < kollar.Length; i++)
        {
            var kol = kollar[i]; if (!kol || kol.childCount == 0) continue;
            kol.GetChild(0).localRotation = Quaternion.Euler(0, 0, a) * Quaternion.Euler(0, Tablo(i == 0 ? egimSurucu : egimYolcu, a), 0);
        }
    }
}
