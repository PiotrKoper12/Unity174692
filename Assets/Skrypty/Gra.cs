using System.Collections.Generic;
using UnityEngine;

// Mecz jak w TFT: gracze (StanGracza - złoto, poziom i PD, życie, seria, sklep, przedmioty), runda (etap-runda)
// i wspólna pula bohaterów. Ustawienia (tryb, liczba graczy, rozmiar puli) z UstawieniaMeczu.
// Właściwości Zloto, Poziom itd. dotyczą gracza przy klawiaturze (Gracz = Gracze[0]).
// Pula jak w TFT: każdy bohater ma ograniczoną liczbę kopii (zależnie od kosztu), sklep bierze z puli,
// sprzedaż oddaje. 3 takie same postacie łączą się w jedną z gwiazdką więcej (SprawdzLaczenia). Po każdej walce (Walka.NowaRunda)
// liczy dochód, odejmuje życie za przegraną i losuje nowy sklep.
public class Gra : MonoBehaviour
{
    public static Gra Instancja;

    [Header("Start")]
    public int zlotoNaStart = 5;
    public int zycie = 3;
    public int miejscWSklepie = 4;

    [Header("Ekonomia")]
    public int kosztPD = 4;          // kupno PD
    public int ilePD = 4;
    public int kosztOdswiezenia = 2;
    public int dochodZaRunde = 5;
    public int maksOdsetki = 5;      // 1 złoto za każde 10, maks. 5

    [Header("Pula bohaterów (prefaby) i ich popiersia do sklepu")]
    public List<GameObject> pula = new List<GameObject>();
    public List<Sprite> popiersia = new List<Sprite>();
    [Tooltip("Gotowe karty do sklepu (Assets/Grafika/Karty) - nazwa jak prefab; bez karty sklep składa ją z popiersia")]
    public List<Sprite> karty = new List<Sprite>();
    [Tooltip("Ikony składników w kolejności enuma Skladnik (Długopis, Jabłko, Piwo, Pendrive, Kebab, Dzik, Papier, RJ45)")]
    public List<Sprite> ikonySkladnikow = new List<Sprite>();
    [Tooltip("Ikony gotowych przedmiotów w kolejności Przedmioty.Gotowe(); puste = znak zapytania")]
    public List<Sprite> ikonyGotowych = new List<Sprite>();
    public Sprite znakZapytania;

    public Transform rodzic;

    // ustawienia meczu (tryb, liczba graczy, pula) i gracze; gracz 0 to ten przy klawiaturze
    public UstawieniaMeczu Ustawienia { get; private set; }
    public readonly List<StanGracza> Gracze = new List<StanGracza>();
    public StanGracza Gracz { get { return Gracze[0]; } }

    // przedmioty gracza (lewy panel HUD), maks. 9
    public List<Przedmiot> Ekwipunek { get { return Gracz.ekwipunek; } }
    // szanse w sklepie na koszt 1..5 zależnie od poziomu (%), jak w TFT
    static readonly int[,] Szanse =
    {
        { 100, 0, 0, 0, 0 }, { 100, 0, 0, 0, 0 }, { 75, 25, 0, 0, 0 }, { 55, 30, 15, 0, 0 }, { 45, 33, 20, 2, 0 },
        { 30, 40, 25, 5, 0 }, { 19, 30, 35, 15, 1 }, { 18, 25, 32, 22, 3 }, { 10, 20, 25, 35, 10 }
    };

    // szanse w sklepie (%) na koszt 1..5 na obecnym poziomie
    public int[] SzanseSklepu()
    {
        int wiersz = Mathf.Clamp(Poziom - 1, 0, Szanse.GetLength(0) - 1);
        int[] w = new int[5];
        for (int k = 0; k < 5; k++)
            w[k] = Szanse[wiersz, k];
        return w;
    }

