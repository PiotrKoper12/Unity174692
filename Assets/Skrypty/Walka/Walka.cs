using UnityEngine;
using UnityEngine.InputSystem;

public enum FazaRundy { Planowanie, Walka, Koniec }

// Przebieg rundy: planowanie (przeciąganie bohaterów) -> walka -> wynik.
// SPACJA - start walki. Debug: R - powrót do planowania. Mecz (Singleplayer...): zegar planowania
// z UstawieniaMeczu i samo przejście do następnej rundy kilka sekund po walce.
public class Walka : MonoBehaviour
{
    public static Walka Instancja;

    [Tooltip("Sam zaczyna walkę po tylu sekundach (0 = tylko spacją)")]
    public float autoStartPo = 0f;
    public PrzeciaganieJednostek przeciaganie;

    public FazaRundy Faza { get; private set; }
    public bool TrwaWalka { get { return Faza == FazaRundy.Walka; } }
    // ile jednostek zwycięzcy przeżyło ostatnią walkę (do obrażeń dla przegranego; przy remisie - rywala)
    public int ZywiZwyciezcy { get; private set; }
    // wynik ostatniej walki z mojej strony: 1 wygrana, 0 remis, -1 przegrana; żywi po obu stronach (bez przywołanych)
    public int WynikWalki { get; private set; }
    public int ZywiMoi { get; private set; }
    public int ZywiRywala { get; private set; }
    // skrót stanu końca walki (kto żyje, z ilu punktami życia, w której klatce) - porównanie u sędziego
    public int SkrotKonca { get; private set; }

    // limit walki (w klatkach symulacji, nie w prawdziwym czasie - remis wypada u wszystkich w tej samej klatce):
    // 45 s zwykła walka, potem dogrywka (co sekundę +20% obrażeń, leczenie o połowę słabsze), po 60 s remis
    public const int KlatkiDoDogrywki = 45 * 60, KlatkiDoRemisu = 60 * 60;
    public int KlatkiWalki { get; private set; }
    float czasWalki;          // czas walki w sekundach gry (walka w czasie rzeczywistym)
    static float startRealny; // stały krok: kiedy (czas rzeczywisty) walka ruszyła - do nadrabiania
    public bool Dogrywka { get { return TrwaWalka && KlatkiWalki >= KlatkiDoDogrywki; } }
    public static float MnoznikDogrywki { get; private set; } = 1f;
    public static float MnoznikLeczenia { get; private set; } = 1f;
    // ile sekund planowania zostało (gdy jest zegar)
    public float PozostaloPlanowania
    {
        get
        {
            if (SiecMeczu.Aktywny)
                return Faza == FazaRundy.Planowanie ? SiecMeczu.Instancja.PozostaloPlanowania : 0f;
            return autoStartPo > 0f && Faza == FazaRundy.Planowanie ? Mathf.Max(0f, autoStartPo - zegar) : 0f;
        }
    }
    // nowa runda gotowa do planowania (po wyniku poprzedniej) - Pojedynek ustawia wtedy przeciwników
    public static event System.Action NowaRundaGotowa;
    // jednostka padła w walce (łup w Singleplayerze)
    public static event System.Action<JednostkaBojowa> JednostkaPadla;
    // start walki i jej wynik dla gracza (lektor)
    public static event System.Action WalkaRozpoczeta;
    public static event System.Action<bool> WalkaZakonczona;

    const float PrzerwaPoWalce = 3f;

    // "moja" drużyna w walce (dolna - Gracz; także u gościa walki sieciowej, bo ma ułożenie lustrzane).
    // HUD, paski życia, łup i wynik liczą się względem niej.
    public static Strona MojaStrona { get; private set; } = Strona.Gracz;
    public static Strona StronaRywala { get { return MojaStrona == Strona.Gracz ? Strona.Przeciwnik : Strona.Gracz; } }
    SkladGracza mojaPlanszaPrzedWalka;   // walka ze zdjęć: moja plansza do odtworzenia po walce
    bool walkaZeZdjec;
    // powtarzalna walka: na czas walki stały krok czasu (każda klatka = 1/60 s czasu gry), żeby ta sama walka
    // (te same składy i ziarno) przebiegała identycznie na każdym komputerze, niezależnie od liczby klatek
    public const float KrokWalki = 1f / 60f;
    bool Mecz { get { return Gra.Instancja != null && Gra.Instancja.Mecz; } }

