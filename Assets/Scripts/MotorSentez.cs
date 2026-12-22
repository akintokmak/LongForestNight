using UnityEngine;

// Devire bağlı motor sesi (sentez): tekrar eden kayıt döngüsü yok.
// Devir: rölanti 800; W'ye basınca yükselir, bırakınca düşer; hız + vitese göre. Araçtan inince sabit rölanti.
[RequireComponent(typeof(AudioSource))]
public class MotorSentez : MonoBehaviour
{
    public AracKontrol arac;
    [Range(0, 1)] public float ses = .5f;
    public float rolanti = 800, kesme = 5200, silindir = 6;
    public float[] vitesOran = { 115, 70, 48, 36, 29 };     // devir / (km/s)
    [Header("Ton")] public float sertlik = .55f, gurultu = .18f;
    public float Devir { get; private set; }
    public int Vites { get; private set; } = 1;

    // ses iş parçacığı ile paylaşılanlar
    volatile float hDevir = 800, hYuk, hSes; int ornekHz; System.Random rnd = new System.Random(7);
    double faz; float lp1, lp2, gurLp, titreme, titremeHedef; int titremeSay;

    void Awake()
    {
        ornekHz = AudioSettings.outputSampleRate; var a = GetComponent<AudioSource>();
        a.clip = AudioClip.Create("motor_tasiyici", ornekHz, 1, ornekHz, false); var bos = new float[ornekHz]; for (int i = 0; i < bos.Length; i++) bos[i] = 1; a.clip.SetData(bos, 0);
        a.loop = true; a.playOnAwake = false; Devir = rolanti;
    }

    void Update()
    {
        if (!arac) return;
        bool calisiyor = arac.motorAcik;
        var a = GetComponent<AudioSource>(); if (calisiyor && !a.isPlaying) a.Play();
        float hiz = Mathf.Abs(arac.IleriHiz), gaz = arac.kontrolde ? Mathf.Abs(arac.GazGirdisi) : 0;
        // otomatik vites
        float tekerDevir = hiz * vitesOran[Vites - 1];
        if (tekerDevir > 4300 && Vites < vitesOran.Length) Vites++;
        else if (Vites > 1 && hiz * vitesOran[Vites - 2] < 2600) Vites--;
        tekerDevir = hiz * vitesOran[Vites - 1];
        float hedef = Mathf.Max(rolanti, tekerDevir) + gaz * (hiz < 4 ? 1800 : 600);   // dururken gaza basınca boşta devir alır
        hedef = Mathf.Min(hedef, kesme);
        float hizlanma = hedef > Devir ? (gaz > .1f ? 3500 : 1500) : 1800;
        Devir = Mathf.MoveTowards(Devir, hedef, hizlanma * Time.deltaTime);
        hDevir = Devir; hYuk = Mathf.MoveTowards(hYuk, gaz, Time.deltaTime * 4);
        hSes = Mathf.MoveTowards(hSes, calisiyor ? ses : 0, Time.deltaTime * (calisiyor ? 2 : .8f));
        if (!calisiyor && hSes <= 0 && a.isPlaying) a.Stop();
    }

    void OnAudioFilterRead(float[] data, int kanal)
    {
        float sr = ornekHz > 0 ? ornekHz : 48000;
        float dev = hDevir, yuk = hYuk, vol = hSes;
        float atesHz = dev / 60f * silindir / 2f;                      // yanma frekansı
        float kesim = Mathf.Lerp(380, 1500, Mathf.Clamp01((dev - 800) / 4000f) * .6f + yuk * .4f);
        float a1 = 1 - Mathf.Exp(-2 * Mathf.PI * kesim / sr);
        float sert = sertlik + yuk * .35f;
        for (int i = 0; i < data.Length; i += kanal)
        {
            // her çevrimde hafif düzensizlik (gerçek motor gibi)
            if (--titremeSay <= 0) { titremeSay = (int)(sr / Mathf.Max(atesHz, 1)); titremeHedef = (float)(rnd.NextDouble() * 2 - 1) * .06f; }
            titreme += (titremeHedef - titreme) * .002f;
            faz += atesHz * (1 + titreme) / sr; if (faz > 1) faz -= 1;
            float p = (float)faz;
            // yanma darbesi: keskin yükseliş, üstel sönüm + alt harmonik (krank)
            float darbe = Mathf.Exp(-p * (6 + sert * 10)) - .25f;
            float alt = Mathf.Sin((float)(faz * Mathf.PI)) * .35f;
            float gur = (float)(rnd.NextDouble() * 2 - 1); gurLp += (gur - gurLp) * .15f;
            float x = darbe + alt + gurLp * (gurultu + yuk * .25f) * (.5f + .5f * Mathf.Exp(-p * 8));
            lp1 += (x - lp1) * a1; lp2 += (lp1 - lp2) * a1;
            float y = Mathf.Clamp(lp2 * 1.6f, -1, 1) * vol;
            for (int c = 0; c < kanal; c++) data[i + c] *= y;   // taşıyıcı 1: çarpım = sentez
        }
    }
}