    public int Zloto { get { return Gracz.zloto; } private set { Gracz.zloto = value; } }
    public int Poziom { get { return Gracz.poziom; } private set { Gracz.poziom = value; } }
    public int PD { get { return Gracz.pd; } private set { Gracz.pd = value; } }
    public int PDDoNastepnego { get { return Gracz.PDDoNastepnego; } }
    public int Zycie { get { return Gracz.zycie; } private set { Gracz.zycie = value; } }
    public int Seria { get { return Gracz.seria; } private set { Gracz.seria = value; } }     // >0 wygrane z rzędu, <0 przegrane z rzędu
    public bool KoniecGry { get { return Gracz.Odpadl; } }
    public GameObject[] Sklep { get { return Gracz.sklep; } }
    public int Etap { get; private set; }
    public int Runda { get; private set; }

    // mecz z zasadami (Singleplayer, Multiplayer) - Debug to piaskownica bez końca i bez rund PvE
    public bool Mecz { get { return Ustawienia.tryb != TrybGry.Debug; } }
    public int RundWEtapie(int etap)
    {
        int[] r = Ustawienia.rundWEtapach;
        if (r != null && r.Length > 0)
            return r[Mathf.Clamp(etap - 1, 0, r.Length - 1)];
        return etap == 1 ? 3 : 6;
    }
    bool SoloNaBota { get { return Ustawienia.tryb == TrybGry.Singleplayer; } }
    // runda z pionkami zamiast z przeciwnikiem: etap 1; w TFT-owym meczu także ostatnia runda etapów 2.. (poza finałem)
    public bool RundaPvE
    {
        get
        {
            if (!Mecz)
                return false;
            if (Etap == 1)
                return true;
            return !SoloNaBota && Runda == RundWEtapie(Etap) && (Ustawienia.ostatniEtap <= 0 || Etap < Ustawienia.ostatniEtap);
        }
    }
    // solo na bota: ostatnia runda etapu (od 2.) to szef etapu, w ostatnim etapie - finał
    public bool RundaSzefa { get { return SoloNaBota && Etap >= 2 && Runda == RundWEtapie(Etap); } }
    public bool RundaFinalu { get { return RundaSzefa && Etap == Ustawienia.ostatniEtap; } }
    // koniec meczu: odpadłeś, pokonałeś finał, odpadli wszyscy rywale (z życiem) albo minął ostatni etap
    public bool KoniecMeczu
    {
        get
        {
            if (Siec && SiecMeczu.Instancja.koniecMeczu.Value)
                return true;
            return KoniecGry || finalWygrany || (Gracze.Count > 1 && !SoloNaBota && WszyscyRywaleOdpadli())
                || (Ustawienia.ostatniEtap > 0 && Etap > Ustawienia.ostatniEtap);
        }
    }
    public bool Wygrana { get { return KoniecMeczu && !KoniecGry; } }
    bool finalWygrany;

    bool WszyscyRywaleOdpadli()
    {
        for (int i = 1; i < Gracze.Count; i++)
            if (!Gracze[i].Odpadl)
                return false;
        return true;
    }

    // ile kopii każdego bohatera jest w puli na start (koszt 1..5, z ustawień meczu) i ile zostało
    readonly Dictionary<string, int> wPuli = new Dictionary<string, int>();
    readonly Dictionary<string, int> maksWPuli = new Dictionary<string, int>();

    // HUD odświeża się, gdy coś się zmieni
    public event System.Action Zmiana;

    void Awake()
    {
        Przedmioty.Ikony = ikonySkladnikow.ToArray();
        Przedmioty.IkonyGotowych = ikonyGotowych.ToArray();
        Przedmioty.ZnakZapytania = znakZapytania;
        Instancja = this;
        Ustawienia = UstawieniaMeczu.Aktualne;
        Los.Sklep = new Los(Los.NoweZiarno());
        Gracze.Clear();
        int lokalnie = Ustawienia.tryb == TrybGry.Multiplayer ? 1 : Mathf.Max(1, Ustawienia.liczbaGraczy);   // multi: inni gracze są w sieci
        for (int i = 0; i < lokalnie; i++)
            Gracze.Add(new StanGracza(i == 0 ? "Gracz" : Ustawienia.liczbaGraczy == 2 ? "Bot" : "Bot " + i, i == 0 ? Strona.Gracz : Strona.Przeciwnik, zlotoNaStart,
                Ustawienia.zycieNaStart > 0 ? Ustawienia.zycieNaStart : zycie, miejscWSklepie));
        // Singleplayer: rywal to bot z gotowymi składami
        for (int i = 1; i < Gracze.Count; i++)
            Gracze[i].bot = Ustawienia.tryb == TrybGry.Singleplayer;
        Etap = 1;
        Runda = 1;
    }