    string wynik = "";
    float zegar;
    bool wygranaOstatnia;

    void Awake()
    {
        Instancja = this;
        Faza = FazaRundy.Planowanie;
        Time.timeScale = 1f; // na wypadek gdyby coś zostawiło zatrzymany czas
    }

    void OnDestroy()
    {
        UstawKrokWalki(false);
        MojaStrona = Strona.Gracz;
        WidokWalki.Ustaw(false);
    }

    // stały krok czasu (każda klatka = 1/60 s czasu gry) i maks. 60 klatek/s - walka trwa tyle samo
    // na każdym monitorze (144 Hz nie przyspiesza) i przebiega identycznie
    static int poprzedniLimitKlatek = -1, poprzedniVSync = 1;
    static bool krokWlaczony;

    // start gry: stan z poprzedniej sesji Play (edytor bez przeładowania domeny) - np. przerwana walka
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ZerujStatyczne()
    {
        krokWlaczony = false;
        Time.captureDeltaTime = 0f;
        UnityEngine.Rendering.OnDemandRendering.renderFrameInterval = 1;
        MnoznikDogrywki = MnoznikLeczenia = 1f;
        MojaStrona = Strona.Gracz;
        Pojedynek.OpisRundy = "";
        Pojedynek.NazwaTreningu = "";
        JednostkaBojowa.Wszystkie.Clear();
    }
    // Stały krok tylko w walkach z graczem (multiplayer) - tam obaj liczą tę samą walkę i musi wyjść identycznie.
    // Gdy komputer nie wyrabia 60 klatek (np. laptop na baterii), walka zostawałaby w tyle za zegarem - wtedy
    // rysujemy tylko co którąś klatkę i liczymy szybciej (NadrabiajKrok); przebieg walki się nie zmienia.
    // Singleplayer, Debug i rundy treningowe: zwykły czas rzeczywisty - prędkość gry niezależna od klatek.
    static void UstawKrokWalki(bool wlacz)
    {
        if (wlacz == krokWlaczony)
            return;
        krokWlaczony = wlacz;
        if (wlacz)
        {
            poprzedniLimitKlatek = Application.targetFrameRate;
            poprzedniVSync = QualitySettings.vSyncCount;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            Time.captureDeltaTime = KrokWalki;
            startRealny = Time.realtimeSinceStartup;
        }
        else
        {
            Time.captureDeltaTime = 0f;
            QualitySettings.vSyncCount = poprzedniVSync;
            Application.targetFrameRate = poprzedniLimitKlatek;
            UnityEngine.Rendering.OnDemandRendering.renderFrameInterval = 1;
        }
    }

    // stały krok: walka w tyle za zegarem - rysuj co 3. klatkę i pozwól na więcej klatek, aż nadrobi
    void NadrabiajKrok()
    {
        float opoznienie = (Time.realtimeSinceStartup - startRealny) - KlatkiWalki / 60f;
        if (opoznienie > 0.15f)
        {
            UnityEngine.Rendering.OnDemandRendering.renderFrameInterval = 3;
            Application.targetFrameRate = 180;
        }
        else if (opoznienie < 0.03f)
        {
            UnityEngine.Rendering.OnDemandRendering.renderFrameInterval = 1;
            Application.targetFrameRate = 60;
        }
    }

    void Start()
    {
        if (przeciaganie == null)
            przeciaganie = FindAnyObjectByType<PrzeciaganieJednostek>();
        if (Mecz)
            autoStartPo = Gra.Instancja.Ustawienia.czasPlanowania;
    }

