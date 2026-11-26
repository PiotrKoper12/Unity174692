using UnityEngine;

// Co robi atak specjalny (ult) poza zadaniem obrażeń
public enum RodzajUmiejetnosci
{
    MocnyAtak,          // tylko mnożnik obrażeń (Adrian, Jackob - komputer)
    TrzyCele,           // trafia kilku wrogów naraz; wręcz tylko tych obok (Piotr)
    Odrzut,             // odpycha o pole, zderzenie z wrogiem ogłusza obu (Wera)
    Leczenie,           // leczy się o część maks. zdrowia
    OgluszenieITarcza,  // ogłusza cel i daje sobie tarczę (Dziekan)
    Wirowanie,          // kręci się na głowie: szybsze ataki w losowych wrogów, leczy sojuszników (PioJas)
    Szarza,             // szarżuje na najdalszego wroga w pobliżu, ogłusza mijanych (Czeczek)
    Biesiada,           // gra na akordeonie: fale dźwięku ranią wrogów obok, na koniec leczy się (Dominik)
    RozbiciePiwa,       // rozbija puszkę o głowę wroga: mocny cios i ogłuszenie (Kondziu)
    Wejscie,            // rozbija flaszkę o wroga: uderza wszystkich wrogów obok i dostaje tarczę (Karol)
    Zbicie,             // siatkarskie zbicie z wyskoku: mocny cios, wróg wylatuje w górę i jest ogłuszony (Dioda)
    Buch,               // buch z sziszy: chmura dymu w wrogów przed sobą - wolniej atakują i nie zbierają many (Władek)
    Bumerang,           // rzuca kijem jak bumerangiem w najdalszego wroga, trafia wszystkich po drodze tam i z powrotem (Kamila)
    Laser,              // przez cały cast laser w atakowanego wroga aż do krawędzi planszy, rani wszystkich na linii (Sobczyński)
    Plusiki,            // breakdance: do każdego sojusznika na planszy leci plusik, leczy o część jego maks. zdrowia (Pani z Dziekanatu)
    LejcieGo,           // łapie bitego wroga na linę, przerzuca za plecy i krzyczy "Lejcie Go!" - członkowie RWSS w zasięgu biją go (Michał)
    Strzal,             // kładzie piłkę i strzela w wroga: odrzut o kilka pól i ogłuszenie, w kogo wpadnie - też ogłuszony (Szypułka)
    Deszcz,             // deszcz pocisków w największe skupisko wrogów (okrąg o średnicy 3 pól) (Dima)
    Armata,             // wyciąga mini armatę pirata i strzela kulą: duże obrażenia, dym z lufy i wybuch (Krzychu)
    Roboty,             // nie atakuje - steruje robotami (Spot); manę dostaje z trafień robotów, ult dokłada robota albo je naprawia (Malina)
    Oberek,             // ludowy taniec z wirowaniem: rani wrogów obok i spowalnia ich ruch i ataki (Dominika)
    Ochrona,            // tarcza (do zbicia) i osłona przed jednym ultem dla sojusznika z najmniejszym zdrowiem (Szczypiorek)
    Gunplay,            // strzela z kija (0 obrażeń) aż do pierwszego ulta: laser przez całą planszę, kij rośnie i od tej pory strzały bolą (Wojtek)
    Rozbieg,            // odskok, nabieg i kopnięcie: ogłuszenie, tarcza i wzmocnienie obrony (Żakoś)
    Prowokacja          // "do tablicy": wrogowie wokół muszą bić jego, obrażenia i tarcza (Czereśnia)
}

// Cechy (klasy) bohaterów - jak cechy w TFT, dają premie za skład drużyny
public enum Cecha { RWSS, Imprezowicz, Siatkarz, Kujon, Matematyk, Specjalista, Wykladowca, SerceWydzialu, Dziekanat, WiecznyStudent, Prezes, Tequila }

