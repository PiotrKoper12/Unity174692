using UnityEngine;
using UnityEngine.InputSystem;

// Sterowanie myszką: podświetlanie pól, łapanie swojej jednostki i upuszczanie
// na naszą połowę planszy albo na ławkę. Jak pole jest zajęte to jednostki się zamieniają.
// Na czas testów: w planowaniu można też przenosić pionki przeciwnika (po ich stronie),
// a jednostkę upuszczoną poza planszą usuwamy. Nowe jednostki daje PanelPostaci.
public class PrzeciaganieJednostek : MonoBehaviour
{
    public Camera kamera;
    public float uniesienie = 0.8f;
    [Tooltip("Blokuje planszę podczas walki (ławka dalej działa)")]
    public bool planszaZablokowana;

    Plansza plansza;
    PanelPostaci panel;
    Jednostka trzymana;
    bool nowa;          // dopiero wyciągnięta z panelu - nie ma jeszcze pola
    float poziomPlanszy;

    public bool Trzyma { get { return trzymana != null; } }
    // trzymana jednostka jest poza planszą - puszczenie ją usunie
    public bool NadUsunieciem { get { return trzymana != null && celUpuszczenia == null; } }
    Pole podKursorem;
    Pole celUpuszczenia;

    void Start()
    {
        plansza = Plansza.Instancja;
        if (kamera == null)
            kamera = Camera.main;
        if (plansza == null)
            Debug.LogError("Brak planszy na scenie!");
        else
            foreach (Pole p in plansza.PolaPlanszy())
            {
                poziomPlanszy = p.PozycjaNaPolu.y;
                break;
            }
        panel = FindAnyObjectByType<PanelPostaci>();
    }

    // panel postaci daje nową jednostkę - od razu trzymamy ją pod kursorem
    public void ZacznijPrzeciaganie(Jednostka j)
    {
        trzymana = j;
        nowa = true;
        celUpuszczenia = null;
        WlaczCollidery(j, false);
        if (podKursorem != null)
        {
            podKursorem.Podswietl(Podswietlenie.Brak);
            podKursorem = null;
        }
    }

    void Update()
    {
        if (plansza == null || kamera == null || Mouse.current == null)
            return;

        Vector2 mysz = Mouse.current.position.ReadValue();
        bool klik = Mouse.current.leftButton.wasPressedThisFrame;
        bool puszczony = Mouse.current.leftButton.wasReleasedThisFrame;
        Ray promien = (WidokWalki.Gosc ? WidokWalki.Kamera : kamera).ScreenPointToRay(mysz);

        if (trzymana == null)
        {
            PodswietlPodKursorem(promien);
            // klik w interfejs (HUD, sklep) nie łapie jednostek pod spodem
            bool nadUI = UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
            if (klik && !nadUI && !PodgladPlanszy.Aktywny && (panel == null || !panel.NadPanelem(mysz)))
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

        // swoje jednostki zawsze (w walce tylko z ławki); przeciwnika tylko w Debug i tylko w planowaniu -
        // w meczu (Singleplayer, Multiplayer) jednostki rywala da się obejrzeć, ale nie przestawić
        if (j == null)
            return;
        bool mecz = Gra.Instancja != null && Gra.Instancja.Mecz;
        if (j.druzyna != Strona.Gracz && (planszaZablokowana || mecz))
            return;
        if (planszaZablokowana && j.Pole != null && !j.Pole.NaLawce)
            return;

        trzymana = j;
        nowa = false;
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
        float y = trzymana.Pole != null ? trzymana.Pole.PozycjaNaPolu.y : poziomPlanszy;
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
            if (MoznaUpuscic(celUpuszczenia, trzymana))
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

        trzymana = null;
        if (celUpuszczenia == null)
        {
            // poza planszą - sprzedajemy (zwrot złota) i usuwamy
            if (!nowa && Gra.Instancja != null)
                Gra.Instancja.Sprzedaj(j);
            j.ZejdzZPola();
            Destroy(j.gameObject);
        }
        else if (celUpuszczenia != skad && MoznaUpuscic(celUpuszczenia, j)
            && (skad != null || celUpuszczenia.Wolne || plansza.WolneMiejsceNaLawce(j.druzyna) != null))
        {
            Jednostka druga = celUpuszczenia.Jednostka;
            j.PostawNa(celUpuszczenia);
            if (druga != null)
            {
                if (skad != null)
                    druga.PostawNa(skad, false); // zamiana miejscami
                else
                    druga.PostawNa(plansza.WolneMiejsceNaLawce(druga.druzyna), false); // nowa wypycha starą na ławkę
            }
            if (nowa)
                ObrocDoWalki(j);
            WlaczCollidery(j, true);
        }
        else if (nowa)
        {
            // nowa upuszczona w złym miejscu - znika
            Destroy(j.gameObject);
        }
        else
        {
            j.WrocNaPole();
            WlaczCollidery(j, true);
        }
        nowa = false;
        celUpuszczenia = null;
    }

    // nowa jednostka patrzy w stronę przeciwnika
    void ObrocDoWalki(Jednostka j)
    {
        Pole przod = plansza.DajPole(plansza.Wiersze - 1, 0), tyl = plansza.DajPole(0, 0);
        if (przod == null || tyl == null)
            return;
        Vector3 kierunek = przod.PozycjaNaPolu - tyl.PozycjaNaPolu;
        kierunek.y = 0f;
        if (j.druzyna != Strona.Gracz)
            kierunek = -kierunek;
        if (kierunek.sqrMagnitude > 0.001f)
            j.UstawObrot(Quaternion.LookRotation(kierunek));
    }

    bool MoznaUpuscic(Pole pole, Jednostka trzymana)
    {
        if (pole.Strona != trzymana.druzyna)
            return false;
        if (!pole.NaLawce && planszaZablokowana)
            return false;

        Jednostka druga = pole.Jednostka;
        // na planszę najwyżej tylu bohaterów, ile wynosi poziom (z ławki albo z panelu)
        if (druga == null && !pole.NaLawce && trzymana.druzyna == Strona.Gracz && (trzymana.Pole == null || trzymana.Pole.NaLawce)
            && Gra.Instancja != null && Gra.Instancja.NaPlanszy() >= Gra.Instancja.Poziom)
            return false;
        if (druga == null)
            return true;
        if (druga.druzyna != trzymana.druzyna)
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
