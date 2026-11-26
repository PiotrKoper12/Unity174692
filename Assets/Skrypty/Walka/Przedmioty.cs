using System.Collections.Generic;
using UnityEngine;

// Składniki przedmiotów (jak w TFT: miecz, różdżka, łza...). Gracz trzyma je w ekwipunku (lewy panel HUD),
// przeciąga na bohatera - każdy bohater nosi maks. 3. Dwa składniki łączą się w gotowy przedmiot
// (na bohaterze albo przeciągnięte jeden na drugi w ekwipunku). Gotowy daje statystyki obu składników.
public enum Skladnik
{
    Dlugopis,          // +10% obrażeń ataku
    Jablko,            // +10% obrażeń ulta
    Piwo,              // +10 many na start
    Pendrive,          // +15% szansy na krytyka
    Kebab,             // +150 zdrowia
    Dzik,              // +10% szybkości ataku
    PapierToaletowy,   // +20 pancerza
    RJ45               // +20 odporności na magię
}

// przedmiot: sam składnik (b = -1) albo gotowy z dwóch składników (a <= b)
[System.Serializable]
public struct Przedmiot : System.IEquatable<Przedmiot>
{
    public Skladnik a;
    public int b;

    public Przedmiot(Skladnik s) { a = s; b = -1; }

    public Przedmiot(Skladnik x, Skladnik y)
    {
        a = x <= y ? x : y;
        b = (int)(x <= y ? y : x);
    }

    public bool Zlozony { get { return b >= 0; } }
    public bool Equals(Przedmiot o) { return a == o.a && b == o.b; }
    public override bool Equals(object o) { return o is Przedmiot && Equals((Przedmiot)o); }
    public override int GetHashCode() { return (int)a * 16 + b + 1; }
    public override string ToString() { return Przedmioty.Nazwa(this); }

    public static implicit operator Przedmiot(Skladnik s) { return new Przedmiot(s); }
}

public static class Przedmioty
{
    public const int MaksNaJednostce = 3;
    public const int MaksWEkwipunku = 9;
    public static readonly int Liczba = System.Enum.GetValues(typeof(Skladnik)).Length;

    // ikony składników w kolejności enuma i gotowych w kolejności Gotowe() (ustawia Gra z inspektora);
    // gotowy bez grafiki dostaje znak zapytania
    public static Sprite[] Ikony;
    public static Sprite[] IkonyGotowych;
    public static Sprite ZnakZapytania;

    // gotowe przedmioty: [mniejszy składnik, większy] -> nazwa, klucz pliku grafiki, efekt (z rozpiski, jak w TFT)
    struct Gotowy
    {
        public string nazwa, plik, efekt;
    }

    static Dictionary<int, Gotowy> gotowe;
    static List<Przedmiot> kolejnosc;

    static int Klucz(Skladnik x, Skladnik y) { return (int)x * 8 + (int)y; }

    static void Dodaj(Skladnik x, Skladnik y, string nazwa, string plik, string efekt)
    {
        Przedmiot p = new Przedmiot(x, y);
        gotowe[Klucz(p.a, (Skladnik)p.b)] = new Gotowy { nazwa = nazwa, plik = plik, efekt = efekt };
        kolejnosc.Add(p);
    }