// Statystyki bohatera wzorowane na TFT. Jeden plik na bohatera:
// Assets > Create > WMiI Fight Tactics > Statystyki bohatera
[CreateAssetMenu(menuName = "WMiI Fight Tactics/Statystyki bohatera", fileName = "Statystyki")]
public class Statystyki : ScriptableObject
{
    [Header("Opis")]
    public string nazwa = "Bohater";
    [Tooltip("Koszt w sklepie (1-5 złota), jak w TFT")]
    [Range(1, 5)] public int koszt = 1;
    [Tooltip("Cechy (klasy) bohatera, np. RWSS")]
    public Cecha[] cechy = new Cecha[0];

    [Header("Przetrwanie")]
    [Tooltip("Punkty zdrowia (HP)")]
    public float zdrowie = 600f;
    [Tooltip("Pancerz - zmniejsza obrażenia fizyczne: obrażenia × 100 / (100 + pancerz)")]
    public float pancerz = 25f;
    [Tooltip("Odporność na magię - działa tak samo jak pancerz, ale na obrażenia magiczne")]
    public float odpornoscNaMagie = 25f;

    [Header("Atak")]
    [Tooltip("Obrażenia od ataku (AD)")]
    public float obrazenia = 50f;
    [Tooltip("Szybkość ataku - ile ataków na sekundę")]
    public float szybkoscAtaku = 0.7f;
    [Tooltip("Zasięg w polach (1 = walka wręcz)")]
    [Min(1)] public int zasieg = 1;
    [Tooltip("Szansa na trafienie krytyczne (0-1), w TFT bazowo 25%")]
    [Range(0f, 1f)] public float szansaNaKrytyka = 0.25f;
    [Tooltip("Mnożnik obrażeń krytycznych, w TFT bazowo 1.4 (140%)")]
    public float mnoznikKrytyka = 1.4f;

    [Header("Umiejętność i mana")]
    [Tooltip("Moc ulta (jak AP), 100 = 100%. Przedmioty (Jabłko, Cydr) ją podnoszą - już wliczona w mnoznikSpecjalnego, tu do opisu")]
    public float mocUmiejetnosci = 100f;
    public float maksMana = 60f;
    public float manaNaStart = 0f;
    [Tooltip("Mana za każdy atak (w TFT 10)")]
    public float manaZaAtak = 10f;

    [Header("Ruch")]
    [Tooltip("Prędkość chodzenia w metrach na sekundę (pole ma ok. 2,2 m)")]
    public float predkoscRuchu = 2.5f;