    void Update()
    {
        zegar += Time.deltaTime;
        // limit walki: dogrywka i remis
        if (Faza == FazaRundy.Walka)
        {
            if (krokWlaczony)
            {
                KlatkiWalki++;   // stały krok: każda klatka = 1/60 s
                NadrabiajKrok();
            }
            else
            {
                czasWalki += Time.deltaTime;
                KlatkiWalki = Mathf.FloorToInt(czasWalki * 60f);
            }
            if (KlatkiWalki >= KlatkiDoDogrywki)
            {
                MnoznikDogrywki = 1f + 0.2f * (KlatkiWalki - KlatkiDoDogrywki) / 60f;
                MnoznikLeczenia = 0.5f;
            }
            if (KlatkiWalki >= KlatkiDoRemisu)
                ZakonczWalke(true);
        }
        if (TrwaWalka)
            CechyDruzyny.Aktualizuj(Time.deltaTime);
        // mecz sieciowy: start walki i następną rundę ogłasza sędzia (SiecMeczu)
        bool siec = SiecMeczu.Aktywny;
        if (!siec && Faza == FazaRundy.Planowanie && autoStartPo > 0f && zegar >= autoStartPo)
            ZacznijWalke();
        // mecz: po wyniku sama następna runda (koniec meczu obsługuje Pojedynek)
        if (!siec && Mecz && Faza == FazaRundy.Koniec && zegar >= PrzerwaPoWalce)
            NowaRunda();

        // Przycisk A na prawym kontrolerze Meta Quest: rozpoczyna walkę w planowaniu albo nową rundę po zakończeniu walki
        if (WskaznikVR.StartWalkiLubRundyVR)
        {
            if (Faza == FazaRundy.Planowanie)
                ZacznijWalke();
            else
                NowaRunda();
        }

        Keyboard kb = Keyboard.current;
        if (kb == null || MenuPauzy.Otwarte)
            return;
        if (kb.spaceKey.wasPressedThisFrame && Faza == FazaRundy.Planowanie && !siec)
            ZacznijWalke();
        if (kb.rKey.wasPressedThisFrame && !Mecz)
            NowaRunda();
    }

    public void ZacznijWalke() { ZacznijWalke(Los.NoweZiarno()); }

    // walka sieciowa: oba komputery stawiają te same dwa składy w tej samej kolejności i liczą je z tym samym
    // ziarnem i stałym krokiem. Każdy widzi swoją drużynę na dole (u gościa ułożenie lustrzane), kamera się nie
    // obraca. Moja plansza (sprzed walki) wraca po walce.
    public void ZacznijWalkeZeZdjec(SkladGracza gospodarz, SkladGracza gosc, int ziarno, bool jestemGosciem)
    {
        if (Faza != FazaRundy.Planowanie)
            return;
        StartCoroutine(WalkaZeZdjec(gospodarz, gosc, ziarno, jestemGosciem));
    }

    System.Collections.IEnumerator WalkaZeZdjec(SkladGracza gospodarz, SkladGracza gosc, int ziarno, bool jestemGosciem)
    {
        mojaPlanszaPrzedWalka = SkladGracza.Zapisz(Strona.Gracz);
        UsunZPlanszy();
        walkaZeZdjec = true;
        // walka liczona zawsze w układzie gospodarza walki (ten sam przebieg na obu komputerach);
        // gość ma "swoją" drużynę na górze, a obraz planszy obrócony (WidokWalki) - widzi ją na dole
        MojaStrona = jestemGosciem ? Strona.Przeciwnik : Strona.Gracz;   // przed stawianiem - kolory pasków życia
        WidokWalki.Ustaw(jestemGosciem);
        if (jestemGosciem)
            PrzeniesLawke(Strona.Gracz, Strona.Przeciwnik);   // moja ławka też ma być na dole obrazu
        Gra g = Gra.Instancja;
        gospodarz.Postaw(Strona.Gracz, g.pula, g.rodzic);
        gosc.Postaw(Strona.Przeciwnik, g.pula, g.rodzic);
        yield return null;   // nowe jednostki muszą się zainicjować przed startem
        ZacznijWalke(ziarno);
    }

    // moje jednostki z ławki "z" na ławkę "na" (miejsce w lustrze - po obrocie obrazu ta sama kolejność)
    static void PrzeniesLawke(Strona z, Strona na)
    {
        Plansza p = Plansza.Instancja;
        if (p == null)
            return;
        System.Collections.Generic.List<Pole> skad = z == Strona.Gracz ? p.lawkaGracza : p.lawkaPrzeciwnika;
        System.Collections.Generic.List<Pole> dokad = na == Strona.Gracz ? p.lawkaGracza : p.lawkaPrzeciwnika;
        for (int i = 0; i < skad.Count && i < dokad.Count; i++)
        {
            Jednostka j = skad[i].Jednostka;
            if (j == null || j.druzyna != Strona.Gracz)
                continue;
            Pole cel = dokad[dokad.Count - 1 - i];
            if (cel.Wolne)
                j.PostawNa(cel);
        }
    }

