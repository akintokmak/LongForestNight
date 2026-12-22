using System;
using UnityEngine;

// Ölçüm için: kamera rotayı araç hızında takip eder (yalnızca -olcum ile)
public class RotaTakip : MonoBehaviour
{
    public Vector3[] noktalar;
    public float hiz = 10f, boy = 1.8f;
    public int baslangic = 60;
    float s; float[] kum;

    void Start()
    {
        if (noktalar == null || noktalar.Length < 2 || Array.IndexOf(Environment.GetCommandLineArgs(), "-olcum") < 0) { enabled = false; return; }
        kum = new float[noktalar.Length];
        for (int i = 1; i < noktalar.Length; i++) kum[i] = kum[i - 1] + Vector3.Distance(noktalar[i], noktalar[i - 1]);
        s = kum[Mathf.Clamp(baslangic, 0, noktalar.Length - 1)];
    }

    Vector3 Nokta(float m)
    {
        m = Mathf.Clamp(m, 0, kum[kum.Length - 1]);
        int i = Array.BinarySearch(kum, m); if (i < 0) i = ~i - 1; i = Mathf.Clamp(i, 0, noktalar.Length - 2);
        return Vector3.Lerp(noktalar[i], noktalar[i + 1], (m - kum[i]) / Mathf.Max(0.001f, kum[i + 1] - kum[i]));
    }

    void LateUpdate()
    {
        var cam = Camera.main; if (!cam) return;
        s += hiz * Time.deltaTime;
        cam.transform.position = Nokta(s) + Vector3.up * boy;
        cam.transform.LookAt(Nokta(s + 18) + Vector3.up * (boy * 0.8f));
    }
}
