using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

// Singleplayer - solo na bota jak Tocker's Trials: gracz ma 3 szanse (każda przegrana zabiera jedną), bot nie ma życia.
// Etapy 3/5/5/5/5/5/3 rund: etap 1 to pionki, ostatnia runda etapów 2-6 to szef etapu (mocniejszy skład, łup),
// 7-3 to finał - wygrana w finale kończy grę zwycięstwem, przegrany finał trzeba powtórzyć.
// Bot nie gra sam: w każdym etapie dostaje gotowy skład (Otwarcia), który rośnie z rundą i etapem
// (więcej postaci, gwiazdki, przedmioty) - gracz musi się do niego dostosować. Bot nie ma sklepu
// i nie zabiera postaci ze wspólnej puli. Dodawany przez Gra tylko w Singleplayer - Debug zostaje bez zmian.
public class Pojedynek : MonoBehaviour
{
    Gra gra;
    StanGracza bot;
    GameObject pionek;
    SkladGracza planszaBota = new SkladGracza { strona = Strona.Gracz };   // współrzędne z jego perspektywy
    string nazwaSkladu = "";
    // jednostki postawione przez Pojedynek po stronie przeciwnika - inne (np. ze sceny do Debug) są usuwane
    readonly HashSet<JednostkaBojowa> postawieni = new HashSet<JednostkaBojowa>();
    // opis rundy do napisu u góry (Walka): skład bota, szef etapu, finał
    public static string OpisRundy = "";

    Font czcionka;
    RectTransform ekranKonca;
    bool koniecPokazany;

    // panel etapu: rywal (w multiplayerze - wszyscy gracze) - ikonka, pod nią rodzaj rundy; po najechaniu szczegóły
    RectTransform kafelekBota, podpowiedz;
    Image ramkaBota;
    Text podpisBota, podpowiedzTekst;

    void Start()
    {
        gra = GetComponent<Gra>();
        bot = gra.Gracze.Count > 1 ? gra.Gracze[1] : null;
        OpisRundy = "";
        // panel Debug (wyciąganie postaci, pionki, przedmioty) tylko w Debug game
        PanelPostaci panel = FindAnyObjectByType<PanelPostaci>();
        if (panel != null)
        {
            pionek = panel.pionek;
            panel.enabled = false;
        }
        foreach (TestoweJednostki t in FindObjectsByType<TestoweJednostki>(FindObjectsSortMode.None))
            t.enabled = false;
        czcionka = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        gameObject.AddComponent<LupPrzeciwnikow>();   // złote kule z pokonanych przeciwników
        ZbudujUI();
        Walka.NowaRundaGotowa += NowaRunda;
        NowaRunda();
    }

    void OnDestroy()
    {
        Walka.NowaRundaGotowa -= NowaRunda;
    }

    // ---------- runda ----------

    void NowaRunda()
    {
        if (gra.KoniecMeczu)
        {
            PokazKoniec();
            return;
        }
        if (gra.RundaPvE)
            OpisRundy = "";
        else
        {
            SkladNaRunde();
            OpisRundy = gra.RundaFinalu ? "FINAŁ: " + nazwaSkladu : gra.RundaSzefa ? "Szef etapu: " + nazwaSkladu : "Bot: " + nazwaSkladu;
        }
        PostawPrzeciwnikow();
        OdswiezUI();
    }

    // po stronie przeciwnika: pionki albo skład bota na tę rundę (wszystko inne znika)
    void PostawPrzeciwnikow()
    {
        UsunPrzeciwnikow();
        postawieni.Clear();
        List<JednostkaBojowa> l = gra.RundaPvE ? PostawPionki() : planszaBota.Postaw(Strona.Przeciwnik, gra.pula, gra.rodzic);
        foreach (JednostkaBojowa j in l)
            postawieni.Add(j);
    }

    // przeciwnicy z poprzedniej rundy (także postawieni w scenie do Debug) znikają
    void UsunPrzeciwnikow() { UsunWszystkichPrzeciwnikow(); }

