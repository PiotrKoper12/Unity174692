using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Unity.Services.Multiplayer;

// Ekran główny (scena Menu): tło z grafiki (Resources/Menu/TloMenu, w opcjach TloOpcji - z logo gry), przyciski po prawej.
// Debug game - piaskownica, Singleplayer - solo na bota, Multiplayer - lobby (nick, utwórz pokój / dołącz kodem,
// lista graczy, start u gospodarza; połączenie: PolaczenieSieciowe), Opcje - głośność gry i muzyki.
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

    // multiplayer: wejście (nick, utwórz / dołącz) i pokój (kod, gracze, start)
    RectTransform multi, pokoj;
    InputField poleNick, poleKod;
    Text kodPokoju, listaGraczy, statusSieci;
    RectTransform wierszeGraczy;
    Button przyciskGotowy;
    Button guzikPowrotu;
    Button przyciskStart;
    bool zajety;

    static bool przywitano;
    // powitanie raz na uruchomienie gry (także przy kolejnym Play w edytorze bez przeładowania skryptów)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Zeruj() { przywitano = false; }

    void Start()
    {
        if (!przywitano)
        {
            przywitano = true;
            Lektor.Powiedz("Powitanie");
        }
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
        Guzik(glowne, "Debug game", () => { UstawieniaMeczu.Wybrane = UstawieniaMeczu.Debug(); SceneManager.LoadScene(scenaGry); });
        Guzik(glowne, "Singleplayer", () => { Lektor.PowiedzTeraz("Wybor_Single"); UstawieniaMeczu.Wybrane = UstawieniaMeczu.Singleplayer(); SceneManager.LoadScene(scenaGry); });
        Guzik(glowne, "Multiplayer", () => { Lektor.PowiedzTeraz("Wybor_Multi"); PokazPanel(PolaczenieSieciowe.Instancja != null && PolaczenieSieciowe.Instancja.Sesja != null ? pokoj : multi); });
        Guzik(glowne, "Jak grać", Poradnik.Pokaz);
        Guzik(glowne, "Opcje", () => PokazPanel(opcje));
        Guzik(glowne, "Wyjście", () => { Application.Quit(); Pokaz("Wyjście działa w zbudowanej grze."); });

        opcje = Kolumna(c.transform, "Opcje");
        Napis(opcje, "Naglowek", "Opcje", 44, Zloty, Vector2.zero, new Vector2(500, 70), FontStyle.Bold).gameObject.AddComponent<LayoutElement>().preferredHeight = 80;
        Suwak(opcje, "Głośność gry", Muzyka.GlosnoscGry, (v) => Muzyka.GlosnoscGry = v);
        Suwak(opcje, "Głośność muzyki", Muzyka.GlosnoscMuzyki, (v) => Muzyka.GlosnoscMuzyki = v);
        Suwak(opcje, "Głośność lektora", Muzyka.GlosnoscLektora, (v) => Muzyka.GlosnoscLektora = v);
        Guzik(opcje, "Wróć", () => PokazPanel(glowne));
        opcje.gameObject.SetActive(false);

        multi = Kolumna(c.transform, "Multiplayer");
        Napis(multi, "Naglowek", "Multiplayer", 44, Zloty, Vector2.zero, new Vector2(500, 70), FontStyle.Bold).gameObject.AddComponent<LayoutElement>().preferredHeight = 70;
        poleNick = Pole(multi, "Twój nick", PlayerPrefs.GetString("nick", "Student"));
        Guzik(multi, "Utwórz pokój", () => Siec(true));
        poleKod = Pole(multi, "Kod pokoju (od znajomego)", "");
        Guzik(multi, "Dołącz", () => Siec(false));
        // powrót do trwającego meczu po rozłączeniu (kod zapamiętany na starcie meczu)
        guzikPowrotu = Guzik(multi, "Wróć do meczu", () => { poleKod.text = PolaczenieSieciowe.KodPowrotu; Siec(false); });
        Guzik(multi, "Wróć", () => PokazPanel(glowne));
        multi.gameObject.SetActive(false);

        pokoj = Kolumna(c.transform, "Pokoj");
        kodPokoju = Napis(pokoj, "Kod", "", 40, Zloty, Vector2.zero, new Vector2(500, 60), FontStyle.Bold);
        kodPokoju.gameObject.AddComponent<LayoutElement>().preferredHeight = 60;
        listaGraczy = Napis(pokoj, "Gracze", "", 26, Color.white, Vector2.zero, new Vector2(500, 40), FontStyle.Normal);
        listaGraczy.gameObject.AddComponent<LayoutElement>().preferredHeight = 40;
        // wiersze graczy: nick, gospodarz / gotowy, przycisk "Wyrzuć" (gospodarz)
        wierszeGraczy = new GameObject("Wiersze_Graczy", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement)).GetComponent<RectTransform>();
        wierszeGraczy.SetParent(pokoj, false);
        wierszeGraczy.GetComponent<LayoutElement>().preferredHeight = 4 * 50;
        VerticalLayoutGroup vw = wierszeGraczy.GetComponent<VerticalLayoutGroup>();
        vw.spacing = 6;
        vw.childControlWidth = vw.childControlHeight = true;
        vw.childForceExpandWidth = true;
        vw.childForceExpandHeight = false;
        przyciskGotowy = Guzik(pokoj, "Gotowy", () => PrzelaczGotowosc());
        przyciskStart = Guzik(pokoj, "Start meczu", () => StartMeczu());
        Guzik(pokoj, "Opuść pokój", () => Opusc());
        pokoj.gameObject.SetActive(false);

        statusSieci = Napis(c.transform, "Status_Sieci", "", 24, new Color(0.95f, 0.9f, 0.8f), new Vector2(560, -455), new Vector2(900, 50), FontStyle.Normal);
        if (PolaczenieSieciowe.Instancja != null)
        {
            PolaczenieSieciowe.Instancja.Zmiana += OdswiezPokoj;
            OdswiezPokoj();
        }

        komunikat = Napis(c.transform, "Komunikat", "", 28, new Color(0.95f, 0.9f, 0.8f), new Vector2(560, -500), new Vector2(900, 60), FontStyle.Bold);
        // wersja gry (przy zgłoszeniach wiadomo, na czym ktoś grał)
        Text wersja = Napis(c.transform, "Wersja", "wersja " + Application.version, 20, new Color(1f, 1f, 1f, 0.55f), new Vector2(-790, -520), new Vector2(300, 30), FontStyle.Normal);
        wersja.alignment = TextAnchor.LowerLeft;

        // Menu w VR wisi przed graczem w centrum widzenia i płynnie podąża za wzrokiem w osi poziomej
        WskaznikVR.DostosujCanvasDoVR(c.GetComponent<Canvas>(), 2.95f, 0.0020f, 0f, 6f);
    }

    void OnDestroy()
    {
        if (PolaczenieSieciowe.Instancja != null)
            PolaczenieSieciowe.Instancja.Zmiana -= OdswiezPokoj;
    }

    void PokazPanel(RectTransform panel)
    {
        foreach (RectTransform p in new[] { glowne, opcje, multi, pokoj })
            if (p != null)
                p.gameObject.SetActive(p == panel);
        if (guzikPowrotu != null)
            guzikPowrotu.gameObject.SetActive(!string.IsNullOrEmpty(PolaczenieSieciowe.KodPowrotu));
        UstawTlo(panel != glowne);
    }

    // ---------- multiplayer ----------

    async void Siec(bool utworz)
    {
        if (zajety)
            return;
        string nick = poleNick.text;
        if (!utworz && string.IsNullOrWhiteSpace(poleKod.text))
        {
            statusSieci.text = "Wpisz kod pokoju od znajomego.";
            return;
        }
        zajety = true;
        PlayerPrefs.SetString("nick", nick);
        PolaczenieSieciowe p = PolaczenieSieciowe.Zapewnij();
        p.Zmiana -= OdswiezPokoj;
        p.Zmiana += OdswiezPokoj;
        try
        {
            if (utworz)
                await p.Utworz(nick);
            else
                await p.Dolacz(nick, poleKod.text);
            if (this != null)
                PokazPanel(pokoj);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Multiplayer: " + e);
            if (!utworz && poleKod.text.Trim().ToUpperInvariant() == PolaczenieSieciowe.KodPowrotu.ToUpperInvariant())
            {
                PolaczenieSieciowe.ZapomnijPowrot();   // mecz się skończył albo pokój zniknął
                if (guzikPowrotu != null)
                    guzikPowrotu.gameObject.SetActive(false);
            }
            if (this != null)
                statusSieci.text = "Nie udało się: " + e.Message;
        }
        zajety = false;
        if (this != null)
            OdswiezPokoj();
    }

    // wiersz gracza w pokoju: nick, stan, [Wyrzuć]
    void WierszGracza(string nick, string stan, string idDoWyrzucenia)
    {
        RectTransform w = new GameObject("Gracz", typeof(RectTransform), typeof(Image), typeof(LayoutElement)).GetComponent<RectTransform>();
        w.SetParent(wierszeGraczy, false);
        w.GetComponent<LayoutElement>().preferredHeight = 44;
        Image tlo = w.GetComponent<Image>();
        tlo.sprite = PanelOpisuUI.Zaokraglony;
        tlo.type = Image.Type.Sliced;
        tlo.color = new Color(0f, 0f, 0f, 0.45f);
        Text t = Napis(w, "Nick", nick + "   " + stan, 24, Color.white, Vector2.zero, Vector2.zero, FontStyle.Normal);
        t.supportRichText = true;
        t.alignment = TextAnchor.MiddleLeft;
        t.rectTransform.anchorMin = Vector2.zero;
        t.rectTransform.anchorMax = Vector2.one;
        t.rectTransform.offsetMin = new Vector2(16, 0);
        t.rectTransform.offsetMax = new Vector2(idDoWyrzucenia != null ? -130 : -10, 0);
        if (idDoWyrzucenia == null)
            return;
        Image bi = new GameObject("Wyrzuc", typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<Image>();
        bi.rectTransform.SetParent(w, false);
        bi.rectTransform.anchorMin = bi.rectTransform.anchorMax = bi.rectTransform.pivot = new Vector2(1f, 0.5f);
        bi.rectTransform.anchoredPosition = new Vector2(-6, 0);
        bi.rectTransform.sizeDelta = new Vector2(116, 34);
        bi.sprite = PanelOpisuUI.Zaokraglony;
        bi.type = Image.Type.Sliced;
        bi.color = new Color(0.6f, 0.2f, 0.18f);
        string id = idDoWyrzucenia;
        bi.GetComponent<Button>().onClick.AddListener(() => Wyrzuc(id));
        Text bt = Napis(bi.rectTransform, "Napis", "Wyrzuć", 20, Color.white, Vector2.zero, Vector2.zero, FontStyle.Bold);
        bt.rectTransform.anchorMin = Vector2.zero;
        bt.rectTransform.anchorMax = Vector2.one;
        bt.rectTransform.offsetMin = bt.rectTransform.offsetMax = Vector2.zero;
    }

    async void Wyrzuc(string id)
    {
        PolaczenieSieciowe p = PolaczenieSieciowe.Instancja;
        if (p == null)
            return;
        try { await p.Wyrzuc(id); }
        catch (System.Exception e) { statusSieci.text = "Nie udało się wyrzucić: " + e.Message; }
    }

    async void PrzelaczGotowosc()
    {
        PolaczenieSieciowe p = PolaczenieSieciowe.Instancja;
        if (p == null)
            return;
        try { await p.UstawGotowosc(!p.JestemGotowy); }
        catch (System.Exception e) { statusSieci.text = "Nie udało się: " + e.Message; }
        if (this != null)
            OdswiezPokoj();
    }

    async void StartMeczu()
    {
        PolaczenieSieciowe p = PolaczenieSieciowe.Instancja;
        if (p == null || !p.MoznaZaczac)
            return;
        try { await p.Start_Meczu(); }
        catch (System.Exception e) { statusSieci.text = "Nie udało się zacząć: " + e.Message; }
    }

    async void Opusc()
    {
        PolaczenieSieciowe p = PolaczenieSieciowe.Instancja;
        if (p != null)
            await p.Opusc();
        if (this != null)
            PokazPanel(multi);
    }

    void OdswiezPokoj()
    {
        if (this == null || statusSieci == null)
            return;
        PolaczenieSieciowe p = PolaczenieSieciowe.Instancja;
        if (p == null)
            return;
        statusSieci.text = p.Status;
        ISession s = p.Sesja;
        if (s == null)
        {
            if (pokoj.gameObject.activeSelf)
                PokazPanel(multi);
            return;
        }
        kodPokoju.text = "Kod pokoju: " + s.Code;
        listaGraczy.text = "Gracze " + s.PlayerCount + " / " + s.MaxPlayers;
        // wiersze graczy od nowa
        foreach (Transform w in wierszeGraczy)
            Destroy(w.gameObject);
        Dictionary<string, int> nicki = new Dictionary<string, int>();
        foreach (IReadOnlyPlayer gr in s.Players)
        {
            string nick = PolaczenieSieciowe.Nick(gr.GetPlayerName());
            int ile;
            nicki.TryGetValue(nick, out ile);
            nicki[nick] = ++ile;
            if (ile > 1)
                nick += " (" + ile + ")";   // ten sam nick - numer, żeby było wiadomo, kto jest kto
            bool gosp = gr.Id == s.Host;
            string stan = gosp ? "<color=#FFD54F>gospodarz</color>" : PolaczenieSieciowe.Gotowy(gr) ? "<color=#8EE58E>gotowy</color>" : "<color=#A8A8A8>nie gotowy</color>";
            WierszGracza(nick + (gr.Id == PolaczenieSieciowe.MojeId ? " (ty)" : ""), stan, s.IsHost && !gosp ? gr.Id : null);
        }
        przyciskStart.gameObject.SetActive(s.IsHost);
        przyciskStart.interactable = p.MoznaZaczac;
        przyciskGotowy.gameObject.SetActive(!s.IsHost);
        przyciskGotowy.GetComponentInChildren<Text>().text = p.JestemGotowy ? "Nie gotowy" : "Gotowy";
    }

    // pole tekstowe: jasne tło, ciemny tekst, szara podpowiedź
    InputField Pole(Transform rodzic, string podpowiedz, string wartosc)
    {
        Image im = new GameObject("Pole_" + podpowiedz, typeof(RectTransform), typeof(Image), typeof(InputField), typeof(LayoutElement)).GetComponent<Image>();
        im.rectTransform.SetParent(rodzic, false);
        im.GetComponent<LayoutElement>().preferredHeight = 64;
        im.sprite = PanelOpisuUI.Zaokraglony;
        im.type = Image.Type.Sliced;
        im.color = new Color(0.95f, 0.93f, 0.9f);
        Text t = Napis(im.transform, "Tekst", "", 28, new Color(0.15f, 0.12f, 0.1f), Vector2.zero, Vector2.zero, FontStyle.Bold);
        Text pp = Napis(im.transform, "Podpowiedz", podpowiedz, 26, new Color(0.45f, 0.43f, 0.4f), Vector2.zero, Vector2.zero, FontStyle.Italic);
        foreach (Text x in new[] { t, pp })
        {
            Destroy(x.GetComponent<Outline>());
            x.alignment = TextAnchor.MiddleLeft;
            x.supportRichText = false;
            x.rectTransform.anchorMin = Vector2.zero;
            x.rectTransform.anchorMax = Vector2.one;
            x.rectTransform.offsetMin = new Vector2(18, 4);
            x.rectTransform.offsetMax = new Vector2(-18, -4);
        }
        InputField f = im.GetComponent<InputField>();
        f.textComponent = t;
        f.placeholder = pp;
        f.characterLimit = 24;
        f.text = wartosc;
        return f;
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

    Button Guzik(Transform rodzic, string tekst, UnityEngine.Events.UnityAction klik)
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
        return b;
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
