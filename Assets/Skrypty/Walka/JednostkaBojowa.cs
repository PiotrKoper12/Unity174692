using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Walka jednostki w stylu TFT: szuka najbliższego wroga, podchodzi pole po polu
// aż ma go w zasięgu, atakuje w swoim tempie, dostaje obrażenia i ginie.
// Jednostki dystansowe rzucają pociskami (Pocisk).
[RequireComponent(typeof(Jednostka))]
public partial class JednostkaBojowa : MonoBehaviour
{
    // parametry animatora
    static readonly int ParamPredkosc = Animator.StringToHash("Predkosc");
    static readonly int ParamAtak = Animator.StringToHash("Atak");
    static readonly int ParamUlt = Animator.StringToHash("Ult");
    static readonly int ParamUltTrwa = Animator.StringToHash("UltTrwa");
    static readonly int ParamSzybkoscAtaku = Animator.StringToHash("SzybkoscAtaku");
    static readonly int ParamSmierc = Animator.StringToHash("Smierc");
    static readonly int ParamZwyciestwo = Animator.StringToHash("Zwyciestwo");
    static readonly int ParamReset = Animator.StringToHash("Reset");

    public static List<JednostkaBojowa> Wszystkie = new List<JednostkaBojowa>();

    public Statystyki statystyki;
    [Tooltip("Cel treningowy - nie chodzi i nie atakuje, tylko przyjmuje obrażenia")]
    public bool celTreningowy;
    // drużyna treningowa (runda treningowa od etapu 2): mnożnik zdrowia i obrażeń, np. 0.5 = o połowę słabsi
    public float mnoznikTreningu = 1f;
    // statystyki walki (zadane i przyjęte obrażenia w bieżącej / ostatniej walce)
    public float ZadaneWWalce { get; private set; }
    public float PrzyjeteWWalce { get; private set; }

    [Header("Atak dystansowy")]
    [Tooltip("Rzuca pociskami zamiast bić wręcz")]
    public bool dystansowy;
    [Tooltip("Skąd wylatuje pocisk (np. kość prawej dłoni)")]
    public Transform punktRzutu;
    [Tooltip("Długość animacji ataku w sekundach")]
    public float dlugoscAnimacjiAtaku = 1.47f;
    [Tooltip("Seria ciosów: cała animacja ataku gra się raz, a w tych momentach (0-1) pada po jednym zwykłym trafieniu")]
    public float[] momentyCiosow;
    [Tooltip("Moment wyrzutu / trafienia jako ułamek animacji ataku")]
    [Range(0f, 1f)] public float momentWyrzutu = 0.74f;
    public RodzajPocisku pocisk = RodzajPocisku.Kartka;
    public RodzajPocisku pociskSpecjalny = RodzajPocisku.ZloteX;

    [Header("Animacja ultimate")]
    [Tooltip("Ma osobną animację ulta (trigger Ult), inaczej ult gra animację ataku")]
    public bool osobnaAnimacjaUlta;
    public float dlugoscAnimacjiUlta = 2f;
    [Range(0f, 1f)] public float momentUlta = 0.5f;

    [Header("Przywołane (roboty Maliny)")]
    [Tooltip("Jednostka wystawiona w walce (robot) - po walce znika, nie liczy się do limitu na planszy")]
    public bool przywolany;
    [Tooltip("Kto steruje tym robotem - dostaje manę z jego trafień; jak zginie, robot po chwili się wyłącza")]
    public JednostkaBojowa operatorRobota;

    [Header("Wygląd")]
    public float wysokoscPaska = 2.0f;
    public float wysokoscCelowania = 0.9f;

    // dla postaci animowanych kodem (bez Animatora, np. Czeczek): nazwa zdarzenia i czas trwania
    // "Atak", "Ult", "Zwyciestwo", "Reset"
    public event System.Action<string, float> Animacja;

    public Jednostka Jednostka { get; private set; }
    // 1-3 gwiazdki (3 takie same łączą się w mocniejszą - Gra.SprawdzLaczenia)
    public int Gwiazdki { get; private set; }
    // statystyki z prefabu (statystyki = ich kopia przeliczona na gwiazdki i koszt)
    public Statystyki Bazowe { get; private set; }
    // przedmioty (maks. 3; składnik łączy się z innym składnikiem w gotowy) - bonusy dodane do statystyk
    public readonly List<Przedmiot> przedmioty = new List<Przedmiot>();
    int kosztDoMnoznikaGwiazdek = -1;
    public Strona Druzyna { get { return Jednostka.druzyna; } }
    public float Zdrowie { get; private set; }
    public float Mana { get; private set; }
    public float Tarcza { get; private set; }
    public int LiczbaAtakow { get; private set; }
    public bool Zyje { get { return Zdrowie > 0f; } }
    public bool Ogluszony { get { return Time.time < ogluszenieDo; } }
    public bool Wiruje { get { return Time.time < wirowanieDo; } }
    // zadymiony (ult Władka): wolniej atakuje i nie zbiera many
    public bool Zadymiony { get { return Time.time < zadymienieDo; } }
    public float SzybkoscAtaku { get { return statystyki.szybkoscAtaku * MnoznikSzybkosciPrzedmiotow * MnoznikSzybkosciCech * (Zadymiony ? spowolnienieAtaku : 1f) * (Time.time < przyspieszenieDo ? 1f + przyspieszenie : 1f) * (Spowolniony ? 1f - spowolnienie : 1f); } }
    // spowolniony (oberek Dominiki): wolniej chodzi i atakuje
    public bool Spowolniony { get { return Time.time < spowolnienieDo; } }
    // osłabiony (ult Michała): mniejszy pancerz i odporność na magię
    public bool Oslabiony { get { return Time.time < oslabienieDo; } }
    public float Pancerz { get { return (statystyki.pancerz * (Oslabiony ? 1f - oslabienieWartosc : 1f) + (Wzmocniony ? wzmocnienie : 0f) + ModyfikatorObrony(false)) * MnoznikObrony(false) * MnoznikObronyCech; } }
    public float OdpornoscNaMagie { get { return (statystyki.odpornoscNaMagie * (Oslabiony ? 1f - oslabienieWartosc : 1f) + (Wzmocniony ? wzmocnienie : 0f) + ModyfikatorObrony(true)) * MnoznikObrony(true) * MnoznikObronyCech; } }
    // wzmocniona obrona (ult Żakosia): więcej pancerza i odporności na magię
    public bool Wzmocniony { get { return Time.time < wzmocnienieDo; } }
    // wywołany do tablicy: atakuje tylko prowokującego, póki ten żyje
    public bool Sprowokowany { get { return prowokujacy != null && prowokujacy.Zyje && Time.time < prowokacjaDo && prowokujacy.Jednostka.Pole != null; } }
    // podrzucenie (szarża Czeczka): wysokość modelu i przechył do tyłu (-90 = leży na plecach)
    public float Podrzut { get; private set; }
    public float ObrotPodrzutu { get; private set; }
    public Vector3 PunktCelowania { get { return transform.position + Vector3.up * wysokoscCelowania; } }

    // ile many (0-1) - pełna = następny atak specjalny
    public float PostepSpecjalnego
    {
        get { return Mana / Mathf.Max(1f, statystyki.maksMana); }
    }

    Animator animator;
    JednostkaBojowa cel;
    float odliczanieAtaku;
    bool atakuje;
    Coroutine biezacyAtak;
    float ogluszenieDo, tarczaDo, wirowanieDo, zadymienieDo, oslabienieDo;
    float oslabienieWartosc;
    float przyspieszenieDo, przyspieszenie;
    float spowolnienieDo, spowolnienie;
    bool kijUrosl;            // Wojtek: do pierwszego ulta strzela z kija za 0
    float wzmocnienieDo, wzmocnienie;   // Żakoś: więcej pancerza i odporności na magię
    JednostkaBojowa prowokujacy;        // Czereśnia wywołał do tablicy - bijemy tylko jego
    float prowokacjaDo;
    float ochronaDo;          // osłona przed ultem (Szczypiorek) - blokuje jeden ult
    int klatkaBloku = -1;     // w klatce bloku blokujemy też efekty tego samego ulta
    GameObject banka;
    float wylaczenieDo = -1f;
    readonly List<JednostkaBojowa> roboty = new List<JednostkaBojowa>();
    float spowolnienieAtaku = 1f;
    bool ultTrwa;
    EfektOgluszenia gwiazdki;
    Coroutine lot;
    Transform modelDoPodrzutu;   // dziecko "Model" (bohaterowie) albo "Wyglad" (pionek); wózek Czeczka podrzuca sam (AnimacjaWozka)
    Vector3 pozycjaModelu;
    Quaternion obrotModelu;
    bool wPowietrzu;
    Pole poleStartowe;
    Quaternion obrotStartowy;
    Transform modelGwiazdek;
    Vector3 skalaModelu;
    float wysokoscPaskaBaza;

    void Awake()
    {
        Jednostka = GetComponent<Jednostka>();
        animator = GetComponentInChildren<Animator>();
        if (GetComponent<AnimacjaWozka>() == null)
        {
            modelDoPodrzutu = transform.Find("Model");
            if (modelDoPodrzutu == null)
                modelDoPodrzutu = transform.Find("Wyglad");
            if (modelDoPodrzutu == null && transform.childCount > 0)
                modelDoPodrzutu = transform.GetChild(0);
            if (modelDoPodrzutu != null)
            {
                pozycjaModelu = modelDoPodrzutu.localPosition;
                obrotModelu = modelDoPodrzutu.localRotation;
            }
        }
        modelGwiazdek = transform.Find("Model") ?? transform.Find("Wyglad");
        if (modelGwiazdek != null)
            skalaModelu = modelGwiazdek.localScale;
        wysokoscPaskaBaza = wysokoscPaska;
        // własna kopia statystyk (1★ z mnożnikiem kosztu)
        Gwiazdki = 1;
        if (statystyki != null)
        {
            Bazowe = statystyki;
            statystyki = Bazowe.ZGwiazdkami(1);
        }
        ZresetujStatystyki();
    }

    // nowe gwiazdki: statystyki, większy model, pełne zdrowie. kosztDoMnoznika - dla robota (koszt operatora)
    public void UstawGwiazdki(int ile, int kosztDoMnoznika = -1)
    {
        if (Bazowe == null)
            return;
        Gwiazdki = Mathf.Clamp(ile, 1, 3);
        kosztDoMnoznikaGwiazdek = kosztDoMnoznika;
        PrzeliczStatystyki();
        float powiekszenie = Gwiazdki == 1 ? 1f : Gwiazdki == 2 ? 1.1f : 1.2f;
        if (modelGwiazdek != null)
            modelGwiazdek.localScale = skalaModelu * powiekszenie;
        wysokoscPaska = wysokoscPaskaBaza * powiekszenie;
    }

    // statystyki od nowa: baza z gwiazdkami + przedmioty; poza walką pełne zdrowie i mana startowa
    void PrzeliczStatystyki()
    {
        Statystyki stara = statystyki;
        statystyki = Bazowe.ZGwiazdkami(Gwiazdki, kosztDoMnoznikaGwiazdek);
        Przedmioty.Zastosuj(statystyki, NoszonePrzedmioty());
        if (mnoznikTreningu != 1f)
        {
            statystyki.zdrowie *= mnoznikTreningu;
            statystyki.obrazenia *= mnoznikTreningu;
        }
        if (stara != null && stara != Bazowe)
            Destroy(stara);
        Zdrowie = statystyki.zdrowie;
        Mana = statystyki.manaNaStart;
    }

    // przedmiot da się dać naszemu bohaterowi (nie robotowi): jest wolne miejsce albo składnik połączy się
    // z niesparowanym składnikiem; w walce tylko temu z ławki
    public bool MozeDostacPrzedmiot(Przedmiot p)
    {
        if (Bazowe == null || przywolany || celTreningowy || Druzyna != Strona.Gracz || !Zyje)
            return false;
        bool walka = Walka.Instancja != null && Walka.Instancja.TrwaWalka;
        if (walka && Jednostka.Pole != null && !Jednostka.Pole.NaLawce)
            return false;
        // Dysk zajmuje wszystkie miejsca (co walkę daje swoje losowe przedmioty)
        if (przedmioty.Contains(Dysk))
            return false;
        return przedmioty.Count < Przedmioty.MaksNaJednostce || (!p.Zlozony && NiesparowanySkladnik() >= 0);
    }

    int NiesparowanySkladnik()
    {
        for (int i = 0; i < przedmioty.Count; i++)
            if (!przedmioty[i].Zlozony)
                return i;
        return -1;
    }