    [Header("Atak specjalny")]
    [Tooltip("Jak mana dojdzie do maksimum, następny atak jest specjalny i zeruje manę")]
    public bool maAtakSpecjalny = false;
    [Tooltip("Mnożnik obrażeń ataku specjalnego")]
    public float mnoznikSpecjalnego = 3f;
    // bonus do ataku z przedmiotów (np. 0,5 = +50%) - do opisu ultów magicznych, które od niego nie rosną
    [System.NonSerialized] public float bonusAD;
    public RodzajUmiejetnosci umiejetnosc = RodzajUmiejetnosci.MocnyAtak;
    [Tooltip("TrzyCele: ilu wrogów trafia naraz")]
    public int liczbaCelow = 3;
    [Tooltip("Odrzut / OgluszenieITarcza: ile sekund trwa ogłuszenie")]
    public float czasOgluszenia = 1.5f;
    [Tooltip("Leczenie / Plusiki: ile maks. zdrowia leczy (0.1 = 10%)")]
    public float leczenie = 0.1f;
    [Tooltip("OgluszenieITarcza: tarcza jako część maks. zdrowia (0.2 = 20%)")]
    public float tarcza = 0.2f;
    [Tooltip("OgluszenieITarcza: ile sekund trzyma tarcza")]
    public float czasTarczy = 4f;
    [Tooltip("Wirowanie: ile sekund trwa")]
    public float czasWirowania = 4f;
    [Tooltip("Wirowanie: mnożnik szybkości ataku")]
    public float przyspieszenieWirowania = 2.5f;
    [Tooltip("Wirowanie: każdy sojusznik leczy się o taką część zadanych obrażeń (0.25 = 25%)")]
    public float leczenieZObrazen = 0.25f;
    [Tooltip("Szarza: w jakim promieniu (w polach) szuka najdalszego wroga")]
    public int zasiegSzarzy = 3;
    [Tooltip("Biesiada: ile fal dźwięku i jaka część obrażeń ataku na falę")]
    public int liczbaFal = 2;
    public float obrazeniaFali = 0.6f;
    [Tooltip("Buch: zasięg chmury w polach, ile sekund trwa i mnożnik szybkości ataku zadymionych")]
    public int zasiegDymu = 2;
    public float czasDymu = 2f;
    public float spowolnienieDymu = 0.5f;
    [Tooltip("LejcieGo: na ile sekund osłabia złapanego wroga i o ile zmniejsza mu pancerz i odporność na magię (0.4 = -40%)")]
    public float czasOslabienia = 3f;
    public float oslabienie = 0.4f;
    [Tooltip("Strzal: o ile pól odlatuje trafiony i ile sekund ogłuszenia dostaje ten, w kogo wpadnie")]
    public int odrzutPol = 2;
    public float ogluszenieZderzenia = 2f;
    [Tooltip("Deszcz: ile sekund sypią się pociski (obrażenia: mnoznikSpecjalnego × atak na wroga, rozłożone w czasie)")]
    public float czasDeszczu = 1.5f;
    [Tooltip("Roboty: ile robotów naraz; przy komplecie ult naprawia je o część HP i przyspiesza ataki na kilka sekund")]
    public int maksRobotow = 3;
    public float naprawaRobotow = 0.3f;
    public float przyspieszenieRobotow = 0.3f;
    public float czasPrzyspieszenia = 3f;
    [Tooltip("Robot: ile many dostaje operator za każde trafienie robota")]
    public float manaDlaOperatora = 5f;
    [Tooltip("Roboty: mana za każdego straconego robota i na sekundę, gdy nie ma żadnego")]
    public float manaZaUtrateRobota = 20f;
    public float manaBezRobotow = 6f;
    [Tooltip("Oberek: ile sekund wiruje; spowolnienie trafionych (0.3 = -30% ruchu i ataków) i jak długo trwa")]
    public float czasOberka = 2f;
    public float spowolnienieOberka = 0.3f;
    public float czasSpowolnienia = 2f;
    [Tooltip("Ochrona: ile sekund trwa osłona przed ultem (tarcza = atak × mnożnik ulta, trzyma do zbicia)")]
    public float czasOchrony = 1.5f;
    [Tooltip("Rozbieg: o ile rośnie pancerz i odporność na magię (na czas tarczy)")]
    public float wzmocnienieObrony = 40f;
    [Tooltip("Prowokacja: ile sekund wrogowie muszą atakować tylko jego")]
    public float czasProwokacji = 2f;
    [Tooltip("Prowokacja: zasięg w polach")]
    public int zasiegProwokacji = 2;

    // ---------- gwiazdki (jak w TFT) ----------
    // baza rośnie z kosztem, a 3 gwiazdki drogich postaci są dużo mocniejsze niż tanich
    static readonly float[] MnoznikKosztu = { 1f, 1.15f, 1.4f, 1.7f, 1.85f };   // HP i atak, koszt 1..5
    static readonly float[] Staty3 = { 3.2f, 3.4f, 3.8f, 5f, 8f };               // HP i atak na 3★ (2★ zawsze ×1,8)
    static readonly float[] Ult2 = { 1.5f, 1.5f, 1.6f, 1.7f, 1.8f };
    static readonly float[] Ult3 = { 2.25f, 2.5f, 3.5f, 7f, 15f };
    static readonly float[] Efekty2 = { 1.1f, 1.1f, 1.15f, 1.2f, 1.25f };      // czasy ogłuszeń, leczenie, roboty...
    static readonly float[] Efekty3 = { 1.25f, 1.35f, 1.6f, 2.5f, 3f };