    void Start()
    {
        if (rodzic == null)
        {
            GameObject g = GameObject.Find("Jednostki");
            if (g != null)
                rodzic = g.transform;
        }
        PrzygotujPule();
        gameObject.AddComponent<StatystykiWalki>();   // zadane i przyjęte obrażenia (lewa strona, w walce i po niej)
        // multi: sklep losuje sędzia (SiecMeczu) ze wspólnej puli
        if (Ustawienia.tryb != TrybGry.Multiplayer)
            foreach (StanGracza g in Gracze)
                if (!g.bot)
                    Losuj(g);
        // pojedynek z botem: przeciwnicy, bot, zegar i ekran końca (Debug zostaje jak był)
        if (Ustawienia.tryb == TrybGry.Singleplayer)
            gameObject.AddComponent<Pojedynek>();
        // lektor w meczu (Singleplayer, Multiplayer)
        if (Mecz)
        {
            gameObject.AddComponent<LektorMeczu>();
            gameObject.AddComponent<WyborEtapu>();   // składnik do wyboru na start etapu (zamiast karuzeli)
        }
    }

    // pula sklepu - raz; sędzia sieciowy może jej potrzebować przed Start
    bool pulaGotowa;
    public void PrzygotujPule()
    {
        if (pulaGotowa)
            return;
        pulaGotowa = true;
        // nowi bohaterowie trafiają do panelu postaci (budowniczy) - stamtąd też do puli sklepu
        PanelPostaci panel = FindAnyObjectByType<PanelPostaci>();
        if (panel != null)
            foreach (GameObject b in panel.bohaterowie)
                if (b != null && !pula.Contains(b))
                    pula.Add(b);
        pula.RemoveAll(p => p == null);
        foreach (GameObject p in pula)
        {
            int n = Ustawienia.rozmiarPuli[Mathf.Clamp(Koszt(p), 1, 5) - 1];
            wPuli[p.name] = n;
            maksWPuli[p.name] = n;
        }
    }

    void Zmienione()
    {
        if (Zmiana != null)
            Zmiana();
    }

    public static int Koszt(GameObject prefab)
    {
        JednostkaBojowa jb = prefab != null ? prefab.GetComponent<JednostkaBojowa>() : null;
        return jb != null && jb.statystyki != null ? jb.statystyki.koszt : 1;
    }

    public static string Nazwa(GameObject prefab)
    {
        JednostkaBojowa jb = prefab != null ? prefab.GetComponent<JednostkaBojowa>() : null;
        return jb != null && jb.statystyki != null && !string.IsNullOrEmpty(jb.statystyki.nazwa) ? jb.statystyki.nazwa : prefab.name;
    }

    public Sprite Popiersie(GameObject prefab)
    {
        return prefab == null ? null : popiersia.Find(s => s != null && s.name == prefab.name);
    }

    public Sprite Karta(GameObject prefab)
    {
        return prefab == null ? null : karty.Find(s => s != null && s.name == prefab.name);
    }

    bool Planowanie { get { return Walka.Instancja == null || Walka.Instancja.Faza == FazaRundy.Planowanie; } }

    // ---------- sklep ----------

    public int WPuli(GameObject prefab)
    {
        int n;
        return prefab != null && wPuli.TryGetValue(prefab.name, out n) ? n : 0;
    }

    public void Zwroc(string nazwa, int ile)
    {
        int n, maks;
        if (wPuli.TryGetValue(nazwa, out n) && maksWPuli.TryGetValue(nazwa, out maks))
            wPuli[nazwa] = Mathf.Min(maks, n + ile);
    }

    // niekupione karty wracają do puli, nowe są z niej brane (sklep każdego gracza bierze z tej samej puli)
    void Losuj() { Losuj(Gracz); }

    public void Losuj(StanGracza g)
    {
        for (int i = 0; i < g.sklep.Length; i++)
        {
            if (g.sklep[i] != null)
                Zwroc(g.sklep[i].name, 1);
            g.sklep[i] = LosujBohatera(g.poziom);
        }
        Zmienione();
    }

