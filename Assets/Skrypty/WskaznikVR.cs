using System.Collections.Generic;
using Oculus.Interaction.Input;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR;
using UnityEngine.UI;
using UnityEngine.XR;

// Obsługa gogli Meta Quest (VR) oparta o komponenty Meta XR Core SDK (com.meta.xr.sdk.core)
// oraz Meta XR Interaction SDK (com.meta.xr.sdk.interaction.ovr):
// - Tworzy hierarchię OVRCameraRig + OVRManager (TrackingSpace -> CenterEyeAnchor, Left/RightHandAnchor, Left/RightControllerAnchor).
// - Podpina potok danych Meta XR Interaction SDK: OVRCameraRigRef, TrackingToWorldTransformerOVR,
//   FromOVRControllerDataSource oraz Controller (kalibrowany pointer pose dla Quest 1/2/Pro/3/3S).
// - Renderuje oficjalne modele 3D kontrolerów Quest przez OVRControllerPrefab / OVRControllerHelper
//   (z automatycznym fallbackiem w edytorze bez gogli).
// - Odczytuje wejście przez OVRInput + Interaction SDK Controller (z zapasowym fallbackiem OpenXR / mysz w edytorze)
//   i wspiera haptykę kontrolerów (OVRInput.SetControllerVibration).
// - Przełącza Canvasy UI (Menu, HUD ze sklepem i kartami) w tryb World Space w centrum pola widzenia,
//   płynnie podążający za wzrokiem wyłącznie w osi poziomej (yaw).
// - Obsługuje skróty na kontrolerze Quest:
//   * Trigger (spust) / Grip (chwyt): klikanie kart w sklepie, suwaków, przycisków, łapanie bohaterów i przedmiotów
//   * Przycisk A (prawy kontroler): Start walki (jak Spacja) lub Nowa runda po walce (jak R)
//   * Przycisk B (prawy kontroler): Odśwież sklep (jak przycisk Odśwież)
//   * Przycisk X (lewy kontroler): Powrót do Menu głównego
//   * Przycisk Y (lewy kontroler): Pokaż/ukryj panel Debug (jak F1)
//   * Gałki analogowe (Thumbstick): przesuwanie / obracanie widoku wokół stołu z planszą
[DefaultExecutionOrder(-50)]
public class WskaznikVR : MonoBehaviour
{
    public static WskaznikVR Instancja { get; private set; }

    // Cały projekt działa w trybie VR
    public static bool CzyVR { get { return true; } }

    // Czy wiązka lasera trafia aktualnie w aktywny element interfejsu (przycisk, kartę, panel, suwak)
    public static bool NadUI { get { return Instancja != null && Instancja.nadUI; } }

    // Aktywne instancje komponentów Meta XR SDK w bieżącej scenie
    public OVRCameraRig CameraRigOVR { get { return ovrCameraRig; } }
    public OVRManager ManagerOVR { get { return ovrManager; } }
    public IController KontrolerPrawyISDK { get { return kontrolerPrawyISDK; } }
    public IController KontrolerLewyISDK { get { return kontrolerLewyISDK; } }

    // Zunifikowane właściwości wejścia
    public static Vector2 PozycjaEkranowa
    {
        get
        {
            if (Instancja != null && Instancja.uzywaLasera)
                return Instancja.pozycjaWirtualna;
            return Mouse.current != null ? Mouse.current.position.ReadValue() : new Vector2(-1f, -1f);
        }
    }

    public static bool Klik
    {
        get
        {
            bool vr = Instancja != null && Instancja.klikVR;
            bool mysz = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            return vr || mysz;
        }
    }

    public static bool Trzymany
    {
        get
        {
            bool vr = Instancja != null && Instancja.trzymanyVR;
            bool mysz = Mouse.current != null && Mouse.current.leftButton.isPressed;
            return vr || mysz;
        }
    }

    public static bool Puszczony
    {
        get
        {
            bool vr = Instancja != null && Instancja.puszczonyVR;
            bool mysz = Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame;
            return vr || mysz;
        }
    }

    public static bool StartWalkiLubRundyVR { get { return Instancja != null && Instancja.przyciskA; } }
    public static bool PrzelaczDebugVR { get { return Instancja != null && Instancja.przyciskY; } }

    // Krótki impuls haptyczny na aktywnym kontrolerze Meta Quest (przez OVRInput)
    public static void Wibruj(float amplituda = 0.35f, float czas = 0.05f, float czestotliwosc = 0.5f)
    {
        if (Instancja != null)
            Instancja.UruchomWibracje(amplituda, czas, czestotliwosc);
    }

    public static Ray Promien(Camera zapasowaKamera = null)
    {
        if (Instancja != null && Instancja.uzywaLasera)
            return Instancja.promienLasera;
        Camera k = zapasowaKamera != null ? zapasowaKamera : Camera.main;
        if (k == null)
            return new Ray(Vector3.zero, Vector3.forward);
        Vector2 m = Mouse.current != null ? Mouse.current.position.ReadValue() : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        return k.ScreenPointToRay(m);
    }

    // Sprawdza czy wskaźnik VR znajduje się wewnątrz danego RectTransforma (bezpośrednio w 3D dla Canvasów WorldSpace)
    public static bool ZawieraPunkt(RectTransform rt, Vector2 punktEkranowy)
    {
        if (rt == null || !rt.gameObject.activeInHierarchy)
            return false;
        Canvas c = rt.GetComponentInParent<Canvas>();
        if (c != null && c.renderMode == RenderMode.WorldSpace && Instancja != null && Instancja.uzywaLasera)
        {
            Plane pl = new Plane(rt.forward, rt.position);
            float odl;
            if (pl.Raycast(Instancja.promienLasera, out odl) && odl > 0.05f && odl < 25f)
            {
                Vector3 p = Instancja.promienLasera.GetPoint(odl);
                Vector3 lok = rt.InverseTransformPoint(p);
                return rt.rect.Contains(new Vector2(lok.x, lok.y));
            }
            return false;
        }
        Camera kam = (c != null && c.renderMode != RenderMode.ScreenSpaceOverlay) ? (c.worldCamera != null ? c.worldCamera : Camera.main) : null;
        return RectTransformUtility.RectangleContainsScreenPoint(rt, punktEkranowy, kam);
    }

