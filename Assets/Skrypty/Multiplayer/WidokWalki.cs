using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Widok walki u gościa walki sieciowej. Walka liczy się zawsze w układzie gospodarza walki (gospodarz na dole,
// gość na górze) - na obu komputerach ta sama symulacja, więc ten sam przebieg co do klatki. U gościa obraz
// planszy, postaci i efektów jest obrócony o 180° (osobna kamera-nakładka), a sala (warstwa "Otoczenie")
// zostaje jak zawsze - każdy widzi swoją drużynę na dole, salę z tej samej strony.
// Na czas rysowania nakładki słońce też jest obrócone (postacie oświetlone jak zwykle), a podświetlenia
// połówek planszy zamienione. Skrypty obracające paski/napisy do kamery używają WidokWalki.Kamera.
[DefaultExecutionOrder(5000)]
public class WidokWalki : MonoBehaviour
{
    public const string WarstwaOtoczenia = "Otoczenie";
    static readonly Quaternion Obrot = Quaternion.Euler(0f, 180f, 0f);

    public static bool Gosc { get; private set; }
    static WidokWalki inst;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ZerujStatyczne()
    {
        Gosc = false;
        inst = null;
    }

    Camera baza, walka;
    int maskaBazy = ~0;
    Light slonce;
    Quaternion slonceZapis;
    bool slonceObrocone;

    // kamera, do której obracają się paski życia, napisy i z której liczy się kursor
    public static Camera Kamera { get { return Gosc && inst != null && inst.walka != null ? inst.walka : Camera.main; } }

    public static void Ustaw(bool gosc)
    {
        if (gosc == Gosc)
            return;
        Camera m = Camera.main;
        if (m == null)
            return;
        if (inst == null)
        {
            inst = m.GetComponent<WidokWalki>();
            if (inst == null)
                inst = m.gameObject.AddComponent<WidokWalki>();
        }
        Gosc = gosc;
        inst.Przelacz(gosc);
    }

    void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += PrzedRysowaniem;
        RenderPipelineManager.endCameraRendering += PoRysowaniu;
    }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= PrzedRysowaniem;
        RenderPipelineManager.endCameraRendering -= PoRysowaniu;
    }

    void OnDestroy()
    {
        if (inst == this)
        {
            inst = null;
            Gosc = false;
        }
    }

    void Przelacz(bool gosc)
    {
        baza = GetComponent<Camera>();
        UniversalAdditionalCameraData daneBazy = baza.GetUniversalAdditionalCameraData();
        int ot = LayerMask.NameToLayer(WarstwaOtoczenia);
        int maskaOt = ot >= 0 ? 1 << ot : 0;
        if (gosc)
        {
            if (walka == null)
            {
                walka = new GameObject("Kamera_Walki").AddComponent<Camera>();
                walka.transform.SetParent(transform.parent, false);
            }
            walka.CopyFrom(baza);
            UniversalAdditionalCameraData daneWalki = walka.GetUniversalAdditionalCameraData();
            daneWalki.renderType = CameraRenderType.Overlay;
            daneWalki.renderPostProcessing = daneBazy.renderPostProcessing;
            maskaBazy = baza.cullingMask;
            baza.cullingMask = maskaBazy & maskaOt;                      // sala
            walka.cullingMask = maskaBazy & ~maskaOt;                    // plansza, postacie, efekty
            if (!daneBazy.cameraStack.Contains(walka))
                daneBazy.cameraStack.Add(walka);
            walka.enabled = true;
            UstawPoze();
            ZamienPodswietlenia();
        }
        else
        {
            if (walka != null)
            {
                daneBazy.cameraStack.Remove(walka);
                walka.enabled = false;
            }
            baza.cullingMask = maskaBazy;
            ZamienPodswietlenia();   // z powrotem
        }
    }

    void LateUpdate()
    {
        if (Gosc && walka != null)
            UstawPoze();
    }

    // nakładka = kamera gry obrócona o 180° wokół środka planszy
    void UstawPoze()
    {
        Vector3 c = SrodekPlanszy();
        walka.transform.SetPositionAndRotation(c + Obrot * (baza.transform.position - c), Obrot * baza.transform.rotation);
        walka.fieldOfView = baza.fieldOfView;
        walka.nearClipPlane = baza.nearClipPlane;
        walka.farClipPlane = baza.farClipPlane;
    }

    void PrzedRysowaniem(ScriptableRenderContext k, Camera c)
    {
        if (!Gosc || c != walka)
            return;
        if (slonce == null)
            slonce = RenderSettings.sun != null ? RenderSettings.sun : FindAnyObjectByType<Light>();
        if (slonce != null)
        {
            slonceZapis = slonce.transform.rotation;
            slonce.transform.rotation = Obrot * slonceZapis;
            slonceObrocone = true;
        }
    }

    void PoRysowaniu(ScriptableRenderContext k, Camera c)
    {
        if (c != walka || !slonceObrocone)
            return;
        slonce.transform.rotation = slonceZapis;
        slonceObrocone = false;
    }

    // podświetlenie "mojej połowy" (materiały pól) - zamiana z polem naprzeciwko, żeby u gościa świeciła jego strona
    static void ZamienPodswietlenia()
    {
        Plansza p = Plansza.Instancja;
        if (p == null)
            return;
        for (int w = 0; w < p.Wiersze / 2; w++)
            for (int k = 0; k < p.Kolumny; k++)
            {
                Pole a = p.DajPole(w, k), b = p.DajPole(p.Wiersze - 1 - w, p.Kolumny - 1 - k);
                MeshRenderer ra = a != null ? a.GetComponent<MeshRenderer>() : null, rb = b != null ? b.GetComponent<MeshRenderer>() : null;
                if (ra == null || rb == null)
                    continue;
                Material[] ma = ra.sharedMaterials;
                ra.sharedMaterials = rb.sharedMaterials;
                rb.sharedMaterials = ma;
            }
    }

    static Vector3 SrodekPlanszy()
    {
        Plansza p = Plansza.Instancja;
        if (p == null)
            return Vector3.zero;
        Vector3 s = Vector3.zero;
        int n = 0;
        foreach (Pole pole in p.PolaPlanszy())
            if (!pole.NaLawce)
            {
                s += pole.transform.position;
                n++;
            }
        return n > 0 ? s / n : Vector3.zero;
    }
}
