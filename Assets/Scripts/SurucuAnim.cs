using System.Collections;
using UnityEngine;

// Araçtaki sürücü (Bob): binme / inme sekansı, kapı, eller direksiyonda (IK).
[RequireComponent(typeof(Animator))]
public class SurucuAnim : MonoBehaviour
{
    public Transform arac, solHedef, sagHedef, solDirsek, sagDirsek, kapi;
    public float kapiAci = 62;
    // araç yerel uzayında kök pozları (editörde hesaplandı)
    public Vector3 surusPoz, binisPoz, inisPoz; public float binisDon = 90;
    public float binisOturY, inisOturY;          // oturur kısımdaki kök yüksekliği
    public float binisHiz = 1.25f, inisHiz = 1.3f;
    public float binisKapiAcBas = .05f, binisKapiAcSon = .2f, binisKapiKapaBas = .8f, binisKapiKapaSon = .93f;
    public float inisKapiAcBas = .04f, inisKapiAcSon = .2f, inisKapiKapaBas = .84f, inisKapiKapaSon = .97f;
    public bool Gecis { get; private set; }
    public bool KapiKapali => kapiDurum < .05f;

    Animator an; float ik = 1, kapiDurum; Quaternion kapiIlk;
    // birinci şahıs (kabin kamerası): kafa, çekiç, çanta yalnız gölge; gövde/eller görünür
    public bool birinciSahis; bool uygulanan; Renderer[] gizlenecek;
    void OnEnable() { uygulanan = !birinciSahis; }
    void LateUpdate()
    {
        if (gizlenecek == null) gizlenecek = System.Array.FindAll(GetComponentsInChildren<Renderer>(true), r => r.name != "Body");
        if (uygulanan == birinciSahis) return; uygulanan = birinciSahis;
        foreach (var r in gizlenecek) r.shadowCastingMode = birinciSahis ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
    }

    void Awake() { an = GetComponent<Animator>(); if (kapi) kapiIlk = kapi.localRotation; }

