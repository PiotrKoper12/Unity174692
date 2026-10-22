using UnityEngine;

// Bohater / jednostka stojąca na polu. Musi mieć collider żeby dało się ją złapać myszką.
public class Jednostka : MonoBehaviour
{
    public Strona druzyna = Strona.Gracz;
    public float predkosc = 12f;
    public float predkoscObrotu = 720f;
    [Tooltip("Jednostka wstawiona na scenę sama staje na najbliższym polu po starcie")]
    public bool stanNaNajblizszymPolu = true;

    public Pole Pole { get; private set; }
    public bool WRuchu { get { return wRuchu; } }
    // przesuwana siłą (odrzut) - nie idzie, tylko sunie tyłem
    public bool Odpychana { get { return wRuchu && odpychana; } }

    Vector3 cel;
    bool wRuchu;
    bool odpychana;
    bool obracaSie;
    Quaternion docelowyObrot;

    void Start()
    {
        if (Pole != null || !stanNaNajblizszymPolu || Plansza.Instancja == null)
            return;
        Pole pole = Plansza.Instancja.NajblizszePole(transform.position, Plansza.Instancja.OdstepPol);
        if (pole != null && pole.Wolne)
            PostawNa(pole);
    }

    // stawia jednostkę na polu (zwalnia poprzednie), jak odRazu = false to dochodzi
    public void PostawNa(Pole pole, bool odRazu = true)
    {
        if (Pole != null && Pole.Jednostka == this)
            Pole.UstawJednostke(null);

        Pole = pole;
        if (pole == null)
            return;

        pole.UstawJednostke(this);
        cel = pole.PozycjaNaPolu;
        odpychana = false;
        if (odRazu)
        {
            transform.position = cel;
            wRuchu = false;
        }
        else
        {
            wRuchu = true;
            ObrocW(cel);
        }
    }

    // odrzut: zajmuje nowe pole i szybko na nie sunie, bez obracania się
    public void Odepchnij(Pole pole)
    {
        PostawNa(pole, false);
        obracaSie = false;
        odpychana = true;
    }

    // schodzi z planszy (np. po śmierci)
    public void ZejdzZPola()
    {
        if (Pole != null && Pole.Jednostka == this)
            Pole.UstawJednostke(null);
        Pole = null;
        wRuchu = false;
    }

    // płynnie obraca się w stronę punktu (wysokość pomijamy)
    public void ObrocW(Vector3 punkt)
    {
        Vector3 kierunek = punkt - transform.position;
        kierunek.y = 0;
        if (kierunek.sqrMagnitude < 0.0001f)
            return;
        docelowyObrot = Quaternion.LookRotation(kierunek);
        obracaSie = true;
    }

    public void UstawObrot(Quaternion obrot)
    {
        transform.rotation = obrot;
        obracaSie = false;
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
        if (obracaSie)
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, docelowyObrot, predkoscObrotu * Time.deltaTime);
            if (Quaternion.Angle(transform.rotation, docelowyObrot) < 0.5f)
                obracaSie = false;
        }

        if (!wRuchu)
            return;
        float v = odpychana ? Mathf.Max(predkosc, 9f) : predkosc;
        transform.position = Vector3.MoveTowards(transform.position, cel, v * Time.deltaTime);
        if (Vector3.Distance(transform.position, cel) < 0.01f)
        {
            wRuchu = false;
            odpychana = false;
        }
    }
}