    // co powstanie, gdy dostanie ten składnik i ma już niesparowany (do podglądu przy przeciąganiu)
    public bool WynikPolaczenia(Przedmiot p, out Przedmiot wynik)
    {
        wynik = default(Przedmiot);
        int i = p.Zlozony || !MozeDostacPrzedmiot(p) ? -1 : NiesparowanySkladnik();
        if (i < 0)
            return false;
        wynik = new Przedmiot(przedmioty[i].a, p.a);
        return true;
    }

    public bool DajPrzedmiot(Przedmiot p)
    {
        if (!MozeDostacPrzedmiot(p))
            return false;
        int i = p.Zlozony ? -1 : NiesparowanySkladnik();
        if (i >= 0)
            przedmioty[i] = new Przedmiot(przedmioty[i].a, p.a);   // dwa składniki -> gotowy
        else
            przedmioty.Add(p);
        PrzeliczStatystyki();
        return true;
    }

    // przy łączeniu gwiazdek: przedmioty przechodzą na ulepszonego, co się nie zmieści - zwracamy
    public List<Przedmiot> ZabierzPrzedmioty()
    {
        List<Przedmiot> l = new List<Przedmiot>(przedmioty);
        przedmioty.Clear();
        if (Bazowe != null && l.Count > 0)
            PrzeliczStatystyki();
        return l;
    }

    void OnDestroy()
    {
        if (statystyki != null && statystyki != Bazowe)
            Destroy(statystyki);
    }

    void OnEnable() { Wszystkie.Add(this); }
    void OnDisable() { Wszystkie.Remove(this); }

    void Start()
    {
        Jednostka.predkosc = statystyki.predkoscRuchu;
        PasekZdrowia.Stworz(this);
    }

    void ZresetujStatystyki()
    {
        Zdrowie = statystyki.zdrowie;
        Mana = statystyki.manaNaStart;
        Tarcza = 0f;
        ogluszenieDo = 0f;
        wirowanieDo = 0f;
        zadymienieDo = 0f;
        oslabienieDo = 0f;
        spowolnienieDo = 0f;
        ochronaDo = 0f;
        kijUrosl = false;
        wzmocnienieDo = 0f;
        prowokujacy = null;
        Podrzut = 0f;
        ObrotPodrzutu = 0f;
        lot = null;
        LiczbaAtakow = 0;
        ZresetujPrzedmioty();
    }

    // ---------- przebieg rundy (wywołuje Walka) ----------

    public void PoczatekWalki()
    {
        ZadaneWWalce = PrzyjeteWWalce = 0f;
        poleStartowe = Jednostka.Pole;
        obrotStartowy = transform.rotation;
        odliczanieAtaku = 0.2f;
        cel = null;
        PrzedmiotyNaPoczatekWalki();
        // Malina od razu wystawia pierwszego robota (tylko z planszy, nie z ławki)
        if (statystyki.umiejetnosc == RodzajUmiejetnosci.Roboty && !przywolany && Jednostka.Pole != null && !Jednostka.Pole.NaLawce)
            PostawRobota();
    }

    public void KoniecWalki(bool wygrana)
    {
        StopAllCoroutines();
        atakuje = false;
        ogluszenieDo = 0f;
        wirowanieDo = 0f;
        zadymienieDo = 0f;
        oslabienieDo = 0f;
        UstawUltTrwa(false);
        if (wygrana && Zyje && Animacja != null)
            Animacja("Zwyciestwo", 0f);
        if (animator == null)
            return;
        animator.SetFloat(ParamPredkosc, 0f);
        if (wygrana && Zyje)
            animator.SetTrigger(ParamZwyciestwo);
    }

    // powrót do fazy planowania: pełne HP i stare pole
    public void PrzygotujDoPlanowania()
    {
        // roboty z walki znikają
        if (przywolany)
        {
            Jednostka.ZejdzZPola();
            Destroy(gameObject);
            return;
        }
        roboty.Clear();
        StopAllCoroutines();
        atakuje = false;
        biezacyAtak = null;
        cel = null;
        ultTrwa = false;
        PrzedmiotyPoWalce();
        ZresetujStatystyki();
        UsunGwiazdki();
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            r.enabled = true;
        transform.localScale = Vector3.one;
        if (Animacja != null)
            Animacja("Reset", 0f);

        if (poleStartowe != null)
        {
            Jednostka.ZejdzZPola();
            Pole pole = poleStartowe.Wolne ? poleStartowe : Plansza.Instancja.WolneMiejsceNaLawce(Druzyna);
            Jednostka.PostawNa(pole);
            Jednostka.UstawObrot(obrotStartowy);
        }
        if (animator != null)
        {
            animator.Rebind();
            animator.Update(0f);
        }
    }

    // ---------- myślenie co klatkę ----------

    void Update()
    {
        if (animator != null)
            animator.SetFloat(ParamPredkosc, Jednostka.WRuchu && !Jednostka.Odpychana ? 1f : 0f);
        Jednostka.predkosc = statystyki.predkoscRuchu * (Spowolniony ? 1f - spowolnienie : 1f);

        if (Tarcza > 0f && Time.time >= tarczaDo)
            Tarcza = 0f;
        PokazBanke(Zyje && Time.time < ochronaDo);
        if (ultTrwa && !Wiruje)
            UstawUltTrwa(false);
        bool ogluszony = Ogluszony && Zyje;
        if (ogluszony != (gwiazdki != null))
        {
            if (ogluszony)
                gwiazdki = EfektOgluszenia.Stworz(this);
            else
                UsunGwiazdki();
        }

        Walka walka = Walka.Instancja;
        if (walka == null || !walka.TrwaWalka || !Zyje || celTreningowy)
            return;
        if (Jednostka.Pole == null || Jednostka.Pole.NaLawce)
            return; // z ławki się nie walczy

        AktualizujPrzedmioty();
        if (!Zyje)
            return;

        odliczanieAtaku -= Time.deltaTime;

        // robot bez operatora: po 2 s się wyłącza
        if (przywolany && operatorRobota != null && !operatorRobota.Zyje)
        {
            if (wylaczenieDo < 0f)
                wylaczenieDo = Time.time + 2f;
            else if (Time.time >= wylaczenieDo)
            {
                EfektDymu.Wydech(PunktCelowania, Vector3.up, 1f);
                Zgin();
                return;
            }
        }

        // Malina nie chodzi i nie bije - patrzy na walkę, a z pełną maną robi ult (robot / naprawa)
        if (statystyki.umiejetnosc == RodzajUmiejetnosci.Roboty && !przywolany)
        {
            // bez żadnego robota mana ładuje się sama - nie zostaje bezużyteczna
            roboty.RemoveAll(r => r == null || !r.Zyje);
            if (roboty.Count == 0)
                DodajMane(statystyki.manaBezRobotow * Time.deltaTime);
            if (atakuje || ogluszony)
                return;
            JednostkaBojowa najblizszy = ZnajdzNajblizszegoWroga();
            if (najblizszy != null)
                Jednostka.ObrocW(najblizszy.transform.position);
            if (statystyki.maAtakSpecjalny && Mana >= statystyki.maksMana)
                biezacyAtak = StartCoroutine(UltRobotow());
            return;
        }

        if (atakuje || Jednostka.WRuchu || ogluszony)
            return;

        if (Wiruje)
        {
            Wiruj();
            return;
        }

        if (Sprowokowany)
            cel = prowokujacy;
        else if (cel == null || !cel.Zyje || cel.Jednostka.Pole == null || cel.Niewidzialny)
            cel = ZnajdzNajblizszegoWroga();
        else
        {
            // cel wyleciał poza zasięg (odrzut, przerzut...) - jak w TFT bierzemy najbliższego wroga
            int doCelu = Plansza.Instancja.Odleglosc(Jednostka.Pole, cel.Jednostka.Pole);
            if (doCelu < 0 || doCelu > statystyki.zasieg)
            {
                JednostkaBojowa najblizszy = ZnajdzNajblizszegoWroga();
                if (najblizszy != null)
                    cel = najblizszy;
            }
        }
        if (cel == null)
            return;

        int odl = Plansza.Instancja.Odleglosc(Jednostka.Pole, cel.Jednostka.Pole);
        if (odl >= 0 && odl <= statystyki.zasieg)
        {
            Jednostka.ObrocW(cel.transform.position);
            if (odliczanieAtaku <= 0f)
            {
                bool ult = statystyki.maAtakSpecjalny && Mana >= statystyki.maksMana;
                if (ult && statystyki.umiejetnosc == RodzajUmiejetnosci.Wirowanie)
                    ZacznijWirowanie();
                else if (ult && statystyki.umiejetnosc == RodzajUmiejetnosci.Szarza)
                    biezacyAtak = StartCoroutine(Szarzuj(cel));
                else if (ult && statystyki.umiejetnosc == RodzajUmiejetnosci.Biesiada)
                    biezacyAtak = StartCoroutine(Biesiada());
                else if (ult && statystyki.umiejetnosc == RodzajUmiejetnosci.Buch)
                    biezacyAtak = StartCoroutine(Buch(cel));
                else if (ult && statystyki.umiejetnosc == RodzajUmiejetnosci.Laser)
                    biezacyAtak = StartCoroutine(Laser(cel));
                else if (ult && statystyki.umiejetnosc == RodzajUmiejetnosci.LejcieGo)
                    biezacyAtak = StartCoroutine(LejcieGo(cel));
                else if (ult && statystyki.umiejetnosc == RodzajUmiejetnosci.Strzal)
                    biezacyAtak = StartCoroutine(Strzal(cel));
                else if (ult && statystyki.umiejetnosc == RodzajUmiejetnosci.Deszcz)
                    biezacyAtak = StartCoroutine(Deszcz(cel));
                else if (ult && statystyki.umiejetnosc == RodzajUmiejetnosci.Oberek)
                    biezacyAtak = StartCoroutine(Oberek());
                else if (ult && statystyki.umiejetnosc == RodzajUmiejetnosci.Rozbieg)
                    biezacyAtak = StartCoroutine(Rozbieg(cel));
                else
                    biezacyAtak = StartCoroutine(Atakuj(cel));
            }
        }
        else
        {
            KrokDo(cel);
        }
    }

    JednostkaBojowa ZnajdzNajblizszegoWroga()
    {
        List<JednostkaBojowa> wrogowie = NajblizsiWrogowie(1, null);
        return wrogowie.Count > 0 ? wrogowie[0] : null;
    }

    // żywi wrogowie na planszy od najbliższego
    List<JednostkaBojowa> NajblizsiWrogowie(int ile, JednostkaBojowa pomin)
    {
        List<KeyValuePair<int, JednostkaBojowa>> lista = new List<KeyValuePair<int, JednostkaBojowa>>();
        foreach (JednostkaBojowa j in Wszystkie)
        {
            if (j == this || j == pomin || j.Druzyna == Druzyna || !j.Zyje || j.Niewidzialny)
                continue;
            if (j.Jednostka.Pole == null || j.Jednostka.Pole.NaLawce)
                continue;
            int odl = Plansza.Instancja.Odleglosc(Jednostka.Pole, j.Jednostka.Pole);
            if (odl >= 0)
                lista.Add(new KeyValuePair<int, JednostkaBojowa>(odl, j));
        }
        lista.Sort((a, b) => a.Key.CompareTo(b.Key));
        List<JednostkaBojowa> wynik = new List<JednostkaBojowa>();
        for (int i = 0; i < lista.Count && wynik.Count < ile; i++)
            wynik.Add(lista[i].Value);
        return wynik;
    }

    void KrokDo(JednostkaBojowa wrog)
    {
        List<Pole> sciezka = Plansza.Instancja.ZnajdzSciezke(Jednostka.Pole, wrog.Jednostka.Pole);
        if (sciezka == null || sciezka.Count < 2)
            return;
        Pole nastepne = sciezka[1];
        if (nastepne == wrog.Jednostka.Pole || !nastepne.Wolne)
            return;
        Jednostka.PostawNa(nastepne, false);
    }

