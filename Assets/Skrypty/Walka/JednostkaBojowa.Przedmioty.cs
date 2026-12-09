using System.Collections.Generic;
using UnityEngine;

// Efekty gotowych przedmiotów (jak w TFT). Statystyki składników liczy Przedmioty.Zastosuj,
// tu są zdolności: kradzież życia, podpalenie, aury, tarcze przy niskim zdrowiu, kumulujące się bonusy...
public partial class JednostkaBojowa
{
    // przedmioty Dysku: 2 losowe gotowe na czas walki
    readonly List<Przedmiot> przedmiotyDysku = new List<Przedmiot>();

    // stan efektów w walce (zerowany w ZresetujPrzedmioty)
    float podpalenieDo, podpalenieNaSekunde, ogienZaleglosc;
    float odpornyNaEfektyDo, niewidzialnyDo;
    float rozbiciePancerzaDo, aurapancerzaDo, auraMagiiDo, rozbicieMagiiDo;
    float zegarSekundy, zegarEduroam, zegarBrzekul, zegarPucharu, zegarAmareny, zegarWieczerzy, zegarZapory, zegarCiernia;
    float granatDo, zeszytDo;
    int stosySesji, stosyAmareny, stosySadu, bijacychMnie, licznikKoktajlu;
    bool l4Uzyte, zeszytUzyty, duszaUzyta, kacUzyty, owocTarcza, owocPekl;

    static readonly Przedmiot Pisak = new Przedmiot(Skladnik.Dlugopis, Skladnik.Dlugopis);
    static readonly Przedmiot JablkoDlugopis = new Przedmiot(Skladnik.Dlugopis, Skladnik.Jablko);
    static readonly Przedmiot ZestawProwadzacego = new Przedmiot(Skladnik.Dlugopis, Skladnik.Piwo);
    static readonly Przedmiot L4 = new Przedmiot(Skladnik.Dlugopis, Skladnik.Kebab);
    static readonly Przedmiot ZestawStudenta = new Przedmiot(Skladnik.Dlugopis, Skladnik.Dzik);
    static readonly Przedmiot Zeszyt = new Przedmiot(Skladnik.Dlugopis, Skladnik.PapierToaletowy);
    static readonly Przedmiot DuszaZlodzieja = new Przedmiot(Skladnik.Dlugopis, Skladnik.RJ45);
    static readonly Przedmiot Myszka = new Przedmiot(Skladnik.Dlugopis, Skladnik.Pendrive);
    static readonly Przedmiot Laptop = new Przedmiot(Skladnik.Jablko, Skladnik.Pendrive);
    static readonly Przedmiot Amarena = new Przedmiot(Skladnik.Jablko, Skladnik.Piwo);
    static readonly Przedmiot PieknaIBestia = new Przedmiot(Skladnik.Jablko, Skladnik.Kebab);
    static readonly Przedmiot DzikiSad = new Przedmiot(Skladnik.Jablko, Skladnik.Dzik);
    static readonly Przedmiot OwocZakazany = new Przedmiot(Skladnik.Jablko, Skladnik.PapierToaletowy);
    static readonly Przedmiot Telefon = new Przedmiot(Skladnik.Jablko, Skladnik.RJ45);
    static readonly Przedmiot KufelBogow = new Przedmiot(Skladnik.Piwo, Skladnik.Piwo);
    static readonly Przedmiot MirekPlany = new Przedmiot(Skladnik.Piwo, Skladnik.Pendrive);
    static readonly Przedmiot KulaBrzekula = new Przedmiot(Skladnik.Piwo, Skladnik.Kebab);
    static readonly Przedmiot KoktajlMolotowa = new Przedmiot(Skladnik.Piwo, Skladnik.Dzik);
    static readonly Przedmiot KacMorderca = new Przedmiot(Skladnik.Piwo, Skladnik.PapierToaletowy);
    static readonly Przedmiot PucharCSA = new Przedmiot(Skladnik.Piwo, Skladnik.RJ45);
    public static readonly Przedmiot Dysk = new Przedmiot(Skladnik.Pendrive, Skladnik.Pendrive);
    static readonly Przedmiot KulaNapedu = new Przedmiot(Skladnik.Pendrive, Skladnik.Kebab);
    static readonly Przedmiot NapedPamieci = new Przedmiot(Skladnik.Pendrive, Skladnik.Dzik);
    static readonly Przedmiot KopiaZapasowa = new Przedmiot(Skladnik.Pendrive, Skladnik.PapierToaletowy);
    static readonly Przedmiot Komputer = new Przedmiot(Skladnik.Pendrive, Skladnik.RJ45);
    static readonly Przedmiot KulaMocy = new Przedmiot(Skladnik.Kebab, Skladnik.Kebab);
    static readonly Przedmiot GranatDymny = new Przedmiot(Skladnik.Kebab, Skladnik.Dzik);
    static readonly Przedmiot OstatniaWieczerza = new Przedmiot(Skladnik.Kebab, Skladnik.PapierToaletowy);
    static readonly Przedmiot Kroplowka = new Przedmiot(Skladnik.Kebab, Skladnik.RJ45);
    static readonly Przedmiot ZawalSerca = new Przedmiot(Skladnik.Dzik, Skladnik.Dzik);
    static readonly Przedmiot SesjaWToalecie = new Przedmiot(Skladnik.Dzik, Skladnik.PapierToaletowy);
    static readonly Przedmiot Maszt6G = new Przedmiot(Skladnik.Dzik, Skladnik.RJ45);
    static readonly Przedmiot StrojKortowski = new Przedmiot(Skladnik.PapierToaletowy, Skladnik.PapierToaletowy);
    static readonly Przedmiot Zapora = new Przedmiot(Skladnik.PapierToaletowy, Skladnik.RJ45);
    static readonly Przedmiot Eduroam = new Przedmiot(Skladnik.RJ45, Skladnik.RJ45);