    static void Wczytaj()
    {
        if (gotowe != null)
            return;
        gotowe = new Dictionary<int, Gotowy>();
        kolejnosc = new List<Przedmiot>();
        const Skladnik D = Skladnik.Dlugopis, J = Skladnik.Jablko, P = Skladnik.Piwo, U = Skladnik.Pendrive,
            K = Skladnik.Kebab, Z = Skladnik.Dzik, T = Skladnik.PapierToaletowy, R = Skladnik.RJ45;
        Dodaj(D, D, "Pisak", "Pisak", "+25% obrażeń ataku.");
        Dodaj(D, J, "JabłkoDługopis", "JablkoDlugopis", "Leczy się za 20% wszystkich zadanych obrażeń.");
        Dodaj(D, P, "Zestaw prowadzącego", "ZestawProwadzacego", "Każdy atak daje +5 many więcej.");
        Dodaj(D, U, "Myszka", "Myszka", "Ult może trafiać krytycznie, +10% szansy na krytyka. Jeśli ult już krytuje: zamiast tego +15% obrażeń krytycznych.");
        Dodaj(D, K, "L4", "L4", "Raz na walkę poniżej 50% zdrowia: leczy 25% zdrowia i do końca walki +25% obrażeń ataku.");
        Dodaj(D, Z, "Zestaw studenta", "ZestawStudenta", "+25% obrażeń przeciw celom z ponad 1600 zdrowia.");
        Dodaj(D, T, "Zeszyt", "Zeszyt", "Raz na walkę przy 60% zdrowia: 1,5 s niewidzialności (wrogowie zmieniają cel) i do końca walki +15% szybkości ataku.");
        Dodaj(D, R, "Dusza Złodzieja", "DuszaZlodzieja", "Leczy się za 20% zadanych obrażeń; raz na walkę przy 40% zdrowia tarcza 25% zdrowia na 5 s.");
        Dodaj(J, J, "Cydr", "Cydr", "+50% mocy ulta.");
        Dodaj(J, P, "Amarena", "Amarena", "Co 5 s +6% obrażeń ulta (przez całą walkę).");
        Dodaj(J, U, "Laptop", "Laptop", "Ult może trafiać krytycznie, +15% szansy na krytyka. Jeśli ult już krytuje: zamiast tego +20% obrażeń krytycznych.");
        Dodaj(J, K, "Piękna i Bestia", "PieknaIBestia", "Ult podpala cel na 10 s: co sekundę 1% jego maks. zdrowia obrażeń nieuchronnych i -33% leczenia.");
        Dodaj(J, Z, "Dziki sad", "DzikiSad", "Każdy atak +5% szybkości ataku, do 15 razy (+75%).");
        Dodaj(J, T, "Owoc Zakazany", "OwocZakazany", "Na start walki tarcza 25% zdrowia na 8 s; gdy pęknie albo zgaśnie: +30% obrażeń ulta.");
        Dodaj(J, R, "Telefon", "Telefon", "Wrogowie do 2 pól mają -30% odporności na magię. Gdy użyją ulta, razi ich prąd: 8% ich maks. zdrowia obrażeń magicznych.");
        Dodaj(P, P, "Kufel Bogów", "KufelBogow", "Po ulcie zostaje mu 20 many.");
        Dodaj(P, U, "Mirek Plany", "MirekPlany", "Leczy się za 15% zadanych obrażeń i zadaje +15% obrażeń.");
        Dodaj(P, K, "Kula Brzękula", "KulaBrzekula", "Co 5 s leczy sojuszników do 2 pól o 10% brakującego zdrowia.");
        Dodaj(P, Z, "Koktajl Mołotowa", "KoktajlMolotowa", "Co 3. atak płonąca butelka w 3 najbliższych wrogów: 70% AD obrażeń magicznych i -30% ich odporności na magię na 5 s.");
        Dodaj(P, T, "Kac Morderca", "KacMorderca", "Raz na walkę przy 40% zdrowia: tarcza 25% zdrowia na 5 s i do końca walki +20 pancerza oraz odporności.");
        Dodaj(P, R, "Puchar z Turnieju CSA", "PucharCSA", "Walczący wręcz: +40 pancerza i odporności. Z dystansu: co 3 s +10 many.");
        Dodaj(U, U, "Dysk", "Dysk", "Na każdą walkę 2 losowe gotowe przedmioty. Zajmuje wszystkie miejsca - nic więcej się nie położy.");
        Dodaj(U, K, "Kula napędu", "KulaNapedu", "+25% obrażeń przeciw celom z tarczą.");
        Dodaj(U, Z, "Napęd pamięci", "NapedPamieci", "Trafienie krytyczne zdejmuje celowi 30% pancerza na 3 s.");
        Dodaj(U, T, "Kopia Zapasowa", "KopiaZapasowa", "-15% otrzymywanych obrażeń, powyżej 50% zdrowia -25%.");
        Dodaj(U, R, "Komputer", "Komputer", "Przez pierwsze 15 s odporny na ogłuszenia, spowolnienia i prowokację.");
        Dodaj(K, K, "Kula Mocy", "KulaMocy", "+10% zdrowia; powyżej połowy zdrowia leczy 3% zdrowia na sekundę.");
        Dodaj(K, Z, "Granat dymny", "GranatDymny", "Po ulcie przez 4 s +30% szybkości ataku.");
        Dodaj(K, T, "Ostatnia Wieczerza", "OstatniaWieczerza", "Co 2 s podpala losowego wroga do 2 pól na 10 s: co sekundę 1% jego maks. zdrowia obrażeń nieuchronnych i -33% leczenia.");
        Dodaj(K, R, "Kroplówka", "Kroplowka", "Przez pierwsze 10 s odporny na ogłuszenia i spowolnienia; wrogowie do 2 pól mają -30% pancerza.");
        Dodaj(Z, Z, "Zawał Serca", "ZawalSerca", "Zadaje +6% obrażeń. Ataki podpalają cel na 5 s: co sekundę 1% jego maks. zdrowia obrażeń nieuchronnych i -33% leczenia.");
        Dodaj(Z, T, "Sesja w toalecie", "SesjaWToalecie", "Każdy atak +2% obrażeń (do 25 razy); na maksie +20 pancerza i odporności.");
        Dodaj(Z, R, "Maszt 6G", "Maszt6G", "Każdy atak trafia też drugiego wroga za 50% obrażeń.");
        Dodaj(T, T, "Strój kortowski", "StrojKortowski", "Krytyki zadają mu zwykłe obrażenia. Trafiony atakiem raz na 2 s rani wrogów obok: 6% swojego maks. zdrowia obrażeń magicznych.");
        Dodaj(T, R, "Zapora", "Zapora", "+10 pancerza i odporności za każdego wroga, który go bije.");
        Dodaj(R, R, "Eduroam", "Eduroam", "Co 2 s leczy 5% zdrowia.");
    }

