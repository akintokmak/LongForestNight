using UnityEngine;
using UnityEngine.InputSystem;
using System.Linq;

// Araç kamerası: dış (takip) ve kabin. C ile geçiş, fare ile etrafa bakma.
public class AracKamera : MonoBehaviour
{
    public Transform arac, kabinNokta;
    public bool kabin, sekans;               // sekans: binme/inme, Bob'un gözünden
    public float sekansYumusak = 7, sekansBakisYumusak = 4;
    SurucuAnim surucuSA; Animator surucuAn; Transform goz1, goz2, kafa; float sekansT; Vector3 basPoz; Quaternion basRot; bool sekansIlk;
    public Vector3 sekansKonum = new Vector3(-3.7f, 1.7f, -2.6f), sekansBakis = new Vector3(-1.0f, .75f, .45f);
    Renderer[] bas; Light kabinIsik; bool sonKabin = true; AracCamur camur;
    public float mesafe = 7.5f, yukseklik = 2.6f, takipYumusaklik = 6;
    float yaw, pitch = 8, kabinYaw, kabinPitch = 6;

    // FPS binme/inme: kamera yolu (araç yerel uzayında), sürücü gizli
    public bool yol; Vector3[] yolNok; Vector3[] yolBak; float yolT;
    public void YolAyarla(Vector3[] nok, Vector3[] bak, float t) { yol = true; yolNok = nok; yolBak = bak; yolT = t; }
    static Vector3 Egri(Vector3[] p, float t) { t = Mathf.Clamp01(t) * (p.Length - 1); int i = Mathf.Min((int)t, p.Length - 2); float u = t - i; var a = p[Mathf.Max(i - 1, 0)]; var b = p[i]; var c = p[i + 1]; var d = p[Mathf.Min(i + 2, p.Length - 1)]; return .5f * (2 * b + (-a + c) * u + (2 * a - 5 * b + 4 * c - d) * u * u + (-a + 3 * b - 3 * c + d) * u * u * u); }

    public void SekansBasla(Vector3 p, Quaternion r) { sekans = true; sekansT = 0; basPoz = p; basRot = r; sekansIlk = true; }

    void OnDisable() { if (kabinIsik) kabinIsik.enabled = false; sonKabin = !(kabin && !sekans); }

