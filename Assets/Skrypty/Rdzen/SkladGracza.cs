using System.Collections.Generic;
using UnityEngine;

// Skład gracza jako dane: kto, ile gwiazdek, jakie przedmioty, na którym polu (plansza i opcjonalnie ławka).
// Da się go zapisać do JSON (duchy, powtórki, wysyłka przez sieć) i postawić z powrotem - po swojej stronie
// albo w lustrze po stronie przeciwnika (walka z czyimś składem).
[System.Serializable]
public class SkladGracza
{
    [System.Serializable]
    public class Postac
    {
        public string prefab;
        public int gwiazdki = 1;
        public int wiersz, kolumna;     // na ławce: kolumna = numer miejsca
        public bool naLawce;
        public List<int> przedmioty = new List<int>();   // Kod(Przedmiot)
    }

    public Strona strona;
    public int poziom = 1;
    public List<Postac> postacie = new List<Postac>();

    static int Kod(Przedmiot p) { return (int)p.a * 100 + (p.b + 1); }
    static Przedmiot ZKodu(int k) { return new Przedmiot { a = (Skladnik)(k / 100), b = k % 100 - 1 }; }

    public string DoJson() { return JsonUtility.ToJson(this); }
    public static SkladGracza ZJson(string json) { return JsonUtility.FromJson<SkladGracza>(json); }

    // obecny skład strony z planszy (bez przywołanych i celów treningowych); zLawka - także ławka
    public static SkladGracza Zapisz(Strona strona, bool zLawka = false, int poziom = 1)
    {
        SkladGracza s = new SkladGracza { strona = strona, poziom = poziom };
        Plansza plansza = Plansza.Instancja;
        foreach (JednostkaBojowa j in JednostkaBojowa.Wszystkie)
        {
            if (j.Druzyna != strona || j.przywolany || j.celTreningowy || j.Bazowe == null)
                continue;
            Pole pole = j.Jednostka.Pole;
            if (pole == null || (pole.NaLawce && !zLawka))
                continue;
            Postac p = new Postac { prefab = j.name, gwiazdki = j.Gwiazdki, wiersz = pole.Wiersz, kolumna = pole.Kolumna, naLawce = pole.NaLawce };
            if (pole.NaLawce && plansza != null)
            {
                List<Pole> lawka = strona == Strona.Gracz ? plansza.lawkaGracza : plansza.lawkaPrzeciwnika;
                p.kolumna = lawka.IndexOf(pole);
            }
            foreach (Przedmiot pr in j.przedmioty)
                p.przedmioty.Add(Kod(pr));
            s.postacie.Add(p);
        }
        return s;
    }

    // stawia skład jako drużynę 'naStrone'; jeśli to inna strona niż zapisana - w lustrze (obrót planszy o 180°).
    // Zajęte pola są pomijane. Zwraca postawione jednostki.
    public List<JednostkaBojowa> Postaw(Strona naStrone, List<GameObject> pula, Transform rodzic)
    {
        List<JednostkaBojowa> wynik = new List<JednostkaBojowa>();
        Plansza plansza = Plansza.Instancja;
        if (plansza == null)
            return wynik;
        bool lustro = naStrone != strona;
        // stała kolejność (ławka na końcu, potem wiersz, kolumna) - na każdym komputerze ta sama
        List<Postac> kolejnosc = new List<Postac>(postacie);
        kolejnosc.Sort((a, b) => a.naLawce != b.naLawce ? a.naLawce.CompareTo(b.naLawce) : a.wiersz != b.wiersz ? a.wiersz.CompareTo(b.wiersz) : a.kolumna.CompareTo(b.kolumna));
        foreach (Postac p in kolejnosc)
        {
            GameObject prefab = pula.Find(x => x != null && x.name == p.prefab);
            if (prefab == null)
                continue;
            Pole pole;
            if (p.naLawce)
            {
                List<Pole> lawka = naStrone == Strona.Gracz ? plansza.lawkaGracza : plansza.lawkaPrzeciwnika;
                pole = p.kolumna >= 0 && p.kolumna < lawka.Count ? lawka[p.kolumna] : null;
            }
            else
                pole = lustro ? plansza.DajPole(plansza.Wiersze - 1 - p.wiersz, plansza.Kolumny - 1 - p.kolumna) : plansza.DajPole(p.wiersz, p.kolumna);
            if (pole == null || !pole.Wolne)
                continue;

            GameObject g = Object.Instantiate(prefab, rodzic);
            g.name = prefab.name;
            Jednostka j = g.GetComponent<Jednostka>();
            JednostkaBojowa jb = g.GetComponent<JednostkaBojowa>();
            if (j == null || jb == null)
            {
                Object.Destroy(g);
                continue;
            }
            j.druzyna = naStrone;
            j.stanNaNajblizszymPolu = false;
            if (naStrone == Strona.Przeciwnik)
                g.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            foreach (int k in p.przedmioty)
                jb.przedmioty.Add(ZKodu(k));
            jb.UstawGwiazdki(p.gwiazdki);   // przelicza statystyki razem z przedmiotami
            j.PostawNa(pole);
            wynik.Add(jb);
        }
        return wynik;
    }
}
