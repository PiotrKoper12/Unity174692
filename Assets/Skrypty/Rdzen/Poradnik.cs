using UnityEngine;
using UnityEngine.UI;

// "Jak grać" - zasady w pigułce (menu główne i menu ESC). Okno nad wszystkim: przewijany tekst w rozdziałach,
// po lewej spis rozdziałów (klik przewija), przycisk Zamknij (albo ESC). Poradnik.Pokaz() buduje okno w bieżącej scenie.
public class Poradnik : MonoBehaviour
{
    static Poradnik inst;
    public static bool Otwarty { get { return inst != null && inst.okno != null && inst.okno.activeSelf; } }

    static readonly Color Zloty = new Color(1f, 0.82f, 0.32f);

    // rozdziały: tytuł, treść (rich text)
    static readonly string[][] Rozdzialy =
    {
        new[] { "Cel gry",
            "Zbierasz drużynę studentów i wykładowców WMiI, ustawiasz ją na planszy, a walki toczą się same. " +
            "Wygrywa ten, kto zbuduje najlepszy skład: dobre postacie, pasujące cechy i przedmioty.\n\n" +
            "<b>Singleplayer</b> - przechodzisz kolejne etapy przeciwko botowi z gotowymi składami. Masz 3 szanse.\n" +
            "<b>Multiplayer</b> - 2-4 graczy, każdy z życiem (100, a w pojedynku 70). Ostatni na placu wygrywa." },
        new[] { "Runda",
            "Każda runda to <b>planowanie</b>, a potem <b>walka</b>.\n" +
            "• W planowaniu kupujesz postacie, ustawiasz je na swojej połowie planszy i zakładasz przedmioty.\n" +
            "• Walka jest automatyczna. Postacie atakują najbliższego wroga, zbierają manę i używają ulta. " +
            "Walczący wręcz (tanki) ładują manę także z otrzymanych obrażeń.\n" +
            "• Walka trwa najwyżej minutę: po 45 s zaczyna się <b>dogrywka</b> (coraz większe obrażenia), po 60 s jest remis - obaj przegrywają.\n" +
            "• Gra jest podzielona na <b>etapy</b> (np. 2-3 to etap 2, runda 3). Najedź na numer etapu u góry, żeby zobaczyć, co cię czeka.\n" +
            "• <b>Runda treningowa</b> - walka z pionkami albo ze słabą drużyną. Daje pewny łup (składniki, złoto) i nie zmienia serii.\n" +
            "• Na start każdego etapu wybierasz jeden z trzech składników (gdy nie wybierzesz - dostaniesz losowy)." },
        new[] { "Sklep i złoto",
            "• Postać kosztuje tyle złota, ile pokazuje karta (1-5). Kupiona trafia na ławkę.\n" +
            "• <b>Odśwież</b> (2 złota) - nowe postacie w sklepie. <b>Kup PD</b> (4 złota) - doświadczenie na wyższy poziom.\n" +
            "• Po każdej rundzie dostajesz: podstawę, <b>odsetki</b> (1 za każde 10 złota, maks. 5) i premię za <b>serię</b>.\n" +
            "• Seria wygranych: 2-3 = +1, 4 = +2, 5+ = +3. Seria porażek też płaci, ale mniej: 3-4 = +1, 5+ = +2.\n" +
            "• Sprzedaż: przeciągnij postać poza planszę i ławkę - wraca złoto, a jej przedmioty trafiają do ekwipunku.\n" +
            "• Kupować, odświeżać i kupować PD możesz też w trakcie walki.\n" +
            "Najedź na złoto, Kup PD albo Odśwież, żeby zobaczyć szczegóły." },
        new[] { "Poziom i plansza",
            "• Na planszy stoi najwyżej tylu bohaterów, ile wynosi twój <b>poziom</b>. Reszta czeka na ławce.\n" +
            "• Wyższy poziom = więcej bohaterów i większa szansa na droższe postacie w sklepie.\n" +
            "• Po każdej rundzie dostajesz 2 PD za darmo.\n" +
            "• Jeśli przed walką masz wolne miejsce na planszy, gra sama dostawi bohatera z ławki." },
        new[] { "Gwiazdki",
            "Trzy takie same postacie łączą się w jedną silniejszą: <b>3 × 1★ = 2★</b>, a <b>3 × 2★ = 3★</b>.\n" +
            "Gwiazdki dużo zwiększają zdrowie, obrażenia i siłę ulta. Łączenie działa samo, także z postacią kupioną przy pełnej ławce." },
        new[] { "Cechy",
            "Każda postać ma 1-3 cechy (np. RWSS, Imprezowicz, Kujon). Kilka różnych postaci z tą samą cechą na planszy " +
            "włącza bonus dla drużyny - kolejne progi są coraz mocniejsze.\n" +
            "Aktywne cechy widać po prawej stronie ekranu; najedź na cechę, żeby zobaczyć progi i kto jeszcze ją ma. " +
            "<b>Planer drużyn</b> (u góry) pomaga zaplanować skład." },
        new[] { "Przedmioty",
            "• Składniki zdobywasz w rundach treningowych, z wyboru na start etapu i ze złotych kul ze znakiem zapytania.\n" +
            "• Przeciągnij składnik z ekwipunku (po lewej) na bohatera. Dwa składniki łączą się w gotowy przedmiot.\n" +
            "• Bohater nosi najwyżej 3 przedmioty. Najedź na bohatera, żeby zobaczyć jego przedmioty i polecane.\n" +
            "• <b>Usuwaczka</b> (gumka nad ekwipunkiem) - przeciągnij na bohatera, a jego przedmioty wrócą do ekwipunku. " +
            "Nie zużywa się; w walce działa tylko na bohaterów z ławki." },
        new[] { "Multiplayer",
            "• Pary losuje gospodarz pokoju. W planowaniu nie wiesz, z kim zagrasz - napis pojawia się na starcie walki.\n" +
            "• Przegrana zabiera życie: podstawa za etap + liczba żywych jednostek rywala.\n" +
            "• Przy nieparzystej liczbie graczy ktoś walczy z <b>duchem</b> (kopią planszy innego gracza).\n" +
            "• Po rundzie treningowej gracz z najmniejszym życiem dostaje <b>stypendium socjalne</b> - dodatkowy wybór składnika.\n" +
            "• Klik w ikonkę gracza u góry (albo klawisze 1-4) - podgląd jego planszy. SPACJA - powrót do swojej.\n" +
            "• Gdy wypadniesz z gry, wróć przez Multiplayer → Wróć do meczu (kod pokoju jest w menu ESC u gospodarza)." },
        new[] { "Sterowanie",
            "• Lewy przycisk myszy - przeciąganie postaci i przedmiotów, klik w kartę - kupno.\n" +
            "• Najechanie na postać - jej statystyki, ult i przedmioty.\n" +
            "• SPACJA - start walki (Singleplayer, Debug).\n" +
            "• 1-4 - podgląd planszy gracza (Multiplayer).\n" +
            "• T - statystyki walki (zadane i przyjęte obrażenia).\n" +
            "• ESC - menu (gra się nie zatrzymuje)." },
    };