    GameObject LosujBohatera(int poziom)
    {
        if (pula.Count == 0)
            return null;
        int wiersz = Mathf.Clamp(poziom - 1, 0, Szanse.GetLength(0) - 1);
        // losujemy koszt, a jak takich bohaterów nie ma - schodzimy niżej
        int los = Los.Sklep.Range(0, 100), suma = 0, koszt = 1;
        for (int k = 0; k < 5; k++)
        {
            suma += Szanse[wiersz, k];
            if (los < suma)
            {
                koszt = k + 1;
                break;
            }
        }
        // w danym koszcie losujemy ważąc liczbą kopii, które zostały w puli; jak pusto - koszt niżej
        for (; koszt >= 1; koszt--)
        {
            int razem = 0;
            foreach (GameObject p in pula)
                if (Koszt(p) == koszt)
                    razem += WPuli(p);
            if (razem <= 0)
                continue;
            int r = Los.Sklep.Range(0, razem);
            foreach (GameObject p in pula)
            {
                if (Koszt(p) != koszt)
                    continue;
                r -= WPuli(p);
                if (r < 0)
                {
                    wPuli[p.name]--;
                    return p;
                }
            }
        }
        return null;
    }

    // bot: odświeżenie i kupno karty bez stawiania jednostki (jego plansza to dane - SkladGracza)
    public bool Odswiez(StanGracza g)
    {
        if (g.zloto < kosztOdswiezenia)
            return false;
        g.zloto -= kosztOdswiezenia;
        Losuj(g);
        return true;
    }

    public GameObject WezZeSklepu(StanGracza g, int miejsce)
    {
        if (miejsce < 0 || miejsce >= g.sklep.Length || g.sklep[miejsce] == null || g.zloto < Koszt(g.sklep[miejsce]))
            return null;
        GameObject p = g.sklep[miejsce];
        g.zloto -= Koszt(p);
        g.sklep[miejsce] = null;
        return p;
    }

    public bool Odswiez()
    {
        if (PodgladPlanszy.Aktywny)
            return false;
        if (Siec)
        {
            if (Zloto >= kosztOdswiezenia)
                SiecMeczu.Instancja.ProsbaOdswiez();
            return true;
        }
        if (KoniecGry || Zloto < kosztOdswiezenia)
            return false;
        Zloto -= kosztOdswiezenia;
        Losuj();
        return true;
    }

    // kupno z miejsca w sklepie: bohater idzie na wolne miejsce na ławce
    // mecz sieciowy: sklep, złoto i pula u sędziego (SiecMeczu) - tu tylko prośby i stan od niego
    bool Siec { get { return SiecMeczu.Aktywny; } }

    public bool Kup(int miejsce)
    {
        Jednostka kupiona;
        return Kup(miejsce, out kupiona);
    }

    public bool Kup(int miejsce, out Jednostka kupiona)
    {
        kupiona = null;
        if (PodgladPlanszy.Aktywny)
            return false;   // oglądam cudzą planszę
        if (miejsce < 0 || miejsce >= Sklep.Length || Sklep[miejsce] == null)
            return false;
        GameObject prefab = Sklep[miejsce];
        int koszt = Koszt(prefab);
        Pole lawka = Plansza.Instancja != null ? Plansza.Instancja.WolneMiejsceNaLawce(WidokWalki.Gosc ? Strona.Przeciwnik : Strona.Gracz) : null;
        // przy pełnej ławce można kupić, jeśli od razu się połączy (jak w TFT)
        bool laczy = DaGwiazdke(prefab);
        if (Zloto < koszt || (lawka == null && !laczy))
            return false;
        if (Siec)
        {
            SiecMeczu.Instancja.ProsbaKup(miejsce);   // postać przyjdzie od sędziego (PostawKupionego)
            return true;
        }
        Zloto -= koszt;
        Sklep[miejsce] = null;
        kupiona = PostawKupionego(prefab);
        return true;
    }

    // kupiona postać na ławkę (w sieci - po zgodzie sędziego)
    public void PostawKupionego(string prefab)
    {
        GameObject p = pula.Find(x => x != null && x.name == prefab);
        if (p != null)
            PostawKupionego(p);
    }

