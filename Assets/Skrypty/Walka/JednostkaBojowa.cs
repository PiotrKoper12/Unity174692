using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Walka jednostki w stylu TFT: szuka najbliższego wroga, podchodzi pole po polu
// aż ma go w zasięgu, atakuje w swoim tempie, dostaje obrażenia i ginie.
// Jednostki dystansowe rzucają pociskami (Pocisk).
[RequireComponent(typeof(Jednostka))]
public class JednostkaBojowa : MonoBehaviour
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

    [Header("Atak dystansowy")]
    [Tooltip("Rzuca pociskami zamiast bić wręcz")]
    public bool dystansowy;
    [Tooltip("Skąd wylatuje pocisk (np. kość prawej dłoni)")]
    public Transform punktRzutu;
    [Tooltip("Długość animacji ataku w sekundach")]
    public float dlugoscAnimacjiAtaku = 1.47f;
    [Tooltip("Moment wyrzutu / trafienia jako ułamek animacji ataku")]
    [Range(0f, 1f)] public float momentWyrzutu = 0.74f;
    public RodzajPocisku pocisk = RodzajPocisku.Kartka;
    public RodzajPocisku pociskSpecjalny = RodzajPocisku.ZloteX;

    [Header("Animacja ultimate")]
    [Tooltip("Ma osobną animację ulta (trigger Ult), inaczej ult gra animację ataku")]
    public bool osobnaAnimacjaUlta;
    public float dlugoscAnimacjiUlta = 2f;
    [Range(0f, 1f)] public float momentUlta = 0.5f;

    [Header("Wygląd")]
    public float wysokoscPaska = 2.0f;
    public float wysokoscCelowania = 0.9f;

    // dla postaci animowanych kodem (bez Animatora, np. Czeczek): nazwa zdarzenia i czas trwania
    // "Atak", "Ult", "Zwyciestwo", "Reset"
    public event System.Action<string, float> Animacja;

    public Jednostka Jednostka { get; private set; }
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
    public float SzybkoscAtaku { get { return statystyki.szybkoscAtaku * (Zadymiony ? spowolnienieAtaku : 1f); } }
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
    float ogluszenieDo, tarczaDo, wirowanieDo, zadymienieDo;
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
        ZresetujStatystyki();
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
        Podrzut = 0f;
        ObrotPodrzutu = 0f;
        lot = null;
        LiczbaAtakow = 0;
    }

    // ---------- przebieg rundy (wywołuje Walka) ----------

    public void PoczatekWalki()
    {
        poleStartowe = Jednostka.Pole;
        obrotStartowy = transform.rotation;
        odliczanieAtaku = 0.2f;
        cel = null;
    }

    public void KoniecWalki(bool wygrana)
    {
        StopAllCoroutines();
        atakuje = false;
        ogluszenieDo = 0f;
        wirowanieDo = 0f;
        zadymienieDo = 0f;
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
        StopAllCoroutines();
        atakuje = false;
        biezacyAtak = null;
        cel = null;
        ultTrwa = false;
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

        if (Tarcza > 0f && Time.time >= tarczaDo)
            Tarcza = 0f;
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

        odliczanieAtaku -= Time.deltaTime;
        if (atakuje || Jednostka.WRuchu || ogluszony)
            return;

        if (Wiruje)
        {
            Wiruj();
            return;
        }

        if (cel == null || !cel.Zyje || cel.Jednostka.Pole == null)
            cel = ZnajdzNajblizszegoWroga();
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
            if (j == this || j == pomin || j.Druzyna == Druzyna || !j.Zyje)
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
        {
            LiczbaAtakow++;
            // ult zeruje manę, zwykły atak ją ładuje
            if (specjalny)
                Mana = 0f;
            else if (!Zadymiony)
                Mana = Mathf.Min(statystyki.maksMana, Mana + statystyki.manaZaAtak);
            bool krytyk = Random.value < statystyki.szansaNaKrytyka;
            float obr = statystyki.obrazenia;
            if (krytyk)
                obr *= statystyki.mnoznikKrytyka;

            if (specjalny)
                UzyjUmiejetnosci(wrog, obr * statystyki.mnoznikSpecjalnego, krytyk);
            else
                Traf(wrog, obr, krytyk, false, null);
        }
        yield return new WaitForSeconds(dlugosc * (1f - moment) / predkoscAnimacji * 0.5f);
        atakuje = false;
        biezacyAtak = null;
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
            wrog.OtrzymajObrazenia(obr, this, krytyk, specjalny);
            if (poTrafieniu != null)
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
        Mana = 0f;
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
                    bool krytyk = Random.value < statystyki.szansaNaKrytyka;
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
        Mana = 0f;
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
                bool krytyk = Random.value < statystyki.szansaNaKrytyka;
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
        Mana = 0f;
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
                bool krytyk = Random.value < statystyki.szansaNaKrytyka;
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

    // ---------- wirowanie (Profesor P) ----------

    // kręci się na głowie przez kilka sekund: animacja ulta w pętli, ataki leci Wiruj()
    void ZacznijWirowanie()
    {
        Mana = 0f;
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
        JednostkaBojowa wrog = wrogowie[Random.Range(0, wrogowie.Count)];
        LiczbaAtakow++;
        bool krytyk = Random.value < statystyki.szansaNaKrytyka;
        float obr = statystyki.obrazenia * statystyki.mnoznikSpecjalnego * (krytyk ? statystyki.mnoznikKrytyka : 1f);
        Traf(wrog, obr, krytyk, true, w => UleczSojusznikow(Statystyki.PoRedukcji(obr, w.statystyki.pancerz) * statystyki.leczenieZObrazen));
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

            case RodzajUmiejetnosci.Zbicie:
                Traf(wrog, obr, krytyk, true, w => w.Podrzuc(statystyki.czasOgluszenia));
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
        if (!Zyje || sekundy <= 0f)
            return;
        if (!Zadymiony)
            EfektDymu.Oblok(this, sekundy);
        zadymienieDo = Mathf.Max(zadymienieDo, Time.time + sekundy);
        spowolnienieAtaku = mnoznik;
    }

    public void Oglusz(float sekundy)
    {
        if (!Zyje || sekundy <= 0f)
            return;
        ogluszenieDo = Mathf.Max(ogluszenieDo, Time.time + sekundy);
        PrzerwijAtak();
        if (animator != null)
            animator.CrossFade("Bezczynnosc", 0.1f, 0);
    }

    // podrzuca w górę: postać leci, przewraca się na plecy, leży przez ogłuszenie i wstaje
    public void Podrzuc(float sekundyOgluszenia)
    {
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

    public void OtrzymajObrazenia(float obrazenia, JednostkaBojowa atakujacy, bool krytyk, bool specjalny)
    {
        if (!Zyje)
            return;
        float poRedukcji = Statystyki.PoRedukcji(obrazenia, statystyki.pancerz);
        LiczbaObrazen.Pokaz(PunktCelowania + Vector3.up * 0.6f, poRedukcji, krytyk, specjalny);
        // najpierw schodzi tarcza
        float naTarcze = Mathf.Min(Tarcza, poRedukcji);
        Tarcza -= naTarcze;
        Zdrowie = Mathf.Max(0f, Zdrowie - (poRedukcji - naTarcze));
        if (Zdrowie <= 0f)
            Zgin();
    }

    void Zgin()
    {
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
