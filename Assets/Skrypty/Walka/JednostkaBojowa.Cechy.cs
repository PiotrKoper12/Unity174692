using System.Collections;
using UnityEngine;

// Efekty cech (synergii) na jednostce. Poziomy cech drużyny liczy CechyDruzyny na start walki;
// bonusy do statystyk znikają po walce (PrzeliczStatystyki w PrzedmiotyPoWalce).
public partial class JednostkaBojowa
{
    int stosyImprezy, licznikSiatki;
    bool tequilaUzyta, powrotUzyty, specjalistaUlt;
    float oslabienieWykladowcyDo, oslabienieWykladowcy;
    float powrotDo, zegarSerca;

    static readonly float[] TarczaRWSS = { 150f, 300f, 500f, 700f };
    static readonly float[] ImprezaZaAtak = { 0.03f, 0.06f, 0.10f };
    static readonly float[] OslabienieWykladowcy = { 0.15f, 0.3f, 0.4f };
    static readonly float[] MocMatematyka = { 0.25f, 0.45f, 0.75f };

    // próg cechy, którą ma ta jednostka (0 - nie ma albo nieaktywna)
    int MojaCecha(Cecha c) { return statystyki.Ma(c) ? CechyDruzyny.PoziomW(Druzyna, c) : 0; }
    int CechaDruzyny(Cecha c) { return CechyDruzyny.PoziomW(Druzyna, c); }
    int CechaWrogow(Cecha c) { return CechyDruzyny.PoziomW(Druzyna == Strona.Gracz ? Strona.Przeciwnik : Strona.Gracz, c); }

    // w czasie "powtarzania roku" nic go nie rani
    bool PowtarzaRokTeraz { get { return Time.time < powrotDo; } }

    void ZresetujCechy()
    {
        stosyImprezy = licznikSiatki = 0;
        tequilaUzyta = powrotUzyty = specjalistaUlt = false;
        oslabienieWykladowcyDo = oslabienieWykladowcy = 0f;
        powrotDo = zegarSerca = 0f;
    }

    // ---------- start walki (po przedmiotach) ----------

    void CechyNaPoczatekWalki()
    {
        if (Jednostka.Pole == null || Jednostka.Pole.NaLawce)
            return;

        // Serce Wydziału: cała drużyna więcej zdrowia
        int serce = CechaDruzyny(Cecha.SerceWydzialu);
        if (serce > 0)
        {
            statystyki.zdrowie *= serce == 1 ? 1.08f : 1.12f;
            Zdrowie = statystyki.zdrowie;
        }

        // RWSS: tarcza członkom, na 8. progu połowa dla reszty drużyny
        int rwss = CechaDruzyny(Cecha.RWSS);
        if (rwss > 0 && statystyki.Ma(Cecha.RWSS))
            DodajTarcze(TarczaRWSS[rwss - 1], 8f);
        else if (rwss == 4)
            DodajTarcze(TarczaRWSS[3] * 0.5f, 8f);

        int mat = MojaCecha(Cecha.Matematyk);
        if (mat > 0)
        {
            statystyki.mnoznikSpecjalnego *= 1f + MocMatematyka[mat - 1];
            statystyki.mocUmiejetnosci *= 1f + MocMatematyka[mat - 1];
            if (mat == 3)
                Mana = Mathf.Min(statystyki.maksMana, Mana + 20f);
        }

        int spec = MojaCecha(Cecha.Specjalista);
        if (spec > 0)
        {
            statystyki.szansaNaKrytyka = Mathf.Min(1f, statystyki.szansaNaKrytyka + (spec == 1 ? 0.2f : 0.4f));
            statystyki.mnoznikKrytyka += spec == 1 ? 0.1f : 0.25f;
            specjalistaUlt = true;
        }

        int kujon = MojaCecha(Cecha.Kujon);
        if (kujon > 0)
            Mana = Mathf.Min(statystyki.maksMana, Mana + (kujon == 1 ? 15f : 40f));

        // Dziekanat wrogów: kolejka do dziekanatu (po przedmiotach, więc Komputer i Kroplówka chronią)
        int dziekanat = CechaWrogow(Cecha.Dziekanat);
        if (dziekanat == 1)
            Spowolnij(0.2f, 5f);
        else if (dziekanat == 2)
        {
            Spowolnij(0.25f, 5f);
            Zadym(2f, 1f);   // bez many przez 2 s
        }
    }

    // ---------- w walce ----------