    Jednostka PostawKupionego(GameObject prefab)
    {
        Pole lawka = Plansza.Instancja != null ? Plansza.Instancja.WolneMiejsceNaLawce(WidokWalki.Gosc ? Strona.Przeciwnik : Strona.Gracz) : null;
        GameObject g = Instantiate(prefab, rodzic);
        g.name = prefab.name;
        Jednostka j = g.GetComponent<Jednostka>();
        j.druzyna = Strona.Gracz;
        j.stanNaNajblizszymPolu = false;
        if (lawka != null)
            j.PostawNa(lawka);
        SprawdzLaczenia();
        Zmienione();
        return j != null && j.gameObject.activeInHierarchy ? j : null;
    }

    // stan od sędziego (mecz sieciowy)
    public void UstawZSieci(int zloto, int poziom, int pd, int seria, int zycie, string[] sklep)
    {
        Gracz.zloto = zloto;
        Gracz.poziom = poziom;
        Gracz.pd = pd;
        Gracz.seria = seria;
        Gracz.zycie = zycie;
        for (int i = 0; i < Gracz.sklep.Length; i++)
        {
            string n = sklep != null && i < sklep.Length ? sklep[i] : "";
            Gracz.sklep[i] = string.IsNullOrEmpty(n) ? null : pula.Find(x => x != null && x.name == n);
        }
        Zmienione();
    }

    // sprzedaż (upuszczenie bohatera poza planszą): koszt × kopie (-1 za gwiazdki droższych), kopie wracają do puli
    public void Sprzedaj(Jednostka j)
    {
        if (j == null || j.druzyna != Strona.Gracz)
            return;
        JednostkaBojowa jb = j.GetComponent<JednostkaBojowa>();
        if (jb != null && jb.przywolany)
            return;
        int gw = jb != null ? jb.Gwiazdki : 1;
        int kopie = gw == 1 ? 1 : gw == 2 ? 3 : 9;
        int koszt = Koszt(j.gameObject);
        if (Siec)
            SiecMeczu.Instancja.ProsbaSprzedaj(j.name, gw);   // złoto i pula u sędziego
        else
        {
            Zloto += koszt * kopie - (gw > 1 && koszt > 1 ? 1 : 0);
            Zwroc(j.name, kopie);
        }
        // przedmioty wracają do ekwipunku
        if (jb != null)
            foreach (Przedmiot s in jb.ZabierzPrzedmioty())
                DodajPrzedmiot(s);
        Zmienione();
    }

    // ---------- gwiazdki ----------

    bool MozeLaczyc(JednostkaBojowa j, bool walka)
    {
        if (j == null || !j.Zyje || j.Druzyna != Strona.Gracz || j.przywolany || j.celTreningowy || j.Gwiazdki >= 3)
            return false;
        Pole p = j.Jednostka.Pole;
        // w walce łączą się tylko postacie z ławki (i świeżo kupione)
        return !walka || p == null || p.NaLawce;
    }

    bool WWalce { get { return Walka.Instancja != null && Walka.Instancja.TrwaWalka; } }

    // czy kupno tego bohatera da gwiazdkę (są już 2 takie same 1★) - sklep podświetla wtedy kartę
    public bool DaGwiazdke(GameObject prefab)
    {
        if (prefab == null)
            return false;
        bool walka = WWalce;
        int n = 0;
        foreach (JednostkaBojowa j in JednostkaBojowa.Wszystkie)
            if (j.name == prefab.name && j.Gwiazdki == 1 && MozeLaczyc(j, walka))
                n++;
        return n >= 2;
    }

