using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

// Gracz w stanie meczu sieciowego (lista u wszystkich, prowadzi ją gospodarz pokoju).
public struct GraczSieci : INetworkSerializable, IEquatable<GraczSieci>
{
    public ulong klient;
    public FixedString64Bytes nick;
    public int zycie, poziom, zloto, seria;
    public bool poWalce;   // skończył walkę w tej rundzie
    public int miejsce;    // 0 - gra dalej; po odpadnięciu (albo wygranej) miejsce w meczu
    public bool rozlaczony;   // wyszedł z meczu - gra za niego duch (ostatnia plansza)
    public FixedString64Bytes rywal;   // z kim walczy w tej rundzie ("pionki", "X (duch)")
    public int wynik;                  // wynik tej walki: 0 trwa / brak, 1 wygrana, 2 remis, 3 przegrana

    public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
    {
        s.SerializeValue(ref klient);
        s.SerializeValue(ref nick);
        s.SerializeValue(ref zycie);
        s.SerializeValue(ref poziom);
        s.SerializeValue(ref zloto);
        s.SerializeValue(ref seria);
        s.SerializeValue(ref poWalce);
        s.SerializeValue(ref miejsce);
        s.SerializeValue(ref rozlaczony);
        s.SerializeValue(ref rywal);
        s.SerializeValue(ref wynik);
    }

    public bool Equals(GraczSieci o)
    {
        return klient == o.klient && nick.Equals(o.nick) && zycie == o.zycie && poziom == o.poziom && zloto == o.zloto && seria == o.seria && poWalce == o.poWalce && miejsce == o.miejsce && rozlaczony == o.rozlaczony && rywal.Equals(o.rywal) && wynik == o.wynik;
    }
}

// Multiplayer - etap 5: wspólny stan meczu. Gospodarz pokoju jest sędzią: prowadzi etap, rundę i zegar planowania
// (30 s), startuje walki u wszystkich naraz i przechodzi do następnej rundy, gdy wszyscy skończą.
// Ekonomia u sędziego (krok 2): dla każdego gracza złoto, poziom, PD, seria, życie i sklep (StanGracza) oraz wspólna
// pula postaci. Kupno, sprzedaż, PD i odświeżanie to prośby do sędziego - sprawdza, wykonuje i odsyła stan.
// Po walce gracz zgłasza wynik, sędzia liczy obrażenia, dochód, serię i PD; w nowej rundzie losuje sklepy.
// Walki z graczami (krok 3): po planowaniu sędzia zbiera zdjęcia plansz, losuje pary (unikając ostatniego rywala;
// przy nieparzystej liczbie jeden gracz walczy z duchem - kopią czyjejś planszy, przy 3 graczach najzdrowszy) i każdej
// parze wysyła oba składy i jedno ziarno - obaj liczą tę samą walkę (Walka.ZacznijWalkeZeZdjec). W planowaniu rywal
// jest nieznany, na starcie walki napis "Walczysz z: ...". Rundy z pionkami: każdy u siebie, to samo ziarno.
// Krok 4: po walkach sędzia sprawdza, kto odpadł (miejsca od końca; kilku naraz - lepsze miejsce ma ten z większym
// życiem), ostatni żywy to prymus roku i koniec meczu. Po rundzie z pionkami (od etapu 2) gracz z najmniejszym
// życiem dostaje "stypendium socjalne" (składnik albo złoto). Klik w ikonkę gracza w planowaniu - podgląd jego
// planszy (PodgladPlanszy). Ekran końca - EkranKoncaSieci.
// Krok 5: rozłączony gracz zostaje w meczu jako duch - jego ostatnia plansza walczy z wylosowanym rywalem, a wynik
// rywala liczy się mu odwrotnie (obrażenia za przegraną); ekonomia stoi. Odpada jak każdy, gdy skończy mu się życie.
// U gracza, który stracił połączenie z gospodarzem - ekran "rozłączono" i powrót do menu.
// Powrót (krok 7): każdy gracz co sekundę (gdy coś się zmieni) wysyła sędziemu kopię drużyny (plansza, ławka) i
// ekwipunku. Rozłączony gracz może wrócić z menu ("Wróć do meczu") - sędzia rozpoznaje go po koncie Unity
// (PlayerId), oddaje mu stan (złoto, sklep, życie) i drużynę z kopii, a duch znika.
// Lista graczy (nick, życie, poziom, złoto, seria) jest wspólna. Obiekt sieciowy w scenie Rozgrywka - poza meczem
// sieciowym nic nie robi.
public class SiecMeczu : NetworkBehaviour
{
    public const float CzasPlanowania = 30f;
    const float PrzerwaPoWalce = 3f;
    const float CzekanieNaZdjecia = 2f;   // sędzia: tyle czeka na plansze graczy (brak = pusta plansza)
    const float MaksCzasWalki = 90f;      // sędzia: zabezpieczenie, gdy ktoś nie zgłosi końca walki

    public static SiecMeczu Instancja { get; private set; }
    public static bool Aktywny { get { return Instancja != null && Instancja.IsSpawned; } }

    public readonly NetworkVariable<int> etap = new NetworkVariable<int>(1);
    public readonly NetworkVariable<int> runda = new NetworkVariable<int>(1);
    public readonly NetworkVariable<bool> trwaWalka = new NetworkVariable<bool>(false);
    public readonly NetworkVariable<double> koniecPlanowania = new NetworkVariable<double>(0);
    public readonly NetworkVariable<bool> koniecMeczu = new NetworkVariable<bool>(false);
    public readonly NetworkVariable<int> maksZycia = new NetworkVariable<int>(100);   // życie na start (od sędziego)
    public NetworkList<GraczSieci> gracze;

    public event Action Zmiana;

    double koniecPrzerwy = -1;      // sędzia: kiedy po walkach zacząć następną rundę
    readonly Dictionary<ulong, StanGracza> stany = new Dictionary<ulong, StanGracza>();   // sędzia: ekonomia graczy
    readonly Dictionary<ulong, string> zdjecia = new Dictionary<ulong, string>();         // sędzia: plansze tej rundy
    readonly Dictionary<ulong, ulong> ostatniRywal = new Dictionary<ulong, ulong>();      // sędzia: bez powtórek par
    readonly Dictionary<ulong, string> ostatnieZdjecia = new Dictionary<ulong, string>(); // sędzia: plansze na ducha
    readonly Dictionary<ulong, string> idGracza = new Dictionary<ulong, string>();        // sędzia: klient -> PlayerId
    readonly Dictionary<ulong, string> kopie = new Dictionary<ulong, string>();           // sędzia: drużyna z ławką (powrót)
    readonly Dictionary<ulong, string> kopieEkw = new Dictionary<ulong, string>();        // sędzia: ekwipunek (powrót)
    string wyslanaKopia = "";
    float nastepnaKopia;
    readonly HashSet<ulong> rozlaczeni = new HashSet<ulong>();                            // sędzia
    readonly Dictionary<ulong, ulong> zaRozlaczonego = new Dictionary<ulong, ulong>();    // sędzia: gracz -> rozłączony rywal
    readonly Dictionary<ulong, ulong> goscWalki = new Dictionary<ulong, ulong>();        // sędzia: gospodarz walki -> gość
    readonly Dictionary<ulong, ulong> gospodarzGoscia = new Dictionary<ulong, ulong>();  // sędzia: gość -> gospodarz
    readonly Dictionary<ulong, Raport> raporty = new Dictionary<ulong, Raport>();       // sędzia: raporty z walk tej rundy
    readonly HashSet<ulong> rozliczeni = new HashSet<ulong>();                            // sędzia: wynik tej rundy już policzony
    public int Rozjazdy { get; private set; }   // sędzia: ile walk wyszło różnie u gospodarza i gościa

