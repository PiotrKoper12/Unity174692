using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

// Menu w grze (ESC): kryjące tło jak w opcjach menu głównego, "Wróć do gry", "Ustawienia" (głośność gry i muzyki),
// "Menu główne", "Wyjście z gry". Gra się NIE zatrzymuje (w multiplayerze i tak nie da się pauzować).
// ESC przy otwartym planerze najpierw zamyka planer. Dodawane przez HudGry.
public class MenuPauzy : MonoBehaviour
{
    public static bool Otwarte { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ZerujStatyczne() { Otwarte = false; }

    static readonly Color Przycisk = new Color(0.45f, 0.29f, 0.21f);
    static readonly Color Zloty = new Color(1f, 0.82f, 0.32f);

    Font czcionka;
    RectTransform okno, glowne, ustawienia;

    void Start()
    {
        czcionka = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Zbuduj();
        Ustaw(false);
    }

    void OnDestroy()
    {
        Otwarte = false;
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null || !kb.escapeKey.wasPressedThisFrame)
            return;
        if (Poradnik.Otwarty || Poradnik.ZamknietyWKlatce == Time.frameCount)
            return;   // ESC zamyka najpierw poradnik
        if (Otwarte)
        {
            // z ustawień wraca do pauzy, z pauzy do gry
            if (ustawienia.gameObject.activeSelf)
                PokazUstawienia(false);
            else
                Ustaw(false);
            return;
        }
        PlanerDruzyn planer = FindAnyObjectByType<PlanerDruzyn>();
        if (planer != null && planer.Otwarty)
        {
            planer.Przelacz();
            return;
        }
        Ustaw(true);
    }

    Text kodPokoju;

    void Ustaw(bool otwarte)
    {
        Otwarte = otwarte;
        if (kodPokoju != null)
        {
            PolaczenieSieciowe pol = PolaczenieSieciowe.Instancja;
            string kod = pol != null && pol.Sesja != null ? pol.Sesja.Code : "";
            kodPokoju.gameObject.SetActive(!string.IsNullOrEmpty(kod));
            kodPokoju.text = "Kod pokoju: <color=#FFD54F><b>" + kod + "</b></color>";
        }
        okno.gameObject.SetActive(otwarte);
        PokazUstawienia(false);
    }

    void PokazUstawienia(bool tak)
    {
        glowne.gameObject.SetActive(!tak);
        ustawienia.gameObject.SetActive(tak);
    }

    // ---------- budowa ----------

    void Zbuduj()
    {
        GameObject c = new GameObject("Menu_Pauzy", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        c.transform.SetParent(transform, false);
        Canvas canvas = c.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler sk = c.GetComponent<CanvasScaler>();
        sk.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sk.referenceResolution = new Vector2(1920, 1080);
        sk.matchWidthOrHeight = 0.5f;

        // tło: przyciemnienie (łapie kliknięcia) i grafika z opcji menu głównego
        Image ciemno = new GameObject("Przyciemnienie", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        ciemno.rectTransform.SetParent(c.transform, false);
        Rozciagnij(ciemno.rectTransform);
        ciemno.color = new Color(0.09f, 0.08f, 0.075f, 1f);   // kryjące, jak tło kamery w menu głównym
        okno = ciemno.rectTransform;
        Texture2D t = Resources.Load<Texture2D>("Menu/TloOpcji");
        if (t != null)
        {
            RawImage tlo = new GameObject("Tlo", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter)).GetComponent<RawImage>();
            tlo.rectTransform.SetParent(okno, false);
            tlo.texture = t;
            tlo.raycastTarget = false;
            AspectRatioFitter f = tlo.GetComponent<AspectRatioFitter>();
            f.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            f.aspectRatio = (float)t.width / t.height;
        }

        glowne = Kolumna(okno, "Menu");
        Napis(glowne, "Naglowek", "Menu", 48, Zloty).gameObject.AddComponent<LayoutElement>().preferredHeight = 80;
        // mecz sieciowy: kod pokoju (dla gracza, który wypadł i chce wrócić - "Wróć do meczu" w menu)
        kodPokoju = Napis(glowne, "Kod_Pokoju", "", 26, Color.white);
        kodPokoju.supportRichText = true;
        kodPokoju.gameObject.AddComponent<LayoutElement>().preferredHeight = 50;
        kodPokoju.gameObject.SetActive(false);
        Guzik(glowne, "Wróć do gry", () => Ustaw(false));
        Guzik(glowne, "Ustawienia", () => PokazUstawienia(true));
        Guzik(glowne, "Jak grać", Poradnik.Pokaz);
        Guzik(glowne, "Menu główne", () => { Ustaw(false); PolaczenieSieciowe.WyjdzDoMenu(); });   // w multi także opuszcza pokój
        Guzik(glowne, "Wyjście z gry", () =>
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        });

        ustawienia = Kolumna(okno, "Ustawienia");
        Napis(ustawienia, "Naglowek", "Ustawienia", 48, Zloty).gameObject.AddComponent<LayoutElement>().preferredHeight = 80;
        Suwak(ustawienia, "Głośność gry", Muzyka.GlosnoscGry, (v) => Muzyka.GlosnoscGry = v);
        Suwak(ustawienia, "Głośność muzyki", Muzyka.GlosnoscMuzyki, (v) => Muzyka.GlosnoscMuzyki = v);
        Suwak(ustawienia, "Głośność lektora", Muzyka.GlosnoscLektora, (v) => Muzyka.GlosnoscLektora = v);
        Guzik(ustawienia, "Wróć", () => PokazUstawienia(false));

        WskaznikVR.DostosujCanvasDoVR(canvas, 2.62f, 0.00167f, -0.05f, 6f);
    }

