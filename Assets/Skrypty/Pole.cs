using System.Collections.Generic;
using UnityEngine;

public enum Strona { Gracz, Przeciwnik }

public enum Podswietlenie { Brak, Najechanie, Dozwolone, Niedozwolone, Wybrane }

// Jedno pole - heks na planszy albo miejsce na ławce.
// Plansza sama dokłada ten skrypt do obiektów z modelu.
public class Pole : MonoBehaviour
{
    public int Wiersz;
    public int Kolumna;
    public bool NaLawce;
    public Strona Strona;

    public Jednostka Jednostka { get; private set; }
    public bool Wolne { get { return Jednostka == null; } }
    public List<Pole> sasiedzi = new List<Pole>();

    // tu stoi jednostka
    public Vector3 PozycjaNaPolu { get; private set; }

    Plansza plansza;
    List<Renderer> obwodkaRenderery = new List<Renderer>();
    List<int> obwodkaIndeksy = new List<int>();
    MaterialPropertyBlock blok;
    Podswietlenie obecnePodswietlenie = Podswietlenie.Brak;

    public void Ustaw(Plansza p, int wiersz, int kolumna, bool lawka, Strona strona, float wysokosc)
    {
        plansza = p;
        Wiersz = wiersz;
        Kolumna = kolumna;
        NaLawce = lawka;
        Strona = strona;
        PozycjaNaPolu = new Vector3(transform.position.x, wysokosc, transform.position.z);
        blok = new MaterialPropertyBlock();
    }

    // materiał który zmienia kolor przy podświetleniu
    public void DodajObwodke(Renderer r, int indeksMaterialu)
    {
        obwodkaRenderery.Add(r);
        obwodkaIndeksy.Add(indeksMaterialu);
    }

    public void UstawJednostke(Jednostka j)
    {
        Jednostka = j;
    }

    public void Podswietl(Podswietlenie stan)
    {
        if (stan == obecnePodswietlenie)
            return;
        obecnePodswietlenie = stan;

        Color kolor = plansza.KolorPodswietlenia(stan);
        for (int i = 0; i < obwodkaRenderery.Count; i++)
        {
            Renderer r = obwodkaRenderery[i];
            int idx = obwodkaIndeksy[i];
            if (r == null)
                continue;

            r.GetPropertyBlock(blok, idx);
            if (stan == Podswietlenie.Brak)
            {
                blok.Clear();
            }
            else
            {
                blok.SetColor("_BaseColor", kolor);
                blok.SetColor("_EmissionColor", kolor * plansza.jasnoscPodswietlenia);
            }
            r.SetPropertyBlock(blok, idx);
        }
    }

    public override string ToString()
    {
        if (NaLawce)
            return "Ławka " + Strona + " " + Kolumna;
        return "Pole w" + Wiersz + " k" + Kolumna + " (" + Strona + ")";
    }
}