    // raport z końca walki (z perspektywy zgłaszającego)
    struct Raport
    {
        public int wynik, zywiMoi, zywiRywala, prezes, prezesRywala, skrot, klatki;
        public bool pve;

        public Raport Odwrocony()
        {
            return new Raport { wynik = -wynik, zywiMoi = zywiRywala, zywiRywala = zywiMoi, prezes = prezesRywala, prezesRywala = prezes, skrot = skrot, klatki = klatki, pve = pve };
        }
    }
    NetworkManager nm;
    readonly Dictionary<ulong, HashSet<ulong>> obserwatorzy = new Dictionary<ulong, HashSet<ulong>>();   // sędzia: kogo kto ogląda
    const ulong Nikt = ulong.MaxValue;
    ulong podgladKogo = Nikt;      // u mnie: czyją planszę oglądam
    bool nadajePodglad;            // u mnie: ktoś ogląda moją planszę - wysyłam zmiany
    string wyslanaPlansza = "";
    float nastepneNadanie;
    double koniecZdjec = -1, koniecWalkiMaks = -1;

    // u każdego: z kim walczę w tej rundzie (pusty w planowaniu i z pionkami)
    public static string Rywal { get; private set; } = "";
    public static bool RywalToDuch { get; private set; }

    // start gry: w edytorze (bez przeładowania domeny) statyczne pola zostają z poprzedniej sesji Play
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ZerujStatyczne()
    {
        Instancja = null;
        Rywal = "";
        RywalToDuch = false;
    }
    float napisOd = -10f;
    string napis = "";
    EkranKoncaSieci ekranKonca;
    GameObject pionek;

    double Czas { get { return NetworkManager != null ? NetworkManager.ServerTime.Time : 0; } }

    // ile sekund planowania zostało (wspólny zegar)
    public float PozostaloPlanowania { get { return trwaWalka.Value ? 0f : Mathf.Max(0f, (float)(koniecPlanowania.Value - Czas)); } }

    void Awake()
    {
        Instancja = this;
        gracze = new NetworkList<GraczSieci>();
    }

    public override void OnNetworkSpawn()
    {
        gracze.OnListChanged += _ => { if (Zmiana != null) Zmiana(); };
        etap.OnValueChanged += (a, b) => { if (Zmiana != null) Zmiana(); };
        runda.OnValueChanged += (a, b) => { if (Zmiana != null) Zmiana(); };
        Walka.WalkaZakonczona += PoMojejWalce;
        nm = NetworkManager;
        if (IsServer)
            nm.OnClientDisconnectCallback += Rozlaczony;
        else
            nm.OnClientStopped += PolaczenieUtracone;

        // scena w trybie meczu: bez panelu Debug i przeciwników postawionych do testów
        PanelPostaci panel = FindAnyObjectByType<PanelPostaci>(FindObjectsInactive.Include);
        if (panel != null)
        {
            pionek = panel.pionek;
            panel.enabled = false;
        }
        foreach (TestoweJednostki t in FindObjectsByType<TestoweJednostki>(FindObjectsSortMode.None))
            t.enabled = false;
        UstawPrzeciwnikow();
        if (FindAnyObjectByType<PasekGraczy>() == null)
            new GameObject("Pasek_Graczy").AddComponent<PasekGraczy>();
        if (Gra.Instancja != null && Gra.Instancja.GetComponent<LupPrzeciwnikow>() == null)
            Gra.Instancja.gameObject.AddComponent<LupPrzeciwnikow>();
        ekranKonca = new GameObject("Ekran_Konca_Sieci").AddComponent<EkranKoncaSieci>();
        PodgladPlanszy.Wyczysc();
        Rywal = "";

        string nick = PolaczenieSieciowe.Instancja != null && Unity.Services.Authentication.AuthenticationService.Instance.IsSignedIn
            ? PolaczenieSieciowe.Nick(Unity.Services.Authentication.AuthenticationService.Instance.PlayerName) : "Gracz";
        // sędzia: życie na start ustawione, zanim zgłosi się ktokolwiek (także on sam)
        if (IsServer && Gra.Instancja != null)
            maksZycia.Value = Gra.Instancja.Ustawienia.zycieNaStart;
        ZglosSieRpc(nick, PolaczenieSieciowe.MojeId);
        if (IsServer)
            NowePlanowanie();
        // późne wejście (powrót): etap i runda od sędziego
        if (!IsServer && Gra.Instancja != null)
            Gra.Instancja.UstawRunde(etap.Value, runda.Value);
        // zapamiętaj pokój - można wrócić po rozłączeniu
        if (PolaczenieSieciowe.Instancja != null && PolaczenieSieciowe.Instancja.Sesja != null)
            PolaczenieSieciowe.ZapamietajPowrot(PolaczenieSieciowe.Instancja.Sesja.Code);
    }

    public override void OnNetworkDespawn()
    {
        Walka.WalkaZakonczona -= PoMojejWalce;
    }

    public override void OnDestroy()
    {
        if (nm != null)
        {
            nm.OnClientDisconnectCallback -= Rozlaczony;
            nm.OnClientStopped -= PolaczenieUtracone;
        }
        if (Instancja == this)
            Instancja = null;
        base.OnDestroy();
    }

    // ---------- gracze ----------

    [Rpc(SendTo.Server)]
    void ZglosSieRpc(FixedString64Bytes nick, FixedString128Bytes pid, RpcParams p = default)
    {
        ulong kto = p.Receive.SenderClientId;
        string id = pid.ToString();
        // powrót rozłączonego gracza (to samo konto)
        if (!string.IsNullOrEmpty(id))
            foreach (KeyValuePair<ulong, string> kv in idGracza)
                if (kv.Value == id && kv.Key != kto && rozlaczeni.Contains(kv.Key))
                {
                    Przywroc(kv.Key, kto);
                    return;
                }
        idGracza[kto] = id;
        // ten sam nick u dwóch graczy - drugi dostaje numer ("Ola (2)")
        string baza = nick.ToString(), unikalny = baza;
        for (int n = 2; NickZajety(unikalny, kto); n++)
            unikalny = baza + " (" + n + ")";
        if (unikalny.Length > 30)
            unikalny = unikalny.Substring(0, 30);
        nick = unikalny;
        for (int i = 0; i < gracze.Count; i++)
            if (gracze[i].klient == kto)
            {
                GraczSieci g = gracze[i];
                g.nick = nick;
                gracze[i] = g;
                return;
            }
        Gra gra = Gra.Instancja;
        StanGracza st = new StanGracza(nick.ToString(), Strona.Gracz, gra != null ? gra.zlotoNaStart : 5, maksZycia.Value, gra != null ? gra.miejscWSklepie : 4);
        stany[kto] = st;
        gracze.Add(new GraczSieci { klient = kto, nick = nick, zycie = st.zycie, poziom = st.poziom, zloto = st.zloto });
        if (gra != null)
        {
            gra.PrzygotujPule();
            gra.Losuj(st);
        }
        PchnijStan(kto);
    }

    bool NickZajety(string nick, ulong pomin)
    {
        for (int i = 0; i < gracze.Count; i++)
            if (gracze[i].klient != pomin && gracze[i].nick.ToString() == nick)
                return true;
        return false;
    }

    StanGracza Stan(ulong kto)
    {
        StanGracza st;
        return stany.TryGetValue(kto, out st) ? st : null;
    }