    // ile sztuk danego przedmiotu nosi (własne + Dysku)
    public int Ma(Przedmiot p)
    {
        int n = 0;
        foreach (Przedmiot x in przedmioty)
            if (x.Equals(p))
                n++;
        foreach (Przedmiot x in przedmiotyDysku)
            if (x.Equals(p))
                n++;
        return n;
    }

    // wszystkie noszone (do statystyk i opisu)
    public List<Przedmiot> NoszonePrzedmioty()
    {
        if (przedmiotyDysku.Count == 0)
            return przedmioty;
        List<Przedmiot> l = new List<Przedmiot>(przedmioty);
        l.AddRange(przedmiotyDysku);
        return l;
    }

    public bool OdpornyNaEfekty { get { return Time.time < odpornyNaEfektyDo; } }
    public bool Niewidzialny { get { return Time.time < niewidzialnyDo; } }
    public bool Podpalony { get { return Time.time < podpalenieDo; } }

    // pancerz i odporność: bonusy z przedmiotów i osłabienia od wrogów (aury, krytyki, koktajl)
    float ModyfikatorObrony(bool magia)
    {
        float bonus = 0f;
        if (stosySesji >= 25 && Ma(SesjaWToalecie) > 0)
            bonus += 20f;
        if (kacUzyty && Ma(KacMorderca) > 0)
            bonus += 20f;
        if (Ma(PucharCSA) > 0 && statystyki.zasieg <= 1)
            bonus += 40f;
        if (Ma(Zapora) > 0)
            bonus += 10f * bijacychMnie;
        return bonus;
    }

    float MnoznikObrony(bool magia)
    {
        float m = 1f;
        if (!magia && (Time.time < rozbiciePancerzaDo || Time.time < aurapancerzaDo))
            m *= 0.7f;
        if (magia && (Time.time < auraMagiiDo || Time.time < rozbicieMagiiDo))
            m *= 0.7f;
        return m;
    }