    // wspólne z Multiplayerem: przeciwnicy znikają (także postawieni w scenie do Debug)
    public static void UsunWszystkichPrzeciwnikow()
    {
        foreach (JednostkaBojowa j in FindObjectsByType<JednostkaBojowa>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (j.Druzyna != Strona.Przeciwnik)
                continue;
            if (j.Jednostka.Pole != null)
                j.Jednostka.ZejdzZPola();
            j.gameObject.SetActive(false);
            Destroy(j.gameObject);
        }
    }

    // pionki rosną z etapem: etap 1 - 2, 3, 4 pionki; później więcej i z gwiazdkami
    List<JednostkaBojowa> PostawPionki() { return PostawPionki(gra, pionek); }

    // drużyny treningowe od etapu 2: zwykli bohaterowie (tani), o połowę słabsi - do łatwego pokonania, ale walczą
    struct DruzynaTreningowa
    {
        public string nazwa;
        public int gwiazdki;
        public string[] postacie;
        public DruzynaTreningowa(string n, int g, params string[] p) { nazwa = n; gwiazdki = g; postacie = p; }
    }
    static readonly DruzynaTreningowa[] DruzynyTreningowe =
    {
        new DruzynaTreningowa("Pierwszaki", 1, "Wladek", "Wera", "Dima"),                                         // etap 2
        new DruzynaTreningowa("Koło naukowe", 1, "Piotr", "Adrian", "Dominika", "Kamila"),                         // etap 3
        new DruzynaTreningowa("Samorząd studencki", 2, "Kondziu", "Wojtek", "Wladek", "Malina", "Dioda"),          // etap 4
        new DruzynaTreningowa("Asystenci", 2, "Zakos", "Kamila", "Dioda", "Malina", "Kondziu", "Wera"),            // etap 5
        new DruzynaTreningowa("Komisja poprawkowa", 2, "Malina", "Zakos", "Kondziu", "Dioda", "Kamila", "Wojtek", "Adrian"),   // etap 6+
    };
    public const float SlaboscTreningu = 0.5f;
    // nazwa przeciwników rundy treningowej (napis rundy): "" - pionki
    public static string NazwaTreningu = "";

    // wspólne z Multiplayerem: przeciwnicy rundy treningowej - etap 1 pionki (2, 3, 4), od etapu 2 słaba drużyna
    public static List<JednostkaBojowa> PostawPionki(Gra gra, GameObject pionek)
    {
        NazwaTreningu = "";
        if (gra.Etap >= 2)
        {
            DruzynaTreningowa d = DruzynyTreningowe[Mathf.Clamp(gra.Etap - 2, 0, DruzynyTreningowe.Length - 1)];
            SkladGracza sk = new SkladGracza { strona = Strona.Gracz };
            int[] kol = { 3, 1, 5, 2, 4, 0, 6 };
            for (int i = 0; i < d.postacie.Length; i++)
                sk.postacie.Add(new SkladGracza.Postac { prefab = d.postacie[i], gwiazdki = d.gwiazdki, wiersz = i < 4 ? 3 : 2, kolumna = kol[i % 7] });
            List<JednostkaBojowa> l = sk.Postaw(Strona.Przeciwnik, gra.pula, gra.rodzic);
            foreach (JednostkaBojowa j in l)
            {
                j.mnoznikTreningu = SlaboscTreningu;
                j.UstawGwiazdki(j.Gwiazdki);   // przelicza statystyki ze słabością
            }
            if (l.Count > 0)
            {
                NazwaTreningu = d.nazwa;
                return l;
            }
        }
        if (pionek == null)
            return new List<JednostkaBojowa>();
        int ile = gra.Etap == 1 ? gra.Runda + 1 : Mathf.Min(3 + gra.Etap, 8);
        int gwiazdki = gra.Etap <= 2 ? 1 : gra.Etap <= 4 ? 2 : 3;
        SkladGracza s = new SkladGracza { strona = Strona.Gracz };
        int[] kolumny = { 3, 1, 5, 2, 4, 0, 6 };
        for (int i = 0; i < ile; i++)
            s.postacie.Add(new SkladGracza.Postac { prefab = pionek.name, gwiazdki = gwiazdki, wiersz = i < 7 ? 3 : 2, kolumna = kolumny[i % 7] });
        return s.Postaw(Strona.Przeciwnik, new List<GameObject> { pionek }, gra.rodzic);
    }

