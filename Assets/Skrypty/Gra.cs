using System.Collections.Generic;
using UnityEngine;

// Stan gracza jak w TFT: złoto, poziom i PD, życie, runda (etap-runda), seria wygranych/przegranych
// i sklep z 4 kartami losowanymi z puli bohaterów według poziomu.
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

    // przedmioty gracza (lewy panel HUD), maks. 9
    public readonly List<Przedmiot> Ekwipunek = new List<Przedmiot>();
    public Transform rodzic;

    // PD potrzebne do następnego poziomu (z poziomu 1 na 2 itd.)
    static readonly int[] PDNaPoziom = { 2, 2, 6, 10, 20, 36, 48, 72 };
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

    public int Zloto { get; private set; }
    public int Poziom { get; private set; }
    public int PD { get; private set; }
    public int PDDoNastepnego { get { return Poziom - 1 < PDNaPoziom.Length ? PDNaPoziom[Poziom - 1] : 0; } }
    public int Zycie { get; private set; }
    public int Etap { get; private set; }
    public int Runda { get; private set; }
    public int Seria { get; private set; }     // >0 wygrane z rzędu, <0 przegrane z rzędu
    public bool KoniecGry { get { return Zycie <= 0; } }
    public GameObject[] Sklep { get; private set; }

    // ile kopii każdego bohatera jest w puli na start (koszt 1..5) i ile zostało
    static readonly int[] RozmiarPuli = { 30, 25, 18, 10, 9 };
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
        Zloto = zlotoNaStart;
        Poziom = 1;
        Zycie = zycie;
        Etap = 1;
        Runda = 1;
        Sklep = new GameObject[miejscWSklepie];
    }

    void Start()
    {
        if (rodzic == null)
        {
            GameObject g = GameObject.Find("Jednostki");
            if (g != null)
                rodzic = g.transform;
        }
        // nowi bohaterowie trafiają do panelu postaci (budowniczy) - stamtąd też do puli sklepu
        PanelPostaci panel = FindAnyObjectByType<PanelPostaci>();
        if (panel != null)
            foreach (GameObject b in panel.bohaterowie)
                if (b != null && !pula.Contains(b))
                    pula.Add(b);
        pula.RemoveAll(p => p == null);
        foreach (GameObject p in pula)
        {
            int n = RozmiarPuli[Mathf.Clamp(Koszt(p), 1, 5) - 1];
            wPuli[p.name] = n;
            maksWPuli[p.name] = n;
        }
        Losuj();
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

    void Zwroc(string nazwa, int ile)
    {
        int n, maks;
        if (wPuli.TryGetValue(nazwa, out n) && maksWPuli.TryGetValue(nazwa, out maks))
            wPuli[nazwa] = Mathf.Min(maks, n + ile);
    }

    // niekupione karty wracają do puli, nowe są z niej brane
    void Losuj()
    {
        for (int i = 0; i < Sklep.Length; i++)
        {
            if (Sklep[i] != null)
                Zwroc(Sklep[i].name, 1);
            Sklep[i] = LosujBohatera();
        }
        Zmienione();
    }

    GameObject LosujBohatera()
    {
        if (pula.Count == 0)
            return null;
        int wiersz = Mathf.Clamp(Poziom - 1, 0, Szanse.GetLength(0) - 1);
        // losujemy koszt, a jak takich bohaterów nie ma - schodzimy niżej
        int los = Random.Range(0, 100), suma = 0, koszt = 1;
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
            int r = Random.Range(0, razem);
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

    public bool Odswiez()
    {
        if (!Planowanie || Zloto < kosztOdswiezenia)
            return false;
        Zloto -= kosztOdswiezenia;
        Losuj();
        return true;
    }

    // kupno z miejsca w sklepie: bohater idzie na wolne miejsce na ławce
    public bool Kup(int miejsce)
    {
        Jednostka kupiona;
        return Kup(miejsce, out kupiona);
    }

    public bool Kup(int miejsce, out Jednostka kupiona)
    {
        kupiona = null;
        if (miejsce < 0 || miejsce >= Sklep.Length || Sklep[miejsce] == null)
            return false;
        GameObject prefab = Sklep[miejsce];
        int koszt = Koszt(prefab);
        Pole lawka = Plansza.Instancja != null ? Plansza.Instancja.WolneMiejsceNaLawce(Strona.Gracz) : null;
        // przy pełnej ławce można kupić, jeśli od razu się połączy (jak w TFT)
        bool laczy = DaGwiazdke(prefab);
        if (Zloto < koszt || (lawka == null && !laczy))
            return false;
        Zloto -= koszt;
        GameObject g = Instantiate(prefab, rodzic);
        g.name = prefab.name;
        Jednostka j = g.GetComponent<Jednostka>();
        j.druzyna = Strona.Gracz;
        j.stanNaNajblizszymPolu = false;
        if (lawka != null)
            j.PostawNa(lawka);
        Sklep[miejsce] = null;
        SprawdzLaczenia();
        if (j != null && j.gameObject.activeInHierarchy)
            kupiona = j;
        Zmienione();
        return true;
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
        Zloto += koszt * kopie - (gw > 1 && koszt > 1 ? 1 : 0);
        Zwroc(j.name, kopie);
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
        if (!Planowanie || Zloto < kosztPD || PDDoNastepnego == 0)
            return false;
        Zloto -= kosztPD;
        DodajPD(ilePD);
        return true;
    }

    void DodajPD(int ile)
    {
        PD += ile;
        while (PDDoNastepnego > 0 && PD >= PDDoNastepnego)
        {
            PD -= PDDoNastepnego;
            Poziom++;
        }
        if (PDDoNastepnego == 0)
            PD = 0;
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

    public void PoWalce(bool wygrana)
    {
        if (KoniecGry)
            return;
        if (wygrana)
            Seria = Seria > 0 ? Seria + 1 : 1;
        else
        {
            Seria = Seria < 0 ? Seria - 1 : -1;
            Zycie--;
        }
        // dochód: podstawa + odsetki + premia za serię (2-3: +1, 4: +2, 5+: +3)
        int s = Mathf.Abs(Seria);
        int zaSerie = s >= 5 ? 3 : s == 4 ? 2 : s >= 2 ? 1 : 0;
        // Prezes: +1 / +2 złota (cechy z ostatniej walki)
        int prezes = CechyDruzyny.PoziomW(Strona.Gracz, Cecha.Prezes);
        Zloto += dochodZaRunde + Mathf.Min(maksOdsetki, Zloto / 10) + zaSerie + prezes;
        DodajPD(2);
        // etap 1 ma 3 rundy, dalsze po 6
        Runda++;
        if (Runda > (Etap == 1 ? 3 : 6))
        {
            Etap++;
            Runda = 1;
        }
        Losuj();
    }
}