    // szybkość ataku z przedmiotów (Dziki sad, Granat dymny, Zeszyt)
    float MnoznikSzybkosciPrzedmiotow
    {
        get
        {
            float m = 1f + 0.05f * stosySadu;
            if (Time.time < granatDo)
                m += 0.3f;
            if (Time.time < zeszytDo)
                m += 0.15f;
            return m;
        }
    }

    void ZresetujPrzedmioty()
    {
        podpalenieDo = podpalenieNaSekunde = ogienZaleglosc = 0f;
        odpornyNaEfektyDo = niewidzialnyDo = 0f;
        rozbiciePancerzaDo = aurapancerzaDo = auraMagiiDo = rozbicieMagiiDo = 0f;
        zegarSekundy = zegarEduroam = zegarBrzekul = zegarPucharu = zegarAmareny = zegarWieczerzy = zegarZapory = zegarCiernia = 0f;
        granatDo = zeszytDo = 0f;
        stosySesji = stosyAmareny = stosySadu = bijacychMnie = licznikKoktajlu = 0;
        l4Uzyte = zeszytUzyty = duszaUzyta = kacUzyty = owocTarcza = owocPekl = false;
        ZresetujCechy();
    }

    // ---------- początek i koniec walki ----------

    void PrzedmiotyNaPoczatekWalki()
    {
        ZresetujPrzedmioty();
        if (Jednostka.Pole == null || Jednostka.Pole.NaLawce)
            return;
        // Dysk: 2 losowe gotowe przedmioty na tę walkę
        przedmiotyDysku.Clear();
        int dyski = Ma(Dysk);
        if (dyski > 0)
        {
            List<Przedmiot> gotowe = Przedmioty.Gotowe();
            for (int i = 0; i < 2 * dyski; i++)
            {
                Przedmiot p;
                do p = gotowe[Los.Walka.Range(0, gotowe.Count)]; while (p.Equals(Dysk));
                przedmiotyDysku.Add(p);
            }
            PrzeliczStatystyki();
        }
        float start = Time.time;
        if (Ma(Komputer) > 0)
            odpornyNaEfektyDo = start + 15f;
        if (Ma(Kroplowka) > 0)
            odpornyNaEfektyDo = Mathf.Max(odpornyNaEfektyDo, start + 10f);
        if (Ma(OwocZakazany) > 0)
        {
            DodajTarcze(statystyki.zdrowie * 0.25f, 8f);
            owocTarcza = true;
        }
        CechyNaPoczatekWalki();
    }

    // po walce przedmioty Dysku znikają (przed przeliczeniem pełnego zdrowia na planowanie)
    void PrzedmiotyPoWalce()
    {
        przedmiotyDysku.Clear();
        if (Bazowe != null)
            PrzeliczStatystyki();
        ZresetujPrzedmioty();
    }

    // ---------- co klatkę w walce ----------