    // stan gracza do niego (złoto, poziom, PD, seria, życie, sklep) i do wspólnej listy
    void PchnijStan(ulong kto)
    {
        StanGracza st = Stan(kto);
        if (st == null)
            return;
        string[] sklep = new string[st.sklep.Length];
        for (int i = 0; i < sklep.Length; i++)
            sklep[i] = st.sklep[i] != null ? st.sklep[i].name : "";
        if (!rozlaczeni.Contains(kto))
            StanDlaRpc(st.zloto, st.poziom, st.pd, st.seria, st.zycie, string.Join("|", sklep), RpcTarget.Single(kto, RpcTargetUse.Temp));
        int i2 = Indeks(kto);
        if (i2 >= 0)
        {
            GraczSieci g = gracze[i2];
            g.zycie = st.zycie;
            g.poziom = st.poziom;
            g.zloto = st.zloto;
            g.seria = st.seria;
            gracze[i2] = g;
        }
    }

    [Rpc(SendTo.SpecifiedInParams)]
    void StanDlaRpc(int zloto, int poziom, int pd, int seria, int zycie, string sklep, RpcParams p)
    {
        if (Gra.Instancja != null)
            Gra.Instancja.UstawZSieci(zloto, poziom, pd, seria, zycie, sklep.Split('|'));
    }

    // ---------- sklep (prośby do sędziego) ----------

    public void ProsbaKup(int miejsce) { KupRpc(miejsce); }
    public void ProsbaSprzedaj(string prefab, int gwiazdki) { SprzedajRpc(prefab, gwiazdki); }
    public void ProsbaPD() { KupPDRpc(); }
    public void ProsbaOdswiez() { OdswiezRpc(); }

    [Rpc(SendTo.Server)]
    void KupRpc(int miejsce, RpcParams p = default)
    {
        ulong kto = p.Receive.SenderClientId;
        StanGracza st = Stan(kto);
        if (st == null || st.Odpadl || Gra.Instancja == null)
            return;
        GameObject pf = Gra.Instancja.WezZeSklepu(st, miejsce);
        if (pf != null)
            KupionoRpc(pf.name, RpcTarget.Single(kto, RpcTargetUse.Temp));
        PchnijStan(kto);
    }

    [Rpc(SendTo.SpecifiedInParams)]
    void KupionoRpc(string prefab, RpcParams p)
    {
        if (Gra.Instancja != null)
            Gra.Instancja.PostawKupionego(prefab);
    }

    // sprzedaż: koszt × kopie (-1 za gwiazdki droższych), kopie wracają do wspólnej puli
    [Rpc(SendTo.Server)]
    void SprzedajRpc(string prefab, int gwiazdki, RpcParams p = default)
    {
        ulong kto = p.Receive.SenderClientId;
        StanGracza st = Stan(kto);
        Gra gra = Gra.Instancja;
        if (st == null || gra == null)
            return;
        GameObject pf = gra.pula.Find(x => x != null && x.name == prefab);
        if (pf == null)
            return;
        int kopie = gwiazdki == 1 ? 1 : gwiazdki == 2 ? 3 : 9;
        int koszt = Gra.Koszt(pf);
        st.zloto += koszt * kopie - (gwiazdki > 1 && koszt > 1 ? 1 : 0);
        gra.Zwroc(prefab, kopie);
        PchnijStan(kto);
    }

    // złoto z kul łupu (rundy z pionkami) - u sędziego
    public void ProsbaZloto(int ile) { ZlotoRpc(ile); }

    [Rpc(SendTo.Server)]
    void ZlotoRpc(int ile, RpcParams p = default)
    {
        StanGracza st = Stan(p.Receive.SenderClientId);
        if (st == null || st.Odpadl)
            return;
        st.zloto += Mathf.Clamp(ile, 0, 4);
        PchnijStan(p.Receive.SenderClientId);
    }

    [Rpc(SendTo.Server)]
    void KupPDRpc(RpcParams p = default)
    {
        ulong kto = p.Receive.SenderClientId;
        StanGracza st = Stan(kto);
        if (st == null || st.Odpadl || Gra.Instancja == null)
            return;
        Gra.Instancja.KupPD(st);
        PchnijStan(kto);
    }

    [Rpc(SendTo.Server)]
    void OdswiezRpc(RpcParams p = default)
    {
        ulong kto = p.Receive.SenderClientId;
        StanGracza st = Stan(kto);
        if (st == null || st.Odpadl || Gra.Instancja == null)
            return;
        Gra.Instancja.Odswiez(st);
        PchnijStan(kto);
    }

    public int Indeks(ulong klient)
    {
        for (int i = 0; i < gracze.Count; i++)
            if (gracze[i].klient == klient)
                return i;
        return -1;
    }

    void Update()
    {
        if (!IsSpawned)
            return;
        NadawajPodglad();
        WysylajKopie();
        PilnujPionkow();
        if (!IsServer || koniecMeczu.Value)
            return;
        // sędzia: koniec planowania -> walka u wszystkich; po walkach wszystkich (i krótkiej przerwie) -> nowa runda
        if (!trwaWalka.Value && Czas >= koniecPlanowania.Value)
        {
            trwaWalka.Value = true;
            for (int i = 0; i < gracze.Count; i++)
            {
                GraczSieci g = gracze[i];
                StanGracza st = Stan(g.klient);
                g.poWalce = st == null || st.Odpadl || rozlaczeni.Contains(g.klient);   // odpadli i rozłączeni nie walczą sami
                g.rywal = default;
                g.wynik = 0;
                gracze[i] = g;
            }
            koniecPrzerwy = -1;
            koniecWalkiMaks = Czas + MaksCzasWalki;
            raporty.Clear();
            rozliczeni.Clear();
            obserwatorzy.Clear();
            KoniecObserwacjiRpc();
            goscWalki.Clear();
            gospodarzGoscia.Clear();
            zaRozlaczonego.Clear();
            Gra gra = Gra.Instancja;
            if (gra != null && gra.RundaPvE)
            {
                for (int i = 0; i < gracze.Count; i++)
                    UstawRywala(gracze[i].klient, "trening");
                StartWalkiRpc(Los.NoweZiarno());   // pionki: każdy u siebie, to samo ziarno
            }
            else
            {
                zdjecia.Clear();
                koniecZdjec = Czas + CzekanieNaZdjecia;
                ZrobZdjecieRpc();
            }
        }
        else if (trwaWalka.Value && koniecZdjec > 0)
        {
            // zdjęcia plansz: wszyscy żywi przysłali albo minął czas -> pary i walki
            bool komplet = true;
            foreach (ulong k in Zywi())
                if (!zdjecia.ContainsKey(k) && !rozlaczeni.Contains(k))
                    komplet = false;
            if (komplet || Czas >= koniecZdjec)
            {
                koniecZdjec = -1;
                koniecWalkiMaks = Czas + MaksCzasWalki;
                Paruj();
            }
        }
        else if (trwaWalka.Value)
        {
            // zabezpieczenie: ktoś nie zgłosił końca walki (rozłączenie, zawieszenie) - liczymy go jako skończonego
            if (koniecWalkiMaks > 0 && Czas >= koniecWalkiMaks)
                for (int i = 0; i < gracze.Count; i++)
                    if (!gracze[i].poWalce)
                    {
                        GraczSieci g = gracze[i];
                        g.poWalce = true;
                        gracze[i] = g;
                    }
            bool wszyscy = gracze.Count > 0;
            for (int i = 0; i < gracze.Count; i++)
                if (!gracze[i].poWalce)
                    wszyscy = false;
            if (wszyscy && koniecPrzerwy < 0)
                koniecPrzerwy = Czas + PrzerwaPoWalce;
            if (koniecPrzerwy > 0 && Czas >= koniecPrzerwy)
                NastepnaRunda();
        }
    }