    // wszystkie gotowe w stałej kolejności (do listy ikon w Gra)
    public static List<Przedmiot> Gotowe()
    {
        Wczytaj();
        return kolejnosc;
    }

    public static string Plik(Przedmiot p)
    {
        Wczytaj();
        return p.Zlozony ? gotowe[Klucz(p.a, (Skladnik)p.b)].plik : null;
    }

    public static Sprite Ikona(Przedmiot p)
    {
        if (!p.Zlozony)
        {
            int i = (int)p.a;
            return Ikony != null && i < Ikony.Length ? Ikony[i] : null;
        }
        int g = Gotowe().IndexOf(p);
        Sprite s = IkonyGotowych != null && g >= 0 && g < IkonyGotowych.Length ? IkonyGotowych[g] : null;
        return s != null ? s : ZnakZapytania;
    }

    public static string Nazwa(Przedmiot p)
    {
        if (p.Zlozony)
        {
            Wczytaj();
            return gotowe[Klucz(p.a, (Skladnik)p.b)].nazwa;
        }
        switch (p.a)
        {
            case Skladnik.Dlugopis: return "Długopis";
            case Skladnik.Jablko: return "Jabłko";
            case Skladnik.Piwo: return "Piwo";
            case Skladnik.Pendrive: return "Pendrive";
            case Skladnik.Kebab: return "Kebab";
            case Skladnik.Dzik: return "Dzik";
            case Skladnik.PapierToaletowy: return "Papier Toaletowy";
            default: return "RJ45";
        }
    }

    // bonus składnika; n = ile razy (gotowy z dwóch takich samych)
    static string Bonus(Skladnik s, int n = 1)
    {
        switch (s)
        {
            case Skladnik.Dlugopis: return "+" + 10 * n + "% obrażeń ataku";
            case Skladnik.Jablko: return "+" + 10 * n + "% mocy ulta";
            case Skladnik.Piwo: return "+" + 10 * n + " many na start walki";
            case Skladnik.Pendrive: return "+" + 15 * n + "% szansy na trafienie krytyczne";
            case Skladnik.Kebab: return "+" + 150 * n + " zdrowia";
            case Skladnik.Dzik: return "+" + 10 * n + "% szybkości ataku";
            case Skladnik.PapierToaletowy: return "+" + 20 * n + " pancerza";
            default: return "+" + 20 * n + " odporności na magię";
        }
    }

