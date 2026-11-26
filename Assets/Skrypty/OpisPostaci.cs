using System.Text;
using UnityEngine;

// Teksty do panelu bohatera (najechanie na kartę w sklepie albo na bohatera na planszy), w stylu TFT:
// cechy, statystyki w dwóch kolumnach, opis ulta z prawdziwą liczbą, skalowaniem (% AD) i typem obrażeń.
// Zwykłe ataki zadają obrażenia fizyczne (zmniejsza je pancerz), ulty - magiczne (odporność na magię).
public static class OpisPostaci
{
    // kolory jak w TFT
    public const string KolorAD = "#FF9A6A";
    public const string KolorMagia = "#B79CFF";
    public const string KolorLecz = "#7CDB7C";
    public const string KolorTarcza = "#E6E6E6";
    public const string KolorMana = "#6FA8FF";
    public const string KolorSzary = "#9A9A9A";

    public static string Cecha(Cecha c)
    {
        switch (c)
        {
            case global::Cecha.Wykladowca: return "Wykładowca";
            case global::Cecha.SerceWydzialu: return "Serce Wydziału";
            case global::Cecha.WiecznyStudent: return "Wieczny Student";
            default: return c.ToString();
        }
    }

    public static string NazwaUlta(RodzajUmiejetnosci u)
    {
        switch (u)
        {
            case RodzajUmiejetnosci.MocnyAtak: return "Mocny atak";
            case RodzajUmiejetnosci.TrzyCele: return "Zamach";
            case RodzajUmiejetnosci.Odrzut: return "Odrzut";
            case RodzajUmiejetnosci.Leczenie: return "Leczenie";
            case RodzajUmiejetnosci.OgluszenieITarcza: return "Ogłuszenie i tarcza";
            case RodzajUmiejetnosci.Wirowanie: return "Wirowanie";
            case RodzajUmiejetnosci.Szarza: return "Szarża";
            case RodzajUmiejetnosci.Biesiada: return "Biesiada";
            case RodzajUmiejetnosci.RozbiciePiwa: return "Rozbicie piwa";
            case RodzajUmiejetnosci.Wejscie: return "Wejście";
            case RodzajUmiejetnosci.Zbicie: return "Zbicie";
            case RodzajUmiejetnosci.Buch: return "Buch";
            case RodzajUmiejetnosci.Bumerang: return "Bumerang";
            case RodzajUmiejetnosci.Laser: return "Laser";
            case RodzajUmiejetnosci.Plusiki: return "Plusiki";
            case RodzajUmiejetnosci.LejcieGo: return "Lejcie Go!";
            case RodzajUmiejetnosci.Strzal: return "Strzał";
            case RodzajUmiejetnosci.Deszcz: return "Deszcz pocisków";
            case RodzajUmiejetnosci.Armata: return "Armata";
            case RodzajUmiejetnosci.Roboty: return "Roboty";
            case RodzajUmiejetnosci.Oberek: return "Oberek";
            case RodzajUmiejetnosci.Ochrona: return "Osłona";
            case RodzajUmiejetnosci.Gunplay: return "Gunplay";
            case RodzajUmiejetnosci.Rozbieg: return "Z rozbiegu";
            case RodzajUmiejetnosci.Prowokacja: return "Do tablicy!";
            default: return u.ToString();
        }
    }

    static int Proc(float x) { return Mathf.RoundToInt(x * 100f); }
    static string F(float x) { return x.ToString("0.#"); }
    static string B(string x) { return "<b><color=#FFFFFF>" + x + "</color></b>"; }
    static string Sek(float x) { return B(F(x)) + " s"; }
    static string Pr(float x) { return B(Proc(x) + "%"); }