    GameObject okno;
    ScrollRect przewijanie;
    RectTransform tresc;
    Text[] naglowki;

    public static void Pokaz()
    {
        if (inst == null)
            inst = new GameObject("Poradnik").AddComponent<Poradnik>();
        inst.okno.SetActive(true);
        inst.przewijanie.verticalNormalizedPosition = 1f;
    }

    // klatka zamknięcia ESC-em - menu ESC w tej samej klatce nic nie robi
    public static int ZamknietyWKlatce { get; private set; } = -1;

    public static void Ukryj()
    {
        if (inst != null && inst.okno != null && inst.okno.activeSelf)
        {
            inst.okno.SetActive(false);
            ZamknietyWKlatce = Time.frameCount;
        }
    }

    void Awake()
    {
        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        GameObject c = new GameObject("Poradnik_UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        c.transform.SetParent(transform, false);
        Canvas cv = c.GetComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay;
        cv.sortingOrder = 120;   // nad menu ESC
        CanvasScaler sk = c.GetComponent<CanvasScaler>();
        sk.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sk.referenceResolution = new Vector2(1920, 1080);
        sk.matchWidthOrHeight = 0.5f;
        okno = c;

        Image zaslona = Obraz(c.transform, "Zaslona", null, new Color(0f, 0f, 0f, 0.75f));
        Rozciagnij(zaslona.rectTransform, 0);
        zaslona.raycastTarget = true;

        Image panel = Obraz(c.transform, "Panel", PanelOpisuUI.Zaokraglony, new Color(0.1f, 0.085f, 0.075f, 0.98f));
        panel.type = Image.Type.Sliced;
        RectTransform pr = panel.rectTransform;
        pr.anchorMin = pr.anchorMax = pr.pivot = new Vector2(0.5f, 0.5f);
        pr.sizeDelta = new Vector2(1400, 860);

        Text tytul = Napis(pr, f, "Jak grać", 46, Zloty, TextAnchor.MiddleLeft, FontStyle.Bold);
        Umiesc(tytul.rectTransform, new Vector2(0, 1), new Vector2(40, -20), new Vector2(600, 60));

        // spis rozdziałów po lewej
        naglowki = new Text[Rozdzialy.Length];
        for (int i = 0; i < Rozdzialy.Length; i++)
        {
            int nr = i;
            Button b = Guzik(pr, f, Rozdzialy[i][0], new Vector2(40, -100 - i * 60), new Vector2(260, 50), 22, () => PrzewinDo(nr));
            b.name = "Rozdzial_" + i;
        }

        // treść: przewijana
        GameObject sv = new GameObject("Tresc", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D));
        sv.transform.SetParent(pr, false);
        RectTransform svr = (RectTransform)sv.transform;
        Umiesc(svr, new Vector2(0, 1), new Vector2(330, -100), new Vector2(1030, 660));
        sv.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.25f);
        przewijanie = sv.GetComponent<ScrollRect>();
        przewijanie.horizontal = false;
        przewijanie.scrollSensitivity = 40f;
        przewijanie.movementType = ScrollRect.MovementType.Clamped;
        tresc = new GameObject("Zawartosc", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter)).GetComponent<RectTransform>();
        tresc.SetParent(svr, false);
        tresc.anchorMin = new Vector2(0, 1);
        tresc.anchorMax = new Vector2(1, 1);
        tresc.pivot = new Vector2(0.5f, 1f);
        tresc.offsetMin = tresc.offsetMax = Vector2.zero;
        VerticalLayoutGroup v = tresc.GetComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(28, 28, 20, 30);
        v.spacing = 10;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
        tresc.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        przewijanie.content = tresc;
        przewijanie.viewport = svr;
        for (int i = 0; i < Rozdzialy.Length; i++)
        {
            naglowki[i] = Napis(tresc, f, Rozdzialy[i][0], 30, Zloty, TextAnchor.UpperLeft, FontStyle.Bold);
            Text t = Napis(tresc, f, Rozdzialy[i][1], 23, new Color(0.95f, 0.93f, 0.9f), TextAnchor.UpperLeft, FontStyle.Normal);
            t.lineSpacing = 1.1f;
        }

        Guzik(pr, f, "Zamknij", new Vector2(1400 - 300, -780), new Vector2(260, 60), 28, Ukryj);
        WskaznikVR.DostosujCanvasDoVR(cv, 2.56f, 0.00163f, 0f, 6f);
        okno.SetActive(false);
    }

    void Update()
    {
        if (Otwarty && UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
            Ukryj();
    }

    void OnDestroy()
    {
        if (inst == this)
            inst = null;
    }

    void PrzewinDo(int i)
    {
        Canvas.ForceUpdateCanvases();
        float y = -naglowki[i].rectTransform.anchoredPosition.y - 20f;
        float zakres = Mathf.Max(1f, tresc.rect.height - ((RectTransform)przewijanie.transform).rect.height);
        przewijanie.verticalNormalizedPosition = 1f - Mathf.Clamp01(y / zakres);
    }

    // ---------- pomocnicze UI ----------

    static Image Obraz(Transform rodzic, string nazwa, Sprite s, Color kolor)
    {
        Image im = new GameObject(nazwa, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        im.rectTransform.SetParent(rodzic, false);
        im.sprite = s;
        im.color = kolor;
        im.raycastTarget = false;
        return im;
    }

    static Text Napis(Transform rodzic, Font f, string tekst, int rozmiar, Color kolor, TextAnchor wyr, FontStyle styl)
    {
        Text t = new GameObject("Napis", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        t.rectTransform.SetParent(rodzic, false);
        t.font = f;
        t.fontSize = rozmiar;
        t.color = kolor;
        t.alignment = wyr;
        t.fontStyle = styl;
        t.supportRichText = true;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.text = tekst;
        return t;
    }

    static Button Guzik(Transform rodzic, Font f, string tekst, Vector2 poz, Vector2 rozmiar, int czcionka, UnityEngine.Events.UnityAction klik)
    {
        Image im = Obraz(rodzic, "Przycisk_" + tekst, PanelOpisuUI.Zaokraglony, new Color(0.45f, 0.29f, 0.21f));
        im.type = Image.Type.Sliced;
        im.raycastTarget = true;
        Umiesc(im.rectTransform, new Vector2(0, 1), poz, rozmiar);
        Button b = im.gameObject.AddComponent<Button>();
        ColorBlock cb = b.colors;
        cb.highlightedColor = new Color(1.3f, 1.2f, 1.1f);
        b.colors = cb;
        b.onClick.AddListener(klik);
        Text t = Napis(im.rectTransform, f, tekst, czcionka, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
        Rozciagnij(t.rectTransform, 0);
        return b;
    }

    static void Umiesc(RectTransform rt, Vector2 kotwica, Vector2 poz, Vector2 rozmiar)
    {
        rt.anchorMin = rt.anchorMax = kotwica;
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = poz;
        rt.sizeDelta = rozmiar;
    }

    static void Rozciagnij(RectTransform rt, float m)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(m, m);
        rt.offsetMax = new Vector2(-m, -m);
    }
}