    // 3 takie same z tymi samymi gwiazdkami -> jedna z gwiazdką więcej (zostaje ta z planszy, potem z ławki)
    public void SprawdzLaczenia()
    {
        bool walka = WWalce;
        for (int proba = 0; proba < 10; proba++)
        {
            Dictionary<string, List<JednostkaBojowa>> grupy = new Dictionary<string, List<JednostkaBojowa>>();
            foreach (JednostkaBojowa j in JednostkaBojowa.Wszystkie)
            {
                if (!MozeLaczyc(j, walka))
                    continue;
                string klucz = j.name + "|" + j.Gwiazdki;
                List<JednostkaBojowa> l;
                if (!grupy.TryGetValue(klucz, out l))
                    grupy[klucz] = l = new List<JednostkaBojowa>();
                l.Add(j);
            }
            bool zmiana = false;
            foreach (List<JednostkaBojowa> l in grupy.Values)
            {
                if (l.Count < 3)
                    continue;
                l.Sort((a, b) => Miejsce(a).CompareTo(Miejsce(b)));
                JednostkaBojowa cel = l[0];
                List<Przedmiot> zLaczonych = new List<Przedmiot>();
                for (int i = 1; i < 3; i++)
                {
                    zLaczonych.AddRange(l[i].ZabierzPrzedmioty());
                    l[i].Jednostka.ZejdzZPola();
                    l[i].gameObject.SetActive(false);   // od razu znika z JednostkaBojowa.Wszystkie
                    Destroy(l[i].gameObject);
                }
                cel.UstawGwiazdki(cel.Gwiazdki + 1);
                foreach (Przedmiot s in zLaczonych)
                    if (!cel.DajPrzedmiot(s))
                        DodajPrzedmiot(s);
                FalaDzwieku.Wypusc(cel.transform.position, 1.6f, new Color(1f, 0.82f, 0.2f));
                zmiana = true;
                break;
            }
            if (!zmiana)
                break;
        }
        Zmienione();
    }

    // która zostaje przy łączeniu: z planszy, potem z ławki, na końcu świeżo kupiona bez pola
    static int Miejsce(JednostkaBojowa j)
    {
        Pole p = j.Jednostka.Pole;
        return p == null ? 2 : p.NaLawce ? 1 : 0;
    }

    // ---------- przedmioty ----------

    // mecz sieciowy: etap i rundę prowadzi sędzia (SiecMeczu)
    public void UstawRunde(int etap, int runda)
    {
        Etap = etap;
        Runda = runda;
        Zmienione();
    }

    public void DodajZloto(int ile)
    {
        if (Siec)
        {
            SiecMeczu.Instancja.ProsbaZloto(ile);   // złoto liczy sędzia
            return;
        }
        Zloto += ile;
        Zmienione();
    }

    public bool DodajPrzedmiot(Przedmiot s)
    {
        if (Ekwipunek.Count >= Przedmioty.MaksWEkwipunku)
            return false;
        Ekwipunek.Add(s);
        Zmienione();
        return true;
    }

    // dwa składniki przeciągnięte jeden na drugi w ekwipunku -> gotowy przedmiot w miejscu docelowym
    public bool PolaczWEkwipunku(int z, int naMiejsce)
    {
        if (z == naMiejsce || z < 0 || naMiejsce < 0 || z >= Ekwipunek.Count || naMiejsce >= Ekwipunek.Count)
            return false;
        Przedmiot a = Ekwipunek[z], b = Ekwipunek[naMiejsce];
        if (a.Zlozony || b.Zlozony)
            return false;
        Ekwipunek[naMiejsce] = new Przedmiot(b.a, a.a);
        Ekwipunek.RemoveAt(z);
        Zmienione();
        return true;
    }

    // przeciągnięty z ekwipunku na bohatera
    public bool DajPrzedmiot(int miejsce, JednostkaBojowa jb)
    {
        if (miejsce < 0 || miejsce >= Ekwipunek.Count || jb == null || !jb.DajPrzedmiot(Ekwipunek[miejsce]))
            return false;
        Ekwipunek.RemoveAt(miejsce);
        Zmienione();
        return true;
    }

    // ---------- poziom ----------

    public bool KupPD()
    {
        if (PodgladPlanszy.Aktywny || KoniecGry)
            return false;
        // PD, odświeżanie i kupno działają też w trakcie walki (jak w TFT)
        if (Siec)
        {
            if (Zloto >= kosztPD && PDDoNastepnego > 0)
                SiecMeczu.Instancja.ProsbaPD();
            return true;
        }
        return KupPD(Gracz);
    }

    public bool KupPD(StanGracza g)
    {
        if (g.zloto < kosztPD || g.PDDoNastepnego == 0)
            return false;
        g.zloto -= kosztPD;
        DodajPD(g, ilePD);
        return true;
    }

