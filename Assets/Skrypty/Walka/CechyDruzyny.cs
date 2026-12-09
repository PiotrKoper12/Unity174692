using System.Collections.Generic;
using UnityEngine;

// Cechy (synergie) jak w TFT: liczą się różni bohaterowie danej drużyny na planszy (bez ławki i robotów).
// Po zebraniu progu cecha daje bonus; wyższy próg zastępuje niższy.
// Na start walki Walka zapisuje stan obu drużyn (Aktywne) - z niego biorą efekty jednostki.
public static class CechyDruzyny
{
    public static readonly Cecha[] Wszystkie = (Cecha[])System.Enum.GetValues(typeof(Cecha));

    public static int[] Progi(Cecha c)
    {
        switch (c)
        {
            case Cecha.RWSS: return new[] { 2, 4, 6, 8 };
            case Cecha.Imprezowicz: return new[] { 2, 4, 6 };
            case Cecha.Wykladowca: return new[] { 2, 4, 6 };
            case Cecha.Matematyk: return new[] { 2, 3, 5 };
            case Cecha.Specjalista:
            case Cecha.Siatkarz:
            case Cecha.Tequila:
            case Cecha.Kujon: return new[] { 2, 4 };
            default: return new[] { 2, 3 };   // Wieczny Student, Prezes, Dziekanat, Serce Wydziału
        }
    }

    public static string Nazwa(Cecha c) { return OpisPostaci.Cecha(c); }

    // skrót do kółka w panelu
    public static string Skrot(Cecha c)
    {
        switch (c)
        {
            case Cecha.RWSS: return "RWSS";
            case Cecha.Imprezowicz: return "IMPR";
            case Cecha.Wykladowca: return "WYKŁ";
            case Cecha.Matematyk: return "MAT";
            case Cecha.Specjalista: return "SPEC";
            case Cecha.Siatkarz: return "SIAT";
            case Cecha.Tequila: return "TEQ";
            case Cecha.Kujon: return "KUJ";
            case Cecha.WiecznyStudent: return "WS";
            case Cecha.Prezes: return "PREZ";
            case Cecha.Dziekanat: return "DZIEK";
            default: return "SERCE";
        }
    }

    // opis ogólny i bonus na każdym progu (do panelu cech)
    public static string Opis(Cecha c)
    {
        switch (c)
        {
            case Cecha.RWSS: return "Wspólny front: na start walki członkowie RWSS dostają tarczę na 8 s.";
            case Cecha.Imprezowicz: return "Rozkręca się: każdy atak Imprezowicza daje mu szybkość ataku (do 10 razy).";
            case Cecha.Wykladowca: return "Egzamin: ataki i ulty Wykładowców zmniejszają celowi pancerz i odporność na magię na 4 s.";
            case Cecha.Matematyk: return "Liczy na zimno: Matematycy mają więcej mocy ulta.";
            case Cecha.Specjalista: return "Precyzja: Specjaliści trafiają krytycznie częściej i mocniej, ich ulty też mogą krytować.";
            case Cecha.Siatkarz: return "Odbicie: co 3. atak Siatkarza odbija się do drugiego wroga.";
            case Cecha.Tequila: return "Shot na odwagę: raz na walkę poniżej 50% zdrowia członek Tequili wypija shota.";
            case Cecha.Kujon: return "Notatki: Kujoni zaczynają z maną i zbierają jej więcej za atak.";
            case Cecha.WiecznyStudent: return "Powtarza rok: Wieczny Student, który zginie, po 2 s wraca do walki.";
            case Cecha.Prezes: return "Kasa i władza: po każdej rundzie dodatkowe złoto.";
            case Cecha.Dziekanat: return "Kolejka do dziekanatu: na start walki wrogowie przez 5 s są wolniejsi.";
            default: return "Wszyscy się wspierają: bonus dla całej drużyny, nie tylko członków cechy.";
        }
    }

    public static string[] OpisyProgow(Cecha c)
    {
        switch (c)
        {
            case Cecha.RWSS: return new[] { "tarcza 150", "tarcza 300", "tarcza 500", "tarcza 700, cała drużyna dostaje połowę" };
            case Cecha.Imprezowicz: return new[] { "+3% szybkości ataku za atak", "+6% za atak", "+10% za atak; po 10 atakach leczy 2% zdrowia za trafienie" };
            case Cecha.Wykladowca: return new[] { "cel -15% pancerza i odporności", "cel -30% pancerza i odporności", "cel -40% pancerza i odporności; co 8 s kartkówka: losowy wróg ogłuszony na 1,5 s" };
            case Cecha.Matematyk: return new[] { "+25% mocy ulta", "+45% mocy ulta", "+75% mocy ulta i 20 many na start" };
            case Cecha.Specjalista: return new[] { "+20% szansy na krytyka, +10% obrażeń krytycznych", "+40% szansy na krytyka, +25% obrażeń krytycznych" };
            case Cecha.Siatkarz: return new[] { "odbicie za 50% obrażeń", "odbicie za 100% i ogłuszenie 0,5 s" };
            case Cecha.Tequila: return new[] { "leczy 20% zdrowia, +15% obrażeń", "leczy 35% zdrowia, +30% obrażeń, 3 s odporności na ogłuszenia" };
            case Cecha.Kujon: return new[] { "+15 many na start, +4 za atak", "+40 many na start, +8 za atak" };
            case Cecha.WiecznyStudent: return new[] { "pierwszy, który zginie, wraca z 30% zdrowia", "każdy raz wraca z 40% zdrowia" };
            case Cecha.Prezes: return new[] { "+1 złota po rundzie", "+2 złota po rundzie, Prezesi zadają +15% obrażeń" };
            case Cecha.Dziekanat: return new[] { "wrogowie -20% szybkości ataku i ruchu", "wrogowie -25% szybkości ataku i ruchu, przez 2 s bez many" };
            default: return new[] { "cała drużyna +8% zdrowia", "cała drużyna +12% zdrowia i leczy 1% zdrowia na sekundę" };
        }
    }

