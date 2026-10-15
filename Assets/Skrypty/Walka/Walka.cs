using UnityEngine;
using UnityEngine.InputSystem;

public enum FazaRundy { Planowanie, Walka, Koniec }

// Przebieg rundy: planowanie (przeciąganie bohaterów) -> walka -> wynik.
// SPACJA - start walki, R - powrót do planowania.
public class Walka : MonoBehaviour
{
    public static Walka Instancja;

    [Tooltip("Sam zaczyna walkę po tylu sekundach (0 = tylko spacją)")]
    public float autoStartPo = 0f;
    public PrzeciaganieJednostek przeciaganie;

    public FazaRundy Faza { get; private set; }
    public bool TrwaWalka { get { return Faza == FazaRundy.Walka; } }

    string wynik = "";
    float zegar;

    void Awake()
    {
        Instancja = this;
        Faza = FazaRundy.Planowanie;
        Time.timeScale = 1f; // na wypadek gdyby coś zostawiło zatrzymany czas
    }

    void Start()
    {
        if (przeciaganie == null)
            przeciaganie = FindAnyObjectByType<PrzeciaganieJednostek>();
    }

    void Update()
    {
        zegar += Time.deltaTime;
        if (Faza == FazaRundy.Planowanie && autoStartPo > 0f && zegar >= autoStartPo)
            ZacznijWalke();

        Keyboard kb = Keyboard.current;
        if (kb == null)
            return;
        if (kb.spaceKey.wasPressedThisFrame && Faza == FazaRundy.Planowanie)
            ZacznijWalke();
        if (kb.rKey.wasPressedThisFrame)
            NowaRunda();
    }

    public void ZacznijWalke()
    {
        if (Faza != FazaRundy.Planowanie)
            return;
        Faza = FazaRundy.Walka;
        wynik = "";
        if (przeciaganie != null)
            przeciaganie.planszaZablokowana = true;
        foreach (JednostkaBojowa j in JednostkaBojowa.Wszystkie.ToArray())
            j.PoczatekWalki();
        SprawdzKoniec();
    }

    public void NowaRunda()
    {
        Faza = FazaRundy.Planowanie;
        wynik = "";
        zegar = 0f;
        foreach (Pocisk p in FindObjectsByType<Pocisk>())
            Destroy(p.gameObject);
        foreach (JednostkaBojowa j in FindObjectsByType<JednostkaBojowa>(FindObjectsInactive.Include))
            j.PrzygotujDoPlanowania();
        if (przeciaganie != null)
            przeciaganie.planszaZablokowana = false;
    }

    public void JednostkaZginela(JednostkaBojowa j)
    {
        SprawdzKoniec();
    }

    void SprawdzKoniec()
    {
        if (Faza != FazaRundy.Walka)
            return;
        bool zyjaNasi = false, zyjaWrogowie = false;
        foreach (JednostkaBojowa j in JednostkaBojowa.Wszystkie)
        {
            if (!j.Zyje || j.Jednostka.Pole == null || j.Jednostka.Pole.NaLawce)
                continue;
            if (j.Druzyna == Strona.Gracz)
                zyjaNasi = true;
            else
                zyjaWrogowie = true;
        }
        if (zyjaNasi && zyjaWrogowie)
            return;

        Faza = FazaRundy.Koniec;
        if (zyjaNasi)
            wynik = "ZWYCIĘSTWO!";
        else if (zyjaWrogowie)
            wynik = "PORAŻKA";
        else
            wynik = "REMIS";
        foreach (JednostkaBojowa j in JednostkaBojowa.Wszystkie)
            j.KoniecWalki(j.Druzyna == Strona.Gracz ? zyjaNasi : zyjaWrogowie);
    }

    void OnGUI()
    {
        string napis;
        if (Faza == FazaRundy.Planowanie)
            napis = "Faza planowania - przeciągnij bohaterów.   SPACJA: start walki";
        else if (Faza == FazaRundy.Walka)
            napis = "Walka!   R: reset";
        else
            napis = wynik + "   R: nowa runda";

        GUIStyle styl = new GUIStyle(GUI.skin.label);
        styl.fontSize = 20;
        styl.fontStyle = FontStyle.Bold;
        styl.alignment = TextAnchor.UpperCenter;
        GUIStyle cien = new GUIStyle(styl);
        cien.normal.textColor = new Color(0, 0, 0, 0.7f);
        styl.normal.textColor = Color.white;

        Rect r = new Rect(0, 12, Screen.width, 40);
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), napis, cien);
        GUI.Label(r, napis, styl);
    }
}
