using System.Collections.Generic;
using UnityEngine;

// Stan jednego gracza w meczu: złoto, poziom i PD, życie, seria, sklep i przedmioty.
// Mecz (Gra) trzyma listę graczy; gracz 0 to ten przy klawiaturze. Reguły (kupno, PD, dochód) są w Gra.
[System.Serializable]
public class StanGracza
{
    // PD potrzebne do następnego poziomu (z poziomu 1 na 2 itd.)
    public static readonly int[] PDNaPoziom = { 2, 2, 6, 10, 20, 36, 48, 72 };

    public string nazwa;
    public Strona strona;
    public bool bot;          // bot z gotowymi składami: bez sklepu, nie bierze postaci ze wspólnej puli
    public int zloto, poziom = 1, pd, zycie, seria;   // seria: >0 wygrane z rzędu, <0 przegrane z rzędu
    public GameObject[] sklep;
    public readonly List<Przedmiot> ekwipunek = new List<Przedmiot>();

    public StanGracza(string nazwa, Strona strona, int zloto, int zycie, int miejscWSklepie)
    {
        this.nazwa = nazwa;
        this.strona = strona;
        this.zloto = zloto;
        this.zycie = zycie;
        sklep = new GameObject[miejscWSklepie];
    }

    public int PDDoNastepnego { get { return poziom - 1 < PDNaPoziom.Length ? PDNaPoziom[poziom - 1] : 0; } }
    public bool Odpadl { get { return zycie <= 0; } }
}