    void AktualizujPrzedmioty()
    {
        AktualizujCechy();
        float dt = Time.deltaTime;
        // podpalenie: obrażenia co sekundę (od zdrowia maks.), bez pancerza
        if (Podpalony)
        {
            ogienZaleglosc += podpalenieNaSekunde * dt;
            if (ogienZaleglosc >= 1f)
            {
                ObrazeniaBezPancerza(ogienZaleglosc);
                ogienZaleglosc = 0f;
                if (!Zyje)
                    return;
            }
        }

        // tarcza Owocu pękła albo zgasła -> mocniejszy ult do końca walki
        if (owocTarcza && Tarcza <= 0f)
        {
            owocTarcza = false;
            owocPekl = true;
            LiczbaObrazen.PokazOkrzyk(PunktCelowania + Vector3.up * 0.9f, "Owoc!");
        }

        // raz na walkę przy niskim zdrowiu
        float hp = Zdrowie / Mathf.Max(1f, statystyki.zdrowie);
        if (!zeszytUzyty && hp <= 0.6f && Ma(Zeszyt) > 0)
        {
            zeszytUzyty = true;
            niewidzialnyDo = Time.time + 1.5f;
            zeszytDo = Time.time + 999f;
            foreach (JednostkaBojowa w in Wszystkie)
                if (w.cel == this)
                    w.cel = null;
            EfektDymu.Wydech(transform.position + Vector3.up * 0.3f, Vector3.up, 1f);
        }
        if (!l4Uzyte && hp <= 0.5f && Ma(L4) > 0)
        {
            l4Uzyte = true;
            Ulecz(statystyki.zdrowie * 0.25f);
            LiczbaObrazen.PokazOkrzyk(PunktCelowania + Vector3.up * 0.9f, "L4!");
        }
        if (!duszaUzyta && hp <= 0.4f && Ma(DuszaZlodzieja) > 0)
        {
            duszaUzyta = true;
            DodajTarcze(statystyki.zdrowie * 0.25f, 5f);
        }
        if (!kacUzyty && hp <= 0.4f && Ma(KacMorderca) > 0)
        {
            kacUzyty = true;
            DodajTarcze(statystyki.zdrowie * 0.25f, 5f);
            FalaDzwieku.Wypusc(transform.position, 1f, new Color(0.8f, 0.75f, 0.6f));
        }

        // co sekundę: Kula Mocy (leczenie powyżej połowy zdrowia), aury Telefonu i Kroplówki
        zegarSekundy += dt;
        if (zegarSekundy >= 1f)
        {
            zegarSekundy -= 1f;
            if (Ma(KulaMocy) > 0 && hp > 0.5f)
                Ulecz(statystyki.zdrowie * 0.03f * Ma(KulaMocy));
        }
        bool telefon = Ma(Telefon) > 0, kroplowka = Ma(Kroplowka) > 0;
        if (telefon || kroplowka)
            foreach (JednostkaBojowa w in WrogowieWPromieniu(2))
            {
                if (telefon)
                    w.auraMagiiDo = Time.time + 0.3f;
                if (kroplowka)
                    w.aurapancerzaDo = Time.time + 0.3f;
            }

        if (Ma(Eduroam) > 0 && Co(ref zegarEduroam, 2f))
            Ulecz(statystyki.zdrowie * 0.05f * Ma(Eduroam));
        if (Ma(KulaBrzekula) > 0 && Co(ref zegarBrzekul, 5f))
        {
            foreach (JednostkaBojowa s in Wszystkie)
                if (s.Druzyna == Druzyna && s.Zyje && s.Jednostka.Pole != null && !s.Jednostka.Pole.NaLawce
                    && Plansza.Instancja.Odleglosc(Jednostka.Pole, s.Jednostka.Pole) <= 2)
                    s.Ulecz((s.statystyki.zdrowie - s.Zdrowie) * 0.1f);
            FalaDzwieku.Wypusc(transform.position, 2f, new Color(0.5f, 1f, 0.6f));
        }
        if (Ma(PucharCSA) > 0 && statystyki.zasieg > 1 && Co(ref zegarPucharu, 3f))
            DodajMane(10f);
        if (Ma(Amarena) > 0 && Co(ref zegarAmareny, 5f))
            stosyAmareny += Ma(Amarena);
        if (Ma(OstatniaWieczerza) > 0 && Co(ref zegarWieczerzy, 2f))
        {
            List<JednostkaBojowa> blisko = WrogowieWPromieniu(2);
            if (blisko.Count > 0)
            {
                JednostkaBojowa w = blisko[Los.Walka.Range(0, blisko.Count)];
                w.Podpal(10f);
                FalaDzwieku.Wypusc(w.transform.position, 0.7f, new Color(1f, 0.5f, 0.15f));
            }
        }
        // Zapora: ilu wrogów mnie bije
        if (Ma(Zapora) > 0 && Co(ref zegarZapory, 0.5f))
        {
            bijacychMnie = 0;
            foreach (JednostkaBojowa w in Wszystkie)
                if (w.Druzyna != Druzyna && w.Zyje && w.cel == this)
                    bijacychMnie++;
        }
        if (zegarCiernia > 0f)
            zegarCiernia -= dt;
    }