    // kopia statystyk dla postaci z danymi gwiazdkami; koszt < 1 = koszt z tych statystyk
    // (robot Maliny bierze koszt Maliny)
    public Statystyki ZGwiazdkami(int gwiazdki, int kosztDoMnoznika = -1)
    {
        int k = Mathf.Clamp(kosztDoMnoznika < 1 ? koszt : kosztDoMnoznika, 1, 5) - 1;
        int g = Mathf.Clamp(gwiazdki, 1, 3);
        Statystyki s = Instantiate(this);
        s.name = name;
        float staty = g == 1 ? 1f : g == 2 ? 1.7f : Staty3[k];
        float ult = g == 1 ? 1f : g == 2 ? Ult2[k] : Ult3[k];
        float ef = g == 1 ? 1f : g == 2 ? Efekty2[k] : Efekty3[k];
        s.zdrowie = zdrowie * staty * MnoznikKosztu[k];
        s.obrazenia = obrazenia * staty * MnoznikKosztu[k];
        // ult liczy się z ataku (już ×staty) - mnożnik ulta dociąga do swojej wartości
        s.mnoznikSpecjalnego = mnoznikSpecjalnego * ult / staty;
        s.czasOgluszenia = czasOgluszenia * ef;
        s.leczenie = leczenie * ef;
        s.tarcza = tarcza * ef;
        s.czasTarczy = czasTarczy * ef;
        s.czasWirowania = czasWirowania * ef;
        s.leczenieZObrazen = leczenieZObrazen * ef;
        s.czasDymu = czasDymu * ef;
        s.spowolnienieDymu = Mathf.Min(0.8f, spowolnienieDymu * ef);
        s.czasOslabienia = czasOslabienia * ef;
        s.oslabienie = Mathf.Min(0.8f, oslabienie * ef);
        s.ogluszenieZderzenia = ogluszenieZderzenia * ef;
        s.czasDeszczu = czasDeszczu * ef;
        s.naprawaRobotow = naprawaRobotow * ef;
        s.przyspieszenieRobotow = przyspieszenieRobotow * ef;
        s.czasPrzyspieszenia = czasPrzyspieszenia * ef;
        s.czasOberka = czasOberka * ef;
        s.spowolnienieOberka = Mathf.Min(0.8f, spowolnienieOberka * ef);
        s.czasSpowolnienia = czasSpowolnienia * ef;
        s.czasOchrony = czasOchrony * ef;
        s.czasProwokacji = czasProwokacji * ef;
        s.wzmocnienieObrony = wzmocnienieObrony * ef;
        s.liczbaCelow = Mathf.Max(liczbaCelow, Mathf.RoundToInt(liczbaCelow * ef));
        s.liczbaFal = Mathf.Max(liczbaFal, Mathf.RoundToInt(liczbaFal * ef));
        s.maksRobotow = Mathf.Max(maksRobotow, Mathf.RoundToInt(maksRobotow * ef));
        return s;
    }

    public bool Ma(Cecha cecha)
    {
        return cechy != null && System.Array.IndexOf(cechy, cecha) >= 0;
    }

    // obrażenia po pancerzu / odporności (wzór z TFT)
    // ulty "fizyczne" (cios, strzał, kopnięcie, pociski) krytują same z siebie; magiczne i wspierające tylko z Myszką albo Laptopem
    public static bool UltKrytuje(RodzajUmiejetnosci u)
    {
        switch (u)
        {
            case RodzajUmiejetnosci.MocnyAtak:
            case RodzajUmiejetnosci.TrzyCele:
            case RodzajUmiejetnosci.RozbiciePiwa:
            case RodzajUmiejetnosci.Zbicie:
            case RodzajUmiejetnosci.Bumerang:
            case RodzajUmiejetnosci.Strzal:
            case RodzajUmiejetnosci.Deszcz:
            case RodzajUmiejetnosci.Armata:
            case RodzajUmiejetnosci.Gunplay:
            case RodzajUmiejetnosci.Rozbieg:
            case RodzajUmiejetnosci.Wirowanie:
                return true;
            default:
                return false;
        }
    }

    public static float PoRedukcji(float obrazenia, float odpornosc)
    {
        return obrazenia * 100f / (100f + Mathf.Max(0f, odpornosc));
    }
}
