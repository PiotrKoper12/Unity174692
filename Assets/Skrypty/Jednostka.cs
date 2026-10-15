using UnityEngine;

// Bohater / jednostka stojąca na polu. Musi mieć collider żeby dało się ją złapać myszką.
public class Jednostka : MonoBehaviour
{
    public Strona druzyna = Strona.Gracz;
    public float predkosc = 12f;

    public Pole Pole { get; private set; }

    Vector3 cel;
    bool wRuchu;

    // stawia jednostkę na polu (zwalnia poprzednie), jak odRazu = false to dojeżdża
    public void PostawNa(Pole pole, bool odRazu = true)
    {
        if (Pole != null && Pole.Jednostka == this)
            Pole.UstawJednostke(null);

        Pole = pole;
        if (pole == null)
            return;

        pole.UstawJednostke(this);
        cel = pole.PozycjaNaPolu;
        if (odRazu)
        {
            transform.position = cel;
            wRuchu = false;
        }
        else
        {
            wRuchu = true;
        }
    }

    // przy przeciąganiu - leci za kursorem, nie rusza pól
    public void UstawPrzyKursorze(Vector3 pozycja)
    {
        wRuchu = false;
        transform.position = pozycja;
    }

    // wraca na swoje pole (np. jak upuścimy w złym miejscu)
    public void WrocNaPole()
    {
        if (Pole == null)
            return;
        cel = Pole.PozycjaNaPolu;
        wRuchu = true;
    }

    void Update()
    {
        if (!wRuchu)
            return;
        transform.position = Vector3.MoveTowards(transform.position, cel, predkosc * Time.deltaTime);
        if (Vector3.Distance(transform.position, cel) < 0.01f)
            wRuchu = false;
    }
}