    void DodajPD(StanGracza g, int ile)
    {
        g.pd += ile;
        while (g.PDDoNastepnego > 0 && g.pd >= g.PDDoNastepnego)
        {
            g.pd -= g.PDDoNastepnego;
            g.poziom++;
            if (g == Gracz)
                Lektor.Efekt("Efekt_PoziomWyzej");
        }
        if (g.PDDoNastepnego == 0)
            g.pd = 0;
        Zmienione();
    }

    // przed walką (mecz): wolne miejsca na planszy (do limitu poziomu) zajmują bohaterowie z ławki, po kolei od
    // pierwszego miejsca ławki, na najbliższe środka pola przedniego rzędu (jak w TFT). Zwraca ilu dostawiono.
    public int DopelnijDruzyne()
    {
        Plansza p = Plansza.Instancja;
        if (!Mecz || p == null || KoniecGry || PodgladPlanszy.Aktywny)
            return 0;
        int brak = Poziom - NaPlanszy();
        int dostawionych = 0;
        foreach (Pole lp in p.lawkaGracza)
        {
            if (brak <= 0)
                break;
            Jednostka j = lp.Jednostka;
            JednostkaBojowa jb = j != null ? j.GetComponent<JednostkaBojowa>() : null;
            if (jb == null || j.druzyna != Strona.Gracz || jb.przywolany || jb.celTreningowy)
                continue;
            Pole cel = WolnePoleGracza(p);
            if (cel == null)
                break;
            j.PostawNa(cel);
            brak--;
            dostawionych++;
        }
        if (dostawionych > 0)
            Zmienione();
        return dostawionych;
    }

    // wolne pole po stronie gracza: najpierw rząd najbliżej środka planszy, w nim kolumny od środka
    static Pole WolnePoleGracza(Plansza p)
    {
        Pole najlepsze = null;
        int najlepszyWynik = int.MaxValue;
        float srodekWierszy = (p.Wiersze - 1) * 0.5f, srodekKolumn = (p.Kolumny - 1) * 0.5f;
        foreach (Pole pole in p.PolaPlanszy())
        {
            if (pole.NaLawce || pole.Strona != Strona.Gracz || !pole.Wolne)
                continue;
            int wynik = Mathf.RoundToInt(Mathf.Abs(pole.Wiersz - srodekWierszy) * 100f) + Mathf.RoundToInt(Mathf.Abs(pole.Kolumna - srodekKolumn) * 2f);
            if (wynik < najlepszyWynik)
            {
                najlepszyWynik = wynik;
                najlepsze = pole;
            }
        }
        return najlepsze;
    }

    // usuwaczka: mój bohater (nie robot, nie pionek) z przedmiotami; w walce tylko z ławki; w ekwipunku musi być miejsce
    public bool MoznaZdjacPrzedmioty(JednostkaBojowa jb)
    {
        if (jb == null || jb.Druzyna != Strona.Gracz || jb.przywolany || jb.celTreningowy || jb.przedmioty.Count == 0 || PodgladPlanszy.Aktywny)
            return false;
        Pole p = jb.Jednostka != null ? jb.Jednostka.Pole : null;
        bool walka = Walka.Instancja != null && Walka.Instancja.TrwaWalka;
        if (walka && (p == null || !p.NaLawce))
            return false;
        return Ekwipunek.Count + jb.przedmioty.Count <= Przedmioty.MaksWEkwipunku;
    }

    public void ZdejmijPrzedmioty(JednostkaBojowa jb)
    {
        if (!MoznaZdjacPrzedmioty(jb))
            return;
        foreach (Przedmiot p in jb.ZabierzPrzedmioty())
            DodajPrzedmiot(p);
        Zmienione();
    }

    // ile bohaterów gracza stoi na planszy (bez ławki) - limit to poziom
    public int NaPlanszy()
    {
        int n = 0;
        foreach (JednostkaBojowa j in JednostkaBojowa.Wszystkie)
            if (j.Druzyna == Strona.Gracz && !j.przywolany && j.Jednostka.Pole != null && !j.Jednostka.Pole.NaLawce)
                n++;
        return n;
    }

    // ---------- po walce ----------