    // jednostki z planszy (obie strony, bez ławki) znikają, pola zapominają lokatorów
    static void UsunZPlanszy()
    {
        foreach (JednostkaBojowa j in FindObjectsByType<JednostkaBojowa>(FindObjectsInactive.Include))
        {
            if (j.Jednostka == null || (j.Jednostka.Pole != null && j.Jednostka.Pole.NaLawce))
                continue;
            if (j.Jednostka.Pole != null)
                j.Jednostka.ZejdzZPola();
            j.gameObject.SetActive(false);
            Destroy(j.gameObject);
        }
        if (Plansza.Instancja != null)
            foreach (Pole p in Plansza.Instancja.PolaPlanszy())
                if (!p.NaLawce)
                    p.UstawJednostke(null);
    }

    // ziarno losowości walki: to samo ziarno i te same składy = ta sama walka
    public void ZacznijWalke(int ziarno)
    {
        if (Faza != FazaRundy.Planowanie)
            return;
        // mecz: puste miejsca na planszy zajmują bohaterowie z ławki (walka ze zdjęć - dopełnione przed zdjęciem)
        if (!walkaZeZdjec && MojaStrona == Strona.Gracz && Gra.Instancja != null)
            Gra.Instancja.DopelnijDruzyne();
        Los.Walka = new Los(ziarno);
        UstawKrokWalki(walkaZeZdjec);   // stały krok tylko w walce z graczem (identyczna u obu)
        KlatkiWalki = 0;
        czasWalki = 0f;
        MnoznikDogrywki = MnoznikLeczenia = 1f;
        Faza = FazaRundy.Walka;
        wynik = "";
        if (przeciaganie != null)
            przeciaganie.planszaZablokowana = true;
        // cechy obu drużyn liczone raz, przed startem jednostek
        CechyDruzyny.NaPoczatekWalki();
        foreach (JednostkaBojowa j in JednostkaBojowa.Wszystkie.ToArray())
            j.PoczatekWalki();
        if (WalkaRozpoczeta != null)
            WalkaRozpoczeta();
        SprawdzKoniec();
    }

    public void NowaRunda()
    {
        UstawKrokWalki(false);
        // po skończonej walce: dochód, życie, nowy sklep (Gra)
        if (Faza == FazaRundy.Koniec && Gra.Instancja != null)
            Gra.Instancja.PoWalce(wygranaOstatnia);
        Faza = FazaRundy.Planowanie;
        wynik = "";
        zegar = 0f;
        foreach (Pocisk p in FindObjectsByType<Pocisk>())
            Destroy(p.gameObject);
        bool odtworzMoja = walkaZeZdjec;
        bool bylemGosciem = walkaZeZdjec && WidokWalki.Gosc;
        if (walkaZeZdjec)
        {
            walkaZeZdjec = false;
            UsunZPlanszy();
            WidokWalki.Ustaw(false);
            MojaStrona = Strona.Gracz;
        }
        // najpierw wszyscy schodzą z planszy i pola zapominają lokatorów (po przesunięciach w walce - odrzut,
        // przyciąganie, ulty - pole potrafiło "pamiętać" kogoś, kto stał gdzie indziej, i bohater lądował na ławce)
        foreach (JednostkaBojowa j in FindObjectsByType<JednostkaBojowa>(FindObjectsInactive.Include))
            if (j.gameObject.activeSelf && j.Jednostka != null && j.Jednostka.Pole != null && !j.Jednostka.Pole.NaLawce)
                j.Jednostka.ZejdzZPola();
        if (Plansza.Instancja != null)
            foreach (Pole p in Plansza.Instancja.PolaPlanszy())
                if (!p.NaLawce)
                    p.UstawJednostke(null);
        foreach (JednostkaBojowa j in FindObjectsByType<JednostkaBojowa>(FindObjectsInactive.Include))
            if (j.gameObject.activeSelf)   // usuwane (połączone, z walki ze zdjęć) pomijamy
                j.PrzygotujDoPlanowania();
        // gość walki: ławka wraca na dół dopiero teraz - PrzygotujDoPlanowania odstawia postacie na pole sprzed walki,
        // a ono (przeniesione na czas walki) leżało na ławce przeciwnika
        if (bylemGosciem)
            PrzeniesLawke(Strona.Przeciwnik, Strona.Gracz);
        if (odtworzMoja && mojaPlanszaPrzedWalka != null && Gra.Instancja != null)
            mojaPlanszaPrzedWalka.Postaw(Strona.Gracz, Gra.Instancja.pula, Gra.Instancja.rodzic);
        mojaPlanszaPrzedWalka = null;
        if (przeciaganie != null)
            przeciaganie.planszaZablokowana = false;
        // po walce łączą się też postacie z planszy
        if (Gra.Instancja != null)
            Gra.Instancja.SprawdzLaczenia();
        if (NowaRundaGotowa != null)
            NowaRundaGotowa();
    }

