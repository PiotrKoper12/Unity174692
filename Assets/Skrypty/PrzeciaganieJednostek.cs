using UnityEngine;
using UnityEngine.InputSystem;

// Sterowanie myszką: podświetlanie pól, łapanie swojej jednostki i upuszczanie
// na naszą połowę planszy albo na ławkę. Jak pole jest zajęte to jednostki się zamieniają.
public class PrzeciaganieJednostek : MonoBehaviour
{
    public Camera kamera;
    public float uniesienie = 0.8f;
    [Tooltip("Blokuje planszę podczas walki (ławka dalej działa)")]
    public bool planszaZablokowana;

    Plansza plansza;
    Jednostka trzymana;
    Pole podKursorem;
    Pole celUpuszczenia;

    void Start()
    {
        plansza = Plansza.Instancja;
        if (kamera == null)
            kamera = Camera.main;
        if (plansza == null)
            Debug.LogError("Brak planszy na scenie!");
    }

    void Update()
    {
        if (plansza == null || kamera == null || Mouse.current == null)
            return;

        Vector2 mysz = Mouse.current.position.ReadValue();
        bool klik = Mouse.current.leftButton.wasPressedThisFrame;
        bool puszczony = Mouse.current.leftButton.wasReleasedThisFrame;
        Ray promien = kamera.ScreenPointToRay(mysz);

        if (trzymana == null)
        {
            PodswietlPodKursorem(promien);
            if (klik)
                ZlapJednostke(promien);
        }
        else
        {
            Przeciagaj(promien);
            if (puszczony)
                Upusc();
        }
    }

    void PodswietlPodKursorem(Ray promien)
    {
        Pole pole = null;
        RaycastHit hit;
        if (Physics.Raycast(promien, out hit, 500f))
        {
            pole = hit.collider.GetComponentInParent<Pole>();
            if (pole == null)
            {
                Jednostka j = hit.collider.GetComponentInParent<Jednostka>();
                if (j != null)
                    pole = j.Pole;
            }
        }

        if (pole == podKursorem)
            return;
        if (podKursorem != null)
            podKursorem.Podswietl(Podswietlenie.Brak);
        podKursorem = pole;
        if (podKursorem != null)
            podKursorem.Podswietl(Podswietlenie.Najechanie);
    }

    void ZlapJednostke(Ray promien)
    {
        RaycastHit hit;
        if (!Physics.Raycast(promien, out hit, 500f))
            return;

        Jednostka j = hit.collider.GetComponentInParent<Jednostka>();
        if (j == null)
        {
            Pole pole = hit.collider.GetComponentInParent<Pole>();
            if (pole != null)
                j = pole.Jednostka;
        }

        // można ruszać tylko swoje jednostki
        if (j == null || j.druzyna != Strona.Gracz)
            return;
        if (planszaZablokowana && j.Pole != null && !j.Pole.NaLawce)
            return;

        trzymana = j;
        WlaczCollidery(trzymana, false);
        if (podKursorem != null)
        {
            podKursorem.Podswietl(Podswietlenie.Brak);
            podKursorem = null;
        }
        if (trzymana.Pole != null)
            trzymana.Pole.Podswietl(Podswietlenie.Wybrane);
    }

    void Przeciagaj(Ray promien)
    {
        // rzutujemy kursor na płaszczyznę planszy
        float y = trzymana.Pole != null ? trzymana.Pole.PozycjaNaPolu.y : 0f;
        Plane plaszczyzna = new Plane(Vector3.up, new Vector3(0, y, 0));
        float odl;
        if (!plaszczyzna.Raycast(promien, out odl))
            return;

        Vector3 punkt = promien.GetPoint(odl);
        trzymana.UstawPrzyKursorze(punkt + Vector3.up * uniesienie);

        Pole nowyCel = plansza.NajblizszePole(punkt);
        if (nowyCel == celUpuszczenia)
            return;

        if (celUpuszczenia != null && celUpuszczenia != trzymana.Pole)
            celUpuszczenia.Podswietl(Podswietlenie.Brak);
        celUpuszczenia = nowyCel;
        if (celUpuszczenia != null && celUpuszczenia != trzymana.Pole)
        {
            if (MoznaUpuscic(celUpuszczenia))
                celUpuszczenia.Podswietl(Podswietlenie.Dozwolone);
            else
                celUpuszczenia.Podswietl(Podswietlenie.Niedozwolone);
        }
    }

    void Upusc()
    {
        Jednostka j = trzymana;
        Pole skad = j.Pole;
        if (skad != null)
            skad.Podswietl(Podswietlenie.Brak);
        if (celUpuszczenia != null)
            celUpuszczenia.Podswietl(Podswietlenie.Brak);

        if (celUpuszczenia != null && celUpuszczenia != skad && MoznaUpuscic(celUpuszczenia))
        {
            Jednostka druga = celUpuszczenia.Jednostka;
            j.PostawNa(celUpuszczenia);
            if (druga != null)
                druga.PostawNa(skad, false); // zamiana miejscami
        }
        else
        {
            j.WrocNaPole();
        }

        WlaczCollidery(j, true);
        trzymana = null;
        celUpuszczenia = null;
    }

    bool MoznaUpuscic(Pole pole)
    {
        if (pole.Strona != Strona.Gracz)
            return false;
        if (!pole.NaLawce && planszaZablokowana)
            return false;

        Jednostka druga = pole.Jednostka;
        if (druga == null)
            return true;
        if (druga.druzyna != Strona.Gracz)
            return false;

        // zamiana z planszą jak jest zablokowana też odpada
        if (planszaZablokowana && trzymana.Pole != null && !trzymana.Pole.NaLawce)
            return false;
        return true;
    }

    void WlaczCollidery(Jednostka j, bool wlacz)
    {
        foreach (Collider c in j.GetComponentsInChildren<Collider>())
            c.enabled = wlacz;
    }
}