    RectTransform Kolumna(Transform rodzic, string nazwa)
    {
        RectTransform rt = new GameObject(nazwa, typeof(RectTransform), typeof(VerticalLayoutGroup)).GetComponent<RectTransform>();
        rt.SetParent(rodzic, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(560, -150);   // po prawej, jak w menu głównym
        rt.sizeDelta = new Vector2(520, 520);
        VerticalLayoutGroup v = rt.GetComponent<VerticalLayoutGroup>();
        v.spacing = 18;
        v.childAlignment = TextAnchor.MiddleCenter;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
        return rt;
    }

    Text Napis(Transform rodzic, string nazwa, string tekst, int rozmiar, Color kolor)
    {
        Text t = new GameObject(nazwa, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        t.rectTransform.SetParent(rodzic, false);
        t.font = czcionka;
        t.fontSize = rozmiar;
        t.color = kolor;
        t.fontStyle = FontStyle.Bold;
        t.alignment = TextAnchor.MiddleCenter;
        t.text = tekst;
        t.raycastTarget = false;
        Outline o = t.gameObject.AddComponent<Outline>();
        o.effectColor = new Color(0f, 0f, 0f, 0.75f);
        o.effectDistance = new Vector2(2f, -2f);
        return t;
    }

    void Guzik(Transform rodzic, string tekst, UnityEngine.Events.UnityAction klik)
    {
        Image im = new GameObject("Przycisk_" + tekst, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement)).GetComponent<Image>();
        im.rectTransform.SetParent(rodzic, false);
        im.GetComponent<LayoutElement>().preferredHeight = 76;
        im.sprite = PanelOpisuUI.Zaokraglony;
        im.type = Image.Type.Sliced;
        im.color = Przycisk;
        Button b = im.GetComponent<Button>();
        ColorBlock cb = b.colors;
        cb.highlightedColor = new Color(1.25f, 1.2f, 1.15f);
        cb.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        b.colors = cb;
        b.onClick.AddListener(klik);
        Text t = Napis(im.transform, "Napis", tekst, 34, Color.white);
        Rozciagnij(t.rectTransform);
    }

    void Suwak(Transform rodzic, string opis, float wartosc, System.Action<float> zmiana)
    {
        RectTransform w = new GameObject("Suwak_" + opis, typeof(RectTransform), typeof(LayoutElement)).GetComponent<RectTransform>();
        w.SetParent(rodzic, false);
        w.GetComponent<LayoutElement>().preferredHeight = 90;
        Text etykieta = Napis(w, "Etykieta", "", 28, Color.white);
        etykieta.fontStyle = FontStyle.Normal;
        etykieta.rectTransform.anchoredPosition = new Vector2(0, 22);
        etykieta.rectTransform.sizeDelta = new Vector2(520, 40);
        System.Action<float> pokaz = (v) => etykieta.text = opis + ": " + Mathf.RoundToInt(v * 100) + "%";
        pokaz(wartosc);

        RectTransform s = new GameObject("Suwak", typeof(RectTransform), typeof(Slider)).GetComponent<RectTransform>();
        s.SetParent(w, false);
        s.anchoredPosition = new Vector2(0, -20);
        s.sizeDelta = new Vector2(460, 24);
        Image tlo = Prostokat(s, "Tlo", new Color(0.2f, 0.18f, 0.16f));
        RectTransform obszar = new GameObject("Wypelnienie", typeof(RectTransform)).GetComponent<RectTransform>();
        obszar.SetParent(s, false);
        Rozciagnij(obszar);
        Image wyp = Prostokat(obszar, "Pasek", Zloty);
        RectTransform obszarU = new GameObject("Uchwyt", typeof(RectTransform)).GetComponent<RectTransform>();
        obszarU.SetParent(s, false);
        obszarU.anchorMin = Vector2.zero; obszarU.anchorMax = Vector2.one; obszarU.offsetMin = new Vector2(12, 0); obszarU.offsetMax = new Vector2(-12, 0);
        Image uchwyt = Prostokat(obszarU, "Galka", Color.white);
        uchwyt.rectTransform.anchorMin = uchwyt.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        uchwyt.rectTransform.sizeDelta = new Vector2(36, 36);
        uchwyt.sprite = PanelOpisuUI.Kolko;
        uchwyt.type = Image.Type.Simple;
        Slider sl = s.GetComponent<Slider>();
        sl.fillRect = wyp.rectTransform;
        sl.handleRect = uchwyt.rectTransform;
        sl.targetGraphic = uchwyt;
        sl.minValue = 0f; sl.maxValue = 1f;
        sl.value = wartosc;
        sl.onValueChanged.AddListener((v) => { zmiana(v); pokaz(v); });
        tlo.raycastTarget = true;
    }

    Image Prostokat(Transform rodzic, string nazwa, Color kolor)
    {
        Image im = new GameObject(nazwa, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        im.rectTransform.SetParent(rodzic, false);
        Rozciagnij(im.rectTransform);
        im.sprite = PanelOpisuUI.Zaokraglony;
        im.type = Image.Type.Sliced;
        im.color = kolor;
        return im;
    }

    static void Rozciagnij(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
