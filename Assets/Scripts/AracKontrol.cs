using UnityEngine;
using UnityEngine.InputSystem;

// Raptor sürüşü: WheelCollider, 4x4, otomatik vites mantığı (ileri/geri), el freni.
[RequireComponent(typeof(Rigidbody))]
public class AracKontrol : MonoBehaviour
{
    [System.Serializable] public class Teker { public WheelCollider c; public Transform gorsel; public bool on; public Quaternion ilkDonus; }
    public Teker[] tekerler;
    public Transform direksiyon; public float direksiyonAci = 270;
    public float motorTork = 2600, frenTork = 6000, elFreni = 9000, azamiHiz = 70, geriAzamiHiz = 18, donusAci = 34;
    [Header("Orman yolu (12-17)")]
    public float hizSiniri = 45;          // km/s, orman yolu için gerçekçi üst sınır
    public float virajDemiri = 22000;     // aynı akstaki iki tekerin süspansiyon farkını dengeler (yatma azalır)
    public float AzamiHiz => Mathf.Min(azamiHiz, hizSiniri);
    public Vector3 agirlikMerkezi = new Vector3(0, .35f, .1f);
    public bool kontrolde, motorAcik;
    [HideInInspector] public float testGaz = -9, testDir;   // otomatik deneme sürüşü için
    public float Hiz => rb ? rb.linearVelocity.magnitude * 3.6f : 0;   // km/s
    public float GazGirdisi { get; private set; }
    public bool GeriViteste => motorAcik && kontrolde && (IleriHiz < -1 || (GazGirdisi < -.1f && IleriHiz < 2));
    public float IleriHiz => rb ? Vector3.Dot(rb.linearVelocity, transform.forward) * 3.6f : 0;
    public float TekerKayma { get { float m = 0; foreach (var t in tekerler) if (t.c.GetGroundHit(out var h)) m = Mathf.Max(m, Mathf.Abs(h.forwardSlip)); return m; } }

    Rigidbody rb; float dir, gaz; Quaternion direksiyonIlk;

    void Awake()
    {
        rb = GetComponent<Rigidbody>(); rb.centerOfMass = agirlikMerkezi;
        if (direksiyon) direksiyonIlk = direksiyon.localRotation;
        foreach (var t in tekerler) if (t.gorsel) t.ilkDonus = t.gorsel.localRotation;
        // düşük hızda tekerlek titremesini azaltır
        altAdimKapali = System.Environment.CommandLine.Contains("-altAdimYok");
        if (!altAdimKapali && tekerler.Length > 0 && tekerler[0].c) tekerler[0].c.ConfigureVehicleSubsteps(5, 12, 15);
    }

    void Update()
    {
        var k = Keyboard.current; float hedefDir = 0, hedefGaz = 0; bool el = false;
        if (kontrolde && k != null)
        {
            hedefDir = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0);
            hedefGaz = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0);
            el = k.spaceKey.isPressed;
        }
        if (testGaz > -2) { hedefGaz = testGaz; hedefDir = testDir; }
        var gp = Gamepad.current;
        if (kontrolde && gp != null) { hedefDir += gp.leftStick.x.ReadValue(); hedefGaz += gp.rightTrigger.ReadValue() - gp.leftTrigger.ReadValue(); el |= gp.buttonSouth.isPressed; }
        // direksiyon yavaş döner ve hız arttıkça açı azalır
        float hizKat = Mathf.Lerp(1, .45f, Hiz / AzamiHiz);
        dir = Mathf.MoveTowards(dir, Mathf.Clamp(hedefDir, -1, 1) * hizKat, Time.deltaTime * (hedefDir == 0 ? 3.5f : 2.2f));
        gaz = Mathf.Clamp(hedefGaz, -1, 1); GazGirdisi = gaz; elBasili = el;
        if (direksiyon) direksiyon.localRotation = direksiyonIlk * Quaternion.Euler(0, 0, -dir * direksiyonAci / hizKat * .5f);
        foreach (var t in tekerler)
        {
            if (!t.gorsel) continue;
            t.c.GetWorldPose(out var p, out var q); t.gorsel.position = p; t.gorsel.rotation = q * t.ilkDonus;
        }
    }
    // 0 = tam sıkışmış, 1 = tamamen açık süspansiyon
    static float Sikisma(WheelCollider c, out bool yerde)
    {
        yerde = c.GetGroundHit(out var h); if (!yerde) return 1;
        return (-c.transform.InverseTransformPoint(h.point).y - c.radius) / c.suspensionDistance;
    }
    [HideInInspector] public string Durum; public static bool altAdimKapali;
    bool elBasili; public bool Frenliyor { get; private set; }

    void FixedUpdate()
    {
        float ileriHiz = Vector3.Dot(rb.linearVelocity, transform.forward) * 3.6f;
        float motor = 0, fren = 0;
        if (gaz > 0) { if (ileriHiz < -1) fren = frenTork * gaz; else motor = motorTork * gaz * Mathf.Clamp01((AzamiHiz - ileriHiz) / 8f); }   // sınıra yaklaştıkça tork söner
        else if (gaz < 0) { if (ileriHiz > 1) fren = frenTork * -gaz; else if (ileriHiz > -geriAzamiHiz) motor = motorTork * gaz * .6f; }
        else fren = 250;   // motor freni
        if (!motorAcik) motor = 0;
        if (!kontrolde) { motor = 0; fren = elFreni; }
        Frenliyor = kontrolde && (fren > 300 || elBasili);
        foreach (var t in tekerler)
        {
            t.c.motorTorque = motor / tekerler.Length;
            t.c.brakeTorque = fren + (elBasili && !t.on ? elFreni : 0);
            if (t.on) t.c.steerAngle = dir * donusAci;
        }
        if (testGaz > -2) { var w0 = tekerler[0].c; Durum = $"ileri={ileriHiz:F1} gaz={gaz:F1} motor={motor:F0} fren={fren:F0} rpm={w0.rpm:F0} yerde={w0.isGrounded} motorAcik={motorAcik} kontrol={kontrolde} adim={(altAdimKapali ? "kapali" : "acik")}"; }
        // viraj demiri: sol/sağ teker çiftleri
        for (int i = 0; i < tekerler.Length; i++) for (int j = i + 1; j < tekerler.Length; j++)
            {
                var a = tekerler[i]; var b = tekerler[j]; if (a.on != b.on) continue;
                float sa = Sikisma(a.c, out bool ya), sb = Sikisma(b.c, out bool yb); float kuv = (sa - sb) * virajDemiri;
                if (ya) rb.AddForceAtPosition(a.c.transform.up * -kuv, a.c.transform.position);
                if (yb) rb.AddForceAtPosition(b.c.transform.up * kuv, b.c.transform.position);
            }
        // aşırı hızda (yokuş aşağı) hafif sürükleme
        if (ileriHiz > AzamiHiz + 3) rb.AddForce(-rb.linearVelocity.normalized * (ileriHiz - AzamiHiz) * rb.mass * .08f);
        // düşük hızda yuvarlanmayı önlemek için hafif aşağı bastırma
        rb.AddForce(-transform.up * rb.linearVelocity.magnitude * 40);
    }
}