    public void JednostkaZginela(JednostkaBojowa j)
    {
        if (JednostkaPadla != null && TrwaWalka)
            JednostkaPadla(j);
        SprawdzKoniec();
    }

    void SprawdzKoniec()
    {
        ZakonczWalke(false);
    }

    // mecz sieciowy: sędzia ogłasza nową rundę, a u mnie walka jeszcze trwa (zawieszona, za wolny komputer) -
    // kończę ją remisem, żeby nie utknąć bez planowania
    public void PrzerwijWalke()
    {
        ZakonczWalke(true);
    }

    // koniec walki: jedna strona wybita (albo obie) lub limit czasu (remis)
    void ZakonczWalke(bool koniecCzasu)
    {
        if (Faza != FazaRundy.Walka)
            return;
        bool zyjaNasi = false, zyjaWrogowie = false;
        foreach (JednostkaBojowa j in JednostkaBojowa.Wszystkie)
        {
            if (!j.Zyje || j.Jednostka.Pole == null || j.Jednostka.Pole.NaLawce)
                continue;
            if (j.Druzyna == Strona.Gracz)
                zyjaNasi = true;
            else
                zyjaWrogowie = true;
        }
        if (zyjaNasi && zyjaWrogowie && !koniecCzasu)
            return;

        Faza = FazaRundy.Koniec;
        UstawKrokWalki(false);   // koniec stałego kroku
        MnoznikDogrywki = MnoznikLeczenia = 1f;
        zegar = 0f;
        bool mojeZyja = MojaStrona == Strona.Gracz ? zyjaNasi : zyjaWrogowie;
        bool rywalaZyja = MojaStrona == Strona.Gracz ? zyjaWrogowie : zyjaNasi;
        bool remis = koniecCzasu || (!mojeZyja && !rywalaZyja);
        wygranaOstatnia = mojeZyja && !rywalaZyja && !koniecCzasu;
        WynikWalki = wygranaOstatnia ? 1 : remis ? 0 : -1;
        // żywe jednostki obu stron (bez przywołanych) - obrażenia dla przegranego (przy remisie - dla obu)
        ZywiMoi = ZywiRywala = 0;
        foreach (JednostkaBojowa j in JednostkaBojowa.Wszystkie)
            if (j.Zyje && !j.przywolany && j.Jednostka.Pole != null && !j.Jednostka.Pole.NaLawce)
            {
                if (j.Druzyna == MojaStrona)
                    ZywiMoi++;
                else
                    ZywiRywala++;
            }
        ZywiZwyciezcy = wygranaOstatnia ? ZywiMoi : ZywiRywala;
        SkrotKonca = PoliczSkrot();
        if (wygranaOstatnia)
            wynik = "ZWYCIĘSTWO!";
        else if (koniecCzasu)
            wynik = "REMIS - koniec czasu";
        else if (rywalaZyja)
            wynik = "PORAŻKA";
        else
            wynik = "REMIS";
        foreach (JednostkaBojowa j in JednostkaBojowa.Wszystkie.ToArray())
            j.KoniecWalki(!koniecCzasu && (j.Druzyna == Strona.Gracz ? zyjaNasi : zyjaWrogowie));
        if (WalkaZakonczona != null)
            WalkaZakonczona(wygranaOstatnia);
    }