    float YerY(Vector3 yerelXZ)
    {
        var w = arac.TransformPoint(new Vector3(yerelXZ.x, 2, yerelXZ.z)); float en = float.MaxValue; float y = arac.TransformPoint(new Vector3(0, binisOturY - .3f, 0)).y;
        foreach (var h in Physics.RaycastAll(w, Vector3.down, 8, ~0, QueryTriggerInteraction.Ignore)) if (!h.transform.IsChildOf(arac) && h.distance < en) { en = h.distance; y = h.point.y; }
        return arac.InverseTransformPoint(new Vector3(w.x, y, w.z)).y;
    }
    [Header("Kapı sesi")] public AudioSource kapiSes; public AudioClip kapiAcKlip, kapiKapaKlip;
    bool kapiAcik; float kapiSesBekle;
    public void Kapi(float a)
    {
        // açılmaya başlarken kol + kilit sesi, tamamen kapanınca çarpma sesi
        if (kapiSes)
        {
            if (!kapiAcik && kapiDurum < .02f && a >= .02f && Time.time > kapiSesBekle) { if (kapiAcKlip) kapiSes.PlayOneShot(kapiAcKlip, .85f); kapiAcik = true; kapiSesBekle = Time.time + .4f; }
            else if (kapiAcik && a <= .015f) { if (kapiKapaKlip) kapiSes.PlayOneShot(kapiKapaKlip, 1f); kapiAcik = false; }
        }
        KapiAyarla(a);
    }
    void KapiAyarla(float a) { kapiDurum = a; if (kapi) kapi.localRotation = kapiIlk * Quaternion.Euler(0, kapiAci * Mathf.SmoothStep(0, 1, a), 0); }
    static float Ara(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));

    public void Oturt() { StopAllCoroutines(); Gecis = false; transform.localPosition = surusPoz; transform.localRotation = Quaternion.identity; an.Play("Surus", 0, 0); ik = 1; Kapi(0); }

    public IEnumerator Bin()
    {
        Gecis = true; ik = 0; gameObject.SetActive(true);
        var rot = Quaternion.Euler(0, binisDon, 0); transform.localRotation = rot;
        float yer = YerY(binisPoz + rot * new Vector3(0, 0, .3f));
        an.speed = binisHiz; an.Play("Binis", 0, 0); an.Update(0);
        float t = 0;
        while (t < 1)
        {
            t = an.GetCurrentAnimatorStateInfo(0).IsName("Binis") ? an.GetCurrentAnimatorStateInfo(0).normalizedTime : t;
            float w = Mathf.SmoothStep(0, 1, Ara(t, .36f, .6f));
            transform.localPosition = new Vector3(binisPoz.x, Mathf.Lerp(yer, binisOturY, w), binisPoz.z);
            Kapi(t < binisKapiKapaBas ? Ara(t, binisKapiAcBas, binisKapiAcSon) : 1 - Ara(t, binisKapiKapaBas, binisKapiKapaSon));
            yield return null;
        }
        an.speed = 1; transform.localPosition = surusPoz; transform.localRotation = Quaternion.identity; an.CrossFade("Surus", .2f, 0, 0); Kapi(0);
        for (float a = 0; a < 1; a += Time.deltaTime / .4f) { ik = a; yield return null; }
        ik = 1; Gecis = false;
    }

    // inme bitince oyuncunun duracağı dünya konumu ve yönü
    public Vector3 InisBitisKonum { get; private set; }
    public Quaternion InisBitisYon { get; private set; }

    public IEnumerator In()
    {
        Gecis = true;
        for (float a = 1; a > 0; a -= Time.deltaTime / .2f) { ik = a; yield return null; }
        ik = 0; transform.localRotation = Quaternion.identity;
        an.speed = inisHiz; an.Play("Inis", 0, 0); an.Update(0);
        var bitis = inisPoz + new Vector3(-1.62f * transform.localScale.x / .9f, 0, .23f); float yer = YerY(bitis);
        float t = 0;
        while (t < 1)
        {
            t = an.GetCurrentAnimatorStateInfo(0).IsName("Inis") ? an.GetCurrentAnimatorStateInfo(0).normalizedTime : t;
            float w = Mathf.SmoothStep(0, 1, Ara(t, .3f, .56f));
            transform.localPosition = new Vector3(inisPoz.x, Mathf.Lerp(inisOturY, yer, w), inisPoz.z);
            Kapi(t < inisKapiKapaBas ? Ara(t, inisKapiAcBas, inisKapiAcSon) : 1 - Ara(t, inisKapiKapaBas, inisKapiKapaSon));
            yield return null;
        }
        Kapi(0); an.speed = 1;
        var kalca = an.GetBoneTransform(HumanBodyBones.Hips).position;
        InisBitisKonum = new Vector3(kalca.x, arac.TransformPoint(new Vector3(0, yer, 0)).y, kalca.z);
        InisBitisYon = Quaternion.LookRotation(Vector3.ProjectOnPlane(-arac.right, Vector3.up));
        Gecis = false;
    }

    void OnAnimatorIK(int katman)
    {
        if (!solHedef || !sagHedef) return;
        an.SetIKPositionWeight(AvatarIKGoal.LeftHand, ik); an.SetIKPositionWeight(AvatarIKGoal.RightHand, ik);
        an.SetIKPosition(AvatarIKGoal.LeftHand, solHedef.position); an.SetIKPosition(AvatarIKGoal.RightHand, sagHedef.position);
        an.SetIKRotationWeight(AvatarIKGoal.LeftHand, ik * .7f); an.SetIKRotationWeight(AvatarIKGoal.RightHand, ik * .7f);
        an.SetIKRotation(AvatarIKGoal.LeftHand, solHedef.rotation); an.SetIKRotation(AvatarIKGoal.RightHand, sagHedef.rotation);
        if (solDirsek) { an.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, ik); an.SetIKHintPosition(AvatarIKHint.LeftElbow, solDirsek.position); }
        if (sagDirsek) { an.SetIKHintPositionWeight(AvatarIKHint.RightElbow, ik); an.SetIKHintPosition(AvatarIKHint.RightElbow, sagDirsek.position); }
    }
}