    // obrażenia ulta jak w TFT: liczba, w nawiasie skalowanie (% ataku, już z mocą ulta), potem typ
    static string Dmg(Statystyki s, float mnoz = 1f)
    {
        float m = s.mnoznikSpecjalnego * mnoz;
        // ult magiczny nie rośnie od ataku z przedmiotów - procent liczony od ataku bez nich
        bool fiz = Statystyki.UltKrytuje(s.umiejetnosc);
        string skala = fiz || s.bonusAD <= 0f ? Proc(m) + "% AD" : Proc(m * (1f + s.bonusAD)) + "% bazowego AD";
        return B(Mathf.RoundToInt(s.obrazenia * m).ToString()) + " <color=" + KolorSzary + ">(" + skala + ")</color> <color=" + KolorMagia + ">obrażeń magicznych</color>";
    }

    // tarcza / leczenie z procentu zdrowia
    static string ZZdrowia(float ulamek, string kolor) { return "<color=" + kolor + ">" + Proc(ulamek) + "% maks. zdrowia</color>"; }

    public static string OpisUlta(Statystyki s)
    {
        switch (s.umiejetnosc)
        {
            case RodzajUmiejetnosci.MocnyAtak:
                return "Następny atak zadaje " + Dmg(s) + ".";
            case RodzajUmiejetnosci.TrzyCele:
                return "Zamach trafia do " + B(s.liczbaCelow.ToString()) + " wrogów w zasięgu, każdemu " + Dmg(s) + ".";
            case RodzajUmiejetnosci.Odrzut:
                return "Kopnięcie zadaje " + Dmg(s) + " i odrzuca cel o pole. Jeśli wpadnie na innego wroga, obaj są ogłuszeni na " + Sek(s.czasOgluszenia) + ".";
            case RodzajUmiejetnosci.Leczenie:
                return "Cios za " + Dmg(s) + ", potem leczy się o " + ZZdrowia(s.leczenie, KolorLecz) + ".";
            case RodzajUmiejetnosci.OgluszenieITarcza:
                return "Uderza cel za " + Dmg(s) + " i ogłusza go na " + Sek(s.czasOgluszenia) + ". Dostaje tarczę " + ZZdrowia(s.tarcza, KolorTarcza) + " na " + Sek(s.czasTarczy) + ".";
            case RodzajUmiejetnosci.Wirowanie:
                return "Przez " + Sek(s.czasWirowania) + " kręci się na głowie i szybko atakuje losowych wrogów: każde trafienie zadaje " + Dmg(s) + ", a sojusznicy leczą się o " + Pr(s.leczenieZObrazen) + " zadanych obrażeń.";
            case RodzajUmiejetnosci.Szarza:
                return "Szarżuje na najdalszego wroga do " + B(s.zasiegSzarzy.ToString()) + " pól i zadaje mu " + Dmg(s) + ". Wszystkich na drodze podrzuca i ogłusza na " + Sek(s.czasOgluszenia) + ".";
            case RodzajUmiejetnosci.Biesiada:
                return "Gra na akordeonie: " + B(s.liczbaFal.ToString()) + " fale dźwięku, każda zadaje " + Dmg(s, s.obrazeniaFali) + " wrogom obok. Na koniec leczy się o " + ZZdrowia(s.leczenie, KolorLecz) + ".";
            case RodzajUmiejetnosci.RozbiciePiwa:
                return "Rozbija puszkę o głowę celu: " + Dmg(s) + " i ogłuszenie na " + Sek(s.czasOgluszenia) + ".";
            case RodzajUmiejetnosci.Wejscie:
                return "Rozbija flaszkę: " + Dmg(s) + " celowi i wszystkim wrogom w zasięgu. Dostaje tarczę " + ZZdrowia(s.tarcza, KolorTarcza) + " na " + Sek(s.czasTarczy) + ".";
            case RodzajUmiejetnosci.Zbicie:
                return "Zbicie z wyskoku: " + Dmg(s) + ", cel wylatuje w górę i jest ogłuszony na " + Sek(s.czasOgluszenia) + ".";
            case RodzajUmiejetnosci.Buch:
                return "Wydmuchuje dym w stożek przed sobą (do " + B(s.zasiegDymu.ToString()) + " pól): " + Dmg(s) + ", a przez " + Sek(s.czasDymu) + " trafieni atakują o " + Pr(s.spowolnienieDymu) + " wolniej i nie zbierają many.";
            case RodzajUmiejetnosci.Bumerang:
                return "Rzuca kijem w najdalszego wroga: " + Dmg(s) + " każdemu po drodze (w drodze powrotnej połowa), a cel jest ogłuszony na " + Sek(s.czasOgluszenia) + ". Po złapaniu kija Kamila leczy się o " + B("20%") + " zadanych obrażeń i przez " + Sek(4f) + " atakuje o " + B("40%") + " szybciej.";
            case RodzajUmiejetnosci.Laser:
                return "Oślepia cel laserem (ogłuszenie na " + Sek(s.czasOgluszenia) + ") i świeci nim aż do krawędzi planszy: łącznie " + Dmg(s) + " każdemu wrogowi na szerokiej linii, a trafieni mają -30% odporności na magię na 4 s. W trakcie osłania się tarczą " + ZZdrowia(s.tarcza, KolorTarcza) + ".";
            case RodzajUmiejetnosci.Plusiki:
                return "Breakdance: każdy sojusznik na planszy dostaje plusik, który leczy " + ZZdrowia(s.leczenie, KolorLecz)
                    + (s.tarcza > 0f ? " i daje tarczę " + ZZdrowia(s.tarcza, KolorTarcza) + " na " + Sek(s.czasTarczy) : "") + ".";
            case RodzajUmiejetnosci.LejcieGo:
                return "Łapie cel na linę: " + Dmg(s) + ", przerzuca go za plecy i osłabia: -" + Pr(s.oslabienie) + " pancerza i odporności na magię na " + Sek(s.czasOslabienia) + ". Sojusznicy z RWSS w zasięgu od razu go biją.";
            case RodzajUmiejetnosci.Strzal:
                return "Strzał z piłki: " + Dmg(s) + ", cel odlatuje o " + B(s.odrzutPol.ToString()) + " pola i jest ogłuszony na " + Sek(s.czasOgluszenia) + ". Wrogowie, nad którymi przeleci, na " + Sek(s.ogluszenieZderzenia) + ".";
            case RodzajUmiejetnosci.Deszcz:
                return "Przez " + Sek(s.czasDeszczu) + " sypie pociskami w największe skupisko wrogów (okrąg o średnicy 3 pól): łącznie " + Dmg(s) + " każdemu w środku.";
            case RodzajUmiejetnosci.Armata:
                return "Wyciąga mini armatę pirata i strzela kulą: " + Dmg(s) + ".";
            case RodzajUmiejetnosci.Roboty:
                return "Nie atakuje - steruje robotami Spot (manę dostaje z ich trafień). Ult dokłada robota (maks. " + B(s.maksRobotow.ToString()) + "), a przy komplecie naprawia je o " + Pr(s.naprawaRobotow) + " zdrowia i przyspiesza.";
            case RodzajUmiejetnosci.Oberek:
                return "Przez " + Sek(s.czasOberka) + " tańczy oberka: łącznie " + Dmg(s) + " wrogom obok i spowolnienie o " + Pr(s.spowolnienieOberka) + " na " + Sek(s.czasSpowolnienia) + ".";
            case RodzajUmiejetnosci.Rozbieg:
                return "Odskakuje i kopie z rozbiegu: " + Dmg(s) + " i ogłuszenie na " + Sek(s.czasOgluszenia) + ". Dostaje tarczę " + ZZdrowia(s.tarcza, KolorTarcza) + " i " + B("+" + F(s.wzmocnienieObrony)) + " pancerza oraz odporności na magię na " + Sek(s.czasTarczy) + ".";
            case RodzajUmiejetnosci.Prowokacja:
                return "Uderza tablicą o ziemię: wrogowie do " + B(s.zasiegProwokacji.ToString()) + " pól dostają " + Dmg(s) + " i przez " + Sek(s.czasProwokacji) + " muszą atakować tylko jego. Dostaje tarczę " + ZZdrowia(s.tarcza, KolorTarcza) + " na " + Sek(s.czasTarczy) + ".";
            case RodzajUmiejetnosci.Gunplay:
                return "Przyszedł na walkę z kijem zamiast pistoletu - do pierwszego ulta jego strzały zadają 0. Ult: laser przez całą planszę za " + Dmg(s) + " każdemu na linii, a kij rośnie i od tej pory strzały bolą.";
            case RodzajUmiejetnosci.Ochrona:
                return "Sojusznik z najmniejszym zdrowiem dostaje tarczę " + B(Mathf.RoundToInt(s.obrazenia * s.mnoznikSpecjalnego).ToString()) + " <color=" + KolorSzary + ">(" + Proc(s.mnoznikSpecjalnego * (1f + s.bonusAD)) + (s.bonusAD > 0f ? "% bazowego AD" : "% AD") + ")</color> (trzyma, aż ktoś ją zbije) i osłonę na " + Sek(s.czasOchrony) + ", która blokuje pierwszy ult wroga.";
            default:
                return "";
        }
    }

