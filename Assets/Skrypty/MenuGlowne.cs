using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

// Ekran główny (scena Menu): tło z grafiki (Resources/Menu/TloMenu, w opcjach TloOpcji - z logo gry), przyciski po prawej.
// Debug game - obecna gra (scena Rozgrywka), Singleplayer i Multiplayer - w budowie, Opcje - głośność gry i muzyki.
// Cały interfejs budowany w kodzie.
public class MenuGlowne : MonoBehaviour
{
    public string scenaGry = "Rozgrywka";

    static readonly Color Tlo = new Color(0.09f, 0.08f, 0.075f);
    static readonly Color Przycisk = new Color(0.45f, 0.29f, 0.21f);
    static readonly Color Zloty = new Color(1f, 0.82f, 0.32f);

    Font czcionka;
    RectTransform glowne, opcje;
    RawImage tlo;
    Texture2D tloMenu, tloOpcji;
    Text komunikat;
    float komunikatDo;

    void Start()
    {
        czcionka = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Camera kam = Camera.main;
        if (kam != null)
        {
            kam.clearFlags = CameraClearFlags.SolidColor;
            kam.backgroundColor = Tlo;
        }
        if (FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));

        GameObject c = new GameObject("Menu", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        c.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler sk = c.GetComponent<CanvasScaler>();
        sk.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sk.referenceResolution = new Vector2(1920, 1080);
        sk.matchWidthOrHeight = 0.5f;

        // tło na cały ekran (logo gry jest na grafice); przycięte, a nie rozciągnięte, gdy proporcje ekranu są inne
        tloMenu = Resources.Load<Texture2D>("Menu/TloMenu");
        tloOpcji = Resources.Load<Texture2D>("Menu/TloOpcji");
        tlo = new GameObject("Tlo", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter)).GetComponent<RawImage>();
        tlo.rectTransform.SetParent(c.transform, false);
        tlo.raycastTarget = false;
        AspectRatioFitter f = tlo.GetComponent<AspectRatioFitter>();
        f.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        f.aspectRatio = tloMenu != null ? (float)tloMenu.width / tloMenu.height : 16f / 9f;
        UstawTlo(false);

        glowne = Kolumna(c.transform, "Glowne");
        Guzik(glowne, "Debug game", () => SceneManager.LoadScene(scenaGry));
        Guzik(glowne, "Singleplayer", () => SceneManager.LoadScene(scenaGry));
        Guzik(glowne, "Multiplayer", () => Pokaz("Multiplayer jest w budowie."));
        Guzik(glowne, "Opcje", () => { glowne.gameObject.SetActive(false); opcje.gameObject.SetActive(true); UstawTlo(true); });
        Guzik(glowne, "Wyjście", () => { Application.Quit(); Pokaz("Wyjście działa w zbudowanej grze."); });

        opcje = Kolumna(c.transform, "Opcje");
        Napis(opcje, "Naglowek", "Opcje", 44, Zloty, Vector2.zero, new Vector2(500, 70), FontStyle.Bold).gameObject.AddComponent<LayoutElement>().preferredHeight = 80;
        Suwak(opcje, "Głośność gry", Muzyka.GlosnoscGry, (v) => Muzyka.GlosnoscGry = v);
        Suwak(opcje, "Głośność muzyki", Muzyka.GlosnoscMuzyki, (v) => Muzyka.GlosnoscMuzyki = v);
        Guzik(opcje, "Wróć", () => { opcje.gameObject.SetActive(false); glowne.gameObject.SetActive(true); UstawTlo(false); });
        opcje.gameObject.SetActive(false);

        komunikat = Napis(c.transform, "Komunikat", "", 28, new Color(0.95f, 0.9f, 0.8f), new Vector2(560, -500), new Vector2(900, 60), FontStyle.Bold);

