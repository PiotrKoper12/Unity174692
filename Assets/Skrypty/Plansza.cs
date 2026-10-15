using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

// Plansza do gry - szuka w modelu obiektów o nazwach Pole_w{wiersz}_k{kolumna}
// oraz Lawka_{Gracz|Przeciwnik}_Miejsce_{nr} i robi z nich pola.
// Do tego liczenie sąsiadów, odległości i ścieżek (BFS).
[DefaultExecutionOrder(-100)]
public class Plansza : MonoBehaviour
{
    public static Plansza Instancja;

    [Tooltip("Obiekt z modelem planszy, jak pusty to bierze ten obiekt")]
    public Transform modelPlanszy;
    [Tooltip("Ile pierwszych wierszy należy do gracza (8 wierszy -> 4 nasze)")]
    public int wierszeGracza = 4;
    [Tooltip("Wysokość górnej powierzchni pola nad jego środkiem")]
    public float wysokoscPola = 0.10f;

    [Header("Kolory podświetlenia")]
    public Color kolorNajechania = Color.white;
    public Color kolorDozwolone = new Color(0.05f, 0.9f, 0.15f);
    public Color kolorNiedozwolone = new Color(1f, 0.08f, 0.05f);
    public Color kolorWybrane = new Color(1f, 0.75f, 0f);
    public float jasnoscPodswietlenia = 0.8f;

    static Regex wzorPola = new Regex(@"^Pole_w(\d+)_k(\d+)$");
    static Regex wzorLawki = new Regex(@"^Lawka_(Gracz|Przeciwnik)_Miejsce_(\d+)$");
    static Regex wzorKrawedziLawki = new Regex(@"^Lawka_(Gracz|Przeciwnik)_Miejsce_(\d+)_Krawedz\d+$");

    Dictionary<Vector2Int, Pole> pola = new Dictionary<Vector2Int, Pole>();
    public List<Pole> lawkaGracza = new List<Pole>();
    public List<Pole> lawkaPrzeciwnika = new List<Pole>();
    public List<Pole> wszystkiePola = new List<Pole>();

    public int Wiersze { get; private set; }
    public int Kolumny { get; private set; }
    public float OdstepPol { get; private set; }

    void Awake()
    {
        Instancja = this;
        if (modelPlanszy == null)
            modelPlanszy = transform;
        ZbudujPlansze();
    }