    IEnumerator Atakuj(JednostkaBojowa wrog)
    {
        atakuje = true;
        float odstep = 1f / Mathf.Max(0.05f, SzybkoscAtaku);
        odliczanieAtaku = odstep;

        // pełna mana -> ten atak jest specjalny (ult)
        bool specjalny = statystyki.maAtakSpecjalny && Mana >= statystyki.maksMana;
        bool animacjaUlta = specjalny && osobnaAnimacjaUlta;
        float dlugosc = animacjaUlta ? dlugoscAnimacjiUlta : dlugoscAnimacjiAtaku;
        float moment = animacjaUlta ? momentUlta : momentWyrzutu;
        if (!specjalny && momentyCiosow != null && momentyCiosow.Length > 1)
        {
            yield return SeriaCiosow(wrog, odstep);
            yield break;
        }

        // zwykła animacja musi się zmieścić w jednym odstępie między atakami,
        // ult może trwać dłużej - wtedy następny atak czeka
        float predkoscAnimacji = animacjaUlta ? 1f : Mathf.Max(1f, dlugosc / odstep);
        if (animacjaUlta)
            odliczanieAtaku = Mathf.Max(odstep, dlugosc);
        if (animator != null)
        {
            animator.SetFloat(ParamSzybkoscAtaku, predkoscAnimacji);
            animator.SetTrigger(animacjaUlta ? ParamUlt : ParamAtak);
        }
        if (Animacja != null)
            Animacja(animacjaUlta ? "Ult" : "Atak", dlugosc / predkoscAnimacji);
        yield return new WaitForSeconds(dlugosc * moment / predkoscAnimacji);

        if (Zyje && wrog != null && wrog.Zyje)
            Cios(wrog, specjalny);
        yield return new WaitForSeconds(dlugosc * (1f - moment) / predkoscAnimacji * 0.5f);
        atakuje = false;
        biezacyAtak = null;
    }

    // seria (Żakoś): jedna długa animacja, kilka zwykłych trafień - każde liczy się jak osobny atak,
    // więc animacja trwa tyle, co tyle ataków. Pełna mana albo martwy cel przerywa serię.
    IEnumerator SeriaCiosow(JednostkaBojowa wrog, float odstep)
    {
        int n = momentyCiosow.Length;
        float predkosc = Mathf.Max(1f, dlugoscAnimacjiAtaku / (odstep * n));
        float czas = dlugoscAnimacjiAtaku / predkosc;
        odliczanieAtaku = odstep * n;
        if (animator != null)
        {
            animator.SetFloat(ParamSzybkoscAtaku, predkosc);
            animator.SetTrigger(ParamAtak);
        }
        if (Animacja != null)
            Animacja("Atak", czas);
        float bylo = 0f;
        bool przerwana = false;
        for (int i = 0; i < n; i++)
        {
            float kiedy = momentyCiosow[i] * czas;
            yield return new WaitForSeconds(kiedy - bylo);
            bylo = kiedy;
            if (!Zyje || wrog == null || !wrog.Zyje)
            {
                przerwana = true;
                break;
            }
            Cios(wrog, false);
            if (i < n - 1 && statystyki.maAtakSpecjalny && Mana >= statystyki.maksMana)
            {
                przerwana = true;
                break;
            }
        }
        if (przerwana)
            odliczanieAtaku = 0f;   // od razu ult albo nowy cel
        else
            yield return new WaitForSeconds((czas - bylo) * 0.5f);
        atakuje = false;
        biezacyAtak = null;
    }

    void Cios(JednostkaBojowa wrog, bool specjalny)
    {
        {
            LiczbaAtakow++;
            // ult zeruje manę, zwykły atak ją ładuje
            if (specjalny)
                PoUlcie();
            else if (!Zadymiony)
                Mana = Mathf.Min(statystyki.maksMana, Mana + statystyki.manaZaAtak);
            // robot ładuje manę operatorowi (Malinie)
            if (operatorRobota != null)
                operatorRobota.DodajMane(statystyki.manaDlaOperatora);
            bool krytyk = specjalny ? KrytykUlta() : Los.Walka.Value < statystyki.szansaNaKrytyka;
            float obr = statystyki.obrazenia;
            if (krytyk)
                obr *= statystyki.mnoznikKrytyka;
            // Wojtek: kij zamiast pistoletu - zanim urośnie, strzały nic nie robią
            if (statystyki.umiejetnosc == RodzajUmiejetnosci.Gunplay && !kijUrosl && !specjalny)
                obr = 0f;

            if (specjalny)
                UzyjUmiejetnosci(wrog, obr * statystyki.mnoznikSpecjalnego, krytyk);
            else
            {
                PrzedmiotyPrzyAtaku(wrog, obr);
                Traf(wrog, obr, krytyk, false, null);
            }
        }
    }

    // zwykłe trafienie: wręcz od razu, z dystansu pociskiem; poTrafieniu odpala się po zadaniu obrażeń
    void Traf(JednostkaBojowa wrog, float obr, bool krytyk, bool specjalny, System.Action<JednostkaBojowa> poTrafieniu)
    {
        if (dystansowy)
        {
            Vector3 skad = punktRzutu != null ? punktRzutu.position : PunktCelowania;
            Pocisk.Wystrzel(specjalny ? pociskSpecjalny : pocisk, skad, this, wrog, obr, krytyk, specjalny, poTrafieniu);
        }
        else
        {
            if (wrog.OtrzymajObrazenia(obr, this, krytyk, specjalny) && poTrafieniu != null)
                poTrafieniu(wrog);
        }
    }

    // ---------- szarża (Czeczek) ----------

    // szarżuje na najdalszego wroga w zasięgu: przejeżdża przez wszystkich wrogów po drodze
    // (podrzuca ich i ogłusza), przejeżdża też przez cel, trafia go i staje za jego plecami.
    // Jak za celem nie ma miejsca (krawędź, róg), staje na najbliższym wolnym polu.
    IEnumerator Szarzuj(JednostkaBojowa obecny)
    {
        atakuje = true;
        PoUlcie();
        float odstep = 1f / Mathf.Max(0.05f, SzybkoscAtaku);
        Plansza plansza = Plansza.Instancja;

        JednostkaBojowa wrog = obecny;
        int najdalej = -1;
        List<JednostkaBojowa> wrogowie = NajblizsiWrogowie(int.MaxValue, null);
        foreach (JednostkaBojowa j in wrogowie)
        {
            int odl = plansza.Odleglosc(Jednostka.Pole, j.Jednostka.Pole);
            if (odl <= statystyki.zasiegSzarzy && odl > najdalej)
            {
                najdalej = odl;
                wrog = j;
            }
        }

        Vector3 start = transform.position;
        Vector3 przezCel = wrog.Jednostka.Pole.PozycjaNaPolu;
        Vector3 kierunek = przezCel - start;
        kierunek.y = 0f;
        kierunek = kierunek.sqrMagnitude > 0.001f ? kierunek.normalized : transform.forward;

        // pole za plecami celu, a jak zajęte / poza planszą - najbliższe wolne do tego miejsca
        Pole moje = Jednostka.Pole;
        Pole za = null;
        float najlepszy = 0.6f;
        foreach (Pole s in wrog.Jednostka.Pole.sasiedzi)
        {
            Vector3 d = s.PozycjaNaPolu - przezCel;
            d.y = 0f;
            float zgodnosc = Vector3.Dot(d.normalized, kierunek);
            if (zgodnosc > najlepszy && (s.Wolne || s == moje))
            {
                najlepszy = zgodnosc;
                za = s;
            }
        }
        if (za == null)
        {
            Vector3 punktZa = przezCel + kierunek * plansza.OdstepPol;
            float najblizej = float.MaxValue;
            foreach (Pole s in plansza.PolaPlanszy())
            {
                if (!s.Wolne && s != moje)
                    continue;
                float d = Vector3.Distance(s.PozycjaNaPolu, punktZa);
                if (d < najblizej)
                {
                    najblizej = d;
                    za = s;
                }
            }
        }
        if (za == null)
            za = moje;

        if (Animacja != null)
            Animacja("Ult", 0f);
        Jednostka.Szarzuj(za, przezCel);

        // kogo mija - podrzuca; cel dostaje jeszcze obrażenia
        float promien = plansza.OdstepPol * 0.55f;
        HashSet<JednostkaBojowa> trafieni = new HashSet<JednostkaBojowa>();
        for (float t = 0f; t < 3f && Jednostka.WRuchu; t += Time.deltaTime)
        {
            foreach (JednostkaBojowa j in wrogowie)
            {
                if (!j.Zyje || trafieni.Contains(j))
                    continue;
                Vector3 d = j.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude > promien)
                    continue;
                trafieni.Add(j);
                if (j == wrog)
                {
                    LiczbaAtakow++;
                    bool krytyk = KrytykUlta();
                    float obr = statystyki.obrazenia * statystyki.mnoznikSpecjalnego * (krytyk ? statystyki.mnoznikKrytyka : 1f);
                    j.OtrzymajObrazenia(obr, this, krytyk, true);
                }
                j.Podrzuc(statystyki.czasOgluszenia);
            }
            yield return null;
        }