    // ---------- walki z graczami ----------

    List<ulong> Zywi()
    {
        List<ulong> l = new List<ulong>();
        for (int i = 0; i < gracze.Count; i++)
        {
            StanGracza st = Stan(gracze[i].klient);
            if (st != null && !st.Odpadl)
                l.Add(gracze[i].klient);
        }
        return l;
    }

    string Nick(ulong kto)
    {
        int i = Indeks(kto);
        return i >= 0 ? gracze[i].nick.ToString() : "?";
    }

    [Rpc(SendTo.ClientsAndHost)]
    void ZrobZdjecieRpc()
    {
        podgladKogo = Nikt;
        PodgladPlanszy.Zakoncz();   // do walki idzie zawsze moja drużyna
        Gra gra = Gra.Instancja;
        if (gra != null)
            gra.DopelnijDruzyne();  // puste miejsca - bohaterowie z ławki
        SkladGracza s = SkladGracza.Zapisz(Strona.Gracz, false, gra != null ? gra.Poziom : 1);
        ZdjecieRpc(s.DoJson());
    }

    [Rpc(SendTo.Server)]
    void ZdjecieRpc(string json, RpcParams p = default)
    {
        if (koniecZdjec > 0)
            zdjecia[p.Receive.SenderClientId] = json;
        ostatnieZdjecia[p.Receive.SenderClientId] = json;
    }

    // pary bez powtórki ostatniego rywala (o ile się da); nieparzyście - jeden z duchem
    void Paruj()
    {
        List<ulong> zywi = Zywi();
        System.Random los = new System.Random(Los.NoweZiarno());
        if (zywi.Count < 2)
        {
            for (int i = 0; i < gracze.Count; i++)
            {
                GraczSieci g = gracze[i];
                g.poWalce = true;
                gracze[i] = g;
            }
            return;
        }
        // duch: przy 3 graczach najzdrowszy (remis - losowo), inaczej losowy
        ulong zDuchem = 0;
        bool jestDuch = zywi.Count % 2 == 1;
        if (jestDuch)
        {
            List<ulong> kandydaci = new List<ulong>(zywi);
            if (zywi.Count == 3)
            {
                int maks = 0;
                foreach (ulong k in zywi)
                    maks = Mathf.Max(maks, Stan(k).zycie);
                kandydaci.RemoveAll(k => Stan(k).zycie != maks);
            }
            zDuchem = kandydaci[los.Next(kandydaci.Count)];
            zywi.Remove(zDuchem);
        }
        // najlepsze z kilku losowych ułożeń: najmniej par z ostatnim rywalem
        List<ulong> najlepsze = null;
        int najmniej = int.MaxValue;
        for (int proba = 0; proba < 30 && najmniej > 0; proba++)
        {
            List<ulong> u = new List<ulong>(zywi);
            for (int i = u.Count - 1; i > 0; i--)
            {
                int j = los.Next(i + 1);
                ulong t = u[i]; u[i] = u[j]; u[j] = t;
            }
            int powtorki = 0;
            for (int i = 0; i + 1 < u.Count; i += 2)
            {
                ulong o;
                if (ostatniRywal.TryGetValue(u[i], out o) && o == u[i + 1])
                    powtorki++;
            }
            if (powtorki < najmniej)
            {
                najmniej = powtorki;
                najlepsze = u;
            }
        }
        for (int i = 0; i + 1 < najlepsze.Count; i += 2)
        {
            ulong a = najlepsze[i], b = najlepsze[i + 1];
            ostatniRywal[a] = b;
            ostatniRywal[b] = a;
            string ja = Zdjecie(a), jb = Zdjecie(b);
            int ziarno = Los.NoweZiarno();
            bool ra = rozlaczeni.Contains(a), rb = rozlaczeni.Contains(b);
            if (ra && rb)
                continue;   // dwa duchy - bez walki
            if (ra || rb)
            {
                // z rozłączonym: walczy tylko obecny (na dole), plansza rozłączonego jako duch; wynik liczy się obu
                ulong obecny = ra ? b : a, nieobecny = ra ? a : b;
                zaRozlaczonego[obecny] = nieobecny;
                UstawRywala(obecny, Nick(nieobecny) + " (duch)");
                UstawRywala(nieobecny, Nick(obecny));
                WalkaRpc(Zdjecie(obecny), Zdjecie(nieobecny), ziarno, false, Nick(nieobecny), true, RpcTarget.Single(obecny, RpcTargetUse.Temp));
                continue;
            }
            goscWalki[a] = b;
            gospodarzGoscia[b] = a;
            UstawRywala(a, Nick(b));
            UstawRywala(b, Nick(a));
            WalkaRpc(ja, jb, ziarno, false, Nick(b), false, RpcTarget.Single(a, RpcTargetUse.Temp));
            WalkaRpc(ja, jb, ziarno, true, Nick(a), false, RpcTarget.Single(b, RpcTargetUse.Temp));
        }
        if (jestDuch)
        {
            // duch: plansza innego gracza (nie zeszłego rywala, jeśli się da); jego właściciel o niczym nie wie
            List<ulong> inni = Zywi();
            inni.Remove(zDuchem);
            ulong o;
            if (inni.Count > 1 && ostatniRywal.TryGetValue(zDuchem, out o))
                inni.Remove(o);
            ulong duch = inni[los.Next(inni.Count)];
            ostatniRywal[zDuchem] = duch;
            UstawRywala(zDuchem, Nick(duch) + " (duch)");
            if (!rozlaczeni.Contains(zDuchem))
                WalkaRpc(Zdjecie(zDuchem), Zdjecie(duch), Los.NoweZiarno(), false, Nick(duch), true, RpcTarget.Single(zDuchem, RpcTargetUse.Temp));
        }
    }

    string Zdjecie(ulong kto)
    {
        string j;
        if (zdjecia.TryGetValue(kto, out j) || ostatnieZdjecia.TryGetValue(kto, out j))
            return j;
        return new SkladGracza().DoJson();
    }

    [Rpc(SendTo.SpecifiedInParams)]
    void WalkaRpc(string gospodarz, string gosc, int ziarno, bool jestemGosciem, string rywal, bool duch, RpcParams p)
    {
        // poprzednia runda u mnie niedomknięta - domykam ją teraz (zamiast odpuszczać walkę)
        DomknijRunde();
        Walka w = Walka.Instancja;
        if (w == null || w.Faza != FazaRundy.Planowanie)
        {
            NieWalczylemRpc();   // nadal nie mogę walczyć - nie blokuj rundy
            return;
        }
        Rywal = rywal;
        RywalToDuch = duch;
        Komunikat("Walczysz z: <color=#FFD54F>" + rywal + "</color>" + (duch ? "  (duch)" : ""));
        Pojedynek.UsunWszystkichPrzeciwnikow();
        w.ZacznijWalkeZeZdjec(SkladGracza.ZJson(gospodarz), SkladGracza.ZJson(gosc), ziarno, jestemGosciem);
    }

    [Rpc(SendTo.Server)]
    void NieWalczylemRpc(RpcParams p = default)
    {
        int i = Indeks(p.Receive.SenderClientId);
        if (i < 0)
            return;
        GraczSieci g = gracze[i];
        g.poWalce = true;
        gracze[i] = g;
    }

    // napis na środku ekranu przez chwilę ("Walczysz z: ...", stypendium, ktoś odpadł)
    public void Komunikat(string tekst)
    {
        napis = tekst;
        napisOd = Time.unscaledTime;
    }