    void ZbudujPlansze()
    {
        List<Transform> krawedzieLawek = new List<Transform>();

        foreach (Transform t in modelPlanszy.GetComponentsInChildren<Transform>(true))
        {
            Match m = wzorPola.Match(t.name);
            if (m.Success)
            {
                int w = int.Parse(m.Groups[1].Value);
                int k = int.Parse(m.Groups[2].Value);
                Strona strona = w < wierszeGracza ? Strona.Gracz : Strona.Przeciwnik;
                Pole pole = DodajPole(t, w, k, false, strona, t.position.y + wysokoscPola);

                // obwódka pola to osobny materiał na tym samym meshu
                MeshRenderer mr = t.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    Material[] mats = mr.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] != null && mats[i].name.StartsWith("Pole_Krawedz"))
                            pole.DodajObwodke(mr, i);
                    }
                }

                pola[new Vector2Int(w, k)] = pole;
                Wiersze = Mathf.Max(Wiersze, w + 1);
                Kolumny = Mathf.Max(Kolumny, k + 1);
                continue;
            }

            m = wzorLawki.Match(t.name);
            if (m.Success)
            {
                Strona strona = m.Groups[1].Value == "Gracz" ? Strona.Gracz : Strona.Przeciwnik;
                int nr = int.Parse(m.Groups[2].Value);
                MeshRenderer mr = t.GetComponent<MeshRenderer>();
                float gora = mr != null ? mr.bounds.max.y : t.position.y;
                Pole miejsce = DodajPole(t, -1, nr, true, strona, gora);
                if (strona == Strona.Gracz)
                    lawkaGracza.Add(miejsce);
                else
                    lawkaPrzeciwnika.Add(miejsce);
                continue;
            }

            if (wzorKrawedziLawki.IsMatch(t.name))
                krawedzieLawek.Add(t);
        }

        // na ławce obwódki są osobnymi obiektami, trzeba je przypiąć do miejsc
        foreach (Transform kr in krawedzieLawek)
        {
            Match m = wzorKrawedziLawki.Match(kr.name);
            List<Pole> lawka = m.Groups[1].Value == "Gracz" ? lawkaGracza : lawkaPrzeciwnika;
            int nr = int.Parse(m.Groups[2].Value);
            Pole miejsce = lawka.Find(p => p.Kolumna == nr);
            Renderer r = kr.GetComponent<Renderer>();
            if (miejsce != null && r != null)
                miejsce.DodajObwodke(r, 0);
        }
        lawkaGracza.Sort((a, b) => a.Kolumna.CompareTo(b.Kolumna));
        lawkaPrzeciwnika.Sort((a, b) => a.Kolumna.CompareTo(b.Kolumna));

        // sąsiedzi = pola oddalone o mniej więcej szerokość jednego heksa
        Pole p00 = DajPole(0, 0);
        Pole p01 = DajPole(0, 1);
        if (p00 != null && p01 != null)
            OdstepPol = Vector3.Distance(p00.PozycjaNaPolu, p01.PozycjaNaPolu);
        else
            OdstepPol = 2.165f;

        float maxOdl = OdstepPol * 1.15f;
        foreach (Pole a in pola.Values)
        {
            foreach (Pole b in pola.Values)
            {
                if (a != b && Vector3.Distance(a.PozycjaNaPolu, b.PozycjaNaPolu) < maxOdl)
                    a.sasiedzi.Add(b);
            }
        }

        Debug.Log("Plansza: " + pola.Count + " pól (" + Wiersze + "x" + Kolumny + "), ławki " + lawkaGracza.Count + "+" + lawkaPrzeciwnika.Count);
    }

    Pole DodajPole(Transform t, int wiersz, int kolumna, bool lawka, Strona strona, float wysokosc)
    {
        Pole pole = t.GetComponent<Pole>();
        if (pole == null)
            pole = t.gameObject.AddComponent<Pole>();
        pole.Ustaw(this, wiersz, kolumna, lawka, strona, wysokosc);

        // collider potrzebny do klikania myszką
        if (t.GetComponent<Collider>() == null)
        {
            if (lawka)
                t.gameObject.AddComponent<BoxCollider>();
            else
                t.gameObject.AddComponent<MeshCollider>();
        }
        wszystkiePola.Add(pole);
        return pole;
    }

    public Color KolorPodswietlenia(Podswietlenie p)
    {
        switch (p)
        {
            case Podswietlenie.Najechanie: return kolorNajechania;
            case Podswietlenie.Dozwolone: return kolorDozwolone;
            case Podswietlenie.Niedozwolone: return kolorNiedozwolone;
            case Podswietlenie.Wybrane: return kolorWybrane;
            default: return Color.clear;
        }
    }

    public Pole DajPole(int wiersz, int kolumna)
    {
        Pole p;
        if (pola.TryGetValue(new Vector2Int(wiersz, kolumna), out p))
            return p;
        return null;
    }

    public IEnumerable<Pole> PolaPlanszy()
    {
        return pola.Values;
    }

    // najbliższe pole do punktu (patrzymy tylko na X i Z), null jak za daleko
    public Pole NajblizszePole(Vector3 punkt, float maxOdleglosc = -1f, bool zLawka = true)
    {
        if (maxOdleglosc < 0)
            maxOdleglosc = OdstepPol * 0.6f;

        Pole najlepsze = null;
        float najmniejsza = maxOdleglosc * maxOdleglosc;
        foreach (Pole p in wszystkiePola)
        {
            if (p.NaLawce && !zLawka)
                continue;
            Vector3 roznica = p.PozycjaNaPolu - punkt;
            roznica.y = 0;
            if (roznica.sqrMagnitude < najmniejsza)
            {
                najmniejsza = roznica.sqrMagnitude;
                najlepsze = p;
            }
        }
        return najlepsze;
    }

    public Pole WolneMiejsceNaLawce(Strona strona)
    {
        List<Pole> lawka = strona == Strona.Gracz ? lawkaGracza : lawkaPrzeciwnika;
        foreach (Pole p in lawka)
        {
            if (p.Wolne)
                return p;
        }
        return null;
    }

    // ile kroków między polami (jednostki nie przeszkadzają), -1 jak się nie da
    public int Odleglosc(Pole z, Pole doPola)
    {
        List<Pole> sciezka = ZnajdzSciezke(z, doPola, true);
        if (sciezka == null)
            return -1;
        return sciezka.Count - 1;
    }

    // najkrótsza ścieżka BFS-em, razem z polem startowym i końcowym.
    // zajęte pola blokują (chyba że ignorujJednostki), ale cel może być zajęty
    public List<Pole> ZnajdzSciezke(Pole start, Pole cel, bool ignorujJednostki = false)
    {
        if (start == null || cel == null || start.NaLawce || cel.NaLawce)
            return null;

        Dictionary<Pole, Pole> skad = new Dictionary<Pole, Pole>();
        skad[start] = null;
        Queue<Pole> kolejka = new Queue<Pole>();
        kolejka.Enqueue(start);

        while (kolejka.Count > 0)
        {
            Pole obecne = kolejka.Dequeue();
            if (obecne == cel)
                break;
            foreach (Pole s in obecne.sasiedzi)
            {
                if (skad.ContainsKey(s))
                    continue;
                if (!ignorujJednostki && !s.Wolne && s != cel)
                    continue;
                skad[s] = obecne;
                kolejka.Enqueue(s);
            }
        }

        if (!skad.ContainsKey(cel))
            return null;

        List<Pole> sciezka = new List<Pole>();
        for (Pole p = cel; p != null; p = skad[p])
            sciezka.Add(p);
        sciezka.Reverse();
        return sciezka;
    }

    // wszystkie pola w zasięgu (bez patrzenia na jednostki)
    public List<Pole> PolaWZasiegu(Pole srodek, int zasieg)
    {
        List<Pole> wynik = new List<Pole>();
        if (srodek == null || srodek.NaLawce)
            return wynik;

        Dictionary<Pole, int> odl = new Dictionary<Pole, int>();
        odl[srodek] = 0;
        Queue<Pole> kolejka = new Queue<Pole>();
        kolejka.Enqueue(srodek);

        while (kolejka.Count > 0)
        {
            Pole obecne = kolejka.Dequeue();
            wynik.Add(obecne);
            if (odl[obecne] == zasieg)
                continue;
            foreach (Pole s in obecne.sasiedzi)
            {
                if (!odl.ContainsKey(s))
                {
                    odl[s] = odl[obecne] + 1;
                    kolejka.Enqueue(s);
                }
            }
        }
        return wynik;
    }

    public void WylaczPodswietlenia()
    {
        foreach (Pole p in wszystkiePola)
            p.Podswietl(Podswietlenie.Brak);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        foreach (Pole p in wszystkiePola)
        {
            foreach (Pole s in p.sasiedzi)
                Gizmos.DrawLine(p.PozycjaNaPolu + Vector3.up * 0.2f, s.PozycjaNaPolu + Vector3.up * 0.2f);
        }
    }
}
