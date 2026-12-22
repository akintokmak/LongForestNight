using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

// Yükleme ekranı (Yukleme sahnesi, build listesinde ilk). Orman sahnesini arka planda yükler, ilerleme çubuğu ve ipucu gösterir.
// Yeniden başlatma da buradan geçer: Yukleme.Yukle("Orman").
public class Yukleme : MonoBehaviour
{
    public static string Hedef = "Orman";
    public float enAzSure = 3f;
    public TMP_FontAsset font;
    public Texture2D logo;

    static readonly string[] Ipuclari =
    {
        "Fırtına yaklaşırken ateşi söndürmeden kamptan ayrılma.",
        "Çamura saplanırsan taş bul, tekerleklerin önüne koy.",
        "Vinç halatını sağlam bir ağaca bağla.",
        "Gece çok karanlık olacak. El fenerini yanından ayırma.",
        "R radyoyu açar, T istasyonu değiştirir, fare tekerleği sesi ayarlar.",
        "Islak toprakta gaza yüklenme; yavaş ve sabit git.",
    };

    public static void Yukle(string sahne)
    {
        Hedef = sahne; Time.timeScale = 1; AudioListener.pause = false;
        SceneManager.LoadScene("Yukleme");
    }

    Image dolgu; TextMeshProUGUI yuzde; CanvasGroup grup;

    IEnumerator Start()
    {
        // oyun her açılışta tam ekran (testler -screen-fullscreen 0 ile pencerede kalır)
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-screen-fullscreen") < 0 && !Application.isEditor)
        { var r = Screen.currentResolution; Screen.SetResolution(r.width, r.height, FullScreenMode.FullScreenWindow); }
        Kur();
        float t0 = Time.unscaledTime;
        for (float t = 0; t < .6f; t += Time.unscaledDeltaTime) { grup.alpha = t / .6f; yield return null; }
        grup.alpha = 1;
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-girisTest") >= 0) ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "giris_yukleme.png"));
        var op = SceneManager.LoadSceneAsync(Hedef); op.allowSceneActivation = false;
        float goster = 0;
        while (true)
        {
            float gercek = Mathf.Clamp01(op.progress / .9f);
            float zaman = Mathf.Clamp01((Time.unscaledTime - t0) / enAzSure);
            goster = Mathf.MoveTowards(goster, Mathf.Min(gercek, zaman), Time.unscaledDeltaTime * .8f);
            dolgu.fillAmount = goster; yuzde.text = Mathf.RoundToInt(goster * 100) + "%";
            if (goster >= .999f && op.progress >= .9f) break;
            yield return null;
        }
        yuzde.text = "100%";
        for (float t = 0; t < .5f; t += Time.unscaledDeltaTime) { grup.alpha = 1 - t / .5f; yield return null; }
        op.allowSceneActivation = true;
    }

    void Kur()
    {
        var kam = new GameObject("Kamera").AddComponent<Camera>(); kam.clearFlags = CameraClearFlags.SolidColor; kam.backgroundColor = Color.black; kam.cullingMask = 0;
        var cg = new GameObject("Tuval"); var c = cg.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay;
        var cs = cg.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = .5f;
        grup = cg.AddComponent<CanvasGroup>(); grup.alpha = 0;
        var acik = new Color(.92f, .9f, .86f); var sari = new Color32(0xd9, 0xa5, 0x20, 0xff);

        var b = Yazi(cg.transform, "LONG FOREST NIGHT", 54, acik); b.characterSpacing = 16; Yer(b.rectTransform, new Vector2(0, -70), new Vector2(1600, 90));
        if (logo) { var lg = new GameObject("Logo"); lg.transform.SetParent(cg.transform, false); var ri = lg.AddComponent<RawImage>(); ri.texture = logo; Yer(ri.rectTransform, new Vector2(0, 160), new Vector2(300, 300)); }
        var cubukArka = Kutu(cg.transform, new Color(.2f, .2f, .22f)); Yer(cubukArka.rectTransform, new Vector2(0, -140), new Vector2(560, 4));
        dolgu = Kutu(cg.transform, sari); Yer(dolgu.rectTransform, new Vector2(0, -140), new Vector2(560, 4));
        dolgu.type = Image.Type.Filled; dolgu.fillMethod = Image.FillMethod.Horizontal; dolgu.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * .5f); dolgu.fillAmount = 0;
        yuzde = Yazi(cg.transform, "0%", 22, new Color(.6f, .6f, .6f)); Yer(yuzde.rectTransform, new Vector2(0, -175), new Vector2(300, 40));
        var ip = Yazi(cg.transform, "<color=#d9a520>İpucu</color>   " + Ipuclari[Random.Range(0, Ipuclari.Length)], 26, new Color(.75f, .73f, .68f)); Yer(ip.rectTransform, new Vector2(0, -400), new Vector2(1500, 60));
    }

    TextMeshProUGUI Yazi(Transform ust, string metin, float punto, Color renk)
    {
        var g = new GameObject("Yazi"); g.transform.SetParent(ust, false); var t = g.AddComponent<TextMeshProUGUI>(); if (font) t.font = font;
        t.text = metin; t.fontSize = punto; t.color = renk; t.alignment = TextAlignmentOptions.Center; return t;
    }
    static Image Kutu(Transform ust, Color renk) { var g = new GameObject("Kutu"); g.transform.SetParent(ust, false); var i = g.AddComponent<Image>(); i.color = renk; return i; }
    static void Yer(RectTransform r, Vector2 konum, Vector2 boyut) { r.anchorMin = r.anchorMax = new Vector2(.5f, .5f); r.anchoredPosition = konum; r.sizeDelta = boyut; }
}