    void OnGUI()
    {
        if (!IsSpawned || MenuPauzy.Otwarte)
            return;
        // podgląd cudzej planszy - stały napis u góry
        if (PodgladPlanszy.Aktywny)
        {
            GUIStyle p = new GUIStyle(GUI.skin.label);
            p.fontSize = Mathf.RoundToInt(Screen.height * 0.026f);
            p.fontStyle = FontStyle.Bold;
            p.alignment = TextAnchor.MiddleCenter;
            p.richText = true;
            Rect rp = new Rect(0, Screen.height * 0.1f, Screen.width, Screen.height * 0.05f);
            GUI.Label(rp, "Oglądasz teraz: <color=#FFD54F>" + PodgladPlanszy.Czyja + "</color>", p);
        }
        float t = Time.unscaledTime - napisOd;
        if (t > 2.6f || string.IsNullOrEmpty(napis))
            return;
        float alfa = Mathf.Clamp01(t / 0.25f) * Mathf.Clamp01((2.6f - t) / 0.5f);
        GUIStyle styl = new GUIStyle(GUI.skin.label);
        styl.fontSize = Mathf.RoundToInt(Screen.height * 0.05f);
        styl.fontStyle = FontStyle.Bold;
        styl.alignment = TextAnchor.MiddleCenter;
        styl.richText = true;
        Rect r = new Rect(0, Screen.height * 0.3f, Screen.width, Screen.height * 0.1f);
        GUIStyle cien = new GUIStyle(styl);
        cien.richText = false;
        cien.normal.textColor = new Color(0, 0, 0, 0.8f * alfa);
        styl.normal.textColor = new Color(1, 1, 1, alfa);
        GUI.color = new Color(1, 1, 1, alfa);
        GUI.Label(new Rect(r.x + 3, r.y + 3, r.width, r.height), System.Text.RegularExpressions.Regex.Replace(napis, "<.*?>", ""), cien);
        GUI.Label(r, napis, styl);
        GUI.color = Color.white;
    }

    // ---------- podgląd plansz ----------

    // klik w ikonkę gracza / klawisz 1-4 (PasekGraczy): moja - powrót, inny - podgląd jego planszy na żywo
    public void ProsbaPodglad(ulong kto)
    {
        Walka w = Walka.Instancja;
        if (kto == NetworkManager.LocalClientId)
        {
            ZakonczPodglad();
            return;
        }
        if (w == null || w.Faza != FazaRundy.Planowanie || trwaWalka.Value)
        {
            Komunikat("Podgląd planszy - w planowaniu (teraz trwa walka)");
            return;
        }
        podgladKogo = kto;
        PodgladRpc(kto);
    }

    public void ZakonczPodglad()
    {
        bool bylo = podgladKogo != Nikt;
        podgladKogo = Nikt;
        PodgladPlanszy.Zakoncz();
        if (bylo && IsSpawned)
            KoniecPodgladuRpc();
    }

    public ulong PodgladKogo { get { return podgladKogo; } }

    [Rpc(SendTo.Server)]
    void PodgladRpc(ulong kto, RpcParams p = default)
    {
        ulong widz = p.Receive.SenderClientId;
        if (Indeks(kto) < 0)
            return;
        OdepnijWidza(widz);
        if (rozlaczeni.Contains(kto))
        {
            PokazPodgladRpc(Zdjecie(kto), Nick(kto) + " (rozłączony)", kto, RpcTarget.Single(widz, RpcTargetUse.Temp));
            return;
        }
        HashSet<ulong> w;
        if (!obserwatorzy.TryGetValue(kto, out w))
            obserwatorzy[kto] = w = new HashSet<ulong>();
        w.Add(widz);
        ObserwujRpc(true, RpcTarget.Single(kto, RpcTargetUse.Temp));
    }

    [Rpc(SendTo.Server)]
    void KoniecPodgladuRpc(RpcParams p = default)
    {
        OdepnijWidza(p.Receive.SenderClientId);
    }

    // sędzia: widz przestaje oglądać; nikt nie ogląda - gracz przestaje nadawać
    void OdepnijWidza(ulong widz)
    {
        foreach (KeyValuePair<ulong, HashSet<ulong>> kv in new List<KeyValuePair<ulong, HashSet<ulong>>>(obserwatorzy))
            if (kv.Value.Remove(widz) && kv.Value.Count == 0)
            {
                obserwatorzy.Remove(kv.Key);
                if (!rozlaczeni.Contains(kv.Key))
                    ObserwujRpc(false, RpcTarget.Single(kv.Key, RpcTargetUse.Temp));
            }
    }

    // u oglądanego: nadawaj moją planszę (od razu i przy każdej zmianie)
    [Rpc(SendTo.SpecifiedInParams)]
    void ObserwujRpc(bool tak, RpcParams p)
    {
        nadajePodglad = tak;
        wyslanaPlansza = "";
        nastepneNadanie = 0f;
    }

    [Rpc(SendTo.ClientsAndHost)]
    void KoniecObserwacjiRpc()
    {
        nadajePodglad = false;
        podgladKogo = Nikt;
        PodgladPlanszy.Zakoncz();
    }

    // co klatkę u oglądanego: zmiana planszy -> do sędziego (najwyżej 2 razy na sekundę)
    void NadawajPodglad()
    {
        if (!nadajePodglad || Time.unscaledTime < nastepneNadanie)
            return;
        nastepneNadanie = Time.unscaledTime + 0.5f;
        Gra gra = Gra.Instancja;
        Walka w = Walka.Instancja;
        if (gra == null || w == null || w.Faza != FazaRundy.Planowanie)
            return;
        // sam coś oglądam - moja drużyna jest zdjęta, wysyłam jej zapis
        string json = PodgladPlanszy.Aktywny ? PodgladPlanszy.MojaJson : SkladGracza.Zapisz(Strona.Gracz, true, gra.Poziom).DoJson();
        if (json == wyslanaPlansza)
            return;
        wyslanaPlansza = json;
        PlanszaRpc(json);
    }

    [Rpc(SendTo.Server)]
    void PlanszaRpc(string json, RpcParams p = default)
    {
        ulong kto = p.Receive.SenderClientId;
        HashSet<ulong> w;
        if (!obserwatorzy.TryGetValue(kto, out w))
            return;
        foreach (ulong widz in w)
            PokazPodgladRpc(json, Nick(kto), kto, RpcTarget.Single(widz, RpcTargetUse.Temp));
    }

    [Rpc(SendTo.SpecifiedInParams)]
    void PokazPodgladRpc(string json, string nick, ulong kto, RpcParams p)
    {
        if (kto != podgladKogo)
            return;   // w międzyczasie przełączyłem na kogoś innego
        PodgladPlanszy.Pokaz(json, nick);
    }

    // ---------- odpadanie, miejsca, koniec meczu ----------

    // sędzia po walkach: nowi odpadli dostają miejsca od końca; zwraca true, gdy mecz się skończył
    bool SprawdzOdpadnietych()
    {
        List<int> nowi = new List<int>();
        int zywych = 0;
        for (int i = 0; i < gracze.Count; i++)
        {
            StanGracza st = Stan(gracze[i].klient);
            if (gracze[i].miejsce > 0)
                continue;
            if (st == null || st.Odpadl)
                nowi.Add(i);
            else
                zywych++;
        }
        if (nowi.Count > 0)
        {
            // kilku naraz: lepsze (niższe) miejsce dla tego, kto ma więcej życia
            nowi.Sort((a, b) => Zycie(gracze[b].klient).CompareTo(Zycie(gracze[a].klient)));
            for (int n = 0; n < nowi.Count; n++)
            {
                GraczSieci g = gracze[nowi[n]];
                g.miejsce = zywych + 1 + n;
                gracze[nowi[n]] = g;
                OdpadlRpc(g.klient, g.nick.ToString(), g.miejsce, gracze.Count, zywych, zywych + nowi.Count > 2 && zywych == 2);
            }
        }
        if (zywych > 1)
            return false;
        // ostatni na placu (albo nikt - wtedy wygrywa ten z najlepszym miejscem)
        int wygrany = -1;
        for (int i = 0; i < gracze.Count; i++)
            if (gracze[i].miejsce == 0 || (zywych == 0 && gracze[i].miejsce == 1))
                wygrany = i;
        if (wygrany >= 0)
        {
            GraczSieci g = gracze[wygrany];
            g.miejsce = 1;
            gracze[wygrany] = g;
            koniecMeczu.Value = true;
            trwaWalka.Value = false;
            KoniecMeczuRpc(g.klient, g.nick.ToString(), gracze.Count);
        }
        return true;
    }

