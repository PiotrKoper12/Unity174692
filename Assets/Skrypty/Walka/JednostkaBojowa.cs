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

    [Header("Wygląd")]
    public float wysokoscPaska = 2.0f;
    public float wysokoscCelowania = 0.9f;

    public Jednostka Jednostka { get; private set; }
    public Strona Druzyna { get { return Jednostka.druzyna; } }
    public float Zdrowie { get; private set; }
    public float Mana { get; private set; }
    public int LiczbaAtakow { get; private set; }
    public bool Zyje { get { return Zdrowie > 0f; } }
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
        cel = null;
        ZresetujStatystyki();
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
            animator.SetFloat(ParamPredkosc, Jednostka.WRuchu ? 1f : 0f);

        Walka walka = Walka.Instancja;
        if (walka == null || !walka.TrwaWalka || !Zyje || celTreningowy)
            return;
        if (Jednostka.Pole == null || Jednostka.Pole.NaLawce)
            return; // z ławki się nie walczy

        odliczanieAtaku -= Time.deltaTime;
        if (atakuje || Jednostka.WRuchu)
            return;

        if (cel == null || !cel.Zyje || cel.Jednostka.Pole == null)
            cel = ZnajdzNajblizszegoWroga();
        if (cel == null)
            return;

        int odl = Plansza.Instancja.Odleglosc(Jednostka.Pole, cel.Jednostka.Pole);
        if (odl >= 0 && odl <= statystyki.zasieg)
        {
            Jednostka.ObrocW(cel.transform.position);
            if (odliczanieAtaku <= 0f)
                StartCoroutine(Atakuj(cel));
        }
        else
        {
            KrokDo(cel);
        }
    }

    JednostkaBojowa ZnajdzNajblizszegoWroga()
    {
        JednostkaBojowa najblizszy = null;
        int najmniejsza = int.MaxValue;
        foreach (JednostkaBojowa j in Wszystkie)
        {
            if (j == this || j.Druzyna == Druzyna || !j.Zyje)
                continue;
            if (j.Jednostka.Pole == null || j.Jednostka.Pole.NaLawce)
                continue;
            int odl = Plansza.Instancja.Odleglosc(Jednostka.Pole, j.Jednostka.Pole);
            if (odl >= 0 && odl < najmniejsza)
            {
                najmniejsza = odl;
                najblizszy = j;
            }
        }
        return najblizszy;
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

        // cała animacja musi się zmieścić w jednym odstępie między atakami
        float predkoscAnimacji = Mathf.Max(1f, dlugoscAnimacjiAtaku / odstep);
        if (animator != null)
        {
            animator.SetFloat(ParamSzybkoscAtaku, predkoscAnimacji);
            animator.SetTrigger(ParamAtak);
        }
        yield return new WaitForSeconds(dlugoscAnimacjiAtaku * momentWyrzutu / predkoscAnimacji);

        if (Zyje && wrog != null && wrog.Zyje)
        {
            LiczbaAtakow++;
            // pełna mana -> atak specjalny i mana od zera, inaczej zwykły atak ładuje manę
            bool specjalny = statystyki.maAtakSpecjalny && Mana >= statystyki.maksMana;
            if (specjalny)
                Mana = 0f;
            else
                Mana = Mathf.Min(statystyki.maksMana, Mana + statystyki.manaZaAtak);
            bool krytyk = Random.value < statystyki.szansaNaKrytyka;
            float obr = statystyki.obrazenia;
            if (krytyk)
                obr *= statystyki.mnoznikKrytyka;
            if (specjalny)
                obr *= statystyki.mnoznikSpecjalnego;

            if (dystansowy)
            {
                Vector3 skad = punktRzutu != null ? punktRzutu.position : PunktCelowania;
                Pocisk.Wystrzel(specjalny ? RodzajPocisku.ZloteX : RodzajPocisku.Kartka, skad, this, wrog, obr, krytyk);
            }
            else
            {
                wrog.OtrzymajObrazenia(obr, this, krytyk, specjalny);
            }
        }
        yield return new WaitForSeconds(dlugoscAnimacjiAtaku * (1f - momentWyrzutu) / predkoscAnimacji * 0.5f);
        atakuje = false;
    }

    // ---------- obrażenia ----------

    public void OtrzymajObrazenia(float obrazenia, JednostkaBojowa atakujacy, bool krytyk, bool specjalny)
    {
        if (!Zyje)
            return;
        float poRedukcji = Statystyki.PoRedukcji(obrazenia, statystyki.pancerz);
        Zdrowie = Mathf.Max(0f, Zdrowie - poRedukcji);
        LiczbaObrazen.Pokaz(PunktCelowania + Vector3.up * 0.6f, poRedukcji, krytyk, specjalny);
        if (Zdrowie <= 0f)
            Zgin();
    }

    void Zgin()
    {
        StopAllCoroutines();
        atakuje = false;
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