    // skrót stanu końca (niezależny od kolejności list): strona, postać, czy żyje, ile życia; do tego numer klatki.
    // Liczony w układzie symulacji (gospodarz walki = Gracz), więc u obu graczy ma wyjść ten sam.
    int PoliczSkrot()
    {
        System.Collections.Generic.List<int> czesci = new System.Collections.Generic.List<int>();
        foreach (JednostkaBojowa j in JednostkaBojowa.Wszystkie)
        {
            if (j.Jednostka == null || (j.Jednostka.Pole != null && j.Jednostka.Pole.NaLawce))
                continue;
            int h = j.Druzyna == Strona.Gracz ? 1 : 2;
            foreach (char c in j.name)
                h = unchecked(h * 31 + c);
            h = unchecked(h * 31 + (j.przywolany ? 7 : 3));
            h = unchecked(h * 31 + (j.Zyje ? Mathf.RoundToInt(j.Zdrowie) + 1 : 0));
            czesci.Add(h);
        }
        czesci.Sort();
        int s = KlatkiWalki;
        foreach (int c in czesci)
            s = unchecked(s * 486187739 + c);
        return s;
    }

    // "walka! 0:38" albo "DOGRYWKA - remis za 9 s"
    string OpisCzasuWalki()
    {
        int s = Mathf.Max(0, (KlatkiDoRemisu - KlatkiWalki + 59) / 60);
        if (Dogrywka)
            return "DOGRYWKA - remis za " + s + " s";
        return "walka!  " + (KlatkiWalki / 60 / 60) + ":" + (KlatkiWalki / 60 % 60).ToString("00");
    }

    void OnGUI()
    {
        if (MenuPauzy.Otwarte)
            return;
        string napis;
        Gra g = Gra.Instancja;
        if (g != null && (g.KoniecGry || g.KoniecMeczu))
            napis = g.Mecz ? "" : "KONIEC GRY";
        else if (Mecz)
        {
            bool siec = SiecMeczu.Aktywny;
            string runda = g.RundaPvE ? (string.IsNullOrEmpty(Pojedynek.NazwaTreningu) ? "Runda treningowa - przećwicz drużynę" : "Runda treningowa: " + Pojedynek.NazwaTreningu) : siec ? (string.IsNullOrEmpty(SiecMeczu.Rywal) ? "Walka z graczem" : "Walka z: " + SiecMeczu.Rywal + (SiecMeczu.RywalToDuch ? " (duch)" : "")) : !string.IsNullOrEmpty(Pojedynek.OpisRundy) ? Pojedynek.OpisRundy : "Pojedynek z botem";
            if (Faza == FazaRundy.Planowanie)
                napis = siec ? runda + "  -  start za " + Mathf.CeilToInt(PozostaloPlanowania) + " s"
                    : autoStartPo > 0f ? runda + "  -  start za " + Mathf.CeilToInt(PozostaloPlanowania) + " s   (SPACJA: od razu)"
                    : runda + "  -  przygotuj drużynę.   SPACJA: start walki";
            else if (Faza == FazaRundy.Walka)
                napis = runda + "  -  " + OpisCzasuWalki();
            else
                napis = wynik;
        }
        else if (Faza == FazaRundy.Planowanie)
            napis = "Faza planowania - przeciągnij bohaterów.   SPACJA: start walki";
        else if (Faza == FazaRundy.Walka)
            napis = OpisCzasuWalki() + "   R: reset";
        else
            napis = wynik + "   R: nowa runda";

        GUIStyle styl = new GUIStyle(GUI.skin.label);
        styl.fontSize = 20;
        styl.fontStyle = FontStyle.Bold;
        styl.alignment = TextAnchor.UpperCenter;
        GUIStyle cien = new GUIStyle(styl);
        cien.normal.textColor = new Color(0, 0, 0, 0.7f);
        styl.normal.textColor = Color.white;

        // pod górnym paskiem HUD (runda)
        Rect r = new Rect(0, Screen.height * 0.06f, Screen.width, 40);
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), napis, cien);
        GUI.Label(r, napis, styl);
    }
}
