using UnityEngine;

// Ön camda yağmur suyu: düşük çözünürlüklü bir "su haritası" yağmurla dolar,
// silecek kolunun o karede süpürdüğü açı aralığı tam olarak temizlenir.
// Harita, ön camın kopyası olan bir kaplamaya (YagmurCam shader) verilir.
public class YagmurCam : MonoBehaviour
{
    public Silecek silecek;
    public Renderer kaplama;                       // ön cam geometrisinin kopyası
    public HavaKontrol hava;
    public int gen = 128, yuk = 64;
    public float dolma = .32f;                     // tam yağmurda saniyede dolma
    public float damlaSayisi = 140;                // tam yağmurda saniyede damla
    public float kalinti = .04f;                   // silecek sonrası ince su izi
    public float suruklenme = .05f;                // hızla suyun yukarı/yana sürüklenmesi
    // cam düzlemi (araç yereli): alt kenar ve üst kenar, x aralığı
    public float xMin = -.85f, xMax = .85f;
    public Vector3 alt = new Vector3(0, .835f, 1.45f), ust = new Vector3(0, 1.29f, .70f);
    public float[] kolBoy = { .75f, .70f };

    float[] su; Texture2D tex; byte[] px; float[] oncekiAci; Transform arac; MaterialPropertyBlock mpb; Rigidbody rb;
    public float Su(int i) => su != null ? su[i] : 0;
    public void Temizle() { if (su != null) System.Array.Clear(su, 0, su.Length); }

    void Start()
    {
        arac = GetComponentInParent<AracKontrol>() ? GetComponentInParent<AracKontrol>().transform : transform.root;
        rb = arac.GetComponent<Rigidbody>();
        if (!hava) hava = FindAnyObjectByType<HavaKontrol>();
        if (!silecek) silecek = GetComponentInChildren<Silecek>(true);
        su = new float[gen * yuk]; px = new byte[gen * yuk];
        tex = new Texture2D(gen, yuk, TextureFormat.R8, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "YagmurSu" };
        mpb = new MaterialPropertyBlock();
        oncekiAci = new float[silecek && silecek.kollar != null ? silecek.kollar.Length : 0];
        for (int i = 0; i < oncekiAci.Length; i++) oncekiAci[i] = silecek.Aci;
    }

    Vector3 Nokta(int x, int y) // doku hücresi -> araç yereli cam noktası
    {
        float u = (x + .5f) / gen, v = (y + .5f) / yuk;
        var p = Vector3.Lerp(alt, ust, v); p.x = Mathf.Lerp(xMin, xMax, u); return p;
    }

    void Update()
    {
        if (su == null) return;
        float dt = Mathf.Min(Time.deltaTime, .1f), y = hava ? hava.yagmur : 0;
        // içeride (çatı altında) olsa bile yağmur camı ıslatır; hızlanınca daha çok damla çarpar
        float hiz = rb ? rb.linearVelocity.magnitude : 0, kat = y * (1 + Mathf.Clamp01(hiz / 20f));
        if (kat > 0)
        {
            float ek = dolma * kat * dt;
            for (int i = 0; i < su.Length; i++) su[i] = Mathf.Min(1, su[i] + ek * (.6f + .8f * Mathf.PerlinNoise(i % gen * .21f, i / gen * .37f + Time.time * .05f)));
            int n = Mathf.RoundToInt(damlaSayisi * kat * dt + Random.value);
            for (int k = 0; k < n; k++)
            {
                int cx = Random.Range(0, gen), cy = Random.Range(0, yuk); float g = Random.Range(.25f, .7f);
                for (int oy = -1; oy <= 1; oy++) for (int ox = -1; ox <= 1; ox++)
                {
                    int xx = cx + ox, yy = cy + oy; if (xx < 0 || yy < 0 || xx >= gen || yy >= yuk) continue;
                    int j = yy * gen + xx; su[j] = Mathf.Min(1, su[j] + g * (ox == 0 && oy == 0 ? 1 : .35f));
                }
            }
        }
        else for (int i = 0; i < su.Length; i++) su[i] = Mathf.Max(0, su[i] - .02f * dt);   // kuruma

        // silecek: bu karede taranan açı aralığındaki hücreler temizlenir
        if (silecek && silecek.kollar != null)
        {
            float a1 = silecek.Aci;
            for (int w = 0; w < silecek.kollar.Length && w < oncekiAci.Length; w++)
            {
                var pv = silecek.kollar[w]; if (!pv) continue;
                float a0 = oncekiAci[w]; oncekiAci[w] = a1;
                if (Mathf.Abs(a1 - a0) < .01f) continue;
                float lo = Mathf.Min(a0, a1) - 1.5f, hi = Mathf.Max(a0, a1) + 1.5f, L = w < kolBoy.Length ? kolBoy[w] : .7f;
                // pivot çerçevesi araç yerelinde
                Vector3 o = arac.InverseTransformPoint(pv.position), e1 = arac.InverseTransformDirection(pv.right), e2 = arac.InverseTransformDirection(pv.up);
                for (int yy = 0; yy < yuk; yy++) for (int xx = 0; xx < gen; xx++)
                {
                    var d = Nokta(xx, yy) - o; float px1 = Vector3.Dot(d, e1), py1 = Vector3.Dot(d, e2);
                    float r = Mathf.Sqrt(px1 * px1 + py1 * py1); if (r < L * .12f || r > L * 1.0f) continue;
                    float a = Mathf.Atan2(py1, px1) * Mathf.Rad2Deg; if (a < lo || a > hi) continue;
                    int j = yy * gen + xx; su[j] = Mathf.Min(su[j], kalinti);
                }
            }
        }

        for (int i = 0; i < su.Length; i++) px[i] = (byte)(su[i] * 255);
        tex.SetPixelData(px, 0); tex.Apply(false);
        if (kaplama)
        {
            kaplama.GetPropertyBlock(mpb);
            mpb.SetTexture("_SuHarita", tex); mpb.SetMatrix("_AracW2L", arac.worldToLocalMatrix);
            mpb.SetVector("_CamAlt", alt); mpb.SetVector("_CamUst", ust); mpb.SetVector("_CamX", new Vector4(xMin, xMax, 0, 0));
            mpb.SetFloat("_Yagmur", y);
            kaplama.SetPropertyBlock(mpb);
        }
    }
}
