using UnityEngine;

// Aracın boya rengi: Inspector'da renk kutusundan seç, araç anında boyanır (Play'e gerek yok).
[ExecuteAlways]
public class AracRenk : MonoBehaviour
{
    public Color govdeRengi = new Color(.11f, .24f, .13f);
    [Range(0, 1)] public float metalik = .45f;
    [Range(0, 1)] public float parlaklik = .62f;
    public Material[] boyaMalzemeleri;
    [Header("Izgara, tampon, ön yazı")] public Color trimRengi = new Color(.07f, .075f, .08f);
    [Range(0, 1)] public float trimParlaklik = .35f;
    public Material[] trimMalzemeleri;

    void OnEnable() => Uygula();
    void OnValidate() => Uygula();

    public void Uygula()
    {
        Boya(boyaMalzemeleri, govdeRengi, metalik, parlaklik);
        Boya(trimMalzemeleri, trimRengi, .2f, trimParlaklik);
        if (trimMalzemeleri != null) foreach (var m in trimMalzemeleri) if (m && m.HasProperty("clearcoatFactor")) m.SetFloat("clearcoatFactor", 0);
    }

    static void Boya(Material[] liste, Color renk, float met, float parl)
    {
        if (liste == null) return;
        foreach (var m in liste)
        {
            if (!m) continue;
            if (m.HasProperty("baseColorFactor")) m.SetColor("baseColorFactor", renk);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", renk);
            if (m.HasProperty("metallicFactor")) m.SetFloat("metallicFactor", met);
            if (m.HasProperty("roughnessFactor")) m.SetFloat("roughnessFactor", 1 - parl);
        }
    }
}