    int Zycie(ulong kto)
    {
        StanGracza st = Stan(kto);
        return st != null ? st.zycie : -999;
    }

    [Rpc(SendTo.ClientsAndHost)]
    void OdpadlRpc(ulong kto, string nick, int miejsce, int graczy, int zostalo, bool finalowa)
    {
        bool ja = kto == NetworkManager.LocalClientId;
        if (ja)
        {
            PolaczenieSieciowe.ZapomnijPowrot();
            PodgladPlanszy.Zakoncz();
            if (miejsce > 1)
            {
                if (ekranKonca != null)
                    ekranKonca.Pokaz(miejsce, graczy);
                Lektor.PowiedzTeraz(Lektor.Ma("Miejsce" + miejsce) ? "Miejsce" + miejsce : "Porazka");
            }
            return;
        }
        if (Gra.Instancja != null && Gra.Instancja.KoniecGry)
            return;   // sam już odpadłem
        Komunikat("<color=#FF8A80>" + nick + "</color> odpada - miejsce " + miejsce);
        if (finalowa && Lektor.Ma("Finalowa2"))
            Lektor.PowiedzTeraz("Finalowa2");
        else if (zostalo > 1)
            Lektor.PowiedzTeraz("KtosOdpadl");
    }

    [Rpc(SendTo.ClientsAndHost)]
    void KoniecMeczuRpc(ulong kto, string nick, int graczy)
    {
        PolaczenieSieciowe.ZapomnijPowrot();
        PodgladPlanszy.Zakoncz();
        if (ekranKonca == null)
            return;
        if (kto == NetworkManager.LocalClientId)
        {
            ekranKonca.Pokaz(1, graczy);
            Lektor.PowiedzTeraz(Lektor.Ma("Prymus") ? "Prymus" : "Zwyciestwo");
        }
        else
            ekranKonca.Zwyciezca(nick);
    }

    // ---------- powrót po rozłączeniu ----------

    // sędzia: gracz 'stary' (rozłączony) wrócił jako 'nowy' - przepisanie stanu i oddanie mu drużyny
    void Przywroc(ulong stary, ulong nowy)
    {
        void Przenies<T>(Dictionary<ulong, T> d)
        {
            T v;
            if (d.TryGetValue(stary, out v))
            {
                d.Remove(stary);
                d[nowy] = v;
            }
        }
        Przenies(stany);
        Przenies(ostatnieZdjecia);
        Przenies(kopie);
        Przenies(kopieEkw);
        Przenies(idGracza);
        Przenies(ostatniRywal);
        foreach (ulong k in new List<ulong>(ostatniRywal.Keys))
            if (ostatniRywal[k] == stary)
                ostatniRywal[k] = nowy;
        rozlaczeni.Remove(stary);
        int i = Indeks(stary);
        if (i < 0)
            return;
        GraczSieci g = gracze[i];
        g.klient = nowy;
        g.rozlaczony = false;
        g.poWalce = trwaWalka.Value;   // walka tej rundy już idzie - dołączy od następnej
        gracze[i] = g;
        string kop, ekw;
        kopie.TryGetValue(nowy, out kop);
        kopieEkw.TryGetValue(nowy, out ekw);
        PrzywrocRpc(kop ?? "", ekw ?? "", etap.Value, runda.Value, RpcTarget.Single(nowy, RpcTargetUse.Temp));
        PchnijStan(nowy);
        PowrotRpc(g.nick.ToString());
    }

    [Rpc(SendTo.ClientsAndHost)]
    void PowrotRpc(string nick)
    {
        Komunikat("<color=#A5D6A7>" + nick + "</color> wrócił do gry");
    }

    [Rpc(SendTo.SpecifiedInParams)]
    void PrzywrocRpc(string druzyna, string ekwipunek, int e, int r, RpcParams p)
    {
        StartCoroutine(Przywracanie(druzyna, ekwipunek, e, r));
    }

    // u wracającego: poczekaj na scenę (Gra, Walka), postaw drużynę z kopii i oddaj ekwipunek
    System.Collections.IEnumerator Przywracanie(string druzyna, string ekwipunek, int e, int r)
    {
        while (Gra.Instancja == null || Walka.Instancja == null || Plansza.Instancja == null)
            yield return null;
        yield return null;
        Gra gra = Gra.Instancja;
        gra.PrzygotujPule();
        gra.UstawRunde(e, r);
        PodgladPlanszy.Wyczysc();
        if (!string.IsNullOrEmpty(druzyna))
        {
            PodgladPlanszy.UsunMojaDruzyne();
            SkladGracza.ZJson(druzyna).Postaw(Strona.Gracz, gra.pula, gra.rodzic);
        }
        gra.Ekwipunek.Clear();
        if (!string.IsNullOrEmpty(ekwipunek))
            foreach (string k in ekwipunek.Split(','))
            {
                int kod;
                if (int.TryParse(k, out kod))
                    gra.DodajPrzedmiot(new Przedmiot { a = (Skladnik)(kod / 100), b = kod % 100 - 1 });
            }
        Komunikat("Witaj z powrotem! Drużyna i ekwipunek przywrócone.");
    }

    // co sekundę u każdego: kopia drużyny (z ławką) i ekwipunku do sędziego, gdy się zmieniła (w planowaniu)
    void WysylajKopie()
    {
        if (Time.unscaledTime < nastepnaKopia)
            return;
        nastepnaKopia = Time.unscaledTime + 1f;
        Gra gra = Gra.Instancja;
        Walka w = Walka.Instancja;
        if (gra == null || w == null || w.Faza != FazaRundy.Planowanie || gra.KoniecGry)
            return;
        string druzyna = PodgladPlanszy.Aktywny ? PodgladPlanszy.MojaJson : SkladGracza.Zapisz(Strona.Gracz, true, gra.Poziom).DoJson();
        System.Text.StringBuilder ekw = new System.Text.StringBuilder();
        foreach (Przedmiot pr in gra.Ekwipunek)
            ekw.Append(ekw.Length > 0 ? "," : "").Append((int)pr.a * 100 + pr.b + 1);
        string razem = druzyna + "#" + ekw;
        if (razem == wyslanaKopia)
            return;
        wyslanaKopia = razem;
        KopiaRpc(druzyna, ekw.ToString());
    }

    [Rpc(SendTo.Server)]
    void KopiaRpc(string druzyna, string ekwipunek, RpcParams p = default)
    {
        kopie[p.Receive.SenderClientId] = druzyna;
        kopieEkw[p.Receive.SenderClientId] = ekwipunek;
    }

    // ---------- rozłączenia ----------

