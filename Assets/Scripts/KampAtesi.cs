using UnityEngine;

// Kamp ateşi: titreyen ışık, çıtırtı sesi; yağmur arttıkça söner, ara ara cızırdar.
public class KampAtesi : MonoBehaviour
{
    public Light isik; public ParticleSystem alev, kivilcim, duman;
    public AudioSource citirti, cizirti;
    public float isikYogunluk = 2.2f, alevHiz = 26;
    HavaKontrol hava; float sonCiz, guc = 1;
    public bool Sondu { get; private set; }
    public float sonmeSure = 3;

    // oyuncu söndürünce: cızırtı, duman patlaması, alev ve ışık yavaşça biter
    public void Sondur() { if (!Sondu) StartCoroutine(Son()); }
    System.Collections.IEnumerator Son()
    {
        Sondu = true;
        if (cizirti) { cizirti.pitch = 1; cizirti.PlayOneShot(cizirti.clip, 1); }
        if (duman) { duman.Emit(25); }
        float g0 = guc; var rs = GetComponentsInChildren<MeshRenderer>(); var mpb = new MaterialPropertyBlock();
        for (float t = 0; t < 1; t += Time.deltaTime / sonmeSure)
        {
            guc = g0 * (1 - t);
            if (duman) { var e = duman.emission; e.rateOverTime = Mathf.Lerp(12, 1, t); }
            mpb.SetColor("_EmissionColor", new Color(1f, .42f, .12f) * 2.5f * (1 - t) * (1 - t)); foreach (var r in rs) r.SetPropertyBlock(mpb);
            if (isik) isik.intensity = isikYogunluk * guc;
            if (alev) { var e = alev.emission; e.rateOverTime = alevHiz * guc; }
            if (kivilcim) { var e = kivilcim.emission; e.rateOverTime = 3 * guc; }
            if (citirti) citirti.volume = .9f * guc;
            yield return null;
        }
        guc = 0; if (isik) isik.enabled = false; if (citirti) citirti.Stop();
        if (alev) alev.Stop(); if (kivilcim) kivilcim.Stop();
        yield return new WaitForSeconds(6); if (duman) duman.Stop();
    }

    void Start() { hava = FindAnyObjectByType<HavaKontrol>(); }

    void Update()
    {
        if (Sondu) return;
        float y = hava ? hava.yagmur : 0;
        guc = Mathf.MoveTowards(guc, Mathf.Lerp(1, .25f, Mathf.InverseLerp(.2f, 1, y)), Time.deltaTime * .05f);   // yağmurda yavaşça zayıflar
        float tit = Mathf.PerlinNoise(Time.time * 7, 0) * .45f + Mathf.PerlinNoise(Time.time * 17, 3) * .2f + .55f;
        if (isik) isik.intensity = isikYogunluk * tit * guc;
        if (alev) { var e = alev.emission; e.rateOverTime = alevHiz * guc; }
        if (kivilcim) { var e = kivilcim.emission; e.rateOverTime = 3 * guc; }
        if (duman) { var e = duman.emission; e.rateOverTime = Mathf.Lerp(2, 6, y); }
        if (citirti) citirti.volume = .9f * guc;
        if (cizirti && y > .25f && Time.time - sonCiz > Random.Range(3f, 9f)) { sonCiz = Time.time; cizirti.pitch = Random.Range(.85f, 1.1f); cizirti.PlayOneShot(cizirti.clip, Random.Range(.3f, .6f) * y); }
    }
}