    // ---------- gotowe składy bota ----------

    class Otwarcie
    {
        public string nazwa;
        public string[] postacie;   // w kolejności wchodzenia na planszę (najważniejsi pierwsi)
        public Otwarcie(string n, params string[] p) { nazwa = n; postacie = p; }
    }

    // skład bota na etap (indeks = etap - 2); finał to najmocniejszy skład
    static readonly Otwarcie[] Otwarcia =
    {
        new Otwarcie("Impreza do rana", "Dima", "Wladek", "Kondziu", "Piotr", "Wera", "Adrian"),
        new Otwarcie("Wszyscy do RWSS", "Piotr", "Kondziu", "Kamila", "Dima", "Karol", "Wojtek", "Dominik"),
        new Otwarcie("Sala wykładowa", "Szypulka", "Czeresnia", "Dioda", "Adrian", "Jackob", "Szczypiorek", "Wera", "Dziekan"),
        new Otwarcie("Kujoni z matmy", "Sobczynski", "Szczypiorek", "Czeresnia", "Kamila", "Wera", "Dominika", "Malina", "Czeczek", "Dominik"),
        new Otwarcie("Dziekanat i serce wydziału", "Dziekan", "PioJas", "Szczypiorek", "PaniZDziekanatu", "Czeresnia", "Karol", "Michal", "Wera", "Szypulka"),
        new Otwarcie("Finał: specjaliści", "Czeczek", "Michal", "Krzychu", "Jackob", "Malina", "Czeresnia", "Szczypiorek", "Dziekan", "PioJas", "Kamila"),
    };

    // skład bota na tę rundę: postaci przybywa z etapem i rundą, gwiazdki i przedmioty rosną z etapem;
    // szef etapu (ostatnia runda) ma jedną postać więcej, gwiazdki jak etap wyżej i więcej przedmiotów
    void SkladNaRunde()
    {
        planszaBota = SkladBota(gra.Etap, gra.Runda, gra.RundaSzefa, gra.pula, out nazwaSkladu);
    }

    // generator składu bota (też dla symulacji balansu)
    public static SkladGracza SkladBota(int etap, int runda, bool szef, List<GameObject> pula, out string nazwa)
    {
        Otwarcie o = Otwarcia[Mathf.Clamp(etap - 2, 0, Otwarcia.Length - 1)];
        nazwa = o.nazwa;
        // tyle postaci co gracz na typowym poziomie (na początku etapu o jedną mniej), szef tyle co gracz, finał o jedną więcej
        bool final = szef && etap >= Otwarcia.Length + 1;
        int poziomGracza = TypowyPoziom(etap);
        // etapy 2-3: o jedną postać więcej (symulacja: inaczej za łatwo)
        int wczesny = etap <= 3 ? 1 : 0;
        int ile = Mathf.Min(o.postacie.Length, (szef ? poziomGracza + (final ? 1 : 0) : poziomGracza - (runda < 3 ? 1 : 0)) + wczesny);
        int zPrzedmiotami = Mathf.Clamp(etap - 3 + (szef ? 1 : 0), 0, ile);       // ilu głównych dostaje przedmioty
        int naPostac = Mathf.Min(3, (etap >= 7 ? 2 : 1) + (szef ? 1 : 0));
        int etapGwiazdek = final ? 8 : etap - 1 + (szef ? 1 : 0);
        SkladGracza sklad = new SkladGracza { strona = Strona.Gracz, poziom = ile };
        for (int i = 0; i < ile; i++)
        {
            GameObject pf = pula.Find(x => x != null && x.name == o.postacie[i]);
            if (pf == null)
                continue;
            SkladGracza.Postac p = new SkladGracza.Postac { prefab = pf.name, gwiazdki = Gwiazdki(Gra.Koszt(pf), etapGwiazdek) };
            if (i < zPrzedmiotami)
            {
                bool dystans = pf.GetComponent<JednostkaBojowa>().statystyki.zasieg > 1;
                List<Przedmiot> polecane = PolecanePrzedmioty.Dla(pf.name, dystans);
                for (int k = 0; k < Mathf.Min(naPostac, polecane.Count); k++)
                    p.przedmioty.Add((int)polecane[k].a * 100 + (polecane[k].b + 1));
            }
            sklad.postacie.Add(p);
        }
        Uloz(sklad, pula);
        return sklad;
    }