    // odlicza okres; true co 'okres' sekund
    static bool Co(ref float zegar, float okres)
    {
        zegar += Time.deltaTime;
        if (zegar < okres)
            return false;
        zegar -= okres;
        return true;
    }

    List<JednostkaBojowa> WrogowieWPromieniu(int pola)
    {
        List<JednostkaBojowa> l = new List<JednostkaBojowa>();
        if (Jednostka.Pole == null || Plansza.Instancja == null)
            return l;
        foreach (JednostkaBojowa w in Wszystkie)
            if (w.Druzyna != Druzyna && w.Zyje && w.Jednostka.Pole != null && !w.Jednostka.Pole.NaLawce
                && Plansza.Instancja.Odleglosc(Jednostka.Pole, w.Jednostka.Pole) <= pola)
                l.Add(w);
        return l;
    }

    // ---------- obrażenia ----------

    // mnożnik obrażeń zadawanych przez tę jednostkę celowi
    float MnoznikZadawanych(JednostkaBojowa cel, bool specjalny)
    {
        float m = 1f;
        if (Ma(ZestawStudenta) > 0 && cel.statystyki.zdrowie > 1600f)
            m += 0.25f;
        if (Ma(KulaNapedu) > 0 && cel.Tarcza > 0f)
            m += 0.25f;
        m += 0.15f * Ma(MirekPlany);
        m += 0.06f * Ma(ZawalSerca);
        m += 0.02f * stosySesji;
        if (l4Uzyte && !specjalny)
            m += 0.25f;
        m += BonusObrazenCech();
        if (specjalny)
        {
            m += 0.06f * stosyAmareny;
            if (owocPekl)
                m += 0.3f;
        }
        return m;
    }

    // mnożnik obrażeń otrzymywanych (Kopia Zapasowa)
    float MnoznikOtrzymywanych()
    {
        if (Ma(KopiaZapasowa) == 0)
            return 1f;
        return Zdrowie > statystyki.zdrowie * 0.5f ? 0.75f : 0.85f;
    }

    // po zadaniu obrażeń: kradzież życia, podpalenia, rozbicie pancerza
    void PoZadaniuObrazen(JednostkaBojowa cel, float zadane, bool krytyk, bool specjalny)
    {
        float wampir = 0.2f * (Ma(JablkoDlugopis) + Ma(DuszaZlodzieja)) + 0.15f * Ma(MirekPlany);
        if (wampir > 0f && zadane > 0f)
            Ulecz(zadane * wampir);
        if (!cel.Zyje)
            return;
        if (specjalny && Ma(PieknaIBestia) > 0)
            cel.Podpal(10f);
        if (!specjalny && Ma(ZawalSerca) > 0)
            cel.Podpal(5f);
        if (krytyk && Ma(NapedPamieci) > 0)
            cel.rozbiciePancerzaDo = Time.time + 3f;
        CechyPoTrafieniu(cel);
    }

    // trafiony: Strój kortowski rani wrogów obok (raz na 2 s)
    void PoOtrzymaniuObrazen(JednostkaBojowa atakujacy, bool specjalny)
    {
        if (!specjalny && Ma(StrojKortowski) > 0 && zegarCiernia <= 0f && Zyje)
        {
            zegarCiernia = 2f;
            foreach (JednostkaBojowa w in WrogowieWPromieniu(1))
                w.OtrzymajObrazenia(statystyki.zdrowie * 0.06f, this, false, true);
            FalaDzwieku.Wypusc(transform.position, 1.1f, new Color(0.85f, 0.85f, 0.8f));
        }
    }