        if (wrog.Zyje)
        {
            Jednostka.ObrocW(wrog.transform.position);
            cel = wrog;
        }
        yield return new WaitForSeconds(0.3f);
        odliczanieAtaku = odstep;
        atakuje = false;
        biezacyAtak = null;
    }

    // ---------- biesiada (Dominik) ----------

    // staje i gra na akordeonie: kilka fal dźwięku rani wszystkich wrogów obok, na koniec leczy się
    IEnumerator Biesiada()
    {
        atakuje = true;
        PoUlcie();
        float odstep = 1f / Mathf.Max(0.05f, SzybkoscAtaku);
        float odFali = 0.55f;
        float czas = 0.45f + statystyki.liczbaFal * odFali + 0.2f;
        if (Animacja != null)
            Animacja("Ult", czas);
        if (animator != null)
            animator.CrossFade("Bezczynnosc", 0.15f, 0);
        yield return new WaitForSeconds(0.45f);

        Color kolor = new Color(1f, 0.85f, 0.3f);
        float promien = Plansza.Instancja.OdstepPol * 1.3f;
        for (int f = 0; f < statystyki.liczbaFal && Zyje; f++)
        {
            FalaDzwieku.Wypusc(transform.position, promien, kolor);
            foreach (JednostkaBojowa w in NajblizsiWrogowie(int.MaxValue, null))
            {
                if (Plansza.Instancja.Odleglosc(Jednostka.Pole, w.Jednostka.Pole) > 1)
                    break;
                bool krytyk = KrytykUlta();
                float obr = statystyki.obrazenia * statystyki.obrazeniaFali * statystyki.mnoznikSpecjalnego * (krytyk ? statystyki.mnoznikKrytyka : 1f);
                w.OtrzymajObrazenia(obr, this, krytyk, true);
            }
            LiczbaAtakow++;
            yield return new WaitForSeconds(odFali);
        }
        Ulecz(statystyki.zdrowie * statystyki.leczenie);
        yield return new WaitForSeconds(0.2f);
        odliczanieAtaku = odstep;
        atakuje = false;
        biezacyAtak = null;
    }

    // ---------- buch z sziszy (Władek) ----------

    // szisza podlatuje do twarzy, bierze bucha i wydmuchuje chmurę w wrogów przed sobą:
    // dostają trochę obrażeń, wolniej atakują i przez chwilę nie zbierają many
    IEnumerator Buch(JednostkaBojowa wrog)
    {
        atakuje = true;
        PoUlcie();
        float odstep = 1f / Mathf.Max(0.05f, SzybkoscAtaku);
        const float wdech = 0.9f, wydech = 0.5f;
        if (Animacja != null)
            Animacja("Ult", wdech + wydech);
        if (animator != null)
            animator.CrossFade("Bezczynnosc", 0.15f, 0);
        yield return new WaitForSeconds(wdech);

        if (Zyje)
        {
            Vector3 kierunek = wrog != null ? wrog.transform.position - transform.position : transform.forward;
            kierunek.y = 0f;
            kierunek = kierunek.sqrMagnitude > 0.001f ? kierunek.normalized : transform.forward;
            Vector3 usta = PunktCelowania + Vector3.up * wysokoscCelowania * 0.55f + kierunek * 0.25f;
            float zasieg = Plansza.Instancja.OdstepPol * (statystyki.zasiegDymu + 0.3f);
            EfektDymu.Wydech(usta, kierunek, zasieg);
            foreach (JednostkaBojowa w in NajblizsiWrogowie(int.MaxValue, null))
            {
                if (Plansza.Instancja.Odleglosc(Jednostka.Pole, w.Jednostka.Pole) > statystyki.zasiegDymu)
                    break;
                Vector3 d = w.transform.position - transform.position;
                d.y = 0f;
                if (w != wrog && Vector3.Dot(d.normalized, kierunek) < 0.35f)
                    continue; // stożek przed sobą
                LiczbaAtakow++;
                bool krytyk = KrytykUlta();
                float obr = statystyki.obrazenia * statystyki.mnoznikSpecjalnego * (krytyk ? statystyki.mnoznikKrytyka : 1f);
                w.OtrzymajObrazenia(obr, this, krytyk, true);
                w.Zadym(statystyki.czasDymu, statystyki.spowolnienieDymu);
            }
        }
        yield return new WaitForSeconds(wydech);
        odliczanieAtaku = odstep;
        atakuje = false;
        biezacyAtak = null;
    }

    // ---------- laser (Sobczyński) ----------

    const float SzerokoscLasera = 1.2f;   // jak daleko od osi lasera jeszcze parzy (m) - prawie całe pole
    const float TikLasera = 0.25f;

    // przez cały cast świeci laserem w atakowanego wroga - promień leci aż do krawędzi planszy
    // i co chwilę rani każdego wroga na linii. Za celem obraca się powoli, więc można z niego zejść.
    // Łącznie jeden wróg dostaje ok. mnoznikSpecjalnego × obrażenia.
    IEnumerator Laser(JednostkaBojowa wrog)
    {
        atakuje = true;
        PoUlcie();
        float odstep = 1f / Mathf.Max(0.05f, SzybkoscAtaku);
        float dlugosc = osobnaAnimacjaUlta ? dlugoscAnimacjiUlta : 2f;
        if (animator != null)
        {
            animator.SetFloat(ParamSzybkoscAtaku, 1f);
            if (osobnaAnimacjaUlta)
                animator.SetTrigger(ParamUlt);
        }
        if (Animacja != null)
            Animacja("Ult", dlugosc);
        float poczatek = dlugosc * momentUlta;
        yield return new WaitForSeconds(poczatek);

        float trwanie = Mathf.Max(0.5f, dlugosc * 0.92f - poczatek);
        int tiki = Mathf.Max(1, Mathf.RoundToInt(trwanie / TikLasera));
        bool krytyk = KrytykUlta();
        float naTik = statystyki.obrazenia * statystyki.mnoznikSpecjalnego * (krytyk ? statystyki.mnoznikKrytyka : 1f) / tiki;

        Vector3 kierunek = wrog != null ? wrog.transform.position - transform.position : transform.forward;
        kierunek.y = 0f;
        kierunek = kierunek.sqrMagnitude > 0.001f ? kierunek.normalized : transform.forward;
        EfektLasera laser = EfektLasera.Stworz(new Color(1f, 0.15f, 0.2f));
        Animator an = animator != null && animator.isHuman ? animator : null;
        // cel oślepiony na start (nie dobiegnie i nie odda w trakcie), Sobczyński osłania się tarczą na czas lasera
        if (wrog != null && wrog.Zyje && statystyki.czasOgluszenia > 0f)
            wrog.Oglusz(statystyki.czasOgluszenia);
        if (statystyki.tarcza > 0f)
            DodajTarcze(statystyki.zdrowie * statystyki.tarcza, trwanie + 0.5f);
        float doTiku = 0f;
        for (float t = 0f; t < trwanie && Zyje; t += Time.deltaTime)
        {
            if (wrog != null && wrog.Zyje)
            {
                Vector3 d = wrog.transform.position - transform.position;
                d.y = 0f;
                if (d.sqrMagnitude > 0.01f)
                    kierunek = Vector3.RotateTowards(kierunek, d.normalized, Mathf.Deg2Rad * 90f * Time.deltaTime, 0f);
            }
            Jednostka.ObrocW(transform.position + kierunek);

            // z dłoni wysuniętej bardziej do przodu
            Vector3 skad = PunktCelowania;
            if (an != null)
            {
                Vector3 l = an.GetBoneTransform(HumanBodyBones.LeftHand).position, p = an.GetBoneTransform(HumanBodyBones.RightHand).position;
                skad = Vector3.Dot(p - l, kierunek) > 0f ? p : l;
            }
            skad += kierunek * 0.15f;
            float dl = DlugoscDoKrawedzi(skad, kierunek);
            laser.Ustaw(skad, skad + kierunek * dl);

            doTiku -= Time.deltaTime;
            if (doTiku <= 0f)
            {
                doTiku += TikLasera;
                foreach (JednostkaBojowa w in NajblizsiWrogowie(int.MaxValue, null))
                {
                    Vector3 v = w.PunktCelowania - skad;
                    v.y = 0f;
                    float wzdluz = Vector3.Dot(v, kierunek);
                    if (wzdluz < 0f || wzdluz > dl)
                        continue;
                    if ((v - kierunek * wzdluz).magnitude > SzerokoscLasera)
                        continue;
                    // przepalona odporność: -30% odporności na magię na 4 s
                    if (w.OtrzymajObrazenia(naTik, this, krytyk, true))
                        w.rozbicieMagiiDo = Time.time + 4f;
                }
                LiczbaAtakow++;
            }
            yield return null;
        }
        laser.Zgas();
        yield return new WaitForSeconds(Mathf.Max(0f, dlugosc - poczatek - trwanie));
        odliczanieAtaku = odstep;
        atakuje = false;
        biezacyAtak = null;
    }

    // jednorazowy laser Wojtka: od dłoni przez cel do krawędzi planszy, każdy wróg na linii dostaje obrażenia raz
    IEnumerator PromienWojtka(JednostkaBojowa wrog, float obr, bool krytyk)
    {
        Vector3 kierunek = wrog != null ? wrog.transform.position - transform.position : transform.forward;
        kierunek.y = 0f;
        kierunek = kierunek.sqrMagnitude > 0.001f ? kierunek.normalized : transform.forward;
        Vector3 skad = (punktRzutu != null ? punktRzutu.position : PunktCelowania) + kierunek * 0.15f;
        float dl = DlugoscDoKrawedzi(skad, kierunek);
        foreach (JednostkaBojowa w in NajblizsiWrogowie(int.MaxValue, null))
        {
            Vector3 v = w.PunktCelowania - skad;
            v.y = 0f;
            float wzdluz = Vector3.Dot(v, kierunek);
            if (wzdluz < 0f || wzdluz > dl || (v - kierunek * wzdluz).magnitude > SzerokoscLasera)
                continue;
            w.OtrzymajObrazenia(obr, this, krytyk, true);
        }
        LiczbaAtakow++;
        EfektLasera laser = EfektLasera.Stworz(new Color(1f, 0.85f, 0.2f));
        for (float t = 0f; t < 0.45f; t += Time.deltaTime)
        {
            laser.Ustaw(skad, skad + kierunek * dl);
            yield return null;
        }
        laser.Zgas();
    }

    // jak daleko od punktu w danym kierunku sięgają pola planszy (laser kończy się na krawędzi)
    float DlugoscDoKrawedzi(Vector3 skad, Vector3 kierunek)
    {
        Plansza plansza = Plansza.Instancja;
        float najdalej = plansza.OdstepPol;
        foreach (Pole p in plansza.PolaPlanszy())
        {
            Vector3 v = p.PozycjaNaPolu - skad;
            v.y = 0f;
            float wzdluz = Vector3.Dot(v, kierunek);
            if (wzdluz > najdalej && (v - kierunek * wzdluz).magnitude < plansza.OdstepPol * 0.6f)
                najdalej = wzdluz;
        }
        return najdalej + plansza.OdstepPol * 0.5f;
    }

    // ---------- Lejcie Go! (Michał) ----------

    // łapie na linę wroga, którego właśnie bił, przyciąga go i przerzuca nad sobą na pole za plecami.
    // Wróg jest osłabiony (mniej pancerza i odporności na magię). Po upadku Michał krzyczy
    // "Lejcie Go!" - sojusznicy z RWSS, którzy go sięgają, od razu go biją.
    IEnumerator LejcieGo(JednostkaBojowa wrog)
    {
        atakuje = true;
        PoUlcie();
        float odstep = 1f / Mathf.Max(0.05f, SzybkoscAtaku);
        float dlugosc = osobnaAnimacjaUlta ? dlugoscAnimacjiUlta : 1.5f;
        if (animator != null)
        {
            animator.SetFloat(ParamSzybkoscAtaku, 1f);
            if (osobnaAnimacjaUlta)
                animator.SetTrigger(ParamUlt);
        }
        if (Animacja != null)
            Animacja("Ult", dlugosc);
        float rzut = dlugosc * momentUlta;
        yield return new WaitForSeconds(rzut);

        // trzyma wroga na linie aż do zamachu (u Michała ok. 3/4 animacji), potem przerzut
        const float wylot = 0.2f, lotPrzerzutu = 0.7f, momentPrzerzutu = 0.75f;
        float uplynelo = rzut;
        if (Zyje && wrog != null && wrog.Zyje && wrog.Jednostka.Pole != null)
        {
            Animator an = animator != null && animator.isHuman ? animator : null;
            Transform dlon = an != null ? an.GetBoneTransform(HumanBodyBones.RightHand) : null;
            EfektLiny lina = EfektLiny.Stworz();

            // lina leci do wroga
            for (float t = 0f; t < wylot; t += Time.deltaTime)
            {
                Vector3 od = dlon != null ? dlon.position : PunktCelowania;
                lina.Ustaw(od, Vector3.Lerp(od, wrog.PunktCelowania, t / wylot), 0.15f * t / wylot);
                yield return null;
            }

            uplynelo += wylot;
            wrog.Oslab(statystyki.czasOslabienia, statystyki.oslabienie);
            float trzymanie = Mathf.Max(0f, dlugosc * momentPrzerzutu - uplynelo);
            wrog.Oglusz(trzymanie + 0.1f);
            for (float t = 0f; t < trzymanie && wrog != null && wrog.Zyje; t += Time.deltaTime)
            {
                Vector3 od = dlon != null ? dlon.position : PunktCelowania;
                lina.Ustaw(od, wrog.PunktCelowania, 0.05f);
                yield return null;
            }
            uplynelo += trzymanie;

            // przerzuca nad sobą za plecy (jak nie ma gdzie - rzuca nim w miejscu)
            Pole za = PoleZaPlecami(wrog);
            if (za != null)
                wrog.Przerzuc(za, transform.position, lotPrzerzutu, statystyki.czasOgluszenia);
            else
                wrog.Podrzuc(lotPrzerzutu + statystyki.czasOgluszenia);
            for (float t = 0f; t < lotPrzerzutu && wrog != null; t += Time.deltaTime)
            {
                Vector3 od = dlon != null ? dlon.position : PunktCelowania;
                lina.Ustaw(od, wrog.PunktCelowania + Vector3.up * wrog.Podrzut, 0.1f);
                yield return null;
            }
            lina.Zgas();
            uplynelo += lotPrzerzutu;

            if (Zyje && wrog != null && wrog.Zyje)
            {
                LiczbaAtakow++;
                bool krytyk = KrytykUlta();
                float obr = statystyki.obrazenia * statystyki.mnoznikSpecjalnego * (krytyk ? statystyki.mnoznikKrytyka : 1f);
                wrog.OtrzymajObrazenia(obr, this, krytyk, true);
                Jednostka.ObrocW(wrog.transform.position);
                cel = wrog;

                LiczbaObrazen.PokazOkrzyk(PunktCelowania + Vector3.up * 1.3f, "Lejcie Go!");
                foreach (JednostkaBojowa j in Wszystkie.ToArray())
                {
                    if (j == this || j.Druzyna != Druzyna || !j.Zyje || !j.statystyki.Ma(Cecha.RWSS))
                        continue;
                    if (j.Jednostka.Pole == null || j.Jednostka.Pole.NaLawce || wrog.Jednostka.Pole == null)
                        continue;
                    if (Plansza.Instancja.Odleglosc(j.Jednostka.Pole, wrog.Jednostka.Pole) <= j.statystyki.zasieg)
                        j.Rozkaz(wrog);
                }
            }
        }
        yield return new WaitForSeconds(Mathf.Max(0f, dlugosc - uplynelo));
        odliczanieAtaku = odstep;
        atakuje = false;
        biezacyAtak = null;
    }

    // wolne pole za moimi plecami (po przeciwnej stronie niż wróg)
    Pole PoleZaPlecami(JednostkaBojowa wrog)
    {
        Pole moje = Jednostka.Pole;
        if (moje == null)
            return null;
        Vector3 kierunek = moje.PozycjaNaPolu - wrog.transform.position;
        kierunek.y = 0f;
        kierunek = kierunek.sqrMagnitude > 0.001f ? kierunek.normalized : -transform.forward;
        // najpierw pole tuż za plecami, potem dwa pola dalej, na końcu z boku
        float krok = Plansza.Instancja.OdstepPol;
        Pole najlepsze = null;
        float wynik = float.MaxValue;
        foreach (Pole s in Plansza.Instancja.PolaPlanszy())
        {
            if (!s.Wolne || s.NaLawce)
                continue;
            Vector3 d = s.PozycjaNaPolu - moje.PozycjaNaPolu;
            d.y = 0f;
            float odl = d.magnitude;
            if (odl > krok * 2.2f || odl < 0.1f)
                continue;
            float zgodnosc = Vector3.Dot(d / odl, kierunek);
            if (zgodnosc < 0.3f)
                continue;
            // kara za odejście od linii "za plecami" i za odległość
            float koszt = (1f - zgodnosc) * 4f + odl / krok;
            if (koszt < wynik)
            {
                wynik = koszt;
                najlepsze = s;
            }
        }
        return najlepsze;
    }

    // sojusznik każe bić tego wroga (np. "Lejcie Go!") - zmienia cel i atakuje od razu
    public void Rozkaz(JednostkaBojowa wrog)
    {
        if (!Zyje || wrog == null || !wrog.Zyje)
            return;
        cel = wrog;
        if (!atakuje && !Ogluszony)
            odliczanieAtaku = 0f;
    }

    // ---------- strzał piłką (Szypułka) ----------

    // trzyma piłkę w rękach i kładzie ją przed sobą (animacja ulta), potem wypad i strzał w bitego wroga:
    // obrażenia, ogłuszenie i odlot o kilka pól. W kogo po drodze wpadnie - ten też ogłuszony.
    IEnumerator Strzal(JednostkaBojowa wrog)
    {
        atakuje = true;
        PoUlcie();
        float odstep = 1f / Mathf.Max(0.05f, SzybkoscAtaku);
        float dlugosc = osobnaAnimacjaUlta ? dlugoscAnimacjiUlta : 1.5f;
        if (animator != null)
        {
            animator.SetFloat(ParamSzybkoscAtaku, 1f);
            if (osobnaAnimacjaUlta)
                animator.SetTrigger(ParamUlt);
        }
        if (Animacja != null)
            Animacja("Ult", dlugosc + 0.6f);

        PilkaSzypulki zrodlo = GetComponent<PilkaSzypulki>();
        Transform pilka = zrodlo != null ? zrodlo.Stworz() : null;
        float promien = zrodlo != null ? zrodlo.Promien : 0.15f;
        Animator an = animator != null && animator.isHuman ? animator : null;
        Vector3 kierunek = wrog != null ? wrog.transform.position - transform.position : transform.forward;
        kierunek.y = 0f;
        kierunek = kierunek.sqrMagnitude > 0.001f ? kierunek.normalized : transform.forward;
        float podloga = transform.position.y;
        Vector3 naZiemi = transform.position + kierunek * 0.8f + Vector3.up * promien;

        // w rękach do chwili położenia, potem leży przed nim
        float polozenie = dlugosc * momentUlta;
        for (float t = 0f; t < dlugosc; t += Time.deltaTime)
        {
            if (pilka != null)
            {
                if (t < polozenie && an != null)
                {
                    Vector3 rece = (an.GetBoneTransform(HumanBodyBones.LeftHand).position + an.GetBoneTransform(HumanBodyBones.RightHand).position) * 0.5f;
                    // przed nim, nie w brzuchu: co najmniej 0,55 m przed środkiem postaci
                    float przod = Vector3.Dot(rece - transform.position, kierunek);
                    pilka.position = rece + kierunek * Mathf.Max(promien, 0.55f - przod + promien);
                }
                else
                    pilka.position = Vector3.MoveTowards(pilka.position, naZiemi, Time.deltaTime * 3f);
                Vector3 pp = pilka.position;
                pp.y = Mathf.Max(pp.y, podloga + promien);
                pilka.position = pp;
            }
            yield return null;
        }

        if (Zyje && wrog != null && wrog.Zyje && wrog.Jednostka.Pole != null)
        {
            // wypad do piłki
            Vector3 start = transform.position;
            Vector3 wypad = start + kierunek * 0.45f;
            for (float t = 0f; t < 0.18f; t += Time.deltaTime)
            {
                transform.position = Vector3.Lerp(start, wypad, Mathf.SmoothStep(0f, 1f, t / 0.18f));
                yield return null;
            }

            // strzał: piłka leci płasko i wiruje
            if (pilka != null)
            {
                Vector3 skad = pilka.position;
                float czasLotu = Mathf.Max(0.12f, Vector3.Distance(skad, wrog.PunktCelowania) / 16f);
                for (float t = 0f; t < czasLotu && wrog != null; t += Time.deltaTime)
                {
                    pilka.position = Vector3.Lerp(skad, wrog.PunktCelowania, t / czasLotu);
                    pilka.Rotate(transform.right, 1440f * Time.deltaTime, Space.World);
                    yield return null;
                }
            }

            if (wrog != null && wrog.Zyje)
            {
                LiczbaAtakow++;
                bool krytyk = KrytykUlta();
                float obr = statystyki.obrazenia * statystyki.mnoznikSpecjalnego * (krytyk ? statystyki.mnoznikKrytyka : 1f);
                wrog.OtrzymajObrazenia(obr, this, krytyk, true);
                Wybij(wrog, kierunek, statystyki.odrzutPol, statystyki.czasOgluszenia, statystyki.ogluszenieZderzenia);
            }

            // piłka odbija się od trafionego, skacze po planszy i znika
            if (pilka != null)
            {
                Vector3 bok = Vector3.Cross(Vector3.up, kierunek) * Los.Walka.Range(-1.5f, 1.5f);
                OdbitaPilka.Odbij(pilka, -kierunek * 3f + bok + Vector3.up * 4.5f, podloga, promien);
                pilka = null;
            }

            // powrót na swoje pole
            for (float t = 0f; t < 0.2f; t += Time.deltaTime)
            {
                transform.position = Vector3.Lerp(wypad, start, Mathf.SmoothStep(0f, 1f, t / 0.2f));
                yield return null;
            }
            transform.position = start;
        }
        if (pilka != null)
            Destroy(pilka.gameObject);
        odliczanieAtaku = odstep;
        atakuje = false;
        biezacyAtak = null;
    }

    // odlot trafionego: leci łukiem o 'pola' pól do tyłu. Jak na drodze ktoś stoi - przelatuje nad nim
    // i ląduje na pierwszym wolnym polu za nim; jak w linii nie ma miejsca - na najbliższym wolnym obok.
    // Każdy z jego drużyny, nad kim przeleci, jest ogłuszony.
    void Wybij(JednostkaBojowa wrog, Vector3 kierunek, int pola, float ogluszenie, float ogluszenieZderzenia)
    {
        Plansza plansza = Plansza.Instancja;
        Pole obecne = wrog.Jednostka.Pole;
        if (obecne == null)
            return;

        // pola w linii za trafionym, aż do krawędzi planszy
        List<Pole> linia = new List<Pole>();
        for (Pole p = obecne; ;)
        {
            Pole nastepne = null;
            float najlepszy = 0.6f;
            foreach (Pole s in p.sasiedzi)
            {
                if (s.NaLawce || linia.Contains(s) || s == obecne)
                    continue;
                Vector3 d = s.PozycjaNaPolu - p.PozycjaNaPolu;
                d.y = 0f;
                float zgodnosc = Vector3.Dot(d.normalized, kierunek);
                if (zgodnosc > najlepszy)
                {
                    najlepszy = zgodnosc;
                    nastepne = s;
                }
            }
            if (nastepne == null)
                break;
            linia.Add(nastepne);
            p = nastepne;
        }

        // gdzie ląduje: pierwsze wolne pole co najmniej 'pola' dalej, a przy krawędzi - najdalsze wolne
        int gdzie = -1;
        for (int i = Mathf.Max(0, pola - 1); i < linia.Count; i++)
            if (linia[i].Wolne)
            {
                gdzie = i;
                break;
            }
        if (gdzie < 0)
            for (int i = Mathf.Min(pola - 1, linia.Count - 1); i >= 0; i--)
                if (linia[i].Wolne)
                {
                    gdzie = i;
                    break;
                }

        Pole ladowanie;
        int przelot;   // ile pól linii przelatuje
        if (gdzie >= 0)
        {
            ladowanie = linia[gdzie];
            przelot = gdzie;
        }
        else
        {
            // w linii nie ma miejsca - najbliższe wolne pole obok końca linii
            przelot = linia.Count;
            Vector3 koniec = linia.Count > 0 ? linia[linia.Count - 1].PozycjaNaPolu : obecne.PozycjaNaPolu;
            ladowanie = null;
            float najblizej = float.MaxValue;
            foreach (Pole s in plansza.PolaPlanszy())
            {
                if (!s.Wolne || s == obecne)
                    continue;
                float d = Vector3.Distance(s.PozycjaNaPolu, koniec);
                if (d < najblizej)
                {
                    najblizej = d;
                    ladowanie = s;
                }
            }
        }

        const float czasLotu = 0.55f;
        if (ladowanie == null)
        {
            wrog.Oglusz(ogluszenie);
            return;
        }
        Vector3 nad = (obecne.PozycjaNaPolu + ladowanie.PozycjaNaPolu) * 0.5f;
        wrog.Przerzuc(ladowanie, nad, czasLotu, Mathf.Max(0.5f, ogluszenie - czasLotu), 0.9f);

        // ci, nad którymi przeleci, dostają ogłuszenie w chwili przelotu
        for (int i = 0; i < przelot; i++)
        {
            Jednostka j = linia[i].Jednostka;
            JednostkaBojowa jb = j != null ? j.GetComponent<JednostkaBojowa>() : null;
            if (jb != null && jb != wrog && jb.Druzyna == wrog.Druzyna)
                StartCoroutine(OgluszPrzyPrzelocie(jb, wrog, czasLotu, ogluszenieZderzenia));
        }
    }

    IEnumerator OgluszPrzyPrzelocie(JednostkaBojowa ofiara, JednostkaBojowa lecacy, float czasLotu, float ogluszenie)
    {
        for (float t = 0f; t < czasLotu + 0.1f && ofiara != null && lecacy != null; t += Time.deltaTime)
        {
            Vector3 d = lecacy.transform.position - ofiara.transform.position;
            d.y = 0f;
            if (d.magnitude < Plansza.Instancja.OdstepPol * 0.5f)
                break;
            yield return null;
        }
        if (ofiara != null)
            ofiara.Oglusz(ogluszenie);
    }

    // ---------- deszcz pocisków (Dima) ----------

    // wybiera pole, wokół którego (ono i sąsiedzi - okrąg o średnicy 3 pól) stoi najwięcej wrogów,
    // zaznacza je na czerwono i sypie tam pociski z nieba. Każdy wróg w okręgu dostaje łącznie
    // ok. mnoznikSpecjalnego × atak, w kilku porcjach.
    IEnumerator Deszcz(JednostkaBojowa wrog)
    {
        atakuje = true;
        PoUlcie();
        float odstep = 1f / Mathf.Max(0.05f, SzybkoscAtaku);
        float dlugosc = osobnaAnimacjaUlta ? dlugoscAnimacjiUlta : 1.2f;
        if (animator != null)
        {
            animator.SetFloat(ParamSzybkoscAtaku, 1f);
            if (osobnaAnimacjaUlta)
                animator.SetTrigger(ParamUlt);
        }
        if (Animacja != null)
            Animacja("Ult", dlugosc);

        Pole srodek = NajwiekszeSkupisko(wrog);
        float rzut = dlugosc * momentUlta;
        float czas = Mathf.Max(0.5f, statystyki.czasDeszczu);
        if (srodek != null)
        {
            Jednostka.ObrocW(srodek.PozycjaNaPolu);
            EfektDeszczu.Stworz(srodek.PozycjaNaPolu, Plansza.Instancja.OdstepPol * 1.5f, rzut, czas);
        }
        yield return new WaitForSeconds(rzut);

        if (srodek != null)
        {
            const float tik = 0.25f;
            int tiki = Mathf.Max(1, Mathf.RoundToInt(czas / tik));
            bool krytyk = KrytykUlta();
            float naTik = statystyki.obrazenia * statystyki.mnoznikSpecjalnego * (krytyk ? statystyki.mnoznikKrytyka : 1f) / tiki;
            for (int i = 0; i < tiki; i++)
            {
                yield return new WaitForSeconds(tik);
                foreach (JednostkaBojowa w in NajblizsiWrogowie(int.MaxValue, null))
                    if (Plansza.Instancja.Odleglosc(srodek, w.Jednostka.Pole) <= 1)
                        w.OtrzymajObrazenia(naTik, this, krytyk, true);
                LiczbaAtakow++;
            }
        }
        float reszta = dlugosc - rzut - (srodek != null ? czas : 0f);
        if (reszta > 0f)
            yield return new WaitForSeconds(reszta);
        odliczanieAtaku = odstep;
        atakuje = false;
        biezacyAtak = null;
    }

    // pole planszy, wokół którego (ono + sąsiedzi) stoi najwięcej wrogów; przy remisie - bliżej obecnego celu
    Pole NajwiekszeSkupisko(JednostkaBojowa wrog)
    {
        Plansza plansza = Plansza.Instancja;
        List<JednostkaBojowa> wrogowie = NajblizsiWrogowie(int.MaxValue, null);
        if (wrogowie.Count == 0)
            return wrog != null ? wrog.Jednostka.Pole : null;
        Pole najlepsze = null;
        int najwiecej = 0;
        float najblizej = float.MaxValue;
        foreach (Pole p in plansza.PolaPlanszy())
        {
            int ile = 0;
            foreach (JednostkaBojowa w in wrogowie)
                if (plansza.Odleglosc(p, w.Jednostka.Pole) <= 1)
                    ile++;
            if (ile == 0)
                continue;
            float odl = wrog != null ? Vector3.Distance(p.PozycjaNaPolu, wrog.transform.position) : 0f;
            if (ile > najwiecej || (ile == najwiecej && odl < najblizej))
            {
                najwiecej = ile;
                najblizej = odl;
                najlepsze = p;
            }
        }
        return najlepsze;
    }

    // ---------- z rozbiegu (Żakoś) ----------

    // szybki odskok do tyłu, nabieg i kopnięcie (animacja ulta): ogłuszenie celu,
    // potem tarcza i wzmocniona obrona na kilka sekund. Z pola nie schodzi - to tylko ruch modelu.
    IEnumerator Rozbieg(JednostkaBojowa wrog)
    {
        atakuje = true;
        PoUlcie();
        float odstep = 1f / Mathf.Max(0.05f, SzybkoscAtaku);
        Vector3 start = transform.position;
        Vector3 kierunek = wrog != null ? wrog.transform.position - start : transform.forward;
        kierunek.y = 0f;
        kierunek = kierunek.sqrMagnitude > 0.001f ? kierunek.normalized : transform.forward;
        float pole = Plansza.Instancja != null ? Plansza.Instancja.OdstepPol : 2f;
        Vector3 tyl = start - kierunek * pole * 0.55f;

        // 1. odskok z podskokiem
        const float czasOdskoku = 0.25f;
        for (float t = 0f; t < czasOdskoku; t += Time.deltaTime)
        {
            float u = t / czasOdskoku;
            transform.position = Vector3.Lerp(start, tyl, Mathf.SmoothStep(0f, 1f, u)) + Vector3.up * Mathf.Sin(u * Mathf.PI) * 0.3f;
            yield return null;
        }
        transform.position = tyl;

        // 2. nabieg (animacja kopnięcia) aż do chwili kopnięcia
        float dlugosc = osobnaAnimacjaUlta ? dlugoscAnimacjiUlta : 1f;
        if (animator != null)
        {
            animator.SetFloat(ParamSzybkoscAtaku, 1f);
            if (osobnaAnimacjaUlta)
                animator.SetTrigger(ParamUlt);
        }
        if (Animacja != null)
            Animacja("Ult", dlugosc);
        float doKopniecia = dlugosc * momentUlta;
        Vector3 przyWrogu = start + kierunek * pole * 0.15f;
        for (float t = 0f; t < doKopniecia; t += Time.deltaTime)
        {
            transform.position = Vector3.Lerp(tyl, przyWrogu, Mathf.SmoothStep(0f, 1f, t / doKopniecia));
            yield return null;
        }

        // 3. kopnięcie
        if (Zyje)
        {
            if (wrog != null && wrog.Zyje)
            {
                LiczbaAtakow++;
                bool krytyk = KrytykUlta();
                float obr = statystyki.obrazenia * statystyki.mnoznikSpecjalnego * (krytyk ? statystyki.mnoznikKrytyka : 1f);
                if (wrog.OtrzymajObrazenia(obr, this, krytyk, true))
                    wrog.Oglusz(statystyki.czasOgluszenia);
            }
            DodajTarcze(statystyki.zdrowie * statystyki.tarcza, statystyki.czasTarczy);
            Wzmocnij(statystyki.wzmocnienieObrony, statystyki.czasTarczy);
            FalaDzwieku.Wypusc(transform.position, 1.3f, new Color(1f, 0.8f, 0.25f));
        }

        // 4. powrót na swoje pole i dokończenie animacji
        float reszta = Mathf.Max(0.2f, dlugosc - doKopniecia);
        for (float t = 0f; t < reszta; t += Time.deltaTime)
        {
            transform.position = Vector3.Lerp(przyWrogu, start, Mathf.SmoothStep(0f, 1f, t / reszta));
            yield return null;
        }
        transform.position = Jednostka.Pole != null ? Jednostka.Pole.PozycjaNaPolu : start;
        odliczanieAtaku = odstep;
        atakuje = false;
        biezacyAtak = null;
    }

    // ---------- wywołanie do tablicy (Czereśnia) ----------

    // uderza tablicą o ziemię: chmura kredy, wrogowie w zasięgu dostają obrażenia
    // i muszą atakować tylko jego; on dostaje tarczę
    void WywolajDoTablicy(float obr, bool krytyk)
    {
        Plansza plansza = Plansza.Instancja;
        foreach (JednostkaBojowa w in NajblizsiWrogowie(int.MaxValue, null))
        {
            if (plansza.Odleglosc(Jednostka.Pole, w.Jednostka.Pole) > statystyki.zasiegProwokacji)
                break;
            if (w.OtrzymajObrazenia(obr, this, krytyk, true))
                w.Prowokuj(this, statystyki.czasProwokacji);
        }
        DodajTarcze(statystyki.zdrowie * statystyki.tarcza, statystyki.czasTarczy);
        float pole = plansza != null ? plansza.OdstepPol : 2f;
        Vector3 ziemia = transform.position + Vector3.up * 0.15f;
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI * 2f / 8f;
            EfektDymu.Wydech(ziemia, new Vector3(Mathf.Cos(a), 0.12f, Mathf.Sin(a)), pole * 0.9f);
        }
        FalaDzwieku.Wypusc(transform.position, pole * (statystyki.zasiegProwokacji + 0.3f), new Color(0.95f, 0.95f, 0.9f));
    }

    public void Prowokuj(JednostkaBojowa kto, float sekundy)
    {
        if (ZablokowanyUlt())
            return;
        if (OdpornyNaEfekty)
            return;
        if (!Zyje || kto == null || sekundy <= 0f)
            return;
        prowokujacy = kto;
        prowokacjaDo = Mathf.Max(prowokacjaDo, Time.time + sekundy);
        cel = kto;
    }

    public void Wzmocnij(float ile, float sekundy)
    {
        if (!Zyje || sekundy <= 0f)
            return;
        wzmocnienie = ile;
        wzmocnienieDo = Mathf.Max(wzmocnienieDo, Time.time + sekundy);
    }

    // ---------- oberek (Dominika) ----------

    // tańczy i wiruje w miejscu: co pół sekundy czerwona fala rani wrogów obok i spowalnia ich
    IEnumerator Oberek()
    {
        atakuje = true;
        PoUlcie();
        float odstep = 1f / Mathf.Max(0.05f, SzybkoscAtaku);
        float czas = Mathf.Max(0.5f, statystyki.czasOberka);
        if (animator != null)
        {
            animator.SetFloat(ParamSzybkoscAtaku, 1f);
            if (osobnaAnimacjaUlta)
                animator.SetTrigger(ParamUlt);
        }
        if (Animacja != null)
            Animacja("Ult", czas);

        const float tik = 0.5f;
        int tiki = Mathf.Max(1, Mathf.RoundToInt(czas / tik));
        float naTik = statystyki.obrazenia * statystyki.mnoznikSpecjalnego / tiki;
        Quaternion obrot0 = transform.rotation;
        float doTiku = 0f;
        Color czerwony = new Color(0.9f, 0.15f, 0.2f);
        for (float t = 0f; t < czas && Zyje; t += Time.deltaTime)
        {
            // wirowanie: szybko się rozkręca i zwalnia na końcu
            float szybkosc = 900f * Mathf.Sin(Mathf.Clamp01(t / czas) * Mathf.PI) + 200f;
            transform.Rotate(Vector3.up, szybkosc * Time.deltaTime, Space.World);
            doTiku -= Time.deltaTime;
            if (doTiku <= 0f)
            {
                doTiku += tik;
                FalaDzwieku.Wypusc(transform.position, Plansza.Instancja.OdstepPol * 1.2f, czerwony);
                foreach (JednostkaBojowa w in NajblizsiWrogowie(int.MaxValue, null))
                {
                    if (Plansza.Instancja.Odleglosc(Jednostka.Pole, w.Jednostka.Pole) > 1)
                        break;
                    bool krytyk = KrytykUlta();
                    w.OtrzymajObrazenia(naTik * (krytyk ? statystyki.mnoznikKrytyka : 1f), this, krytyk, true);
                    w.Spowolnij(statystyki.spowolnienieOberka, statystyki.czasSpowolnienia);
                }
                LiczbaAtakow++;
            }
            yield return null;
        }
        transform.rotation = obrot0;
        if (cel != null && cel.Zyje)
            Jednostka.ObrocW(cel.transform.position);
        if (animator != null)
            animator.CrossFade("Bezczynnosc", 0.15f, 0);
        odliczanieAtaku = odstep;
        atakuje = false;
        biezacyAtak = null;
    }

    public void Spowolnij(float ile, float sekundy)
    {
        if (ZablokowanyUlt())
            return;
        if (OdpornyNaEfekty)
            return;
        if (!Zyje || sekundy <= 0f)
            return;
        spowolnienie = Mathf.Clamp01(ile);
        spowolnienieDo = Mathf.Max(spowolnienieDo, Time.time + sekundy);
    }

    // ---------- roboty (Malina) ----------

    // tanki (walczący wręcz, przód) ładują manę także z otrzymanych obrażeń: 1% przed redukcją + 3% po, maks. 15
    // na jedno trafienie (jak w TFT)
    public bool Tank { get { return statystyki != null && statystyki.zasieg <= 1 && !przywolany && !celTreningowy; } }

    void ManaZObrazen(float przedRedukcja, float poRedukcji)
    {
        if (Tank && !ultTrwa)
            DodajMane(Mathf.Min(15f, przedRedukcja * 0.01f + poRedukcji * 0.03f));
    }

    public void DodajMane(float ile)
    {
        if (!Zyje || Zadymiony || ile <= 0f)
            return;
        Mana = Mathf.Min(statystyki.maksMana, Mana + ile);
    }

    // salut: nowy robot obok, a przy komplecie - naprawa wszystkich i szybsze ataki
    IEnumerator UltRobotow()
    {
        atakuje = true;
        PoUlcie();
        float dlugosc = osobnaAnimacjaUlta ? dlugoscAnimacjiUlta : 1f;
        if (animator != null)
        {
            animator.SetFloat(ParamSzybkoscAtaku, 1f);
            if (osobnaAnimacjaUlta)
                animator.SetTrigger(ParamUlt);
        }
        if (Animacja != null)
            Animacja("Ult", dlugosc);
        yield return new WaitForSeconds(dlugosc * momentUlta);

        roboty.RemoveAll(r => r == null || !r.Zyje);
        if (roboty.Count < statystyki.maksRobotow)
            PostawRobota();
        else
            foreach (JednostkaBojowa r in roboty)
            {
                r.Ulecz(r.statystyki.zdrowie * statystyki.naprawaRobotow);
                r.Przyspiesz(statystyki.przyspieszenieRobotow, statystyki.czasPrzyspieszenia);
            }
        yield return new WaitForSeconds(dlugosc * (1f - momentUlta));
        atakuje = false;
        biezacyAtak = null;
    }

    public void Przyspiesz(float ile, float sekundy)
    {
        przyspieszenie = ile;
        przyspieszenieDo = Time.time + sekundy;
    }

    // robot na wolnym polu obok (najlepiej w stronę wrogów), a jak nie ma - najbliższe wolne na planszy
    void PostawRobota()
    {
        OperatorRobotow op = GetComponent<OperatorRobotow>();
        Pole moje = Jednostka.Pole;
        if (op == null || op.robot == null || moje == null)
            return;
        JednostkaBojowa wrog = ZnajdzNajblizszegoWroga();
        Pole gdzie = null;
        float najlepsze = float.MaxValue;
        foreach (Pole p in Plansza.Instancja.PolaPlanszy())
        {
            if (!p.Wolne)
                continue;
            float koszt = Vector3.Distance(p.PozycjaNaPolu, moje.PozycjaNaPolu) * 2f
                + (wrog != null ? Vector3.Distance(p.PozycjaNaPolu, wrog.transform.position) * 0.3f : 0f);
            if (koszt < najlepsze)
            {
                najlepsze = koszt;
                gdzie = p;
            }
        }
        if (gdzie == null)
            return;
        GameObject g = Instantiate(op.robot, transform.parent);
        g.name = op.robot.name + "_" + name;
        Jednostka j = g.GetComponent<Jednostka>();
        j.druzyna = Druzyna;
        j.stanNaNajblizszymPolu = false;
        j.PostawNa(gdzie);
        if (wrog != null)
            j.UstawObrot(Quaternion.LookRotation(Vector3.ProjectOnPlane(wrog.transform.position - gdzie.PozycjaNaPolu, Vector3.up)));
        JednostkaBojowa jb = g.GetComponent<JednostkaBojowa>();
        jb.przywolany = true;
        jb.operatorRobota = this;
        jb.UstawGwiazdki(Gwiazdki, Bazowe != null ? Bazowe.koszt : -1);
        roboty.Add(jb);
        if (Walka.Instancja != null && Walka.Instancja.TrwaWalka)
            jb.PoczatekWalki();
        EfektDymu.Wydech(gdzie.PozycjaNaPolu + Vector3.up * 0.3f, Vector3.up, 1.2f);
    }

    // ---------- wirowanie (PioJas) ----------

    // kręci się na głowie przez kilka sekund: animacja ulta w pętli, ataki leci Wiruj()
    void ZacznijWirowanie()
    {
        PoUlcie();
        wirowanieDo = Time.time + statystyki.czasWirowania;
        odliczanieAtaku = 0.3f;
        UstawUltTrwa(true);
        if (animator != null)
        {
            animator.SetFloat(ParamSzybkoscAtaku, 1f);
            animator.SetTrigger(ParamUlt);
        }
    }

    // w trakcie wirowania: szybsze ataki bez animacji rzutu, za każdym razem w losowego wroga
    void Wiruj()
    {
        if (odliczanieAtaku > 0f)
            return;
        odliczanieAtaku = 1f / Mathf.Max(0.05f, SzybkoscAtaku * statystyki.przyspieszenieWirowania);

        List<JednostkaBojowa> wrogowie = NajblizsiWrogowie(int.MaxValue, null);
        if (wrogowie.Count == 0)
            return;
        JednostkaBojowa wrog = wrogowie[Los.Walka.Range(0, wrogowie.Count)];
        LiczbaAtakow++;
        bool krytyk = KrytykUlta();
        float obr = statystyki.obrazenia * statystyki.mnoznikSpecjalnego * (krytyk ? statystyki.mnoznikKrytyka : 1f);
        Traf(wrog, obr, krytyk, true, w => UleczSojusznikow(Statystyki.PoRedukcji(obr, w.Pancerz) * statystyki.leczenieZObrazen));
    }

    void UleczSojusznikow(float ile)
    {
        foreach (JednostkaBojowa j in Wszystkie)
        {
            if (j.Druzyna == Druzyna && j.Zyje && j.Jednostka.Pole != null && !j.Jednostka.Pole.NaLawce && j.Zdrowie < j.statystyki.zdrowie)
                j.Ulecz(ile);
        }
    }

    void UstawUltTrwa(bool trwa)
    {
        ultTrwa = trwa;
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            foreach (AnimatorControllerParameter p in animator.parameters)
                if (p.nameHash == ParamUltTrwa)
                {
                    animator.SetBool(ParamUltTrwa, trwa);
                    break;
                }
        }
    }

    // ---------- ult ----------

    void UzyjUmiejetnosci(JednostkaBojowa wrog, float obr, bool krytyk)
    {
        switch (statystyki.umiejetnosc)
        {
            case RodzajUmiejetnosci.TrzyCele:
                // z dystansu: najbliżsi wrogowie gdziekolwiek; wręcz: tylko ci, których sięga (zamach w kilku)
                Traf(wrog, obr, krytyk, true, null);
                foreach (JednostkaBojowa inny in NajblizsiWrogowie(statystyki.liczbaCelow - 1, wrog))
                {
                    if (!dystansowy && Plansza.Instancja.Odleglosc(Jednostka.Pole, inny.Jednostka.Pole) > statystyki.zasieg)
                        break;
                    Traf(inny, obr, krytyk, true, null);
                }
                break;

            case RodzajUmiejetnosci.Odrzut:
                Traf(wrog, obr, krytyk, true, Odrzuc);
                break;

            case RodzajUmiejetnosci.Leczenie:
                Traf(wrog, obr, krytyk, true, null);
                Ulecz(statystyki.zdrowie * statystyki.leczenie);
                break;

            case RodzajUmiejetnosci.RozbiciePiwa:
                // puszka rozbita o głowę: rozprysk, ogłuszenie, a w dłoni po chwili pojawia się nowa
                if (Animacja != null)
                    Animacja("Rozbicie", 0f);
                EfektPlynu.Rozbij(wrog.PunktCelowania + Vector3.up * wrog.wysokoscCelowania * 0.65f);
                Traf(wrog, obr, krytyk, true, w => w.Oglusz(statystyki.czasOgluszenia));
                break;

            case RodzajUmiejetnosci.Wejscie:
                // flaszka rozbita o cel (rozprysk, szkło), oberwie każdy wróg w zasięgu ręki, potem tarcza
                if (Animacja != null)
                    Animacja("Rozbicie", 0f);
                EfektPlynu.Rozbij(wrog.PunktCelowania + Vector3.up * wrog.wysokoscCelowania * 0.65f, true);
                Traf(wrog, obr, krytyk, true, null);
                foreach (JednostkaBojowa inny in NajblizsiWrogowie(int.MaxValue, wrog))
                {
                    if (Plansza.Instancja.Odleglosc(Jednostka.Pole, inny.Jednostka.Pole) > statystyki.zasieg)
                        break;
                    Traf(inny, obr, krytyk, true, null);
                }
                DodajTarcze(statystyki.zdrowie * statystyki.tarcza, statystyki.czasTarczy);
                break;

            case RodzajUmiejetnosci.Bumerang:
                {
                    // rzuca kijem w najdalszego wroga na planszy, kij wraca (ZlapanoBumerang)
                    List<JednostkaBojowa> wrogowie = NajblizsiWrogowie(int.MaxValue, null);
                    JednostkaBojowa najdalszy = wrogowie.Count > 0 ? wrogowie[wrogowie.Count - 1] : wrog;
                    if (Animacja != null)
                        Animacja("Rzut", 0f);
                    BumerangKamili.Rzuc(this, najdalszy, GetComponent<RekwizytWDloni>(), obr, krytyk);
                }
                break;

            case RodzajUmiejetnosci.Armata:
                // mini armata (BronKrzycha): dym z lufy, ciężka kula, przy trafieniu wybuch dymu
                {
                    BronKrzycha bron = GetComponent<BronKrzycha>();
                    Vector3 wylot = bron != null ? bron.Wylot : PunktCelowania;
                    Vector3 kier = wrog.PunktCelowania - wylot;
                    kier = kier.sqrMagnitude > 0.001f ? kier.normalized : transform.forward;
                    EfektDymu.Wydech(wylot, kier, 1.6f);
                    Pocisk.Wystrzel(RodzajPocisku.KulaArmatnia, wylot, this, wrog, obr, krytyk, true,
                        w => EfektDymu.Wydech(w.PunktCelowania, Vector3.up, 1.2f));
                }
                break;

            case RodzajUmiejetnosci.Gunplay:
                // laser przez całą planszę, a kij rośnie do wzrostu Wojtka - od teraz strzały bolą
                {
                    kijUrosl = true;
                    RekwizytWDloni kij = GetComponent<RekwizytWDloni>();
                    if (kij != null)
                        kij.Powieksz(4f, 0.4f);
                    StartCoroutine(PromienWojtka(wrog, obr, krytyk));
                }
                break;

            case RodzajUmiejetnosci.Ochrona:
                // tarcza (trzyma do zbicia) i osłona przed ultem dla sojusznika z najmniejszym zdrowiem
                {
                    JednostkaBojowa najslabszy = null;
                    foreach (JednostkaBojowa j in Wszystkie)
                    {
                        if (j.Druzyna != Druzyna || !j.Zyje || j.Jednostka.Pole == null || j.Jednostka.Pole.NaLawce)
                            continue;
                        if (najslabszy == null || j.Zdrowie < najslabszy.Zdrowie)
                            najslabszy = j;
                    }
                    if (najslabszy != null)
                    {
                        najslabszy.DodajTarcze(statystyki.obrazenia * statystyki.mnoznikSpecjalnego, float.PositiveInfinity);
                        najslabszy.Oslon(statystyki.czasOchrony);
                        FalaDzwieku.Wypusc(najslabszy.transform.position, 1.4f, new Color(0.6f, 0.85f, 1f));
                    }
                }
                break;

            case RodzajUmiejetnosci.Plusiki:
                // bez obrażeń: plusik do każdego sojusznika na planszy (też do siebie), leczy o % jego maks. zdrowia
                {
                    Vector3 skad = PunktCelowania + Vector3.up * 0.6f;
                    foreach (JednostkaBojowa j in Wszystkie.ToArray())
                    {
                        if (j.Druzyna != Druzyna || !j.Zyje)
                            continue;
                        if (j.Jednostka.Pole == null || j.Jednostka.Pole.NaLawce)
                            continue;
                        Pocisk.Wystrzel(RodzajPocisku.Plusik, skad, this, j, j.statystyki.zdrowie * statystyki.leczenie, false, true);
                        if (statystyki.tarcza > 0f)
                            j.DodajTarcze(j.statystyki.zdrowie * statystyki.tarcza, statystyki.czasTarczy);
                    }
                }
                break;

            case RodzajUmiejetnosci.Zbicie:
                Traf(wrog, obr, krytyk, true, w => w.Podrzuc(statystyki.czasOgluszenia));
                break;

            case RodzajUmiejetnosci.Prowokacja:
                WywolajDoTablicy(obr, krytyk);
                break;

            case RodzajUmiejetnosci.OgluszenieITarcza:
                Traf(wrog, obr, krytyk, true, w => w.Oglusz(statystyki.czasOgluszenia));
                DodajTarcze(statystyki.zdrowie * statystyki.tarcza, statystyki.czasTarczy);
                break;

            default:
                Traf(wrog, obr, krytyk, true, null);
                break;
        }
    }

    // odpycha wroga o pole dalej ode mnie. Na krawędzi planszy nie ma gdzie, więc zostaje.
    // Jak za nim stoi inny wróg - zderzają się i obaj są ogłuszeni.
    void Odrzuc(JednostkaBojowa wrog)
    {
        Pole jego = wrog.Jednostka.Pole;
        if (jego == null || Jednostka.Pole == null)
            return;
        Vector3 kierunek = jego.PozycjaNaPolu - Jednostka.Pole.PozycjaNaPolu;
        kierunek.y = 0;
        if (kierunek.sqrMagnitude < 0.001f)
            return;
        kierunek.Normalize();

        Pole za = null;
        float najlepszy = 0.6f; // heks: sąsiad w tę samą stronę (cos < 53°)
        foreach (Pole s in jego.sasiedzi)
        {
            Vector3 d = s.PozycjaNaPolu - jego.PozycjaNaPolu;
            d.y = 0;
            float zgodnosc = Vector3.Dot(d.normalized, kierunek);
            if (zgodnosc > najlepszy)
            {
                najlepszy = zgodnosc;
                za = s;
            }
        }
        if (za == null)
            return; // koniec planszy

        if (!za.Wolne)
        {
            JednostkaBojowa drugi = za.Jednostka.GetComponent<JednostkaBojowa>();
            if (drugi != null && drugi.Zyje && drugi.Druzyna == wrog.Druzyna)
            {
                wrog.Oglusz(statystyki.czasOgluszenia);
                drugi.Oglusz(statystyki.czasOgluszenia);
            }
            return;
        }
        wrog.PrzerwijAtak();
        wrog.Jednostka.Odepchnij(za);
    }

    // ---------- efekty ----------

    // bumerang Kamili wrócił do ręki
    public void ZlapanoBumerang()
    {
        if (Animacja != null)
            Animacja("Powrot", 0f);
    }

    // dym w twarz: szybkość ataku × mnoznik i brak many przez kilka sekund
    public void Zadym(float sekundy, float mnoznik)
    {
        if (ZablokowanyUlt())
            return;
        if (OdpornyNaEfekty)
            return;
        if (!Zyje || sekundy <= 0f)
            return;
        if (!Zadymiony)
            EfektDymu.Oblok(this, sekundy);
        zadymienieDo = Mathf.Max(zadymienieDo, Time.time + sekundy);
        spowolnienieAtaku = mnoznik;
    }

    public void Oglusz(float sekundy)
    {
        if (ZablokowanyUlt())
            return;
        if (OdpornyNaEfekty)
            return;
        if (!Zyje || sekundy <= 0f)
            return;
        ogluszenieDo = Mathf.Max(ogluszenieDo, Time.time + sekundy);
        PrzerwijAtak();
        if (animator != null)
            animator.CrossFade("Bezczynnosc", 0.1f, 0);
    }

    // osłabienie: mniejszy pancerz i odporność na magię (o 'ile', np. 0.4 = -40%) przez kilka sekund
    public void Oslab(float sekundy, float ile)
    {
        if (ZablokowanyUlt())
            return;
        if (!Zyje || sekundy <= 0f)
            return;
        oslabienieDo = Mathf.Max(oslabienieDo, Time.time + sekundy);
        oslabienieWartosc = Mathf.Clamp01(ile);
    }

    // przerzut (lina Michała): leci łukiem nad punktem 'nad' na nowe pole, ląduje na plecach, leży i wstaje
    public void Przerzuc(Pole naPole, Vector3 nad, float czasLotu, float ogluszenie, float wysokosc = 2.6f)
    {
        if (ZablokowanyUlt())
            return;
        if (OdpornyNaEfekty)
            return;
        if (!Zyje || naPole == null)
            return;
        Oglusz(czasLotu + ogluszenie);
        Vector3 start = transform.position;
        Jednostka.PostawNa(naPole);
        transform.position = start;
        if (lot != null)
            StopCoroutine(lot);
        lot = StartCoroutine(LotPrzerzutu(start, naPole.PozycjaNaPolu, nad, czasLotu, ogluszenie, wysokosc));
    }

    IEnumerator LotPrzerzutu(Vector3 a, Vector3 b, Vector3 nad, float czasLotu, float ogluszenie, float wysokosc)
    {
        const float wstawanie = 0.35f, naZiemi = 0.22f;
        Vector3 k = nad + Vector3.up * wysokosc * 2f;   // punkt kontrolny łuku - szczyt na tej wysokości nad 'nad'
        for (float t = 0f; t < czasLotu; t += Time.deltaTime)
        {
            float u = t / czasLotu;
            transform.position = (1f - u) * (1f - u) * a + 2f * u * (1f - u) * k + u * u * b;
            Podrzut = naZiemi * u;
            ObrotPodrzutu = -90f * Mathf.SmoothStep(0f, 1f, u);
            yield return null;
        }
        transform.position = b;
        Podrzut = naZiemi;
        ObrotPodrzutu = -90f;
        yield return new WaitForSeconds(Mathf.Max(0.2f, ogluszenie - wstawanie));
        for (float t = 0f; t < wstawanie; t += Time.deltaTime)
        {
            float u = Mathf.SmoothStep(0f, 1f, t / wstawanie);
            Podrzut = naZiemi * (1f - u);
            ObrotPodrzutu = -90f * (1f - u);
            yield return null;
        }
        Podrzut = 0f;
        ObrotPodrzutu = 0f;
        lot = null;
    }

    // podrzuca w górę: postać leci, przewraca się na plecy, leży przez ogłuszenie i wstaje
    public void Podrzuc(float sekundyOgluszenia)
    {
        if (ZablokowanyUlt())
            return;
        if (OdpornyNaEfekty)
            return;
        if (!Zyje)
            return;
        Oglusz(sekundyOgluszenia);
        if (lot != null)
            StopCoroutine(lot);
        lot = StartCoroutine(Lot(sekundyOgluszenia));
    }

    IEnumerator Lot(float ogluszenie)
    {
        const float czasLotu = 0.6f, wysokosc = 1.2f, wstawanie = 0.35f, naZiemi = 0.22f;
        float lezenie = Mathf.Max(0.2f, ogluszenie - czasLotu - wstawanie);

        // lot w górę i w dół, w trakcie przechyla się do tyłu
        for (float t = 0f; t < czasLotu; t += Time.deltaTime)
        {
            float u = t / czasLotu;
            Podrzut = 4f * wysokosc * u * (1f - u) + naZiemi * u;
            ObrotPodrzutu = -90f * Mathf.SmoothStep(0f, 1f, u);
            yield return null;
        }
        // upadek - leży na plecach
        Podrzut = naZiemi;
        ObrotPodrzutu = -90f;
        yield return new WaitForSeconds(lezenie);
        // wstaje
        for (float t = 0f; t < wstawanie; t += Time.deltaTime)
        {
            float u = Mathf.SmoothStep(0f, 1f, t / wstawanie);
            Podrzut = naZiemi * (1f - u);
            ObrotPodrzutu = -90f * (1f - u);
            yield return null;
        }
        Podrzut = 0f;
        ObrotPodrzutu = 0f;
        lot = null;
    }

    void LateUpdate()
    {
        if (modelDoPodrzutu == null)
            return;
        if (Podrzut > 0f || lot != null)
        {
            // obrót wokół stóp: -90 = na plecach
            modelDoPodrzutu.localPosition = pozycjaModelu + new Vector3(0f, Podrzut, 0f);
            modelDoPodrzutu.localRotation = Quaternion.Euler(ObrotPodrzutu, 0f, 0f) * obrotModelu;
            wPowietrzu = true;
        }
        else if (wPowietrzu)
        {
            modelDoPodrzutu.localPosition = pozycjaModelu;
            modelDoPodrzutu.localRotation = obrotModelu;
            wPowietrzu = false;
        }
    }

    // przerwany atak nie zadaje obrażeń
    public void PrzerwijAtak()
    {
        if (biezacyAtak != null)
            StopCoroutine(biezacyAtak);
        biezacyAtak = null;
        atakuje = false;
    }

    public void Ulecz(float ile)
    {
        if (!Zyje || ile <= 0f)
            return;
        // podpalony: słabsze leczenie; dogrywka - o połowę
        if (Podpalony)
            ile *= 0.67f;
        ile *= Walka.MnoznikLeczenia;
        float przed = Zdrowie;
        Zdrowie = Mathf.Min(statystyki.zdrowie, Zdrowie + ile);
        if (Zdrowie - przed >= 1f)
            LiczbaObrazen.PokazLeczenie(PunktCelowania + Vector3.up * 0.8f, Zdrowie - przed);
    }

    public void DodajTarcze(float ile, float sekundy)
    {
        if (!Zyje || ile <= 0f)
            return;
        Tarcza = Mathf.Max(Tarcza, ile);
        tarczaDo = Time.time + sekundy;
    }

    void UsunGwiazdki()
    {
        if (gwiazdki != null)
            Destroy(gwiazdki.gameObject);
        gwiazdki = null;
    }

    // ---------- obrażenia ----------

    // false = nie trafiło (martwy albo osłona zatrzymała ult)
    public bool OtrzymajObrazenia(float obrazenia, JednostkaBojowa atakujacy, bool krytyk, bool specjalny)
    {
        if (!Zyje || PowtarzaRokTeraz)
            return false;
        if (specjalny && ZablokowanyUlt())
            return false;
        // przedmioty: bonusy atakującego, Strój kortowski ścina krytyki, Kopia Zapasowa zmniejsza obrażenia
        if (atakujacy != null)
        {
            obrazenia *= atakujacy.MnoznikZadawanych(this, specjalny);
            if (krytyk && Ma(StrojKortowski) > 0)
                obrazenia /= Mathf.Max(1f, atakujacy.statystyki.mnoznikKrytyka);
        }
        obrazenia *= MnoznikOtrzymywanych() * Walka.MnoznikDogrywki;   // dogrywka: coraz mocniej
        // zwykły atak - pancerz, ult - odporność na magię
        float poRedukcji = Statystyki.PoRedukcji(obrazenia, specjalny ? OdpornoscNaMagie : Pancerz);
        LiczbaObrazen.Pokaz(PunktCelowania + Vector3.up * 0.6f, poRedukcji, krytyk, specjalny);
        // najpierw schodzi tarcza
        float naTarcze = Mathf.Min(Tarcza, poRedukcji);
        Tarcza -= naTarcze;
        float strata = Mathf.Min(Zdrowie, poRedukcji - naTarcze) + naTarcze;   // do statystyk: zdrowie i tarcza
        PrzyjeteWWalce += strata;
        ManaZObrazen(obrazenia, poRedukcji);
        if (atakujacy != null)
            atakujacy.ZadaneWWalce += strata;
        Zdrowie = Mathf.Max(0f, Zdrowie - (poRedukcji - naTarcze));
        if (Zdrowie <= 0f && !PowtarzaRok())
            Zgin();
        if (atakujacy != null)
            atakujacy.PoZadaniuObrazen(this, poRedukcji, krytyk, specjalny);
        PoOtrzymaniuObrazen(atakujacy, specjalny);
        return true;
    }

    // ---------- osłona przed ultem (Szczypiorek) ----------

    public void Oslon(float sekundy)
    {
        if (!Zyje || sekundy <= 0f)
            return;
        ochronaDo = Mathf.Max(ochronaDo, Time.time + sekundy);
    }

    // osłona zatrzymuje pierwszy ult, który trafi (obrażenia i efekty tego ulta w tej samej klatce)
    bool ZablokowanyUlt()
    {
        if (Time.frameCount == klatkaBloku)
            return true;
        if (Time.time >= ochronaDo)
            return false;
        ochronaDo = 0f;
        klatkaBloku = Time.frameCount;
        LiczbaObrazen.PokazOkrzyk(PunktCelowania + Vector3.up * 0.9f, "Blok!");
        FalaDzwieku.Wypusc(transform.position, 1.2f, new Color(0.55f, 0.45f, 1f));
        return true;
    }

    // fioletowa bańka wokół postaci, póki trwa osłona
    static Material matBanki;
    void PokazBanke(bool tak)
    {
        if (tak == (banka != null))
            return;
        if (!tak)
        {
            Destroy(banka);
            banka = null;
            return;
        }
        banka = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        banka.name = "Oslona";
        Destroy(banka.GetComponent<Collider>());
        banka.transform.SetParent(transform, false);
        float wys = wysokoscCelowania * 2.2f;
        banka.transform.localPosition = Vector3.up * wys * 0.5f;
        banka.transform.localScale = new Vector3(wys * 0.75f, wys, wys * 0.75f);
        if (matBanki == null)
        {
            matBanki = Shadery.Material("Universal Render Pipeline/Unlit");
            matBanki.SetFloat("_Surface", 1f);
            matBanki.SetOverrideTag("RenderType", "Transparent");
            matBanki.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            matBanki.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            matBanki.SetInt("_ZWrite", 0);
            matBanki.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            matBanki.renderQueue = 3000;
            matBanki.SetColor("_BaseColor", new Color(0.55f, 0.4f, 1f, 0.25f));
        }
        Renderer r = banka.GetComponent<Renderer>();
        r.sharedMaterial = matBanki;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void Zgin()
    {
        // stracony robot: operator odzyskuje część many
        if (przywolany && operatorRobota != null)
            operatorRobota.DodajMane(operatorRobota.statystyki.manaZaUtrateRobota);
        StopAllCoroutines();
        atakuje = false;
        biezacyAtak = null;
        Tarcza = 0f;
        Podrzut = 0f;
        ObrotPodrzutu = 0f;
        lot = null;
        UsunGwiazdki();
        Jednostka.ZejdzZPola();
        if (animator != null)
        {
            animator.SetTrigger(ParamSmierc);
            StartCoroutine(UkryjPo(2.8f));
        }
        else
        {
            StartCoroutine(PrzewrocPionka());
        }
        if (Walka.Instancja != null)
            Walka.Instancja.JednostkaZginela(this);
    }

    IEnumerator UkryjPo(float sekundy)
    {
        yield return new WaitForSeconds(sekundy);
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
            r.enabled = false;
    }

    // pionek nie ma animacji - przewraca się i znika
    IEnumerator PrzewrocPionka()
    {
        Quaternion z = transform.rotation;
        Quaternion naBok = z * Quaternion.Euler(80f, 0f, 0f);
        for (float t = 0; t < 1f; t += Time.deltaTime * 2f)
        {
            transform.rotation = Quaternion.Slerp(z, naBok, t);
            yield return null;
        }
        yield return new WaitForSeconds(0.6f);
        for (float t = 0; t < 1f; t += Time.deltaTime * 2f)
        {
            transform.localScale = Vector3.one * (1f - t);
            yield return null;
        }
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
            r.enabled = false;
        transform.rotation = z;
    }
}