    public static string Cechy(Statystyki s)
    {
        if (s.cechy == null || s.cechy.Length == 0)
            return "";
        StringBuilder b = new StringBuilder();
        foreach (Cecha c in s.cechy)
        {
            if (b.Length > 0)
                b.Append("  •  ");
            b.Append(Cecha(c));
        }
        return b.ToString();
    }

    static string Wiersz(string kolor, string nazwa, string wartosc)
    {
        return "<color=" + kolor + ">" + nazwa + "</color>  <b>" + wartosc + "</b>";
    }

    // statystyki w dwóch kolumnach (jb = bohater na planszy: aktualne HP, mana, bonusy w walce)
    public static void Staty(Statystyki s, JednostkaBojowa jb, out string lewa, out string prawa)
    {
        string hp = jb != null ? Mathf.CeilToInt(jb.Zdrowie) + "/" + Mathf.RoundToInt(s.zdrowie) : Mathf.RoundToInt(s.zdrowie).ToString();
        if (jb != null && jb.Tarcza > 0f)
            hp += " <color=" + KolorTarcza + ">+" + Mathf.CeilToInt(jb.Tarcza) + "</color>";
        string mana = !s.maAtakSpecjalny ? "-" : (jb != null ? Mathf.FloorToInt(jb.Mana) : Mathf.RoundToInt(s.manaNaStart)) + "/" + Mathf.RoundToInt(s.maksMana);
        float szybkosc = jb != null ? jb.SzybkoscAtaku : s.szybkoscAtaku;
        float pancerz = jb != null ? jb.Pancerz : s.pancerz;
        float magia = jb != null ? jb.OdpornoscNaMagie : s.odpornoscNaMagie;
        lewa = Wiersz(KolorLecz, "Zdrowie", hp) + "\n"
            + Wiersz(KolorAD, "Atak (AD)", Mathf.RoundToInt(s.obrazenia).ToString()) + "\n"
            + Wiersz("#C9B38F", "Pancerz", Mathf.RoundToInt(pancerz).ToString()) + "\n"
            + Wiersz("#BBBBBB", "Zasięg", s.zasieg <= 1 ? "wręcz" : s.zasieg + " pola") + "\n"
            + Wiersz(KolorAD, "Kryt", Proc(s.szansaNaKrytyka) + "%");
        prawa = Wiersz(KolorMana, "Mana", mana) + "\n"
            + Wiersz(KolorAD, "Szybkość ataku", szybkosc.ToString("0.00")) + "\n"
            + Wiersz(KolorMagia, "Odp. na magię", Mathf.RoundToInt(magia).ToString()) + "\n"
            + Wiersz(KolorMagia, "Moc ulta", Mathf.RoundToInt(s.mocUmiejetnosci) + "%") + "\n"
            + Wiersz(KolorAD, "Obr. kryt.", Proc(s.mnoznikKrytyka) + "%");
    }

    // opis ulta z dopiskami (krytyk)
    public static string Ult(Statystyki s, JednostkaBojowa jb)
    {
        string t = OpisUlta(s);
        bool kryt = jb != null ? jb.UltMozeKrytowac : Statystyki.UltKrytuje(s.umiejetnosc);
        if (kryt)
            t += "\n<color=" + KolorSzary + ">Może trafić krytycznie.</color>";
        return t;
    }
}