    // ogień: obrażenia prosto ze zdrowia (najpierw tarcza)
    void ObrazeniaBezPancerza(float ile)
    {
        if (!Zyje || ile <= 0f || PowtarzaRokTeraz)
            return;
        ile *= Walka.MnoznikDogrywki;
        LiczbaObrazen.Pokaz(PunktCelowania + Vector3.up * 0.6f, ile, false, false);
        PrzyjeteWWalce += Mathf.Min(Zdrowie + Tarcza, ile);
        ManaZObrazen(ile, ile);
        float naTarcze = Mathf.Min(Tarcza, ile);
        Tarcza -= naTarcze;
        Zdrowie = Mathf.Max(0f, Zdrowie - (ile - naTarcze));
        if (Zdrowie <= 0f && !PowtarzaRok())
            Zgin();
    }

    // podpalenie: 1% zdrowia maks. na sekundę i -33% leczenia
    public void Podpal(float sekundy)
    {
        if (!Zyje || sekundy <= 0f)
            return;
        podpalenieNaSekunde = statystyki.zdrowie * 0.01f;
        podpalenieDo = Mathf.Max(podpalenieDo, Time.time + sekundy);
    }

    // ---------- ataki i ulty ----------

    // ult krytuje sam z siebie (fizyczny) albo dzięki Myszce / Laptopowi
    public bool UltMozeKrytowac { get { return Statystyki.UltKrytuje(statystyki.umiejetnosc) || Ma(Myszka) > 0 || Ma(Laptop) > 0 || specjalistaUlt; } }

    bool KrytykUlta()
    {
        return UltMozeKrytowac && Los.Walka.Value < statystyki.szansaNaKrytyka;
    }

    // każdy zwykły atak: mana Zestawu, Dziki sad, Sesja, Koktajl co 3. atak, Maszt 6G w drugiego wroga
    void PrzedmiotyPrzyAtaku(JednostkaBojowa wrog, float obr)
    {
        CechyPrzyAtaku(wrog, obr);
        if (Ma(ZestawProwadzacego) > 0)
            DodajMane(5f * Ma(ZestawProwadzacego));
        stosySadu = Mathf.Min(15 * Ma(DzikiSad), stosySadu + Ma(DzikiSad));
        if (Ma(SesjaWToalecie) > 0)
            stosySesji = Mathf.Min(25, stosySesji + 1);
        if (Ma(KoktajlMolotowa) > 0 && ++licznikKoktajlu >= 3)
        {
            licznikKoktajlu = 0;
            foreach (JednostkaBojowa w in NajblizsiWrogowie(3, null))
            {
                w.OtrzymajObrazenia(statystyki.obrazenia * 0.7f, this, false, true);
                w.rozbicieMagiiDo = Time.time + 5f;
                FalaDzwieku.Wypusc(w.transform.position, 0.8f, new Color(1f, 0.45f, 0.1f));
            }
        }
        if (Ma(Maszt6G) > 0)
        {
            List<JednostkaBojowa> drugi = NajblizsiWrogowie(1, wrog);
            if (drugi.Count > 0 && drugi[0] != null)
                drugi[0].OtrzymajObrazenia(obr * 0.5f, this, false, false);
        }
    }

    // ult: Kufel zostawia manę, Granat przyspiesza, a wrogów z Telefonem obok kopie prąd
    void PoUlcie()
    {
        Mana = Ma(KufelBogow) > 0 ? Mathf.Min(statystyki.maksMana, 20f * Ma(KufelBogow)) : 0f;
        if (Ma(GranatDymny) > 0)
            granatDo = Time.time + 4f;
        if (Jednostka.Pole == null)
            return;
        foreach (JednostkaBojowa w in WrogowieWPromieniu(2))
            if (w.Ma(Telefon) > 0)
            {
                OtrzymajObrazenia(statystyki.zdrowie * 0.08f, w, false, true);
                FalaDzwieku.Wypusc(transform.position, 0.8f, new Color(0.5f, 0.8f, 1f));
                break;
            }
    }
}
