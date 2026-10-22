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

    public Jednostka Jednostka { get; private set; }
    public Strona Druzyna { get { return Jednostka.druzyna; } }
    public float Zdrowie { get; private set; }
    public float Mana { get; private set; }
    public float Tarcza { get; private set; }
    public int LiczbaAtakow { get; private set; }
    public bool Zyje { get { return Zdrowie > 0f; } }
    public bool Ogluszony { get { return Time.time < ogluszenieDo; } }
    public bool Wiruje { get { return Time.time < wirowanieDo; } }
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
    float ogluszenieDo, tarczaDo, wirowanieDo;
    bool ultTrwa;
    EfektOgluszenia gwiazdki;
    Pole poleStartowe;
    Quaternion obrotStartowy;

    void Awake()
    {
        Jednostka = GetComponent<Jednostka>();
        animator = GetComponentInChildren<Animator>();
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
        UstawUltTrwa(false);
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
                if (statystyki.umiejetnosc == RodzajUmiejetnosci.Wirowanie && statystyki.maAtakSpecjalny && Mana >= statystyki.maksMana)
                    ZacznijWirowanie();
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
        float odstep = 1f / Mathf.Max(0.05f, statystyki.szybkoscAtaku);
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
        yield return new WaitForSeconds(dlugosc * moment / predkoscAnimacji);

        if (Zyje && wrog != null && wrog.Zyje)
        {
            LiczbaAtakow++;
            // ult zeruje manę, zwykły atak ją ładuje
            if (specjalny)
                Mana = 0f;
            else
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
        odliczanieAtaku = 1f / Mathf.Max(0.05f, statystyki.szybkoscAtaku * statystyki.przyspieszenieWirowania);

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
                Traf(wrog, obr, krytyk, true, null);
                foreach (JednostkaBojowa inny in NajblizsiWrogowie(statystyki.liczbaCelow - 1, wrog))
                    Traf(inny, obr, krytyk, true, null);
                break;

            case RodzajUmiejetnosci.Odrzut:
                Traf(wrog, obr, krytyk, true, Odrzuc);
                break;

            case RodzajUmiejetnosci.Leczenie:
                Traf(wrog, obr, krytyk, true, null);
                Ulecz(statystyki.zdrowie * statystyki.leczenie);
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

    public void Oglusz(float sekundy)
    {
        if (!Zyje || sekundy <= 0f)
            return;
        ogluszenieDo = Mathf.Max(ogluszenieDo, Time.time + sekundy);
        PrzerwijAtak();
        if (animator != null)
            animator.CrossFade("Bezczynnosc", 0.1f, 0);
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