    void AktualizujCechy()
    {
        // Tequila: shot poniżej połowy zdrowia
        int teq = MojaCecha(Cecha.Tequila);
        if (teq > 0 && !tequilaUzyta && Zdrowie <= statystyki.zdrowie * 0.5f)
        {
            tequilaUzyta = true;
            Ulecz(statystyki.zdrowie * (teq == 1 ? 0.2f : 0.35f));
            if (teq == 2)
                odpornyNaEfektyDo = Mathf.Max(odpornyNaEfektyDo, Time.time + 3f);
            LiczbaObrazen.PokazOkrzyk(PunktCelowania + Vector3.up * 0.9f, "Shot!");
        }
        // Serce Wydziału (3): leczenie co sekundę
        if (CechaDruzyny(Cecha.SerceWydzialu) == 2 && Co(ref zegarSerca, 1f))
            Ulecz(statystyki.zdrowie * 0.01f);
    }

    float MnoznikSzybkosciCech
    {
        get
        {
            int impr = MojaCecha(Cecha.Imprezowicz);
            return impr > 0 ? 1f + stosyImprezy * ImprezaZaAtak[impr - 1] : 1f;
        }
    }

    // bonus do zadawanych obrażeń z cech
    float BonusObrazenCech()
    {
        float b = 0f;
        int teq = MojaCecha(Cecha.Tequila);
        if (tequilaUzyta && teq > 0)
            b += teq == 1 ? 0.15f : 0.3f;
        if (MojaCecha(Cecha.Prezes) == 2)
            b += 0.15f;
        return b;
    }

    // osłabienie od Wykładowców (mnożnik do pancerza i odporności)
    float MnoznikObronyCech { get { return Time.time < oslabienieWykladowcyDo ? 1f - oslabienieWykladowcy : 1f; } }

    // zwykły atak: Imprezowicz, Kujon, Siatkarz
    void CechyPrzyAtaku(JednostkaBojowa wrog, float obr)
    {
        int impr = MojaCecha(Cecha.Imprezowicz);
        if (impr > 0)
        {
            stosyImprezy = Mathf.Min(10, stosyImprezy + 1);
            if (impr == 3 && stosyImprezy >= 10)
                Ulecz(statystyki.zdrowie * 0.02f);
        }
        int kujon = MojaCecha(Cecha.Kujon);
        if (kujon > 0)
            DodajMane(kujon == 1 ? 4f : 8f);
        int siatka = MojaCecha(Cecha.Siatkarz);
        if (siatka > 0 && ++licznikSiatki % 3 == 0)
        {
            System.Collections.Generic.List<JednostkaBojowa> drugi = NajblizsiWrogowie(1, wrog);
            if (drugi.Count > 0 && drugi[0] != null)
            {
                drugi[0].OtrzymajObrazenia(obr * (siatka == 1 ? 0.5f : 1f), this, false, false);
                if (siatka == 2)
                    drugi[0].Oglusz(0.5f);
                FalaDzwieku.Wypusc(drugi[0].transform.position, 0.6f, new Color(1f, 0.95f, 0.6f));
            }
        }
    }

    // trafienie (atak albo ult): Wykładowca zbija celowi pancerz i odporność
    void CechyPoTrafieniu(JednostkaBojowa cel)
    {
        int wyk = MojaCecha(Cecha.Wykladowca);
        if (wyk > 0 && cel.Zyje)
        {
            float nowe = OslabienieWykladowcy[wyk - 1];
            cel.oslabienieWykladowcy = Time.time < cel.oslabienieWykladowcyDo ? Mathf.Max(cel.oslabienieWykladowcy, nowe) : nowe;
            cel.oslabienieWykladowcyDo = Time.time + 4f;
        }
    }

    // Wieczny Student: zamiast zginąć - 2 s poza walką i powrót z częścią zdrowia
    bool PowtarzaRok()
    {
        if (powrotUzyty || !statystyki.Ma(Cecha.WiecznyStudent))
            return false;
        int ws = CechaDruzyny(Cecha.WiecznyStudent);
        if (ws == 0 || (ws == 1 && !CechyDruzyny.WezPowrotWS(Druzyna)))
            return false;
        powrotUzyty = true;
        Zdrowie = 0.01f;
        Tarcza = 0f;
        powrotDo = Time.time + 2f;
        niewidzialnyDo = Mathf.Max(niewidzialnyDo, powrotDo);
        ogluszenieDo = Mathf.Max(ogluszenieDo, powrotDo);
        PrzerwijAtak();
        foreach (JednostkaBojowa w in Wszystkie)
            if (w.cel == this)
                w.cel = null;
        LiczbaObrazen.PokazOkrzyk(PunktCelowania + Vector3.up * 0.9f, "Powtarzam rok!");
        StartCoroutine(Powrot(ws == 1 ? 0.3f : 0.4f));
        return true;
    }

    IEnumerator Powrot(float ulamek)
    {
        yield return new WaitForSeconds(2f);
        if (Zdrowie > 0f)
        {
            Zdrowie = statystyki.zdrowie * ulamek;
            FalaDzwieku.Wypusc(transform.position, 1.2f, new Color(0.6f, 1f, 0.7f));
        }
    }
}
