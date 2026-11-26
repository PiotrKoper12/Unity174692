using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// TYMCZASOWE (do testów): panel postaci na dole ekranu i przycisk pionka po prawej.
// Przy HUD gry (sklep) w prawym dolnym rogu jest przycisk "Debug" (albo F1) - pokazuje listę postaci
// w dwóch kolumnach nad przyciskiem i pionka na górze listy.
// Wciśnij kafelek i przeciągnij na planszę - postać pojawia się pod kursorem i niesie ją PrzeciaganieJednostek.
// Postać albo pionka upuszczonego poza planszą usuwamy (też tych, co już stali na planszy).
public class PanelPostaci : MonoBehaviour
{
    public List<GameObject> bohaterowie = new List<GameObject>();
    public GameObject pionek;
    public PrzeciaganieJednostek przeciaganie;
    [Tooltip("Gdzie wrzucać nowe jednostki w hierarchii (np. obiekt Jednostki)")]
    public Transform rodzic;

    const float Wysokosc = 58f, MaxSzerokosc = 108f, Odstep = 6f, Margines = 10f, Pionek = 96f;

    // TFT: 1 szary, 2 zielony, 3 niebieski, 4 fioletowy, 5 złoty
    static readonly Color[] KoloryKosztu =
    {
        new Color(0.55f, 0.58f, 0.62f), new Color(0.2f, 0.65f, 0.3f), new Color(0.2f, 0.45f, 0.9f),
        new Color(0.6f, 0.25f, 0.8f), new Color(0.95f, 0.7f, 0.1f)
    };

    [System.NonSerialized] GUIStyle styl, stylMaly, stylDebug;   // style tworzone w OnGUI - nie przenosić przez przeładowanie skryptów
    bool pokazany;
    bool zHud;   // jest HUD gry - lista po prawej zamiast paska na dole

    const float KolSzer = 150f, KolWys = 36f, PrzyciskSzer = 140f, PrzyciskWys = 44f;

    void Start()
    {
        if (przeciaganie == null)
            przeciaganie = FindAnyObjectByType<PrzeciaganieJednostek>();
        zHud = FindAnyObjectByType<HudGry>() != null;
        if (rodzic == null)
        {
            GameObject g = GameObject.Find("Jednostki");
            if (g != null)
                rodzic = g.transform;
        }
        // od najtańszych
        bohaterowie.RemoveAll(b => b == null);
        bohaterowie.Sort((a, b) => Koszt(a) != Koszt(b) ? Koszt(a).CompareTo(Koszt(b)) : string.Compare(Nazwa(a), Nazwa(b)));
    }

    static int Koszt(GameObject prefab)
    {
        JednostkaBojowa jb = prefab.GetComponent<JednostkaBojowa>();
        return jb != null && jb.statystyki != null ? jb.statystyki.koszt : 1;
    }

    static string Nazwa(GameObject prefab)
    {
        JednostkaBojowa jb = prefab.GetComponent<JednostkaBojowa>();
        return jb != null && jb.statystyki != null && !string.IsNullOrEmpty(jb.statystyki.nazwa) ? jb.statystyki.nazwa : prefab.name;
    }

    bool Aktywny
    {
        get { return (pokazany || !zHud) && (Walka.Instancja == null || Walka.Instancja.Faza == FazaRundy.Planowanie); }
    }

    // ---------- układ (współrzędne GUI: zero w lewym górnym rogu) ----------

    Rect PrzyciskDebug()
    {
        return new Rect(Screen.width - Margines - PrzyciskSzer, Screen.height - Margines - PrzyciskWys, PrzyciskSzer, PrzyciskWys);
    }

    // lista przy HUD: dwie kolumny nad przyciskiem Debug, od najtańszych
    float GoraListy()
    {
        int wiersze = (bohaterowie.Count + 1) / 2;
        // nad paskiem sklepu (zaczyna się ok. 86% wysokości ekranu)
        float dol = Mathf.Min(PrzyciskDebug().yMin, Screen.height * 0.855f);
        return dol - 8f - wiersze * (KolWys + Odstep) + Odstep;
    }

