using UnityEngine;

// Co robi atak specjalny (ult) poza zadaniem obrażeń
public enum RodzajUmiejetnosci
{
    MocnyAtak,          // tylko mnożnik obrażeń (Adrian, Jackob - komputer)
    TrzyCele,           // trafia kilku wrogów naraz; wręcz tylko tych obok (Piotr)
    Odrzut,             // odpycha o pole, zderzenie z wrogiem ogłusza obu (Wera)
    Leczenie,           // leczy się o część maks. zdrowia
    OgluszenieITarcza,  // ogłusza cel i daje sobie tarczę (Dziekan)
    Wirowanie,          // kręci się na głowie: szybsze ataki w losowych wrogów, leczy sojuszników (Profesor P)
    Szarza,             // szarżuje na najdalszego wroga w pobliżu, ogłusza mijanych (Czeczek)
    Biesiada,           // gra na akordeonie: fale dźwięku ranią wrogów obok, na koniec leczy się (Dominik)
    RozbiciePiwa,       // rozbija puszkę o głowę wroga: mocny cios i ogłuszenie (Kondziu)
    Wejscie,            // rozbija flaszkę o wroga: uderza wszystkich wrogów obok i dostaje tarczę (Karol)
    Zbicie,             // siatkarskie zbicie z wyskoku: mocny cios, wróg wylatuje w górę i jest ogłuszony (Dioda)
    Buch,               // buch z sziszy: chmura dymu w wrogów przed sobą - wolniej atakują i nie zbierają many (Władek)
    Bumerang            // rzuca kijem jak bumerangiem w najdalszego wroga, trafia wszystkich po drodze tam i z powrotem (Kamila)
}

// Statystyki bohatera wzorowane na TFT. Jeden plik na bohatera:
// Assets > Create > WMiI Fight Tactics > Statystyki bohatera
[CreateAssetMenu(menuName = "WMiI Fight Tactics/Statystyki bohatera", fileName = "Statystyki")]
public class Statystyki : ScriptableObject
{
    [Header("Opis")]
    public string nazwa = "Bohater";
    [Tooltip("Koszt w sklepie (1-5 złota), jak w TFT")]
    [Range(1, 5)] public int koszt = 1;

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
    [Tooltip("Moc umiejętności (AP), 100 = 100%")]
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
    public RodzajUmiejetnosci umiejetnosc = RodzajUmiejetnosci.MocnyAtak;
    [Tooltip("TrzyCele: ilu wrogów trafia naraz")]
    public int liczbaCelow = 3;
    [Tooltip("Odrzut / OgluszenieITarcza: ile sekund trwa ogłuszenie")]
    public float czasOgluszenia = 1.5f;
    [Tooltip("Leczenie: ile maks. zdrowia leczy (0.1 = 10%)")]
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

    // obrażenia po pancerzu / odporności (wzór z TFT)
    public static float PoRedukcji(float obrazenia, float odpornosc)
    {
        return obrazenia * 100f / (100f + Mathf.Max(0f, odpornosc));
    }
}
