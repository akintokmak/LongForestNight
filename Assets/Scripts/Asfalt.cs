using UnityEngine;

// Çıkış asfaltı: yağmurla ıslanıp parlar; işaretli sokak lambası ara ara kısa titrer.
public class Asfalt : MonoBehaviour
{
    public Renderer[] islakOlanlar;
    public Light titrekLamba; public Renderer titrekKafa;
    public Vector3 kavsak, ileri, yolYon;   // kavşak merkezi, toprak yoldan gelen yön, asfaltın sola (Kütahya) yönü
    public float kuruParlak = .32f, islakParlak = .78f;
    HavaKontrol hava; Material[] mats; float taban, faz; Color kafaRenk; Material kafaMat;

    void Start()
    {
        hava = FindAnyObjectByType<HavaKontrol>();
        mats = new Material[islakOlanlar.Length]; for (int i = 0; i < mats.Length; i++) if (islakOlanlar[i]) mats[i] = islakOlanlar[i].material;
        if (titrekLamba) taban = titrekLamba.intensity;
        if (titrekKafa) { kafaMat = titrekKafa.material; kafaRenk = kafaMat.GetColor("_EmissionColor"); }
    }

    void Update()
    {
        float y = hava ? hava.yagmur : 0, s = Mathf.Lerp(kuruParlak, islakParlak, Mathf.SmoothStep(0, 1, y));
        foreach (var m in mats) if (m) m.SetFloat("_Smoothness", s);
        if (!titrekLamba) return;
        // ~6 sn'de bir yarım saniyelik takılma
        faz += Time.deltaTime; float k = faz % 6.3f < .5f && Mathf.PerlinNoise(Time.time * 22, .3f) < .45f ? .08f : 1;
        titrekLamba.intensity = taban * k;
        if (kafaMat) kafaMat.SetColor("_EmissionColor", kafaRenk * k);
    }
}