    Rect Kafelek(int i)
    {
        if (zHud)
        {
            float lewa = Screen.width - Margines - 2f * KolSzer - Odstep;
            return new Rect(lewa + (i % 2) * (KolSzer + Odstep), GoraListy() + (i / 2) * (KolWys + Odstep), KolSzer, KolWys);
        }
        int n = Mathf.Max(1, bohaterowie.Count);
        float dostepne = Screen.width - 2f * Margines - Pionek - 3f * Margines;
        float szer = Mathf.Min(MaxSzerokosc, (dostepne - Odstep * (n - 1)) / n);
        float calosc = n * szer + (n - 1) * Odstep;
        float x0 = Margines + (dostepne - calosc) * 0.5f;
        return new Rect(x0 + i * (szer + Odstep), Screen.height - Margines - Wysokosc, szer, Wysokosc);
    }

    Rect PrzyciskPionka()
    {
        if (zHud)
            return new Rect(Screen.width - Margines - 2f * KolSzer - Odstep, GoraListy() - 8f - 40f, 2f * KolSzer + Odstep, 40f);
        return new Rect(Screen.width - Margines - Pionek, Screen.height * 0.5f - Pionek * 0.5f, Pionek, Pionek);
    }

    // rząd 8 składników (debug): klik dodaje składnik do ekwipunku
    Rect PrzyciskPrzedmiotu(int i)
    {
        Rect p = PrzyciskPionka();
        float bok = (p.width - (Przedmioty.Liczba - 1) * 4f) / Przedmioty.Liczba;
        return new Rect(p.x + i * (bok + 4f), p.y - 8f - bok, bok, bok);
    }

    Rect TloPanelu()
    {
        Rect a = Kafelek(0), b = Kafelek(bohaterowie.Count - 1);
        return Rect.MinMaxRect(a.xMin - Odstep, a.yMin - Odstep, b.xMax + Odstep, a.yMax + Odstep);
    }

    // mysz z Input System (zero w lewym dolnym rogu) nad panelem lub przyciskiem?
    public bool NadPanelem(Vector2 mysz)
    {
        Vector2 p = new Vector2(mysz.x, Screen.height - mysz.y);
        if (zHud && PrzyciskDebug().Contains(p))
            return true;
        if (!Aktywny)
            return false;
        if (zHud)
            for (int i = 0; i < Przedmioty.Liczba; i++)
                if (PrzyciskPrzedmiotu(i).Contains(p))
                    return true;
        return TloPanelu().Contains(p) || PrzyciskPionka().Contains(p);
    }

    // ---------- wyciąganie postaci ----------

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
            pokazany = !pokazany;
        if (zHud && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && (przeciaganie == null || !przeciaganie.Trzyma))
        {
            Vector2 mm = Mouse.current.position.ReadValue();
            if (PrzyciskDebug().Contains(new Vector2(mm.x, Screen.height - mm.y)))
            {
                pokazany = !pokazany;
                return;
            }
        }
        if (!Aktywny || przeciaganie == null || przeciaganie.Trzyma || Mouse.current == null)
            return;
        if (!Mouse.current.leftButton.wasPressedThisFrame)
            return;
        Vector2 m = Mouse.current.position.ReadValue();
        Vector2 p = new Vector2(m.x, Screen.height - m.y);