    // Przelicza punkt ze świata 3D (np. róg elementu na Canvasie WorldSpace) na piksele ekranowe
    public static Vector2 SwiatNaEkran(Vector3 punktSwiata, Canvas canvas = null)
    {
        if (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            return punktSwiata;
        Camera kam = canvas != null && canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
        if (kam == null)
            return punktSwiata;
        return kam.WorldToScreenPoint(punktSwiata);
    }

    // Automatyczne utworzenie menedżera VR po wczytaniu dowolnej sceny
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void InicjalizujNaScenie()
    {
        if (Instancja == null)
        {
            GameObject go = new GameObject("System_VR_MetaQuest");
            DontDestroyOnLoad(go);
            Instancja = go.AddComponent<WskaznikVR>();
        }
    }

    // ---------- Canvasy podążające poziomo za wzrokiem ----------

    class SledzonyCanvas
    {
        public Canvas canvas;
        public RectTransform rt;
        public float odleglosc;
        public float przesuniecieY;
        public float predkoscPodazania;
        public float obecnyYaw;
        public Vector3 obecnySrodek;
        public bool zainicjalizowany;
    }

    static readonly List<SledzonyCanvas> sledzoneCanvasy = new List<SledzonyCanvas>();

    // Przekształca Canvas w przestrzenną tablicę 3D przed graczem w VR,
    // podążającą płynnie za wzrokiem wyłącznie w osi poziomej (yaw).
    public static void DostosujCanvasDoVR(Canvas canvas, float odleglosc = 2.2f, float skala = 0.0014f, float przesuniecieY = 0f, float predkoscPodazania = 6f)
    {
        if (canvas == null)
            return;

        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = Camera.main;
        CanvasScaler sk = canvas.GetComponent<CanvasScaler>();
        if (sk != null)
        {
            sk.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            sk.scaleFactor = 1f;
        }

        RectTransform rt = canvas.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(1917f, 1078f);
        rt.localScale = Vector3.one * skala;

        // Rejestrujemy (lub aktualizujemy) Canvas na liście podążających poziomo za wzrokiem
        SledzonyCanvas wpis = null;
        for (int i = 0; i < sledzoneCanvasy.Count; i++)
        {
            if (sledzoneCanvasy[i].canvas == canvas)
            {
                wpis = sledzoneCanvasy[i];
                break;
            }
        }
        if (wpis == null)
        {
            wpis = new SledzonyCanvas { canvas = canvas, rt = rt };
            sledzoneCanvasy.Add(wpis);
        }

        wpis.odleglosc = odleglosc;
        wpis.przesuniecieY = przesuniecieY;
        wpis.predkoscPodazania = predkoscPodazania;
        wpis.zainicjalizowany = false;

        if (Instancja != null)
            Instancja.AktualizujSledzaceCanvasy(true);
    }

    // Przeciążenie wstecznie kompatybilne — również włącza poziome podążanie za wzrokiem
    public static void DostosujCanvasDoVR(Canvas canvas, Vector3 pozycjaSwiata, Quaternion obrotSwiata, float skala = 0.0014f)
    {
        float odl = 2.2f;
        Camera kam = Camera.main;
        if (kam != null)
            odl = Mathf.Clamp(Vector3.Distance(kam.transform.position, pozycjaSwiata), 1.5f, 3.5f);
        DostosujCanvasDoVR(canvas, odl, skala, 0f, 6f);
    }

    // ---------- Komponenty Meta XR Core SDK & Meta XR Interaction SDK ----------

    OVRCameraRig ovrCameraRig;
    OVRManager ovrManager;
    OVRCameraRigRef cameraRigRef;
    TrackingToWorldTransformerOVR trackingTransformer;
    FromOVRControllerDataSource zrodloPrawyISDK;
    FromOVRControllerDataSource zrodloLewyISDK;
    Controller kontrolerPrawyISDK;
    Controller kontrolerLewyISDK;

    Transform rigRoot;
    Transform cameraOffset;
    Camera kameraGlowna;
    Transform prawyKontroler, lewyKontroler;
    GameObject prawyModelZapasowy, lewyModelZapasowy;
    bool maPrefabKontroleraOVR;

    LineRenderer liniaLasera;
    Transform kropkaLasera;

    bool aktywnaLewaReka;
    bool uzywaLasera;
    bool nadUI;
    Ray promienLasera;
    Vector2 pozycjaWirtualna = new Vector2(-1f, -1f);

    bool klikVR, trzymanyVR, puszczonyVR;
    bool poprzTrigger;
    bool klikKontroler, trzymanyKontroler, puszczonyKontroler;
    bool poprzTriggerKontroler;
    bool przyciskA, przyciskB, przyciskX, przyciskY;
    bool poprzA, poprzB, poprzX, poprzY;
    bool poprzStickKlik;

    // Stan haptyki OVRInput
    float koniecWibracji;
    OVRInput.Controller wibrujacyKontroler = OVRInput.Controller.None;

    // Podgląd obrotu głowy w edytorze bez fizycznych gogli (PPM + ruch myszką)
    float edytorYaw, edytorPitch;
    bool edytorKatyZainicjalizowane;

    GameObject najechanyObiektUI;
    GameObject wcisnietyObiektUI;
    GameObject przeciaganyObiektUI;
    Slider przeciaganySuwak;
    TouchScreenKeyboard klawiaturaVR;
    InputField aktywnePoleTekstowe;
    TMP_InputField aktywnePoleTMP;
    Canvas trafionyCanvas;
    Vector3 punktNaCanvasie;
    bool maPunktNaCanvasie;
    readonly List<Graphic> trafioneGrafiki3D = new List<Graphic>();
    readonly List<Graphic> buforGrafik = new List<Graphic>();
    readonly List<CanvasGroup> buforGrup = new List<CanvasGroup>();
    readonly List<RaycastResult> wynikiUI = new List<RaycastResult>();

    void Awake()
    {
        if (Instancja != null && Instancja != this)
        {
            Destroy(gameObject);
            return;
        }
        Instancja = this;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += PoZaladowaniuSceny;
    }

    void OnDisable()
    {
        ZatrzymajWibracje();
        ZamknijKlawiatureVR();
        WyczyscStanUI();
    }

    void OnApplicationFocus(bool maFocus)
    {
        if (!maFocus)
        {
            ZatrzymajWibracje();
            ResetujStanWejscia();
        }
    }

    void OnApplicationPause(bool pauza)
    {
        if (pauza)
        {
            ZatrzymajWibracje();
            ResetujStanWejscia();
        }
    }

    void ResetujStanWejscia()
    {
        poprzTrigger = false;
        poprzTriggerKontroler = false;
        poprzA = poprzB = poprzX = poprzY = false;
        poprzStickKlik = false;
        WyczyscStanUI();
    }

    void WyczyscStanUI()
    {
        if (najechanyObiektUI != null && EventSystem.current != null)
            ExecuteEvents.Execute(najechanyObiektUI, new PointerEventData(EventSystem.current), ExecuteEvents.pointerExitHandler);
        najechanyObiektUI = null;
        wcisnietyObiektUI = null;
        przeciaganyObiektUI = null;
        przeciaganySuwak = null;
        trafionyCanvas = null;
        maPunktNaCanvasie = false;
        trafioneGrafiki3D.Clear();
    }

    void ZamknijKlawiatureVR()
    {
        if (klawiaturaVR != null && klawiaturaVR.active)
            klawiaturaVR.active = false;
        klawiaturaVR = null;
        aktywnePoleTekstowe = null;
        aktywnePoleTMP = null;
    }

    void OnDestroy()
    {
        ZatrzymajWibracje();
        ZamknijKlawiatureVR();
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= PoZaladowaniuSceny;
    }

    void Start()
    {
        SkonfigurujScene();
    }

    void PoZaladowaniuSceny(UnityEngine.SceneManagement.Scene scena, UnityEngine.SceneManagement.LoadSceneMode tryb)
    {
        SkonfigurujScene();
    }

    void SkonfigurujScene()
    {
        ZatrzymajWibracje();
        ZamknijKlawiatureVR();
        WyczyscStanUI();
        sledzoneCanvasy.RemoveAll(s => s.canvas == null || s.rt == null);
        edytorKatyZainicjalizowane = false;

        kameraGlowna = Camera.main;
        if (kameraGlowna == null)
            return;

        ZbudujRigMetaXR(kameraGlowna);
        PrzelaczIstniejaceCanvasyNaVR();
        AktualizujSledzaceCanvasy(true);
    }

    void ZbudujRigMetaXR(Camera kam)
    {
        // Wyłączamy skrypty wymuszające sztywną pozycję kamery na PC
        BlokadaKamery blokada = kam.GetComponent<BlokadaKamery>();
        if (blokada != null)
            blokada.enabled = false;
        WolnaKamera wolna = kam.GetComponent<WolnaKamera>();
        if (wolna != null)
            wolna.enabled = false;

        OVRCameraRig istniejacyRig = kam.GetComponentInParent<OVRCameraRig>();
        if (istniejacyRig != null)
        {
            ovrCameraRig = istniejacyRig;
            ovrManager = istniejacyRig.GetComponent<OVRManager>();
            rigRoot = istniejacyRig.transform;
            cameraOffset = istniejacyRig.trackingSpace;
            prawyKontroler = istniejacyRig.rightControllerAnchor != null ? istniejacyRig.rightControllerAnchor : istniejacyRig.rightHandAnchor;
            lewyKontroler = istniejacyRig.leftControllerAnchor != null ? istniejacyRig.leftControllerAnchor : istniejacyRig.leftHandAnchor;
            PodlaczInteractionSDK(rigRoot);
            StworzWizualizacjeLasera();
            return;
        }

        if (rigRoot == null || ovrCameraRig == null || kam.transform.parent != cameraOffset)
        {
            Vector3 startPoz = kam.transform.position;
            Quaternion startRot = kam.transform.rotation;

            // Płaski kierunek patrzenia (bez pochylenia w dół, bo w VR głowa patrzy naturalnie)
            Vector3 przod = startRot * Vector3.forward;
            przod.y = 0f;
            if (przod.sqrMagnitude < 0.001f)
                przod = Vector3.forward;
            Quaternion obrotStolu = Quaternion.LookRotation(przod.normalized, Vector3.up);

            // 1. Tworzymy OVRCameraRig + OVRManager (Meta XR Core SDK) w stanie nieaktywnym,
            //    aby Awake() odnalazł gotowe TrackingSpace i CenterEyeAnchor z istniejącą kamerą URP.
            GameObject rigObj = new GameObject("OVRCameraRig");
            rigObj.SetActive(false);
            rigRoot = rigObj.transform;
            rigRoot.position = startPoz - Vector3.up * 0.25f;
            rigRoot.rotation = obrotStolu;

            GameObject trackingSpaceObj = new GameObject("TrackingSpace");
            cameraOffset = trackingSpaceObj.transform;
            cameraOffset.SetParent(rigRoot, false);

            // Usuwamy skybox w VR i ustawiamy jednolite ciemne tło
            RenderSettings.skybox = null;
            kam.clearFlags = CameraClearFlags.SolidColor;
            kam.backgroundColor = new Color(0.06f, 0.06f, 0.08f, 1f);

            // Przenosimy istniejącą kamerę sceny jako CenterEyeAnchor (zachowując URP post-processing i AudioListener)
            kam.gameObject.name = "CenterEyeAnchor";
            kam.tag = "MainCamera";
            kam.transform.SetParent(cameraOffset, false);
            kam.transform.localPosition = Vector3.zero;
            kam.transform.localRotation = Quaternion.identity;
            kam.transform.localScale = Vector3.one;
            kam.nearClipPlane = 0.05f;

            ovrManager = rigObj.AddComponent<OVRManager>();
            ovrManager.trackingOriginType = OVRManager.TrackingOrigin.EyeLevel;
            ovrManager.usePositionTracking = true;
            ovrManager.useRotationTracking = true;
            ovrManager.LateControllerUpdate = true;

            ovrCameraRig = rigObj.AddComponent<OVRCameraRig>();
            ovrCameraRig.usePerEyeCameras = false;
            ovrCameraRig.disableEyeAnchorCameras = false;

            // Aktywacja wywołuje OVRManager.Awake() i OVRCameraRig.EnsureGameObjectIntegrity(),
            // tworząc Left/RightEyeAnchor, Left/RightHandAnchor oraz Left/RightControllerAnchor.
            rigObj.SetActive(true);
            ovrCameraRig.EnsureGameObjectIntegrity();

            prawyKontroler = ovrCameraRig.rightControllerAnchor != null ? ovrCameraRig.rightControllerAnchor : ovrCameraRig.rightHandAnchor;
            lewyKontroler = ovrCameraRig.leftControllerAnchor != null ? ovrCameraRig.leftControllerAnchor : ovrCameraRig.leftHandAnchor;

            // ControllerAnchor musi pozostać w (0,0,0) względem HandAnchor, inaczej modele kontrolerów w Quest są przesunięte!
            if (ovrCameraRig.rightControllerAnchor != null)
            {
                ovrCameraRig.rightControllerAnchor.localPosition = Vector3.zero;
                ovrCameraRig.rightControllerAnchor.localRotation = Quaternion.identity;
            }
            if (ovrCameraRig.leftControllerAnchor != null)
            {
                ovrCameraRig.leftControllerAnchor.localPosition = Vector3.zero;
                ovrCameraRig.leftControllerAnchor.localRotation = Quaternion.identity;
            }
            // Domyślne pozycje startowe wyłącznie na HandAnchor (nadpisywane co klatkę przez Quest / OpenXR)
            if (ovrCameraRig.rightHandAnchor != null)
                ovrCameraRig.rightHandAnchor.localPosition = new Vector3(0.22f, -0.2f, 0.35f);
            if (ovrCameraRig.leftHandAnchor != null)
                ovrCameraRig.leftHandAnchor.localPosition = new Vector3(-0.22f, -0.2f, 0.35f);

            // 2. Podpinamy modele 3D kontrolerów Meta Quest (OVRControllerPrefab z OVRControllerHelper)
            PodlaczModeleKontrolerowOVR();

            // 3. Podpinamy potok danych Meta XR Interaction SDK (OVRCameraRigRef + FromOVRControllerDataSource + Controller)
            PodlaczInteractionSDK(rigRoot);

            // 4. Wiązka lasera i punkt trafienia
            StworzWizualizacjeLasera();
        }
    }

    void PodlaczModeleKontrolerowOVR()
    {
        GameObject prefabOVR = ZaladujPrefabKontroleraOVR();
        maPrefabKontroleraOVR = prefabOVR != null;

        prawyModelZapasowy = KonfigurujWizualizacjeKontrolera(prawyKontroler, OVRInput.Controller.RTouch, prefabOVR);
        lewyModelZapasowy = KonfigurujWizualizacjeKontrolera(lewyKontroler, OVRInput.Controller.LTouch, prefabOVR);
    }

    static GameObject ZaladujPrefabKontroleraOVR()
    {
        KonfiguracjaAssetowMetaXR zasoby = KonfiguracjaAssetowMetaXR.Zaladuj();
        if (zasoby != null && zasoby.prefabKontroleraOVR != null)
            return zasoby.prefabKontroleraOVR;

#if UNITY_EDITOR
        return UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Packages/com.meta.xr.sdk.core/Prefabs/OVRControllerPrefab.prefab");
#else
        return null;
#endif
    }

    GameObject KonfigurujWizualizacjeKontrolera(Transform kotwica, OVRInput.Controller typKontrolera, GameObject prefabOVR)
    {
        if (kotwica == null)
            return null;

        if (prefabOVR != null)
        {
            GameObject inst = Instantiate(prefabOVR, kotwica, false);
            inst.name = typKontrolera == OVRInput.Controller.RTouch ? "OVRController_Prawy" : "OVRController_Lewy";
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            OVRControllerHelper helper = inst.GetComponent<OVRControllerHelper>();
            if (helper != null)
            {
                helper.m_controller = typKontrolera;
                helper.m_showState = OVRInput.InputDeviceShowState.Always;
            }
        }

        // Prosty model zapasowy widoczny wyłącznie w edytorze bez aktywnego kontrolera OVR
        GameObject zapasowy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        zapasowy.name = "Model_Kontrolera_Zapasowy";
        Destroy(zapasowy.GetComponent<Collider>());
        zapasowy.transform.SetParent(kotwica, false);
        zapasowy.transform.localPosition = new Vector3(0f, 0f, -0.05f);
        zapasowy.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        zapasowy.transform.localScale = new Vector3(0.032f, 0.055f, 0.032f);
        Renderer r = zapasowy.GetComponent<Renderer>();
        Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (sh != null && r != null)
        {
            Material m = new Material(sh);
            m.SetColor("_BaseColor", new Color(0.18f, 0.2f, 0.24f));
            r.sharedMaterial = m;
        }
        return zapasowy;
    }

    void PodlaczInteractionSDK(Transform rodzicRiga)
    {
        if (ovrCameraRig == null || rodzicRiga == null)
            return;

        Transform istniejacy = rodzicRiga.Find("MetaXR_Interaction");
        if (istniejacy != null)
        {
            cameraRigRef = istniejacy.GetComponent<OVRCameraRigRef>();
            trackingTransformer = istniejacy.GetComponent<TrackingToWorldTransformerOVR>();
            Transform prawyT = istniejacy.Find("ISDK_Controller_Right");
            Transform lewyT = istniejacy.Find("ISDK_Controller_Left");
            if (prawyT != null)
            {
                zrodloPrawyISDK = prawyT.GetComponent<FromOVRControllerDataSource>();
                kontrolerPrawyISDK = prawyT.GetComponent<Controller>();
            }
            if (lewyT != null)
            {
                zrodloLewyISDK = lewyT.GetComponent<FromOVRControllerDataSource>();
                kontrolerLewyISDK = lewyT.GetComponent<Controller>();
            }
            return;
        }

        // Budujemy w stanie nieaktywnym, aby wstrzyknąć zależności przed Start() i uniknąć asercji ISDK
        GameObject isdkRoot = new GameObject("MetaXR_Interaction");
        isdkRoot.SetActive(false);
        isdkRoot.transform.SetParent(rodzicRiga, false);

        cameraRigRef = isdkRoot.AddComponent<OVRCameraRigRef>();
        cameraRigRef.InjectAllOVRCameraRigRef(ovrCameraRig, false);

        trackingTransformer = isdkRoot.AddComponent<TrackingToWorldTransformerOVR>();
        trackingTransformer.InjectAllTrackingToWorldTransformerOVR(cameraRigRef);

        // Prawy kontroler (Meta XR Interaction SDK)
        GameObject prawyObj = new GameObject("ISDK_Controller_Right");
        prawyObj.transform.SetParent(isdkRoot.transform, false);
        zrodloPrawyISDK = prawyObj.AddComponent<FromOVRControllerDataSource>();
        zrodloPrawyISDK.InjectAllFromOVRControllerDataSource(
            DataSource<ControllerDataAsset>.UpdateModeFlags.UnityUpdate,
            null,
            Handedness.Right,
            cameraRigRef,
            trackingTransformer);
        kontrolerPrawyISDK = prawyObj.AddComponent<Controller>();
        kontrolerPrawyISDK.InjectAllController(
            DataSource<ControllerDataAsset>.UpdateModeFlags.AfterPreviousStep,
            zrodloPrawyISDK,
            zrodloPrawyISDK,
            false);

        // Lewy kontroler (Meta XR Interaction SDK)
        GameObject lewyObj = new GameObject("ISDK_Controller_Left");
        lewyObj.transform.SetParent(isdkRoot.transform, false);
        zrodloLewyISDK = lewyObj.AddComponent<FromOVRControllerDataSource>();
        zrodloLewyISDK.InjectAllFromOVRControllerDataSource(
            DataSource<ControllerDataAsset>.UpdateModeFlags.UnityUpdate,
            null,
            Handedness.Left,
            cameraRigRef,
            trackingTransformer);
        kontrolerLewyISDK = lewyObj.AddComponent<Controller>();
        kontrolerLewyISDK.InjectAllController(
            DataSource<ControllerDataAsset>.UpdateModeFlags.AfterPreviousStep,
            zrodloLewyISDK,
            zrodloLewyISDK,
            false);

        isdkRoot.SetActive(true);
    }

    void StworzWizualizacjeLasera()
    {
        if (liniaLasera != null)
            return;

        GameObject laserObj = new GameObject("Laser_VR");
        laserObj.transform.SetParent(transform, false);
        liniaLasera = laserObj.AddComponent<LineRenderer>();
        liniaLasera.positionCount = 2;
        liniaLasera.startWidth = 0.008f;
        liniaLasera.endWidth = 0.003f;
        liniaLasera.useWorldSpace = true;
        liniaLasera.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        liniaLasera.receiveShadows = false;

        Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
        Material mat = new Material(sh);
        mat.SetColor("_BaseColor", new Color(0.2f, 0.85f, 1f, 0.9f));
        mat.color = new Color(0.2f, 0.85f, 1f, 0.9f);
        liniaLasera.sharedMaterial = mat;

        GameObject kropka = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        kropka.name = "Kropka_Lasera";
        Destroy(kropka.GetComponent<Collider>());
        kropka.transform.SetParent(transform, false);
        kropka.transform.localScale = Vector3.one * 0.04f;
        Renderer kr = kropka.GetComponent<Renderer>();
        kr.sharedMaterial = mat;
        kr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        kropkaLasera = kropka.transform;
    }

    void Update()
    {
        if (kameraGlowna == null)
            kameraGlowna = Camera.main;

        if ((rigRoot == null || ovrCameraRig == null) && kameraGlowna != null)
        {
            ZbudujRigMetaXR(kameraGlowna);
            PrzelaczIstniejaceCanvasyNaVR();
            AktualizujSledzaceCanvasy(true);
        }

        // Klawisz F2: natychmiastowe wycentrowanie HUD/Menu przed wzrokiem
        if (Keyboard.current != null && Keyboard.current.f2Key.wasPressedThisFrame)
            AktualizujSledzaceCanvasy(true);

        AktualizujWibracje();
        AktualizujKlawiatureVR();
        AktualizujSledzenieXR();
        OdczytajPrzyciskiKontrolerow();
        AktualizujPromienLasera();
        ObsluzSkrotyVR();
    }

    void LateUpdate()
    {
        AktualizujSledzaceCanvasy(false);
    }

    void UruchomWibracje(float amplituda, float czas, float czestotliwosc)
    {
        if (!OVRManager.OVRManagerinitialized)
            return;

        OVRInput.Controller cel = aktywnaLewaReka ? OVRInput.Controller.LTouch : OVRInput.Controller.RTouch;
        if (!OVRInput.IsControllerConnected(cel))
            return;

        if (wibrujacyKontroler != OVRInput.Controller.None && wibrujacyKontroler != cel)
            OVRInput.SetControllerVibration(0f, 0f, wibrujacyKontroler);

        wibrujacyKontroler = cel;
        koniecWibracji = Time.unscaledTime + Mathf.Clamp(czas, 0.01f, 0.35f);
        OVRInput.SetControllerVibration(Mathf.Clamp01(czestotliwosc), Mathf.Clamp01(amplituda), cel);
    }

    void AktualizujWibracje()
    {
        if (wibrujacyKontroler != OVRInput.Controller.None && Time.unscaledTime >= koniecWibracji)
            ZatrzymajWibracje();
    }

    void ZatrzymajWibracje()
    {
        if (wibrujacyKontroler == OVRInput.Controller.None)
            return;
        if (OVRManager.OVRManagerinitialized)
            OVRInput.SetControllerVibration(0f, 0f, wibrujacyKontroler);
        wibrujacyKontroler = OVRInput.Controller.None;
    }

    void AktualizujSledzaceCanvasy(bool natychmiast)
    {
        if (kameraGlowna == null)
            kameraGlowna = Camera.main;
        if (kameraGlowna == null)
            return;

        Vector3 pozKamery = kameraGlowna.transform.position;
        Vector3 przod = kameraGlowna.transform.forward;
        przod.y = 0f;
        // Gdy gracz patrzy niemal pionowo w dół/górę, zachowujemy ostatni kąt poziomy, żeby HUD nie wirował
        bool maPoziomy = przod.sqrMagnitude > 0.02f;
        float docelowyYaw = 0f;
        if (maPoziomy)
        {
            przod.Normalize();
            docelowyYaw = Mathf.Atan2(przod.x, przod.z) * Mathf.Rad2Deg;
        }

        float dt = Time.unscaledDeltaTime;

        for (int i = sledzoneCanvasy.Count - 1; i >= 0; i--)
        {
            SledzonyCanvas s = sledzoneCanvasy[i];
            if (s.canvas == null || s.rt == null)
            {
                sledzoneCanvasy.RemoveAt(i);
                continue;
            }

            if (s.canvas.worldCamera != kameraGlowna)
                s.canvas.worldCamera = kameraGlowna;

            if (!s.zainicjalizowany)
            {
                Vector3 startKier = maPoziomy ? przod : (rigRoot != null ? rigRoot.forward : Vector3.forward);
                startKier.y = 0f;
                if (startKier.sqrMagnitude < 0.001f)
                    startKier = Vector3.forward;
                startKier.Normalize();

                s.obecnyYaw = Mathf.Atan2(startKier.x, startKier.z) * Mathf.Rad2Deg;
                s.obecnySrodek = pozKamery;
                s.zainicjalizowany = true;
            }
            else
            {
                if (maPoziomy)
                {
                    if (natychmiast)
                        s.obecnyYaw = docelowyYaw;
                    else
                    {
                        float tYaw = 1f - Mathf.Exp(-s.predkoscPodazania * dt);
                        s.obecnyYaw = Mathf.LerpAngle(s.obecnyYaw, docelowyYaw, tYaw);
                    }
                }

                if (natychmiast)
                    s.obecnySrodek = pozKamery;
                else
                {
                    float tPoz = 1f - Mathf.Exp(-12f * dt);
                    s.obecnySrodek = Vector3.Lerp(s.obecnySrodek, pozKamery, tPoz);
                }
            }

            float rad = s.obecnyYaw * Mathf.Deg2Rad;
            Vector3 kierPoziomy = new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad));
            s.rt.position = s.obecnySrodek + kierPoziomy * s.odleglosc + Vector3.up * s.przesuniecieY;
            s.rt.rotation = Quaternion.Euler(0f, s.obecnyYaw, 0f);
        }
    }

    void PrzelaczIstniejaceCanvasyNaVR()
    {
        foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
        {
            if (c.renderMode != RenderMode.ScreenSpaceOverlay)
                continue;
            if (c.name == "HUD")
                DostosujCanvasDoVR(c, 2.75f, 0.00175f, -0.05f, 6f);
            else if (c.name == "Menu")
                DostosujCanvasDoVR(c, 2.95f, 0.0020f, 0f, 6f);
        }
    }

    void AktualizujSledzenieXR()
    {
        bool ovrAktywny = OVRManager.OVRManagerinitialized && OVRManager.isHmdPresent;
        bool maPrawyOVR = ovrAktywny && (OVRInput.IsControllerConnected(OVRInput.Controller.RTouch) || (kontrolerPrawyISDK != null && kontrolerPrawyISDK.IsConnected));
        bool maLewyOVR = ovrAktywny && (OVRInput.IsControllerConnected(OVRInput.Controller.LTouch) || (kontrolerLewyISDK != null && kontrolerLewyISDK.IsConnected));

        // Ukrywamy zapasową kapsułkę, gdy oficjalny OVRControllerHelper renderuje model kontrolera Quest
        if (prawyModelZapasowy != null)
            prawyModelZapasowy.SetActive(!(maPrefabKontroleraOVR && maPrawyOVR));
        if (lewyModelZapasowy != null)
            lewyModelZapasowy.SetActive(!(maPrefabKontroleraOVR && maLewyOVR));

        Transform prawaKotwica = (ovrCameraRig != null && ovrCameraRig.rightHandAnchor != null) ? ovrCameraRig.rightHandAnchor : prawyKontroler;
        Transform lewaKotwica = (ovrCameraRig != null && ovrCameraRig.leftHandAnchor != null) ? ovrCameraRig.leftHandAnchor : lewyKontroler;

        UnityEngine.XR.InputDevice prawa = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        UnityEngine.XR.InputDevice lewa = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);

        // Gdy OVRCameraRig + OVRManager są zainicjalizowane (Quest / Meta XR Simulator z MetaXRFeature),
        // głowa jest śledzona przez Meta XR Core SDK; dla pojedynczego kontrolera bez OVR wspieramy fallback OpenXR.
        if (ovrAktywny)
        {
            if (!maPrawyOVR)
                AktualizujKontrolerXR(prawa, prawaKotwica);
            if (!maLewyOVR)
                AktualizujKontrolerXR(lewa, lewaKotwica);
            return;
        }

        // Zapasowe śledzenie przez ogólny podsystem Unity XR (gdy brak MetaXRFeature lub test bez gogli)
        UnityEngine.XR.InputDevice glowa = InputDevices.GetDeviceAtXRNode(XRNode.CenterEye);
        bool maSledzenieGlowy = false;
        if (glowa.isValid && kameraGlowna != null)
        {
            Vector3 poz;
            Quaternion rot;
            if (glowa.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition, out poz))
            {
                kameraGlowna.transform.localPosition = poz;
                maSledzenieGlowy = true;
            }
            if (glowa.TryGetFeatureValue(UnityEngine.XR.CommonUsages.deviceRotation, out rot))
            {
                kameraGlowna.transform.localRotation = rot;
                maSledzenieGlowy = true;
            }
        }

        // Gdy testujemy w edytorze bez aktywnego śledzenia głowy XR, PPM + ruch myszką obraca widok
        if (!maSledzenieGlowy && kameraGlowna != null && Mouse.current != null)
        {
            if (!edytorKatyZainicjalizowane)
            {
                Vector3 e = kameraGlowna.transform.localEulerAngles;
                edytorPitch = e.x > 180f ? e.x - 360f : e.x;
                edytorYaw = e.y;
                edytorKatyZainicjalizowane = true;
            }
            if (Mouse.current.rightButton.isPressed)
            {
                Vector2 d = Mouse.current.delta.ReadValue();
                edytorYaw += d.x * 0.18f;
                edytorPitch = Mathf.Clamp(edytorPitch - d.y * 0.18f, -85f, 85f);
                kameraGlowna.transform.localRotation = Quaternion.Euler(edytorPitch, edytorYaw, 0f);
            }
        }

        bool maPrawyXR = AktualizujKontrolerXR(prawa, prawaKotwica);
        AktualizujKontrolerXR(lewa, lewaKotwica);

        // Gdy NIE ma śledzonego kontrolera XR (test w oknie Game bez symulatora/gogli), celujemy wirtualnym kontrolerem za myszką
        if (!maPrawyXR && prawaKotwica != null && kameraGlowna != null && Mouse.current != null)
        {
            prawaKotwica.position = kameraGlowna.transform.TransformPoint(new Vector3(0.22f, -0.2f, 0.35f));
            Vector2 mPoz = Mouse.current.position.ReadValue();
            if (mPoz.x >= 0f && mPoz.y >= 0f && mPoz.x <= Screen.width && mPoz.y <= Screen.height)
            {
                Ray r = kameraGlowna.ScreenPointToRay(mPoz);
                Vector3 cel = r.GetPoint(6f);
                Vector3 kier = cel - prawaKotwica.position;
                if (kier.sqrMagnitude > 0.001f)
                    prawaKotwica.rotation = Quaternion.LookRotation(kier.normalized, Vector3.up);
            }
        }
    }

    static XRController DajKontrolerIS(bool prawaReka)
    {
        return InputSystem.GetDevice<XRController>(prawaReka ? UnityEngine.InputSystem.CommonUsages.RightHand : UnityEngine.InputSystem.CommonUsages.LeftHand);
    }

    static bool AktualizujKontrolerXR(UnityEngine.XR.InputDevice urzadzenie, Transform cel)
    {
        if (!urzadzenie.isValid || cel == null)
            return false;
        bool zaktualizowano = false;
        Vector3 poz;
        Quaternion rot;
        if (urzadzenie.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition, out poz))
        {
            cel.localPosition = poz;
            zaktualizowano = true;
        }
        if (urzadzenie.TryGetFeatureValue(UnityEngine.XR.CommonUsages.deviceRotation, out rot))
        {
            cel.localRotation = rot;
            zaktualizowano = true;
        }
        return zaktualizowano;
    }

    void OdczytajPrzyciskiKontrolerow()
    {
        UnityEngine.XR.InputDevice prawa = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        UnityEngine.XR.InputDevice lewa = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        XRController prawaIS = DajKontrolerIS(true);
        XRController lewaIS = DajKontrolerIS(false);

        bool pTrig = CzyWcisnietySpustOVR(true) || CzyWcisnietySpust(prawa, prawaIS);
        bool lTrig = CzyWcisnietySpustOVR(false) || CzyWcisnietySpust(lewa, lewaIS);

        bool maPrawy = (OVRManager.OVRManagerinitialized && OVRInput.IsControllerConnected(OVRInput.Controller.RTouch))
            || (kontrolerPrawyISDK != null && kontrolerPrawyISDK.IsConnected)
            || prawa.isValid;
        bool maLewy = (OVRManager.OVRManagerinitialized && OVRInput.IsControllerConnected(OVRInput.Controller.LTouch))
            || (kontrolerLewyISDK != null && kontrolerLewyISDK.IsConnected)
            || lewa.isValid;

        // Automatyczne przełączanie aktywnej dłoni po naciśnięciu spustu lub gdy obecny kontroler zasnął / jest rozłączony
        if (lTrig && !pTrig)
            aktywnaLewaReka = true;
        else if (pTrig && !lTrig)
            aktywnaLewaReka = false;
        else if (aktywnaLewaReka && !maLewy && maPrawy)
            aktywnaLewaReka = false;
        else if (!aktywnaLewaReka && !maPrawy && maLewy)
            aktywnaLewaReka = true;

        bool triggerKontroler = pTrig || lTrig;
        klikKontroler = triggerKontroler && !poprzTriggerKontroler;
        trzymanyKontroler = triggerKontroler;
        puszczonyKontroler = !triggerKontroler && poprzTriggerKontroler;
        poprzTriggerKontroler = triggerKontroler;

        bool obecnyTrigger = triggerKontroler || (Mouse.current != null && Mouse.current.leftButton.isPressed);
        klikVR = obecnyTrigger && !poprzTrigger;
        trzymanyVR = obecnyTrigger;
        puszczonyVR = !obecnyTrigger && poprzTrigger;
        poprzTrigger = obecnyTrigger;

        // Przyciski A / B (prawy kontroler) oraz X / Y (lewy kontroler): jawne maski RTouch/LTouch działają nawet z 1 kontrolerem
        bool a = CzyPrzyciskOVR(OVRInput.RawButton.A, OVRInput.Controller.RTouch, kontrolerPrawyISDK, ControllerButtonUsage.PrimaryButton)
            || CzyPrzycisk(prawa, prawaIS, UnityEngine.XR.CommonUsages.primaryButton, "primaryButton");
        bool b = CzyPrzyciskOVR(OVRInput.RawButton.B, OVRInput.Controller.RTouch, kontrolerPrawyISDK, ControllerButtonUsage.SecondaryButton)
            || CzyPrzycisk(prawa, prawaIS, UnityEngine.XR.CommonUsages.secondaryButton, "secondaryButton");
        bool x = CzyPrzyciskOVR(OVRInput.RawButton.X, OVRInput.Controller.LTouch, kontrolerLewyISDK, ControllerButtonUsage.PrimaryButton)
            || CzyPrzycisk(lewa, lewaIS, UnityEngine.XR.CommonUsages.primaryButton, "primaryButton");
        bool y = CzyPrzyciskOVR(OVRInput.RawButton.Y, OVRInput.Controller.LTouch, kontrolerLewyISDK, ControllerButtonUsage.SecondaryButton)
            || CzyPrzycisk(lewa, lewaIS, UnityEngine.XR.CommonUsages.secondaryButton, "secondaryButton");

        przyciskA = a && !poprzA;
        przyciskB = b && !poprzB;
        przyciskX = x && !poprzX;
        przyciskY = y && !poprzY;
        poprzA = a;
        poprzB = b;
        poprzX = x;
        poprzY = y;

        // Wciśnięcie gałki (Thumbstick Press) centruje HUD/Menu natychmiast przed wzrokiem
        bool stickKlik = CzyPrzyciskOVR(OVRInput.RawButton.LThumbstick, OVRInput.Controller.LTouch, kontrolerLewyISDK, ControllerButtonUsage.Primary2DAxisClick)
            || CzyPrzyciskOVR(OVRInput.RawButton.RThumbstick, OVRInput.Controller.RTouch, kontrolerPrawyISDK, ControllerButtonUsage.Primary2DAxisClick)
            || CzyPrzycisk(prawa, prawaIS, UnityEngine.XR.CommonUsages.primary2DAxisClick, "thumbstickClicked")
            || CzyPrzycisk(lewa, lewaIS, UnityEngine.XR.CommonUsages.primary2DAxisClick, "thumbstickClicked");
        if (stickKlik && !poprzStickKlik)
            AktualizujSledzaceCanvasy(true);
        poprzStickKlik = stickKlik;

        // Poruszanie się wokół planszy gałkami analogowymi (lewa gałka: ruch, prawa gałka: obrót / góra-dół)
        if (rigRoot != null)
        {
            Vector2 lewyJoy = OdczytajGalkeOVR(false, lewa, lewaIS);
            Vector2 prawyJoy = OdczytajGalkeOVR(true, prawa, prawaIS);

            if (lewyJoy.sqrMagnitude > 0.04f && kameraGlowna != null)
            {
                Vector3 przod = kameraGlowna.transform.forward;
                przod.y = 0f;
                if (przod.sqrMagnitude > 0.001f)
                    przod.Normalize();
                Vector3 prawo = kameraGlowna.transform.right;
                prawo.y = 0f;
                if (prawo.sqrMagnitude > 0.001f)
                    prawo.Normalize();
                rigRoot.position += (przod * lewyJoy.y + prawo * lewyJoy.x) * (4.5f * Time.unscaledDeltaTime);
            }

            if (Mathf.Abs(prawyJoy.x) > 0.25f)
                rigRoot.Rotate(Vector3.up, prawyJoy.x * 75f * Time.unscaledDeltaTime, Space.World);
            if (Mathf.Abs(prawyJoy.y) > 0.25f)
                rigRoot.position += Vector3.up * (prawyJoy.y * 2.5f * Time.unscaledDeltaTime);
        }
    }

    bool CzyWcisnietySpustOVR(bool prawaReka)
    {
        Controller isdk = prawaReka ? kontrolerPrawyISDK : kontrolerLewyISDK;
        if (isdk != null && isdk.IsConnected)
        {
            ControllerInput ci = isdk.ControllerInput;
            if (ci.TriggerButton || ci.Trigger > 0.55f || ci.GripButton || ci.Grip > 0.65f)
                return true;
        }

        if (!OVRManager.OVRManagerinitialized)
            return false;

        // Jawne użycie RawButton/RawAxis1D z maską RTouch/LTouch — działa poprawnie także wtedy, gdy aktywny jest tylko jeden kontroler!
        if (prawaReka)
        {
            return OVRInput.Get(OVRInput.RawButton.RIndexTrigger, OVRInput.Controller.RTouch)
                || OVRInput.Get(OVRInput.RawAxis1D.RIndexTrigger, OVRInput.Controller.RTouch) > 0.55f
                || OVRInput.Get(OVRInput.RawButton.RHandTrigger, OVRInput.Controller.RTouch)
                || OVRInput.Get(OVRInput.RawAxis1D.RHandTrigger, OVRInput.Controller.RTouch) > 0.65f;
        }
        return OVRInput.Get(OVRInput.RawButton.LIndexTrigger, OVRInput.Controller.LTouch)
            || OVRInput.Get(OVRInput.RawAxis1D.LIndexTrigger, OVRInput.Controller.LTouch) > 0.55f
            || OVRInput.Get(OVRInput.RawButton.LHandTrigger, OVRInput.Controller.LTouch)
            || OVRInput.Get(OVRInput.RawAxis1D.LHandTrigger, OVRInput.Controller.LTouch) > 0.65f;
    }

    static bool CzyPrzyciskOVR(OVRInput.RawButton ovrPrzycisk, OVRInput.Controller kontroler, Controller isdk, ControllerButtonUsage isdkUsage)
    {
        if (isdk != null && isdk.IsConnected && isdk.IsButtonUsageAnyActive(isdkUsage))
            return true;
        return OVRManager.OVRManagerinitialized && OVRInput.Get(ovrPrzycisk, kontroler);
    }

    Vector2 OdczytajGalkeOVR(bool prawaReka, UnityEngine.XR.InputDevice urzadzenie, XRController isDev)
    {
        Controller isdk = prawaReka ? kontrolerPrawyISDK : kontrolerLewyISDK;
        if (isdk != null && isdk.IsConnected)
        {
            Vector2 v = isdk.ControllerInput.Primary2DAxis;
            if (v.sqrMagnitude > 0.0001f)
                return v;
        }

        if (OVRManager.OVRManagerinitialized)
        {
            Vector2 ovrV = prawaReka
                ? OVRInput.Get(OVRInput.RawAxis2D.RThumbstick, OVRInput.Controller.RTouch)
                : OVRInput.Get(OVRInput.RawAxis2D.LThumbstick, OVRInput.Controller.LTouch);
            if (ovrV.sqrMagnitude > 0.0001f)
                return ovrV;
        }

        return OdczytajGalke(urzadzenie, isDev);
    }

    static bool CzyPrzycisk(UnityEngine.XR.InputDevice urzadzenie, XRController isDev, InputFeatureUsage<bool> xrCecha, string nazwaKontrolki)
    {
        if (isDev != null)
        {
            ButtonControl btn = isDev.TryGetChildControl<ButtonControl>(nazwaKontrolki);
            if (btn != null && btn.isPressed)
                return true;
        }
        bool stan = false;
        return urzadzenie.isValid && urzadzenie.TryGetFeatureValue(xrCecha, out stan) && stan;
    }

    static Vector2 OdczytajGalke(UnityEngine.XR.InputDevice urzadzenie, XRController isDev)
    {
        if (isDev != null)
        {
            Vector2Control stick = isDev.TryGetChildControl<Vector2Control>("thumbstick");
            if (stick != null)
            {
                Vector2 v = stick.ReadValue();
                if (v.sqrMagnitude > 0.0001f)
                    return v;
            }
        }
        Vector2 xrV = Vector2.zero;
        if (urzadzenie.isValid)
            urzadzenie.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis, out xrV);
        return xrV;
    }

    static bool CzyWcisnietySpust(UnityEngine.XR.InputDevice urzadzenie, XRController isDev)
    {
        if (isDev != null)
        {
            ButtonControl trigBtn = isDev.TryGetChildControl<ButtonControl>("triggerPressed");
            if (trigBtn != null && trigBtn.isPressed)
                return true;
            AxisControl trigAxis = isDev.TryGetChildControl<AxisControl>("trigger");
            if (trigAxis != null && trigAxis.ReadValue() > 0.55f)
                return true;
            ButtonControl gripBtn = isDev.TryGetChildControl<ButtonControl>("gripPressed");
            if (gripBtn != null && gripBtn.isPressed)
                return true;
            AxisControl gripAxis = isDev.TryGetChildControl<AxisControl>("grip");
            if (gripAxis != null && gripAxis.ReadValue() > 0.65f)
                return true;
        }
        if (!urzadzenie.isValid)
            return false;
        bool przycisk = false;
        float wartosc = 0f;
        if (urzadzenie.TryGetFeatureValue(UnityEngine.XR.CommonUsages.triggerButton, out przycisk) && przycisk)
            return true;
        if (urzadzenie.TryGetFeatureValue(UnityEngine.XR.CommonUsages.trigger, out wartosc) && wartosc > 0.55f)
            return true;
        if (urzadzenie.TryGetFeatureValue(UnityEngine.XR.CommonUsages.gripButton, out przycisk) && przycisk)
            return true;
        if (urzadzenie.TryGetFeatureValue(UnityEngine.XR.CommonUsages.grip, out wartosc) && wartosc > 0.65f)
            return true;
        return false;
    }

    void AktualizujPromienLasera()
    {
        // Pierwszeństwo: kalibrowany Pointer Pose z Meta XR Interaction SDK (dopasowany do Quest 1/2/Pro/3/3S)
        Controller aktywnyISDK = aktywnaLewaReka ? kontrolerLewyISDK : kontrolerPrawyISDK;
        if (aktywnyISDK != null && aktywnyISDK.IsConnected && aktywnyISDK.TryGetPointerPose(out Pose pointerPose))
        {
            uzywaLasera = true;
            promienLasera = new Ray(pointerPose.position, pointerPose.forward);
        }
        else
        {
            Transform reka = aktywnaLewaReka ? lewyKontroler : prawyKontroler;
            if (reka == null && kameraGlowna != null)
                reka = kameraGlowna.transform;
            if (reka == null)
                return;

            uzywaLasera = true;
            promienLasera = new Ray(reka.position, reka.forward);
        }

        float dlugosc = 25f;
        Vector3 koniec = promienLasera.GetPoint(dlugosc);
        bool trafiono = false;
        nadUI = false;

        // 1. Sprawdzamy przecięcie z tablicami Canvas WorldSpace (Menu, HUD) BEZPOŚREDNIO w 3D!
        // Nie polegamy na WorldToScreenPoint + GraphicRaycaster (które w stereo na Quest 3 obcinają przyciski po bokach).
        float odlTlaCanvasu = dlugosc;
        Vector3 punktTlaCanvasu = Vector3.zero;
        Vector2 ekranTlaCanvasu = new Vector2(-1000f, -1000f);
        bool trafionoTloCanvasu = false;
        bool trafionoAktywneUI = false;
        Vector2 ekranAktywnegoUI = new Vector2(-1000f, -1000f);
        int najlepszySortingOrder = int.MinValue;

        trafioneGrafiki3D.Clear();
        trafionyCanvas = null;
        maPunktNaCanvasie = false;

        foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
        {
            if (c.renderMode != RenderMode.WorldSpace || !c.isActiveAndEnabled)
                continue;
            RectTransform rt = c.GetComponent<RectTransform>();
            if (rt == null)
                continue;
            // Akceptujemy trafienia od frontu Canvasu (kierunek promienia zgodny z rt.forward)
            if (Vector3.Dot(promienLasera.direction, rt.forward) <= 0.01f)
                continue;

            Plane pl = new Plane(rt.forward, rt.position);
            float odl;
            if (!pl.Raycast(promienLasera, out odl) || odl <= 0.05f || odl > dlugosc + 0.01f)
                continue;

            Vector3 p = promienLasera.GetPoint(odl);
            Vector2 pEkran2D = new Vector2(-1000f, -1000f);
            if (kameraGlowna != null)
            {
                Vector3 pe = kameraGlowna.WorldToScreenPoint(p);
                if (pe.z > 0f)
                    pEkran2D = new Vector2(pe.x, pe.y);
            }

            // Bezpośrednie sprawdzenie klikalnych grafik w 3D na tym Canvasie (niezależne od FOV/stereo)
            ZbierzTrafieniaUI3D(c, p, buforGrafik);
            bool maElementUI = buforGrafik.Count > 0;

            if (maElementUI)
            {
                bool lepszy = !trafionoAktywneUI
                    || odl < dlugosc - 0.01f
                    || (Mathf.Abs(odl - dlugosc) <= 0.01f && c.sortingOrder >= najlepszySortingOrder);
                if (lepszy)
                {
                    dlugosc = odl;
                    koniec = p;
                    trafiono = true;
                    trafionoAktywneUI = true;
                    nadUI = true;
                    ekranAktywnegoUI = pEkran2D;
                    najlepszySortingOrder = c.sortingOrder;
                    trafionyCanvas = c;
                    punktNaCanvasie = p;
                    maPunktNaCanvasie = true;
                    trafioneGrafiki3D.Clear();
                    trafioneGrafiki3D.AddRange(buforGrafik);
                }
            }
            else
            {
                Vector3 lok = rt.InverseTransformPoint(p);
                if (rt.rect.Contains(new Vector2(lok.x, lok.y)) && odl < odlTlaCanvasu)
                {
                    odlTlaCanvasu = odl;
                    punktTlaCanvasu = p;
                    ekranTlaCanvasu = pEkran2D;
                    trafionoTloCanvasu = true;
                }
            }
        }

        // 2. Jeśli nie trafiliśmy w aktywny element UI, sprawdzamy fizykę 3D (plansza, ławka, bohaterowie)
        bool trafiono3D = false;
        if (!trafionoAktywneUI)
        {
            RaycastHit hit;
            if (Physics.Raycast(promienLasera, out hit, dlugosc))
            {
                dlugosc = hit.distance;
                koniec = hit.point;
                trafiono = true;
                trafiono3D = true;
            }
            else if (trafionoTloCanvasu)
            {
                // Np. tło w scenie Menu, gdzie nie ma planszy 3D za Canvasem
                dlugosc = odlTlaCanvasu;
                koniec = punktTlaCanvasu;
                trafiono = true;
            }
        }

        // Wyliczamy wirtualną pozycję ekranową dla trafionego punktu (karty, przyciski, tooltipy, plansza)
        if (trafionoAktywneUI)
        {
            pozycjaWirtualna = ekranAktywnegoUI;
        }
        else if (trafiono3D && kameraGlowna != null)
        {
            Vector3 pEkran = kameraGlowna.WorldToScreenPoint(koniec);
            pozycjaWirtualna = pEkran.z > 0f ? new Vector2(pEkran.x, pEkran.y) : new Vector2(-1000f, -1000f);
        }
        else if (trafionoTloCanvasu)
        {
            pozycjaWirtualna = ekranTlaCanvasu;
        }
        else if (kameraGlowna != null)
        {
            Vector3 pEkran = kameraGlowna.WorldToScreenPoint(koniec);
            pozycjaWirtualna = pEkran.z > 0f ? new Vector2(pEkran.x, pEkran.y) : new Vector2(-1000f, -1000f);
        }

        // Obsługa kliknięć i suwaków uGUI za pomocą spustu VR
        ObsluzKlikniecieUI();

        // Aktualizacja rysowania lasera
        if (liniaLasera != null)
        {
            liniaLasera.enabled = true;
            liniaLasera.SetPosition(0, promienLasera.origin);
            liniaLasera.SetPosition(1, koniec);
            Color kolor = trzymanyVR
                ? new Color(1f, 0.85f, 0.2f, 0.95f)
                : (nadUI ? new Color(0.35f, 1f, 0.55f, 0.95f) : new Color(0.2f, 0.85f, 1f, 0.85f));
            liniaLasera.sharedMaterial.SetColor("_BaseColor", kolor);
            liniaLasera.sharedMaterial.color = kolor;
        }
        if (kropkaLasera != null)
        {
            kropkaLasera.gameObject.SetActive(trafiono);
            kropkaLasera.position = koniec;
        }
    }

    void ZbierzTrafieniaUI3D(Canvas c, Vector3 punktSwiata, List<Graphic> wynik)
    {
        wynik.Clear();
        IList<Graphic> grafiki = GraphicRegistry.GetRaycastableGraphicsForCanvas(c);
        if (grafiki == null || grafiki.Count == 0)
            return;

        for (int i = 0; i < grafiki.Count; i++)
        {
            Graphic g = grafiki[i];
            if (g == null || !g.isActiveAndEnabled || !g.raycastTarget || g.depth == -1)
                continue;
            if (g.canvasRenderer != null && g.canvasRenderer.cull)
                continue;
            if (!CzyBlokujeRaycastyWGrupach(g.transform))
                continue;
            if (!CzyPunktWRectTransform3D(g.rectTransform, punktSwiata, g.raycastPadding))
                continue;
            if (!CzyWewnatrzMasek3D(g.transform, punktSwiata))
                continue;
            wynik.Add(g);
        }

        if (wynik.Count > 1)
            wynik.Sort((a, b) => b.depth.CompareTo(a.depth));
    }

    bool CzyBlokujeRaycastyWGrupach(Transform t)
    {
        Transform akt = t;
        while (akt != null)
        {
            buforGrup.Clear();
            akt.GetComponents(buforGrup);
            bool ignorujRodzicow = false;
            for (int i = 0; i < buforGrup.Count; i++)
            {
                CanvasGroup cg = buforGrup[i];
                if (!cg.enabled)
                    continue;
                if (!cg.blocksRaycasts)
                    return false;
                if (cg.ignoreParentGroups)
                    ignorujRodzicow = true;
            }
            if (ignorujRodzicow)
                break;
            akt = akt.parent;
        }
        return true;
    }

    static bool CzyPunktWRectTransform3D(RectTransform rt, Vector3 punktSwiata, Vector4 padding)
    {
        if (rt == null)
            return false;
        Vector3 lok = rt.InverseTransformPoint(punktSwiata);
        Rect r = rt.rect;
        return lok.x >= r.xMin + padding.x
            && lok.x <= r.xMax - padding.z
            && lok.y >= r.yMin + padding.y
            && lok.y <= r.yMax - padding.w;
    }

    static bool CzyWewnatrzMasek3D(Transform t, Vector3 punktSwiata)
    {
        Transform p = t.parent;
        while (p != null)
        {
            RectMask2D rm = p.GetComponent<RectMask2D>();
            if (rm != null && rm.isActiveAndEnabled && !CzyPunktWRectTransform3D(rm.rectTransform, punktSwiata, rm.padding))
                return false;
            Mask m = p.GetComponent<Mask>();
            if (m != null && m.isActiveAndEnabled && !CzyPunktWRectTransform3D(p as RectTransform, punktSwiata, Vector4.zero))
                return false;
            p = p.parent;
        }
        return true;
    }

    void AktualizujSuwakVR(Slider suwak, Vector3 punktSwiata)
    {
        if (suwak == null || !suwak.IsInteractable())
            return;
        RectTransform obszar = suwak.handleRect != null && suwak.handleRect.parent is RectTransform
            ? (RectTransform)suwak.handleRect.parent
            : (RectTransform)suwak.transform;
        Vector3 lok = obszar.InverseTransformPoint(punktSwiata);
        Rect r = obszar.rect;
        if (r.width <= 0.001f)
            return;
        float t = Mathf.Clamp01((lok.x - r.xMin) / r.width);
        suwak.normalizedValue = t;
    }

    void ObsluzKlikniecieUI()
    {
        if (EventSystem.current == null)
            return;

        // Podświetlanie przycisku / elementu UI pod laserem VR (pointerEnter / pointerExit)
        GameObject nowyNajechany = null;
        for (int i = 0; i < trafioneGrafiki3D.Count; i++)
        {
            Graphic g = trafioneGrafiki3D[i];
            if (g == null)
                continue;
            GameObject cel = ExecuteEvents.GetEventHandler<IPointerEnterHandler>(g.gameObject)
                ?? ExecuteEvents.GetEventHandler<IPointerClickHandler>(g.gameObject);
            if (cel != null)
            {
                nowyNajechany = cel;
                break;
            }
        }
        if (nowyNajechany != najechanyObiektUI)
        {
            PointerEventData daneHover = new PointerEventData(EventSystem.current) { position = pozycjaWirtualna };
            if (najechanyObiektUI != null)
                ExecuteEvents.Execute(najechanyObiektUI, daneHover, ExecuteEvents.pointerExitHandler);
            if (nowyNajechany != null)
                ExecuteEvents.Execute(nowyNajechany, daneHover, ExecuteEvents.pointerEnterHandler);
            najechanyObiektUI = nowyNajechany;
        }

        // Dla fizycznych/symulowanych kontrolerów VR przekazujemy kliknięcie i przeciąganie suwaków bezpośrednio z trafień 3D
        // (myszka w edytorze jest już obsługiwana przez InputSystemUIInputModule, więc unikamy podwójnego kliknięcia)
        if (klikKontroler)
        {
            PointerEventData dane = new PointerEventData(EventSystem.current)
            {
                position = pozycjaWirtualna,
                button = PointerEventData.InputButton.Left
            };

            bool obsluzono = false;
            GraphicRaycaster gr = trafionyCanvas != null ? trafionyCanvas.GetComponent<GraphicRaycaster>() : null;

            for (int i = 0; i < trafioneGrafiki3D.Count; i++)
            {
                Graphic g = trafioneGrafiki3D[i];
                if (g == null)
                    continue;

                RaycastResult w = new RaycastResult
                {
                    gameObject = g.gameObject,
                    module = gr,
                    screenPosition = pozycjaWirtualna,
                    worldPosition = punktNaCanvasie,
                    worldNormal = -g.transform.forward,
                    depth = g.depth,
                    sortingLayer = trafionyCanvas != null ? trafionyCanvas.sortingLayerID : 0,
                    sortingOrder = trafionyCanvas != null ? trafionyCanvas.sortingOrder : 0
                };
                dane.pointerCurrentRaycast = w;
                dane.pointerPressRaycast = w;

                // Pola tekstowe (np. kod dołączenia w Multiplayer): otwieramy systemową klawiaturę gogli Meta Quest
                InputField poleUI = g.GetComponentInParent<InputField>();
                if (poleUI != null && poleUI.IsInteractable())
                {
                    OtworzKlawiatureVR(poleUI);
                    wcisnietyObiektUI = poleUI.gameObject;
                    UruchomWibracje(0.25f, 0.03f, 0.6f);
                    obsluzono = true;
                    break;
                }
                TMP_InputField poleTMP = g.GetComponentInParent<TMP_InputField>();
                if (poleTMP != null && poleTMP.IsInteractable())
                {
                    OtworzKlawiatureVR(poleTMP);
                    wcisnietyObiektUI = poleTMP.gameObject;
                    UruchomWibracje(0.25f, 0.03f, 0.6f);
                    obsluzono = true;
                    break;
                }

                // Suwaki obsługujemy bezpośrednio w 3D (w stereo VR standardowy Slider.OnDrag gubi pozycję ekranową)
                Slider suwak = g.GetComponentInParent<Slider>();
                if (suwak != null && suwak.IsInteractable())
                {
                    przeciaganySuwak = suwak;
                    wcisnietyObiektUI = suwak.gameObject;
                    AktualizujSuwakVR(suwak, punktNaCanvasie);
                    UruchomWibracje(0.25f, 0.03f, 0.6f);
                    obsluzono = true;
                    break;
                }

                GameObject odbiorcaKlik = ExecuteEvents.GetEventHandler<IPointerClickHandler>(g.gameObject);
                GameObject odbiorcaDrag = ExecuteEvents.GetEventHandler<IDragHandler>(g.gameObject);
                GameObject odbiorcaDown = ExecuteEvents.GetEventHandler<IPointerDownHandler>(g.gameObject);
                GameObject cel = odbiorcaKlik != null ? odbiorcaKlik : (odbiorcaDrag != null ? odbiorcaDrag : odbiorcaDown);
                if (cel == null)
                    continue;

                Selectable sel = cel.GetComponent<Selectable>();
                if (sel != null && !sel.IsInteractable())
                    continue;

                ExecuteEvents.Execute(cel, dane, ExecuteEvents.pointerDownHandler);
                if (odbiorcaKlik != null)
                    ExecuteEvents.Execute(odbiorcaKlik, dane, ExecuteEvents.pointerClickHandler);
                if (odbiorcaDrag != null)
                {
                    ExecuteEvents.Execute(odbiorcaDrag, dane, ExecuteEvents.initializePotentialDrag);
                    ExecuteEvents.Execute(odbiorcaDrag, dane, ExecuteEvents.beginDragHandler);
                    przeciaganyObiektUI = odbiorcaDrag;
                }
                wcisnietyObiektUI = cel;
                UruchomWibracje(0.3f, 0.04f, 0.6f);
                obsluzono = true;
                break;
            }

            // Zapasowo dla ewentualnych Canvasów ScreenSpaceOverlay (np. testy w edytorze)
            if (!obsluzono && !maPunktNaCanvasie)
            {
                wynikiUI.Clear();
                EventSystem.current.RaycastAll(dane, wynikiUI);
                foreach (RaycastResult w in wynikiUI)
                {
                    if (w.gameObject == null)
                        continue;
                    dane.pointerCurrentRaycast = w;
                    dane.pointerPressRaycast = w;

                    GameObject odbiorcaKlik = ExecuteEvents.GetEventHandler<IPointerClickHandler>(w.gameObject);
                    GameObject odbiorcaDrag = ExecuteEvents.GetEventHandler<IDragHandler>(w.gameObject);
                    GameObject odbiorcaDown = ExecuteEvents.GetEventHandler<IPointerDownHandler>(w.gameObject);
                    GameObject cel = odbiorcaKlik != null ? odbiorcaKlik : (odbiorcaDrag != null ? odbiorcaDrag : odbiorcaDown);
                    if (cel == null)
                        continue;

                    Selectable sel = cel.GetComponent<Selectable>();
                    if (sel != null && !sel.IsInteractable())
                        continue;

                    ExecuteEvents.Execute(cel, dane, ExecuteEvents.pointerDownHandler);
                    if (odbiorcaKlik != null)
                        ExecuteEvents.Execute(odbiorcaKlik, dane, ExecuteEvents.pointerClickHandler);
                    if (odbiorcaDrag != null)
                    {
                        ExecuteEvents.Execute(odbiorcaDrag, dane, ExecuteEvents.initializePotentialDrag);
                        ExecuteEvents.Execute(odbiorcaDrag, dane, ExecuteEvents.beginDragHandler);
                        przeciaganyObiektUI = odbiorcaDrag;
                    }
                    wcisnietyObiektUI = cel;
                    UruchomWibracje(0.3f, 0.04f, 0.6f);
                    break;
                }
            }
        }
        else if (trzymanyKontroler && przeciaganySuwak != null)
        {
            RectTransform rt = (RectTransform)przeciaganySuwak.transform;
            Plane pl = new Plane(rt.forward, rt.position);
            float odl;
            if (pl.Raycast(promienLasera, out odl) && odl > 0.05f && odl < 25f)
                AktualizujSuwakVR(przeciaganySuwak, promienLasera.GetPoint(odl));
        }
        else if (trzymanyKontroler && przeciaganyObiektUI != null)
        {
            PointerEventData dane = new PointerEventData(EventSystem.current)
            {
                position = pozycjaWirtualna,
                button = PointerEventData.InputButton.Left,
                dragging = true
            };
            ExecuteEvents.Execute(przeciaganyObiektUI, dane, ExecuteEvents.dragHandler);
        }
        else if (puszczonyKontroler)
        {
            przeciaganySuwak = null;
            PointerEventData dane = new PointerEventData(EventSystem.current)
            {
                position = pozycjaWirtualna,
                button = PointerEventData.InputButton.Left
            };
            if (przeciaganyObiektUI != null)
            {
                ExecuteEvents.Execute(przeciaganyObiektUI, dane, ExecuteEvents.endDragHandler);
                przeciaganyObiektUI = null;
            }
            if (wcisnietyObiektUI != null)
            {
                ExecuteEvents.Execute(wcisnietyObiektUI, dane, ExecuteEvents.pointerUpHandler);
                wcisnietyObiektUI = null;
            }
        }
    }

    // Otwiera systemową klawiaturę gogli Meta Quest dla pola UnityEngine.UI.InputField (np. kod dołączenia Multiplayer)
    public static void OtworzKlawiatureVR(InputField pole)
    {
        if (pole == null || !pole.IsInteractable())
            return;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(pole.gameObject);
        pole.ActivateInputField();
        if (Instancja == null)
            return;
        Instancja.aktywnePoleTekstowe = pole;
        Instancja.aktywnePoleTMP = null;
        if (pole.touchScreenKeyboard != null && pole.touchScreenKeyboard.active)
        {
            Instancja.klawiaturaVR = pole.touchScreenKeyboard;
            return;
        }
        bool haslo = pole.contentType == InputField.ContentType.Password;
        bool wielolin = pole.multiLine;
        Instancja.klawiaturaVR = TouchScreenKeyboard.Open(pole.text ?? "", pole.keyboardType, false, wielolin, haslo, false, "", pole.characterLimit);
    }

    // Otwiera systemową klawiaturę gogli Meta Quest dla pola TMPro.TMP_InputField
    public static void OtworzKlawiatureVR(TMP_InputField pole)
    {
        if (pole == null || !pole.IsInteractable())
            return;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(pole.gameObject);
        pole.ActivateInputField();
        if (Instancja == null)
            return;
        Instancja.aktywnePoleTMP = pole;
        Instancja.aktywnePoleTekstowe = null;
        bool haslo = pole.contentType == TMP_InputField.ContentType.Password;
        bool wielolin = pole.multiLine;
        Instancja.klawiaturaVR = TouchScreenKeyboard.Open(pole.text ?? "", pole.keyboardType, false, wielolin, haslo, false, "", pole.characterLimit);
    }

    void AktualizujKlawiatureVR()
    {
        if (klawiaturaVR == null)
            return;

        string tekst = klawiaturaVR.text ?? "";
        if (aktywnePoleTekstowe != null)
        {
            if (aktywnePoleTekstowe.characterLimit > 0 && tekst.Length > aktywnePoleTekstowe.characterLimit)
                tekst = tekst.Substring(0, aktywnePoleTekstowe.characterLimit);
            if (aktywnePoleTekstowe.text != tekst)
                aktywnePoleTekstowe.text = tekst;
        }
        else if (aktywnePoleTMP != null)
        {
            if (aktywnePoleTMP.characterLimit > 0 && tekst.Length > aktywnePoleTMP.characterLimit)
                tekst = tekst.Substring(0, aktywnePoleTMP.characterLimit);
            if (aktywnePoleTMP.text != tekst)
                aktywnePoleTMP.text = tekst;
        }

        if (klawiaturaVR.status != TouchScreenKeyboard.Status.Visible)
        {
            bool zatwierdzono = klawiaturaVR.status == TouchScreenKeyboard.Status.Done;
            if (aktywnePoleTekstowe != null)
            {
                if (zatwierdzono)
                {
                    aktywnePoleTekstowe.onSubmit?.Invoke(aktywnePoleTekstowe.text);
                    aktywnePoleTekstowe.onEndEdit?.Invoke(aktywnePoleTekstowe.text);
                }
                aktywnePoleTekstowe.DeactivateInputField();
            }
            else if (aktywnePoleTMP != null)
            {
                if (zatwierdzono)
                {
                    aktywnePoleTMP.onSubmit?.Invoke(aktywnePoleTMP.text);
                    aktywnePoleTMP.onEndEdit?.Invoke(aktywnePoleTMP.text);
                }
                aktywnePoleTMP.DeactivateInputField();
            }
            klawiaturaVR = null;
            aktywnePoleTekstowe = null;
            aktywnePoleTMP = null;
        }
    }

    void ObsluzSkrotyVR()
    {
        // Przycisk B (prawy kontroler): Odśwież sklep z kartami
        if (przyciskB && Gra.Instancja != null)
        {
            Gra.Instancja.Odswiez();
            UruchomWibracje(0.25f, 0.04f, 0.5f);
        }

        // Przycisk X (lewy kontroler): Powrót do Menu głównego
        if (przyciskX && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "Menu")
        {
            UruchomWibracje(0.25f, 0.04f, 0.5f);
            UnityEngine.SceneManagement.SceneManager.LoadScene("Menu");
        }
    }
}