    // sędzia: gracz wyszedł albo stracił połączenie - zostaje duchem (ostatnia plansza), nie blokuje rundy
    void Rozlaczony(ulong kto)
    {
        if (kto == NetworkManager.ServerClientId || !IsSpawned)
            return;
        int i = Indeks(kto);
        if (i < 0 || rozlaczeni.Contains(kto))
            return;
        rozlaczeni.Add(kto);
        GraczSieci g = gracze[i];
        g.rozlaczony = true;
        g.poWalce = true;
        gracze[i] = g;
        if (!koniecMeczu.Value)
            RozlaczonyRpc(g.nick.ToString(), g.miejsce > 0);
    }

    [Rpc(SendTo.ClientsAndHost)]
    void RozlaczonyRpc(string nick, bool juzOdpadl)
    {
        Komunikat("<color=#FF8A80>" + nick + "</color> " + (juzOdpadl ? "wyszedł z meczu" : "się rozłączył - gra za niego duch"));
        Lektor.PowiedzTeraz("Rozlaczony");
    }

    // klient: zerwane połączenie z gospodarzem (wyszedł, zamknął grę, sieć) - mecz przerwany
    void PolaczenieUtracone(bool bylemGospodarzem)
    {
        if (PolaczenieSieciowe.Wychodze || koniecMeczu.Value)
            return;
        PolaczenieSieciowe.ZapomnijPowrot();
        PodgladPlanszy.Wyczysc();
        if (Walka.Instancja != null)
            Walka.Instancja.enabled = false;
        if (ekranKonca != null)
            ekranKonca.Rozlaczono();
        Lektor.PowiedzTeraz("Rozlaczony");
    }

    // ---------- stypendium socjalne ----------

    // sędzia po rundzie z pionkami (od etapu 2): najmniej życia (remis - wszyscy z najmniejszym; gdy wszyscy
    // równo - nikt) dostaje składnik albo złoto
    void Stypendium()
    {
        List<ulong> zywi = Zywi();
        if (zywi.Count < 2)
            return;
        int min = int.MaxValue, max = int.MinValue;
        foreach (ulong k in zywi)
        {
            min = Mathf.Min(min, Stan(k).zycie);
            max = Mathf.Max(max, Stan(k).zycie);
        }
        if (min == max)
            return;
        foreach (ulong k in zywi)
            if (Stan(k).zycie == min && !rozlaczeni.Contains(k))
                StypendiumRpc(RpcTarget.Single(k, RpcTargetUse.Temp));
    }

    [Rpc(SendTo.SpecifiedInParams)]
    void StypendiumRpc(RpcParams p)
    {
        Gra gra = Gra.Instancja;
        if (gra == null || gra.KoniecGry)
            return;
        // drugi wybór w panelu na start etapu (WyborEtapu); bez panelu - składnik od razu (pełny ekwipunek - 3 zł)
        WyborEtapu w = gra.GetComponent<WyborEtapu>();
        if (w != null && w.DodajStypendium())
        {
            Komunikat("Stypendium socjalne: <color=#FFD54F>wybierasz dwa składniki</color>");
            return;
        }
        Skladnik s = (Skladnik)UnityEngine.Random.Range(0, 8);
        if (gra.DodajPrzedmiot(new Przedmiot(s)))
            Komunikat("Stypendium socjalne: <color=#FFD54F>+1 składnik</color>");
        else
        {
            ProsbaZloto(3);
            Komunikat("Stypendium socjalne: <color=#FFD54F>+3 złota</color>");
        }
    }

    // ---------- rundy ----------

    void NowePlanowanie()
    {
        trwaWalka.Value = false;
        koniecPlanowania.Value = Czas + CzasPlanowania;
    }

    void NastepnaRunda()
    {
        koniecPrzerwy = -1;
        koniecWalkiMaks = -1;
        Gra gra = Gra.Instancja;
        bool bylyPionki = gra != null && gra.RundaPvE && etap.Value >= 2;
        RozliczZaleglych();
        if (SprawdzOdpadnietych())
            return;
        int e = etap.Value, r = runda.Value + 1;
        if (r > (gra != null ? gra.RundWEtapie(e) : 6))
        {
            e++;
            r = 1;
        }
        etap.Value = e;
        runda.Value = r;
        NowaRundaRpc(e, r);
        if (gra != null)
            foreach (KeyValuePair<ulong, StanGracza> kv in stany)
                if (!kv.Value.Odpadl)
                    gra.Losuj(kv.Value);
        foreach (ulong kto in new List<ulong>(stany.Keys))
            PchnijStan(kto);
        if (bylyPionki)
            Stypendium();
        NowePlanowanie();
    }

    [Rpc(SendTo.ClientsAndHost)]
    void StartWalkiRpc(int ziarno)
    {
        if (Gra.Instancja != null && Gra.Instancja.KoniecGry)
        {
            ZakonczPodglad();
            return;   // odpadłem - tylko oglądam
        }
        StartCoroutine(StartWalkiZPionkami(ziarno));
    }

    // przed walką: koniec podglądu i domknięcie poprzedniej rundy, jeśli u mnie się nie domknęła;
    // jednostki postawione na nowo (po podglądzie) potrzebują jednej klatki na Start
    System.Collections.IEnumerator StartWalkiZPionkami(int ziarno)
    {
        bool czekaj = DomknijRunde();
        // pionki muszą stać (nowa runda mogła się dopiero domknąć)
        bool sa = false;
        foreach (JednostkaBojowa j in JednostkaBojowa.Wszystkie)
            if (j.Druzyna == Strona.Przeciwnik && j.Jednostka.Pole != null && !j.Jednostka.Pole.NaLawce)
                sa = true;
        if (!sa)
        {
            Gra gra = Gra.Instancja;
            if (gra != null && (gra.Etap != etap.Value || gra.Runda != runda.Value))
                gra.UstawRunde(etap.Value, runda.Value);
            UstawPrzeciwnikow();
            czekaj = true;
        }
        if (czekaj)
            yield return null;
        Walka w = Walka.Instancja;
        if (w != null && w.Faza == FazaRundy.Planowanie)
            w.ZacznijWalke(ziarno);
    }

    // podgląd zamknięty, walka/wynik z poprzedniej rundy domknięte; true - coś się zmieniło na planszy
    bool DomknijRunde()
    {
        bool zmiana = PodgladPlanszy.Aktywny;
        podgladKogo = Nikt;
        PodgladPlanszy.Zakoncz();
        Walka w = Walka.Instancja;
        if (w == null)
            return zmiana;
        if (w.Faza == FazaRundy.Walka)
            w.PrzerwijWalke();
        if (w.Faza == FazaRundy.Koniec)
        {
            w.NowaRunda();
            zmiana = true;
        }
        return zmiana;
    }

    [Rpc(SendTo.ClientsAndHost)]
    void NowaRundaRpc(int e, int r)
    {
        // walka u mnie jeszcze trwa (zawieszona albo wolniejsza) - kończę ją, żeby była nowa runda z planowaniem
        DomknijRunde();
        if (Gra.Instancja != null)
            Gra.Instancja.UstawRunde(e, r);
        Rywal = "";
        RywalToDuch = false;
        UstawPrzeciwnikow();
    }

    // moja walka się skończyła - zgłoś sędziemu (wynik, żywi po obu stronach, Prezes obu, skrót stanu)
    void PoMojejWalce(bool wygrana)
    {
        Gra gra = Gra.Instancja;
        Walka w = Walka.Instancja;
        if (!IsSpawned || gra == null || w == null)
            return;
        SkonczylemRpc(gra.Etap * 100 + gra.Runda, w.WynikWalki, w.ZywiMoi, w.ZywiRywala, gra.RundaPvE, CechyDruzyny.PoziomW(Walka.MojaStrona, Cecha.Prezes),
            CechyDruzyny.PoziomW(Walka.StronaRywala, Cecha.Prezes), w.SkrotKonca, w.KlatkiWalki);
    }

