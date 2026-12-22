using UnityEngine;
using UnityEngine.Rendering.Universal;

// Dikiz / yan ayna: küçük bir kamera arkayı çeker, aynadaki ekrana yatay çevrilmiş olarak basılır.
// Yalnızca kabin görüşünde ve birkaç karede bir çizilir (iGPU için ucuz kalsın).
public class Ayna : MonoBehaviour
{
    public Camera cam;
    public Renderer ekran;
    public AracKamera aracKamera;
    public Vector2Int boyut = new Vector2Int(256, 128);
    [Range(1, 4)] public int kareAtla = 4;
    public int sira;                       // aynalar aynı karede çizilmesin
    RenderTexture rt; int sayac;

    void Start()
    {
        if (!aracKamera) aracKamera = FindFirstObjectByType<AracKamera>();
        rt = new RenderTexture(boyut.x, boyut.y, 16) { name = "Ayna_" + name };
        cam.targetTexture = rt; cam.enabled = false;
        cam.farClipPlane = Mathf.Min(cam.farClipPlane, 70); var d = cam.GetUniversalAdditionalCameraData(); d.renderPostProcessing = false; d.renderShadows = false; d.antialiasing = AntialiasingMode.None;
        var m = ekran.material; m.SetTexture("_BaseMap", rt); m.SetTextureScale("_BaseMap", new Vector2(-1, 1)); m.SetTextureOffset("_BaseMap", new Vector2(1, 0));
        sayac = sira;
    }

    void LateUpdate()
    {
        bool aktif = !aracKamera || aracKamera.kabin;
        ekran.enabled = aktif;
        if (!aktif || ++sayac % kareAtla != 0) return;
        cam.Render();
    }

    void OnDestroy() { if (rt) rt.Release(); }
}
