using UnityEngine;

// Havanın akışı: zaman sayacı ve rota üzerindeki ilerleme; hangisi ilerideyse o geçerli, geri dönüş yok.
[RequireComponent(typeof(HavaKontrol))]
public class HavaAkisi : MonoBehaviour
{
    public Vector3[] rota;                 // rota noktaları (x, y, z), kamp → çıkış
    public Transform takip;                // oyuncu ya da araç; boşsa ana kamera
    [Header("Zaman (saniye)")] public float tamGeceSure = 330;     // hiç ilerlemese de bu sürede tam gece
    [Header("Konum (metre, rota boyunca)")] public float kararmaBas = 40, tamGeceMesafe = 480;
    [Header("Yağmur, ilerlemeye göre (0-1 aşama)")] public float yagmurBas = .3f, saganak = .85f;
    public float cikisMesafe = 600, cikisYagmur = .45f;            // çamurdan çıkınca yağmur hafifler
    public bool calis = true;

    float asama; float[] kum; HavaKontrol hk; float baslangic;
    public float Asama => asama;
    public void Sifirla() { baslangic = Time.time; }

    void Start()
    {
        hk = GetComponent<HavaKontrol>(); baslangic = Time.time;
        if (rota != null && rota.Length > 1) { kum = new float[rota.Length]; for (int i = 1; i < rota.Length; i++) kum[i] = kum[i - 1] + Vector3.Distance(rota[i - 1], rota[i]); }
        asama = 0;
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-karanlik") < 0) Uygula(0);   // ölçümde elle verilen hava ezilmesin
    }

    float Mesafe(Vector3 p)
    {
        if (kum == null) return 0;
        int en = 0; float d = float.MaxValue;
        for (int i = 0; i < rota.Length; i += 2) { float q = (new Vector2(rota[i].x - p.x, rota[i].z - p.z)).sqrMagnitude; if (q < d) { d = q; en = i; } }
        return kum[en];
    }

    void Update()
    {
        if (!calis || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-karanlik") >= 0) return;
        var t = takip ? takip : (Camera.main ? Camera.main.transform : null);
        float m = t ? Mesafe(t.position) : 0;
        float zaman = (Time.time - baslangic) / tamGeceSure;
        float konum = Mathf.InverseLerp(kararmaBas, tamGeceMesafe, m);
        float hedef = Mathf.Max(zaman, konum);
        asama = Mathf.Max(asama, Mathf.MoveTowards(asama, hedef, Time.deltaTime / 20f));   // en hızlı 20 sn'de tam geçiş, hiç geri gitmez
        Uygula(m);
    }

    void Uygula(float m)
    {
        hk.karanlik = Mathf.SmoothStep(0, 1, asama);
        float y = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(yagmurBas, saganak, asama));
        if (m > cikisMesafe) y = Mathf.Lerp(y, cikisYagmur, Mathf.InverseLerp(cikisMesafe, cikisMesafe + 80, m));
        hk.yagmur = y;
        hk.simsekAcik = asama > .55f;
    }
}
// derleme