    // sędzia: walka pary liczy się raz - z raportu gospodarza walki (obaj gracze dostają wynik z niego).
    // Raport gościa służy do sprawdzenia zgodności; gdy gospodarz nie zgłosi (rozłączenie) - liczy się gość.
    [Rpc(SendTo.Server)]
    void SkonczylemRpc(int numerRundy, int wynik, int zywiMoi, int zywiRywala, bool pve, int prezes, int prezesRywala, int skrot, int klatki, RpcParams p = default)
    {
        ulong kto = p.Receive.SenderClientId;
        int i = Indeks(kto);
        if (i < 0 || gracze[i].poWalce || !trwaWalka.Value)
            return;
        // spóźniony raport z poprzedniej rundy (walka domknięta u gracza dopiero po ogłoszeniu nowej) - pomijamy
        if (numerRundy != etap.Value * 100 + runda.Value)
            return;
        Raport r = new Raport { wynik = wynik, zywiMoi = zywiMoi, zywiRywala = zywiRywala, pve = pve, prezes = prezes, prezesRywala = prezesRywala, skrot = skrot, klatki = klatki };
        raporty[kto] = r;
        GraczSieci g = gracze[i];
        g.poWalce = true;
        gracze[i] = g;
        ulong inny;
        if (!pve && goscWalki.TryGetValue(kto, out inny))
        {
            Rozlicz(kto, r, inny, true);
            SprawdzZgodnosc(kto, inny);
        }
        else if (!pve && gospodarzGoscia.TryGetValue(kto, out inny))
            SprawdzZgodnosc(inny, kto);   // wynik przyjdzie (albo przyszedł) od gospodarza walki
        else if (!pve && zaRozlaczonego.TryGetValue(kto, out inny))
            Rozlicz(kto, r, inny, true);  // walka z planszą rozłączonego - on dostaje odwrotny wynik
        else
            Rozlicz(kto, r, 0, false);    // pionki albo duch (właściciel ducha nic nie traci)
    }

    // wynik dla gracza 'a' (z jego raportu) i - gdy jest - odwrotny dla jego rywala 'b'
    void Rozlicz(ulong a, Raport r, ulong b, bool zRywalem)
    {
        Gra gra = Gra.Instancja;
        if (gra == null)
            return;
        StanGracza sa = Stan(a);
        if (sa != null && rozliczeni.Add(a))
        {
            gra.Wynik(sa, r.wynik > 0, r.wynik > 0 ? 0 : gra.ObrazeniaPorazki(r.pve, r.zywiRywala), r.prezes, r.pve);
            UstawWynik(a, r.wynik);
            PchnijStan(a);
        }
        if (!zRywalem)
            return;
        StanGracza sb = Stan(b);
        if (sb != null && rozliczeni.Add(b))
        {
            gra.Wynik(sb, r.wynik < 0, r.wynik < 0 ? 0 : gra.ObrazeniaPorazki(r.pve, r.zywiMoi), r.prezesRywala, r.pve);
            UstawWynik(b, -r.wynik);
            PchnijStan(b);
        }
    }

    // gospodarz i gość tej samej walki: czy wyszło im to samo; gość z innym wynikiem dostaje oficjalny
    void SprawdzZgodnosc(ulong gospodarz, ulong gosc)
    {
        Raport rg, rk;
        if (!raporty.TryGetValue(gospodarz, out rg) || !raporty.TryGetValue(gosc, out rk))
            return;
        if (rg.skrot != rk.skrot || rg.klatki != rk.klatki)
        {
            Rozjazdy++;
            Debug.LogWarning("[Siec] ROZJAZD walki " + Nick(gospodarz) + " vs " + Nick(gosc) + ": klatki " + rg.klatki + "/" + rk.klatki +
                ", wynik " + rg.wynik + "/" + (-rk.wynik) + ", skrot " + rg.skrot + "/" + rk.skrot);
        }
        if (rk.wynik != -rg.wynik && !rozlaczeni.Contains(gosc))
            OficjalnyWynikRpc(-rg.wynik, RpcTarget.Single(gosc, RpcTargetUse.Temp));
    }

    [Rpc(SendTo.SpecifiedInParams)]
    void OficjalnyWynikRpc(int wynik, RpcParams p)
    {
        Komunikat("Wynik według gospodarza walki: <color=#FFD54F>" + (wynik > 0 ? "wygrana" : wynik < 0 ? "przegrana" : "remis") + "</color>");
    }

    void UstawRywala(ulong kto, string rywal)
    {
        int i = Indeks(kto);
        if (i < 0)
            return;
        GraczSieci g = gracze[i];
        g.rywal = rywal.Length > 28 ? rywal.Substring(0, 28) : rywal;   // FixedString64 - bajty UTF-8
        gracze[i] = g;
    }

    void UstawWynik(ulong kto, int wynik)
    {
        int i = Indeks(kto);
        if (i < 0)
            return;
        GraczSieci g = gracze[i];
        g.wynik = wynik > 0 ? 1 : wynik == 0 ? 2 : 3;
        gracze[i] = g;
    }

    // sędzia przed nową rundą: pary, w których gospodarz walki nie zgłosił wyniku - liczy się raport gościa
    void RozliczZaleglych()
    {
        foreach (KeyValuePair<ulong, ulong> para in goscWalki)
        {
            Raport rk;
            if (!rozliczeni.Contains(para.Key) && raporty.TryGetValue(para.Value, out rk))
                Rozlicz(para.Value, rk, para.Key, true);
        }
    }

    // u każdego: w planowaniu rundy z pionkami muszą stać pionki (gdyby ogłoszenie rundy przyszło w złej chwili)
    float nastepneSprawdzeniePionkow;
    void PilnujPionkow()
    {
        if (Time.unscaledTime < nastepneSprawdzeniePionkow)
            return;
        nastepneSprawdzeniePionkow = Time.unscaledTime + 0.5f;
        Gra gra = Gra.Instancja;
        Walka w = Walka.Instancja;
        if (gra == null || w == null || w.Faza != FazaRundy.Planowanie || !gra.RundaPvE || gra.KoniecGry || trwaWalka.Value)
            return;
        if (gra.Etap != etap.Value || gra.Runda != runda.Value)
            gra.UstawRunde(etap.Value, runda.Value);   // runda u mnie rozjechana z sędzią
        foreach (JednostkaBojowa j in JednostkaBojowa.Wszystkie)
            if (j.Druzyna == Strona.Przeciwnik && j.Jednostka.Pole != null && !j.Jednostka.Pole.NaLawce)
                return;
        Debug.LogWarning("[Siec] brak pionków w rundzie " + etap.Value + "-" + runda.Value + " - stawiam");
        UstawPrzeciwnikow();
    }

    // przeciwnicy na rundę: pionki w rundach PvE; w PvP nikt - rywal przychodzi ze zdjęciem na starcie walki
    void UstawPrzeciwnikow()
    {
        Gra gra = Gra.Instancja;
        if (gra == null || Walka.Instancja == null || Walka.Instancja.Faza != FazaRundy.Planowanie)
            return;
        Pojedynek.UsunWszystkichPrzeciwnikow();
        if (gra.RundaPvE)
        {
            if (pionek == null)
            {
                PanelPostaci panel = FindAnyObjectByType<PanelPostaci>(FindObjectsInactive.Include);
                pionek = panel != null ? panel.pionek : null;
            }
            int ile = Pojedynek.PostawPionki(gra, pionek).Count;
            Debug.Log("[Siec] pionki " + gra.Etap + "-" + gra.Runda + ": " + ile + (pionek == null ? " (BRAK prefabu pionka!)" : ""));
        }
    }
}