    // opis do panelu: statystyki, a przy gotowym też zdolność
    public static string Opis(Przedmiot p)
    {
        string e = Efekt(p);
        return Staty(p) + (e != null ? "\n\n<color=#E8C25A>" + e + "</color>" : "");
    }

    // statystyki z obu składników (gotowy) albo jednego
    public static string Staty(Przedmiot p)
    {
        if (!p.Zlozony)
            return Bonus(p.a);
        Skladnik b = (Skladnik)p.b;
        return p.a == b ? Bonus(p.a, 2) : Bonus(p.a) + "\n" + Bonus(b);
    }

    // zdolność gotowego przedmiotu (składnik nie ma)
    public static string Efekt(Przedmiot p)
    {
        if (!p.Zlozony)
            return null;
        Wczytaj();
        return gotowe[Klucz(p.a, (Skladnik)p.b)].efekt;
    }

    // bonusy dodawane do statystyk z gwiazdkami (procenty się sumują, jak w TFT); gotowy liczy oba składniki
    public static void Zastosuj(Statystyki st, List<Przedmiot> lista)
    {
        if (st == null || lista == null || lista.Count == 0)
            return;
        float ad = 0f, ult = 0f, szybkosc = 0f, zdrowie = 0f;
        // Myszka i Laptop: pierwszy pozwala ultowi krytować; jeśli ult już krytuje (sam albo dzięki
        // wcześniejszemu przedmiotowi), kolejny daje obrażenia krytyczne
        bool ultKrytuje = Statystyki.UltKrytuje(st.umiejetnosc);
        foreach (Przedmiot p in lista)
        {
            // zdolności gotowych, które są zwykłymi statystykami
            if (p.Zlozony)
            {
                string plik = Plik(p);
                if (plik == "Pisak") ad += 0.25f;
                else if (plik == "Cydr") ult += 0.5f;
                else if (plik == "KulaMocy") zdrowie += 0.1f;
                else if (plik == "Myszka" || plik == "Laptop")
                {
                    bool myszka = plik == "Myszka";
                    if (ultKrytuje)
                        st.mnoznikKrytyka += myszka ? 0.15f : 0.2f;
                    else
                        st.szansaNaKrytyka += myszka ? 0.1f : 0.15f;
                    ultKrytuje = true;
                }
            }
            for (int k = 0; k < (p.Zlozony ? 2 : 1); k++)
            {
                switch (k == 0 ? p.a : (Skladnik)p.b)
                {
                    case Skladnik.Dlugopis: ad += 0.1f; break;
                    case Skladnik.Jablko: ult += 0.1f; break;
                    case Skladnik.Piwo: st.manaNaStart += 10f; break;
                    case Skladnik.Pendrive: st.szansaNaKrytyka += 0.15f; break;
                    case Skladnik.Kebab: st.zdrowie += 150f; break;
                    case Skladnik.Dzik: szybkosc += 0.1f; break;
                    case Skladnik.PapierToaletowy: st.pancerz += 20f; break;
                    case Skladnik.RJ45: st.odpornoscNaMagie += 20f; break;
                }
            }
        }
        st.zdrowie *= 1f + zdrowie;
        st.obrazenia *= 1f + ad;
        // ult magiczny (tarcze, leczenie, AoE) skaluje się z mocą ulta, nie z atakiem z przedmiotów;
        // fizyczny (cios, strzał, kopnięcie) dalej rośnie od ataku - jak AD-casterzy w TFT
        st.bonusAD = ad;
        if (!Statystyki.UltKrytuje(st.umiejetnosc))
            st.mnoznikSpecjalnego /= 1f + ad;
        else
            st.mnoznikSpecjalnego *= (1f + ad * 0.5f) / (1f + ad);   // fizyczny: połowa bonusu z przedmiotów
        st.mnoznikSpecjalnego *= 1f + ult;
        st.mocUmiejetnosci *= 1f + ult;
        st.szybkoscAtaku *= 1f + szybkosc;
        st.szansaNaKrytyka = Mathf.Min(1f, st.szansaNaKrytyka);
        st.manaNaStart = Mathf.Min(st.manaNaStart, st.maksMana);
    }
}