    // obrażenia dla przegranego (jak w TFT): podstawa za etap + żywe jednostki zwycięzcy; w rundzie PvE bez podstawy
    static readonly int[] PodstawaObrazen = { 0, 2, 5, 8, 10, 12, 15 };
    public int ObrazeniaPorazki(bool pve, int zywiZwyciezcy)
    {
        int podstawa = pve ? 0 : PodstawaObrazen[Mathf.Clamp(Etap - 1, 0, PodstawaObrazen.Length - 1)];
        return podstawa + zywiZwyciezcy;
    }

    // wynik rundy dla gracza 0 (przy klawiaturze); rywale dostają odwrotny wynik (w rundzie PvE wygrywają)
    public void PoWalce(bool wygrana)
    {
        if (KoniecGry || KoniecMeczu)
            return;
        bool pve = RundaPvE, szef = RundaSzefa, final = RundaFinalu;
        int zywi = Walka.Instancja != null ? Walka.Instancja.ZywiZwyciezcy : 0;
        // Debug i solo na bota (szanse): przegrana zabiera 1 życie; mecz jak w TFT: obrażenia za etap i żywe jednostki
        int obrazenia = Mecz && !Ustawienia.szanse ? ObrazeniaPorazki(pve, zywi) : 1;
        // solo na bota: rozgrzewka z pionkami nie zabiera szansy
        if (Ustawienia.szanse && pve)
            obrazenia = 0;
        // mecz sieciowy: obrażenia, dochód, seria i sklep liczy sędzia (SiecMeczu)
        if (!Siec)
        {
            Wynik(Gracz, wygrana, obrazenia, CechyDruzyny.PoziomW(Walka.MojaStrona, Cecha.Prezes), pve);
            // bot z gotowymi składami nie ma życia ani ekonomii
            for (int i = 1; i < Gracze.Count; i++)
                if (!Gracze[i].bot)
                    Wynik(Gracze[i], pve || !wygrana, obrazenia, pve ? 0 : CechyDruzyny.PoziomW(Strona.Przeciwnik, Cecha.Prezes), pve);
        }
        // łup: wygrana runda PvE - składnik, pokonany szef etapu - dwa składniki
        if (wygrana && (pve || szef) && !SoloNaBota && !Siec)   // solo i multi: łup w kulach (LupPrzeciwnikow)
            for (int k = 0; k < (szef ? 2 : 1); k++)
                DodajPrzedmiot(new Przedmiot((Skladnik)Los.Sklep.Range(0, 8)));
        if (final && wygrana)
            finalWygrany = true;
        // finał: przegrany trzeba powtórzyć (póki są szanse), wygrany kończy mecz na 7-3; inaczej następna runda
        if (!final)
        {
            Runda++;
            if (Runda > RundWEtapie(Etap))
            {
                Etap++;
                Runda = 1;
            }
        }
        if (!Siec)
            foreach (StanGracza g in Gracze)
                if (!g.Odpadl && !g.bot)
                    Losuj(g);
        Zmienione();
    }

    // premia za serię (seria > 0 - wygrane, < 0 - przegrane z rzędu): wygrane 2-3: +1, 4: +2, 5+: +3;
    // przegrane mniej - 3-4: +1, 5+: +2
    public static int PremiaZaSerie(int seria)
    {
        if (seria > 0)
            return seria >= 5 ? 3 : seria == 4 ? 2 : seria >= 2 ? 1 : 0;
        int s = -seria;
        return s >= 5 ? 2 : s >= 3 ? 1 : 0;
    }

    // pve: runda treningowa - nie zmienia serii (jak w TFT)
    public void Wynik(StanGracza g, bool wygrana, int obrazenia, int prezes, bool pve = false)
    {
        if (g.Odpadl)
            return;
        if (wygrana)
        {
            if (!pve)
                g.seria = g.seria > 0 ? g.seria + 1 : 1;
        }
        else
        {
            if (!pve)
                g.seria = g.seria < 0 ? g.seria - 1 : -1;
            g.zycie = Mathf.Max(0, g.zycie - obrazenia);
        }
        // dochód: podstawa + odsetki + premia za serię + Prezes (+1 / +2)
        g.zloto += dochodZaRunde + Mathf.Min(maksOdsetki, g.zloto / 10) + PremiaZaSerie(g.seria) + prezes;
        DodajPD(g, 2);
    }
}