        if (zHud && Gra.Instancja != null)
            for (int i = 0; i < Przedmioty.Liczba; i++)
                if (PrzyciskPrzedmiotu(i).Contains(p))
                {
                    Gra.Instancja.DodajPrzedmiot((Skladnik)i);
                    return;
                }
        if (pionek != null && PrzyciskPionka().Contains(p))
        {
            Wyciagnij(pionek, Strona.Przeciwnik);
            return;
        }
        for (int i = 0; i < bohaterowie.Count; i++)
        {
            if (Kafelek(i).Contains(p))
            {
                Wyciagnij(bohaterowie[i], Strona.Gracz);
                return;
            }
        }
    }

    void Wyciagnij(GameObject prefab, Strona druzyna)
    {
        GameObject g = Instantiate(prefab, rodzic);
        g.name = prefab.name;
        Jednostka j = g.GetComponent<Jednostka>();
        if (j == null)
        {
            Destroy(g);
            return;
        }
        j.druzyna = druzyna;
        j.stanNaNajblizszymPolu = false;   // stanie tam, gdzie go upuścimy
        przeciaganie.ZacznijPrzeciaganie(j);
    }

    // ---------- rysowanie ----------

    void OnGUI()
    {
        if (styl == null || stylDebug == null)
        {
            styl = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            styl.normal.textColor = Color.white;
            stylMaly = new GUIStyle(styl) { fontSize = 11, fontStyle = FontStyle.Normal, alignment = TextAnchor.LowerRight };
            stylMaly.normal.textColor = new Color(1f, 1f, 1f, 0.85f);
            stylDebug = new GUIStyle(styl) { fontSize = 18 };
        }
        // przycisk Debug - zawsze widoczny przy HUD
        if (zHud)
        {
            Rect d = PrzyciskDebug();
            Prostokat(d, new Color(0f, 0f, 0f, 0.85f));
            Prostokat(new Rect(d.x + 2, d.y + 2, d.width - 4, d.height - 4), pokazany ? new Color(0.55f, 0.35f, 0.2f) : new Color(0.45f, 0.29f, 0.21f));
            GUI.Label(d, pokazany ? "Debug ▼" : "Debug ▲", stylDebug);
        }
        // przy kursorze: upuszczenie tutaj usunie (sprzeda) jednostkę
        if (przeciaganie != null && przeciaganie.NadUsunieciem && Mouse.current != null)
        {
            Vector2 m = Mouse.current.position.ReadValue();
            Rect r = new Rect(m.x + 16, Screen.height - m.y - 10, 110, 24);
            Prostokat(r, new Color(0.7f, 0.1f, 0.1f, 0.85f));
            GUI.Label(r, "Usuń", styl);
        }
        if (!Aktywny)
            return;

        if (bohaterowie.Count > 0)
        {
            Prostokat(TloPanelu(), new Color(0f, 0f, 0f, 0.45f));
            for (int i = 0; i < bohaterowie.Count; i++)
            {
                Rect r = Kafelek(i);
                int koszt = Mathf.Clamp(Koszt(bohaterowie[i]), 1, 5);
                Prostokat(r, KoloryKosztu[koszt - 1]);
                Prostokat(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), new Color(0.12f, 0.13f, 0.16f, 0.92f));
                Prostokat(new Rect(r.x + 2, r.yMax - 6, r.width - 4, 4), KoloryKosztu[koszt - 1]);
                GUI.Label(new Rect(r.x + 4, r.y + 2, r.width - 8, r.height - 10), Nazwa(bohaterowie[i]), styl);
                GUI.Label(new Rect(r.x + 4, r.y + 2, r.width - 8, r.height - 8), koszt + "$", stylMaly);
            }
        }

        if (pionek != null)
        {
            Rect r = PrzyciskPionka();
            Prostokat(r, new Color(0.75f, 0.15f, 0.15f));
            Prostokat(new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6), new Color(0.15f, 0.08f, 0.08f, 0.92f));
            GUI.Label(r, "PIONEK\n+", styl);
        }
        if (zHud)
            for (int i = 0; i < Przedmioty.Liczba; i++)
            {
                Rect r = PrzyciskPrzedmiotu(i);
                Prostokat(r, new Color(0f, 0f, 0f, 0.6f));
                Sprite s = Przedmioty.Ikona((Skladnik)i);
                if (s != null)
                    GUI.DrawTexture(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), s.texture, ScaleMode.ScaleToFit);
            }

    }

    static void Prostokat(Rect r, Color c)
    {
        Color stary = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = stary;
    }
}