    // typowy poziom gracza w etapie (ile postaci stawia rozsądny gracz)
    public static int TypowyPoziom(int etap) { return etap <= 2 ? 4 : etap == 3 ? 5 : etap == 4 ? 6 : etap == 5 ? 7 : 8; }

    // tanie postacie szybciej dostają gwiazdki; w finale tanie są 3★, reszta 2★
    // (etap 8 = finał: tanie 3★, 4- i 5-kosztowe 2★; symulacja: wcześniej to ściana nie do przejścia)
    static int Gwiazdki(int koszt, int etap)
    {
        if (koszt <= 2)
            return etap >= 8 ? 3 : etap >= 3 ? 2 : 1;
        if (koszt == 3)
            return etap >= 4 ? 2 : 1;
        return etap >= 8 ? 2 : 1;
    }

    // wręcz z przodu od środka, dystans w tylnych rogach (współrzędne z perspektywy właściciela, wiersz 3 = przód)
    public static void Uloz(SkladGracza sklad, List<GameObject> pula)
    {
        int[] srodek = { 3, 2, 4, 1, 5, 0, 6 }, rogi = { 0, 6, 1, 5, 2, 4, 3 };
        int wrecz = 0, dystans = 0;
        foreach (SkladGracza.Postac p in sklad.postacie)
        {
            GameObject pf = pula.Find(x => x != null && x.name == p.prefab);
            if (pf == null)
                continue;
            if (pf.GetComponent<JednostkaBojowa>().statystyki.zasieg <= 1)
            {
                p.wiersz = wrecz < 7 ? 3 : 2;
                p.kolumna = srodek[wrecz % 7];
                wrecz++;
            }
            else
            {
                p.wiersz = dystans < 7 ? 0 : 1;
                p.kolumna = rogi[dystans % 7];
                dystans++;
            }
        }
    }

    GameObject Prefab(string nazwa) { return gra.pula.Find(x => x != null && x.name == nazwa); }

    // ---------- UI: życie bota i ekran końca ----------

    void ZbudujUI()
    {
        GameObject c = new GameObject("Pojedynek_UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        c.transform.SetParent(transform, false);
        Canvas canvas = c.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        CanvasScaler sk = c.GetComponent<CanvasScaler>();
        sk.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sk.referenceResolution = new Vector2(1920, 1080);
        sk.matchWidthOrHeight = 0.5f;

        // w panelu etapu, na prawo od napisu z etapem: ikonka rywala, pod nią rodzaj rundy (szef / finał);
        // w multiplayerze - kolejni gracze obok. Po najechaniu podpowiedź ze szczegółami
        kafelekBota = new GameObject("Rywal_Bot", typeof(RectTransform)).GetComponent<RectTransform>();
        kafelekBota.SetParent(c.transform, false);
        Umiesc(kafelekBota, new Vector2(0, 1), new Vector2(840, -1), new Vector2(46, 46));
        kafelekBota.pivot = new Vector2(0f, 1f);
        ramkaBota = Obraz(kafelekBota, "Ikona_Ramka", PanelOpisuUI.Kolko, new Color(0.85f, 0.3f, 0.28f));
        Umiesc(ramkaBota.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -1), new Vector2(34, 34));
        Image ikona = Obraz(ramkaBota.transform, "Ikona", PanelOpisuUI.Kolko, new Color(0.18f, 0.16f, 0.15f));
        Rozciagnij(ikona.rectTransform, 3);
        Text b = Napis(ikona.transform, "Skrot", "BOT", 10, Color.white, TextAnchor.MiddleCenter);
        b.fontStyle = FontStyle.Bold;
        Rozciagnij(b.rectTransform, 0);
        podpisBota = Napis(kafelekBota, "Podpis", "", 10, new Color(1f, 0.82f, 0.32f), TextAnchor.MiddleCenter);
        podpisBota.fontStyle = FontStyle.Bold;
        Umiesc(podpisBota.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 0), new Vector2(60, 12));