    Camera kamC; float temelFov = -1;
    void LateUpdate()
    {
        if (!arac) return;
        // sağ tık basılı: yakınlaştır (uzaktaki bir şeye iyi bakmak için)
        if (!kamC) kamC = GetComponent<Camera>();
        if (kamC)
        {
            if (temelFov < 0) temelFov = kamC.fieldOfView;
            var ms = UnityEngine.InputSystem.Mouse.current; bool zoom = ms != null && ms.rightButton.isPressed && !sekans && !yol;
            kamC.fieldOfView = Mathf.Lerp(kamC.fieldOfView, zoom ? temelFov * .42f : temelFov, 1 - Mathf.Exp(-9 * Time.deltaTime));
        }
        if (bas == null) { var su = arac.Find("Surucu"); bas = su ? su.GetComponentsInChildren<Renderer>(true).Where(r => r.name == "Head" || r.name == "Hammer").ToArray() : new Renderer[0]; var ki = arac.Find("KabinIsik"); kabinIsik = ki ? ki.GetComponent<Light>() : null; }
        bool ic = kabin || sekans || yol;
        if (!surucuSA) { var su = arac.Find("Surucu"); surucuSA = su ? su.GetComponent<SurucuAnim>() : null; }
        if (surucuSA) surucuSA.birinciSahis = ic;
        if (ic != sonKabin)
        {
            sonKabin = ic;
            if (kabinIsik) kabinIsik.enabled = ic;
        }
        if (yol)
        {
            var p = arac.TransformPoint(Egri(yolNok, yolT)); var b = arac.TransformPoint(Egri(yolBak, yolT));
            transform.SetPositionAndRotation(p, Quaternion.LookRotation(b - p));
            kabinYaw = 0; kabinPitch = 6; sekansT = 999;
            return;
        }
        if (sekans)
        {
            if (!surucuAn) { var su = arac.Find("Surucu"); surucuAn = su ? su.GetComponent<Animator>() : null; if (surucuAn) { kafa = surucuAn.GetBoneTransform(HumanBodyBones.Head); goz1 = surucuAn.GetBoneTransform(HumanBodyBones.LeftEye); goz2 = surucuAn.GetBoneTransform(HumanBodyBones.RightEye); } }
            if (!kafa) return;
            var govde = surucuAn.bodyRotation; var ileri = Vector3.ProjectOnPlane(govde * Vector3.forward, Vector3.up).normalized;
            var goz = goz1 && goz2 ? (goz1.position + goz2.position) * .5f + ileri * .06f : kafa.position + Vector3.up * .09f + ileri * .12f;
            // bakış: gövde yönü + kafanın eğimi, yumuşatılmış (Mixamo kafa sallantısı mide bulandırmasın)
            var kafaIleri = Vector3.Slerp(ileri, kafa.rotation * Vector3.forward, .35f); var hedefRot = Quaternion.LookRotation(Vector3.Slerp(kafaIleri, ileri - Vector3.up * .15f, .5f));
            sekansT += Time.deltaTime;
            if (sekansIlk) { transform.SetPositionAndRotation(basPoz, basRot); sekansIlk = false; }
            float giris = Mathf.SmoothStep(0, 1, sekansT / .5f);
            transform.position = Vector3.Lerp(transform.position, goz, 1 - Mathf.Exp(-sekansYumusak * Mathf.Lerp(.5f, 1, giris) * Time.deltaTime));
            transform.rotation = Quaternion.Slerp(transform.rotation, hedefRot, 1 - Mathf.Exp(-sekansBakisYumusak * Time.deltaTime));
            kabinYaw = 0; kabinPitch = 6;
            return;
        }
        var k = Keyboard.current; var m = Mouse.current;
        if (k != null && k.cKey.wasPressedThisFrame) kabin = !kabin;
        Vector2 d = m != null ? m.delta.ReadValue() * .12f * Ayarlar.Fare * (Ayarlar.Acik ? 0 : 1) : Vector2.zero;
        if (kabin && kabinNokta)
        {
            kabinYaw = Mathf.Clamp(kabinYaw + d.x, -120, 120); kabinPitch = Mathf.Clamp(kabinPitch - d.y, -40, 50);
            float y = sekansT < 99 ? 1 - Mathf.Exp(-10 * Time.deltaTime) : 1; sekansT = sekansT < 99 && Vector3.Distance(transform.position, kabinNokta.position) < .01f ? 999 : sekansT;
            transform.position = Vector3.Lerp(transform.position, kabinNokta.position, y); transform.rotation = Quaternion.Slerp(transform.rotation, arac.rotation * Quaternion.Euler(kabinPitch, kabinYaw, 0), y);
            // çamurda patinaj: motorun zorlanması kabine titreme olarak geçer
            if (!camur) camur = arac.GetComponent<AracCamur>();
            if (camur && camur.Patinaj > .01f)
            {
                float p = camur.Patinaj, t = Time.time;
                transform.position += arac.TransformVector(new Vector3(Mathf.PerlinNoise(t * 17, 1) - .5f, Mathf.PerlinNoise(t * 21, 5) - .5f, 0) * .022f * p);
                transform.rotation *= Quaternion.Euler((Mathf.PerlinNoise(t * 9, 9) - .5f) * 1.4f * p, 0, (Mathf.PerlinNoise(t * 7, 13) - .5f) * 1.8f * p);
            }
        }
        else
        {
            yaw = Mathf.Lerp(yaw + d.x, 0, m != null && d.sqrMagnitude > .01f ? 0 : Time.deltaTime * 1.2f); pitch = Mathf.Clamp(pitch - d.y, -5, 40);
            var hedefYon = Quaternion.Euler(pitch, arac.eulerAngles.y + yaw, 0);
            var hedef = arac.position + Vector3.up * yukseklik - hedefYon * Vector3.forward * mesafe;
            // araziye gömülmesin
            if (Physics.Linecast(arac.position + Vector3.up * 1.5f, hedef, out var h, ~0, QueryTriggerInteraction.Ignore) && !h.transform.IsChildOf(arac)) hedef = h.point + h.normal * .3f;
            transform.position = Vector3.Lerp(transform.position, hedef, 1 - Mathf.Exp(-takipYumusaklik * Time.deltaTime));
            transform.rotation = Quaternion.LookRotation(arac.position + Vector3.up * 1.2f - transform.position);
        }
    }
}