    // ile różnych bohaterów z cechą ma drużyna na planszy
    public static Dictionary<Cecha, int> Policz(Strona strona)
    {
        Dictionary<Cecha, int> wynik = new Dictionary<Cecha, int>();
        HashSet<string> byli = new HashSet<string>();
        foreach (JednostkaBojowa j in JednostkaBojowa.Wszystkie)
        {
            if (j.Druzyna != strona || j.przywolany || j.celTreningowy || j.statystyki == null || j.statystyki.cechy == null)
                continue;
            if (j.Jednostka.Pole == null || j.Jednostka.Pole.NaLawce)
                continue;
            if (!byli.Add(j.name))
                continue;
            foreach (Cecha c in j.statystyki.cechy)
            {
                int n;
                wynik.TryGetValue(c, out n);
                wynik[c] = n + 1;
            }
        }
        return wynik;
    }

    // osiągnięty próg: 0 = brak, 1 = pierwszy próg...
    public static int Poziom(Cecha c, int ile)
    {
        int[] p = Progi(c);
        int poz = 0;
        for (int i = 0; i < p.Length; i++)
            if (ile >= p[i])
                poz = i + 1;
        return poz;
    }

    // ---------- stan na czas walki ----------

    static readonly Dictionary<Cecha, int>[] aktywne = { new Dictionary<Cecha, int>(), new Dictionary<Cecha, int>() };
    static readonly int[] powrotyWS = new int[2];      // Wieczny Student (2): ile powrotów zostało drużynie
    static readonly float[] zegarKartkowki = new float[2];

    static int Idx(Strona s) { return s == Strona.Gracz ? 0 : 1; }

    // wołane przez Walkę na start walki, przed PoczatekWalki jednostek
    public static void NaPoczatekWalki()
    {
        foreach (Strona s in new[] { Strona.Gracz, Strona.Przeciwnik })
        {
            int i = Idx(s);
            aktywne[i].Clear();
            foreach (KeyValuePair<Cecha, int> kv in Policz(s))
            {
                int poz = Poziom(kv.Key, kv.Value);
                if (poz > 0)
                    aktywne[i][kv.Key] = poz;
            }
            powrotyWS[i] = PoziomW(s, Cecha.WiecznyStudent) == 1 ? 1 : 0;
            zegarKartkowki[i] = 0f;
        }
    }

    public static int PoziomW(Strona s, Cecha c)
    {
        int p;
        return aktywne[Idx(s)].TryGetValue(c, out p) ? p : 0;
    }

    // Wieczny Student na 1. progu: tylko pierwszy z drużyny wraca
    public static bool WezPowrotWS(Strona s)
    {
        int i = Idx(s);
        if (powrotyWS[i] <= 0)
            return false;
        powrotyWS[i]--;
        return true;
    }

    // co klatkę walki: kartkówka Wykładowców (6) - co 8 s losowy wróg ogłuszony
    public static void Aktualizuj(float dt)
    {
        foreach (Strona s in new[] { Strona.Gracz, Strona.Przeciwnik })
        {
            if (PoziomW(s, Cecha.Wykladowca) < 3)
                continue;
            int i = Idx(s);
            zegarKartkowki[i] += dt;
            if (zegarKartkowki[i] < 8f)
                continue;
            zegarKartkowki[i] -= 8f;
            List<JednostkaBojowa> wrogowie = JednostkaBojowa.Wszystkie.FindAll(j => j.Druzyna != s && j.Zyje && j.Jednostka.Pole != null && !j.Jednostka.Pole.NaLawce);
            if (wrogowie.Count == 0)
                continue;
            JednostkaBojowa cel = wrogowie[Los.Walka.Range(0, wrogowie.Count)];
            cel.Oglusz(1.5f);
            LiczbaObrazen.PokazOkrzyk(cel.PunktCelowania + Vector3.up * 0.9f, "Kartkówka!");
        }
    }
}