        // Menu w VR wisi przed graczem w centrum widzenia i płynnie podąża za wzrokiem w osi poziomej
        WskaznikVR.DostosujCanvasDoVR(c.GetComponent<Canvas>(), 2.95f, 0.0020f, 0f, 6f);
    }

    void UstawTlo(bool wOpcjach)
    {
        Texture2D t = wOpcjach && tloOpcji != null ? tloOpcji : tloMenu;
        tlo.texture = t;
        tlo.enabled = t != null;
    }

    void Update()
    {
        if (komunikat != null && komunikat.text != "" && Time.unscaledTime > komunikatDo)
            komunikat.text = "";
    }

    void Pokaz(string tekst)
    {
        komunikat.text = tekst;
        komunikatDo = Time.unscaledTime + 2.5f;
    }

    RectTransform Kolumna(Transform rodzic, string nazwa)
    {
        RectTransform rt = new GameObject(nazwa, typeof(RectTransform), typeof(VerticalLayoutGroup)).GetComponent<RectTransform>();
        rt.SetParent(rodzic, false);
        // prawa strona (logo z grafiki tła jest po lewej)
        rt.anchoredPosition = new Vector2(560, -170);
        rt.sizeDelta = new Vector2(520, 520);
        VerticalLayoutGroup v = rt.GetComponent<VerticalLayoutGroup>();
        v.spacing = 18;
        v.childAlignment = TextAnchor.MiddleCenter;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
        return rt;
    }

    Text Napis(Transform rodzic, string nazwa, string tekst, int rozmiar, Color kolor, Vector2 poz, Vector2 rozm, FontStyle styl)
    {
        Text t = new GameObject(nazwa, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        t.rectTransform.SetParent(rodzic, false);
        t.rectTransform.anchoredPosition = poz;
        t.rectTransform.sizeDelta = rozm;
        t.font = czcionka;
        t.fontSize = rozmiar;
        t.color = kolor;
        t.fontStyle = styl;
        t.alignment = TextAnchor.MiddleCenter;
        t.text = tekst;
        t.raycastTarget = false;
        // ciemny obrys - napisy czytelne na jasnym tle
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
        im.color = Color.white;
        Button b = im.GetComponent<Button>();
        ColorBlock cb = b.colors;
        cb.normalColor = Przycisk;
        cb.highlightedColor = new Color(0.72f, 0.48f, 0.32f);
        cb.pressedColor = new Color(0.32f, 0.2f, 0.14f);
        cb.selectedColor = cb.highlightedColor;
        b.colors = cb;
        b.onClick.AddListener(klik);
        Text t = Napis(im.transform, "Napis", tekst, 34, Color.white, Vector2.zero, Vector2.zero, FontStyle.Bold);
        t.rectTransform.anchorMin = Vector2.zero;
        t.rectTransform.anchorMax = Vector2.one;
    }

    void Suwak(Transform rodzic, string opis, float wartosc, System.Action<float> zmiana)
    {
        RectTransform w = new GameObject("Suwak_" + opis, typeof(RectTransform), typeof(LayoutElement)).GetComponent<RectTransform>();
        w.SetParent(rodzic, false);
        w.GetComponent<LayoutElement>().preferredHeight = 90;
        Text etykieta = Napis(w, "Etykieta", "", 28, Color.white, new Vector2(0, 22), new Vector2(520, 40), FontStyle.Normal);
        System.Action<float> pokaz = (v) => etykieta.text = opis + ": " + Mathf.RoundToInt(v * 100) + "%";
        pokaz(wartosc);

        // suwak z prostych prostokątów: tło, wypełnienie, uchwyt
        RectTransform s = new GameObject("Suwak", typeof(RectTransform), typeof(Slider)).GetComponent<RectTransform>();
        s.SetParent(w, false);
        s.anchoredPosition = new Vector2(0, -20);
        s.sizeDelta = new Vector2(460, 24);
        Image tlo = Prostokat(s, "Tlo", new Color(0.2f, 0.18f, 0.16f));
        RectTransform obszar = new GameObject("Wypelnienie", typeof(RectTransform)).GetComponent<RectTransform>();
        obszar.SetParent(s, false);
        obszar.anchorMin = Vector2.zero; obszar.anchorMax = Vector2.one; obszar.offsetMin = obszar.offsetMax = Vector2.zero;
        Image wyp = Prostokat(obszar, "Pasek", Zloty);
        RectTransform obszarU = new GameObject("Uchwyt", typeof(RectTransform)).GetComponent<RectTransform>();
        obszarU.SetParent(s, false);
        obszarU.anchorMin = Vector2.zero; obszarU.anchorMax = Vector2.one; obszarU.offsetMin = new Vector2(12, 0); obszarU.offsetMax = new Vector2(-12, 0);
        Image uchwyt = Prostokat(obszarU, "Galka", Color.white);
        uchwyt.rectTransform.sizeDelta = new Vector2(36, 12);
        uchwyt.sprite = PanelOpisuUI.Kolko;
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
        im.rectTransform.anchorMin = Vector2.zero;
        im.rectTransform.anchorMax = Vector2.one;
        im.rectTransform.offsetMin = im.rectTransform.offsetMax = Vector2.zero;
        im.sprite = PanelOpisuUI.Zaokraglony;
        im.type = Image.Type.Sliced;
        im.color = kolor;
        return im;
    }
}