        // podpowiedź po najechaniu na rywala (pod panelem etapu)
        Image tp = Obraz(c.transform, "Rywal_Podpowiedz", PanelOpisuUI.Zaokraglony, new Color(0.07f, 0.065f, 0.06f, 0.96f));
        tp.type = Image.Type.Sliced;
        podpowiedz = tp.rectTransform;
        Umiesc(podpowiedz, new Vector2(0, 1), new Vector2(812, -100), new Vector2(240, 112));
        podpowiedz.pivot = new Vector2(0f, 1f);
        podpowiedzTekst = Napis(podpowiedz, "Tekst", "", 18, Color.white, TextAnchor.UpperLeft);
        Rozciagnij(podpowiedzTekst.rectTransform, 12);
        podpowiedz.gameObject.SetActive(false);

        // ekran końca meczu
        Image zaslona = Obraz(c.transform, "Koniec", null, new Color(0f, 0f, 0f, 0.72f));
        zaslona.raycastTarget = true;
        ekranKonca = zaslona.rectTransform;
        Rozciagnij(ekranKonca, 0);
        ekranKonca.gameObject.SetActive(false);
    }

    void OdswiezUI()
    {
        if (bot == null || ramkaBota == null)
            return;
        bool szef = !gra.KoniecMeczu && gra.RundaSzefa;
        ramkaBota.color = szef ? new Color(1f, 0.78f, 0.2f) : new Color(0.85f, 0.3f, 0.28f);
        podpisBota.text = gra.RundaFinalu ? "FINAŁ" : szef ? "SZEF" : "";

        // najechanie: szczegóły rywala i rundy
        Vector2 mysz = UnityEngine.InputSystem.Mouse.current != null ? UnityEngine.InputSystem.Mouse.current.position.ReadValue() : new Vector2(-1f, -1f);
        bool nad = RectTransformUtility.RectangleContainsScreenPoint(kafelekBota, mysz, null);
        podpowiedz.gameObject.SetActive(nad);
        if (nad)
        {
            string runda = gra.RundaPvE ? "runda treningowa (bot czeka)" : gra.RundaFinalu ? "<color=#FFD54F>FINAŁ</color> - wygraj i koniec gry" :
                szef ? "<color=#FFD54F>szef etapu</color> - więcej łupu" : "zwykła";
            podpowiedzTekst.text = "<b>" + bot.nazwa + "</b>\nSkład: <b>" + nazwaSkladu + "</b>\nPostaci: <b>" + planszaBota.postacie.Count +
                "</b>\nRunda: " + runda + "\nTwoje szanse: <color=#FF8A80><b>" + gra.Zycie + "</b></color>";
        }
    }

    void Update()
    {
        OdswiezUI();
        // w planowaniu po stronie przeciwnika mają stać tylko nasze jednostki (np. pionki ze sceny Debug znikają)
        Walka w = Walka.Instancja;
        if (koniecPokazany || w == null || w.Faza != FazaRundy.Planowanie)
            return;
        foreach (JednostkaBojowa j in JednostkaBojowa.Wszystkie)
            if (j.Druzyna == Strona.Przeciwnik && !j.przywolany && !postawieni.Contains(j))
            {
                PostawPrzeciwnikow();
                break;
            }
    }

    void PokazKoniec()
    {
        if (koniecPokazany)
            return;
        koniecPokazany = true;
        UsunPrzeciwnikow();
        Walka w = Walka.Instancja;
        if (w != null)
            w.enabled = false;   // bez zegara i kolejnych rund
        bool wygrana = gra.Wygrana;
        OpisRundy = "";
        Lektor.PowiedzTeraz(wygrana ? "Zwyciestwo" : "Porazka");
        string etap = wygrana ? "Bot pokonany w finale! Przeszedłeś wszystkie " + gra.Ustawienia.ostatniEtap + " etapów."
            : "Straciłeś wszystkie szanse. Doszedłeś do etapu " + gra.Etap + "-" + gra.Runda + ".";
        Text t = Napis(ekranKonca, "Tytul", wygrana ? "WYGRANA!" : "PRZEGRANA", 96, wygrana ? new Color(1f, 0.82f, 0.32f) : new Color(1f, 0.42f, 0.36f), TextAnchor.MiddleCenter);
        Umiesc(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(1200, 130));
        Text o = Napis(ekranKonca, "Opis", etap + (wygrana ? "\nPozostałe szanse: " + gra.Zycie : ""), 30, Color.white, TextAnchor.MiddleCenter);
        Umiesc(o.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 50), new Vector2(1200, 100));
        Guzik("Zagraj ponownie", new Vector2(-180, -90), () => SceneManager.LoadScene(SceneManager.GetActiveScene().name));
        Guzik("Menu główne", new Vector2(180, -90), () => SceneManager.LoadScene("Menu"));
        ekranKonca.gameObject.SetActive(true);
    }

    // ---------- pomocnicze UI ----------

    void Guzik(string tekst, Vector2 poz, UnityEngine.Events.UnityAction klik)
    {
        Image im = Obraz(ekranKonca, "Przycisk_" + tekst, PanelOpisuUI.Zaokraglony, new Color(0.45f, 0.29f, 0.21f));
        im.type = Image.Type.Sliced;
        im.raycastTarget = true;
        Umiesc(im.rectTransform, new Vector2(0.5f, 0.5f), poz, new Vector2(320, 72));
        Button b = im.gameObject.AddComponent<Button>();
        ColorBlock cb = b.colors;
        cb.highlightedColor = new Color(1.25f, 1.2f, 1.15f);
        b.colors = cb;
        b.onClick.AddListener(klik);
        Text t = Napis(im.transform, "Napis", tekst, 30, Color.white, TextAnchor.MiddleCenter);
        t.fontStyle = FontStyle.Bold;
        Rozciagnij(t.rectTransform, 0);
    }

    Image Obraz(Transform rodzic, string nazwa, Sprite s, Color kolor)
    {
        Image im = new GameObject(nazwa, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        im.rectTransform.SetParent(rodzic, false);
        im.sprite = s;
        im.color = kolor;
        im.raycastTarget = false;
        return im;
    }

    Text Napis(Transform rodzic, string nazwa, string tekst, int rozmiar, Color kolor, TextAnchor wyr)
    {
        Text t = new GameObject(nazwa, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        t.rectTransform.SetParent(rodzic, false);
        t.font = czcionka;
        t.fontSize = rozmiar;
        t.color = kolor;
        t.alignment = wyr;
        t.supportRichText = true;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.text = tekst;
        Outline ob = t.gameObject.AddComponent<Outline>();
        ob.effectColor = new Color(0f, 0f, 0f, 0.75f);
        ob.effectDistance = new Vector2(2f, -2f);
        return t;
    }

    static void Umiesc(RectTransform rt, Vector2 kotwica, Vector2 poz, Vector2 rozmiar)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = kotwica;
        rt.anchoredPosition = poz;
        rt.sizeDelta = rozmiar;
    }

    static void Rozciagnij(RectTransform rt, float margines)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(margines, margines);
        rt.offsetMax = new Vector2(-margines, -margines);
    }
}
