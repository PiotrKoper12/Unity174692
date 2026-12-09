using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Statystyki walki (jak w TFT): po lewej stronie, w trakcie walki i po niej - moi bohaterowie posortowani po
// zadanych obrażeniach; pomarańczowy pasek - zadane, niebieski - przyjęte (z tarczą). Klawisz T chowa / pokazuje.
// W planowaniu niewidoczne. Dodawany przez Gra (każdy tryb).
public class StatystykiWalki : MonoBehaviour
{
    static bool ukryte;
    static Texture2D biala;

    readonly List<JednostkaBojowa> lista = new List<JednostkaBojowa>();
    GUIStyle styl, stylNaglowka, stylLiczby;

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null && kb.tKey.wasPressedThisFrame && !MenuPauzy.Otwarte)
            ukryte = !ukryte;
    }

    void OnGUI()
    {
        Walka w = Walka.Instancja;
        if (w == null || w.Faza == FazaRundy.Planowanie || MenuPauzy.Otwarte || PodgladPlanszy.Aktywny)
            return;
        float s = Screen.height / 1080f;
        Przygotuj(s);
        if (ukryte)
        {
            GUI.Label(new Rect(100 * s, 300 * s, 400 * s, 30 * s), "Statystyki walki: T", stylNaglowka);
            return;
        }
        lista.Clear();
        foreach (JednostkaBojowa j in JednostkaBojowa.Wszystkie)
            if (j.Druzyna == Walka.MojaStrona && !j.przywolany && !j.celTreningowy && j.statystyki != null
                && (j.Jednostka.Pole == null || !j.Jednostka.Pole.NaLawce))
                lista.Add(j);
        // polegli zostają na liście (zniknęli z planszy, ale są w JednostkaBojowa.Wszystkie z polem startowym)
        if (lista.Count == 0)
            return;
        lista.Sort((a, b) => b.ZadaneWWalce.CompareTo(a.ZadaneWWalce));
        float maks = 1f;
        foreach (JednostkaBojowa j in lista)
            maks = Mathf.Max(maks, Mathf.Max(j.ZadaneWWalce, j.PrzyjeteWWalce));

        float x = 100 * s, y = 300 * s, szer = 300 * s, wiersz = 46 * s;
        Rect tlo = new Rect(x - 10 * s, y - 8 * s, szer + 20 * s, 40 * s + lista.Count * wiersz);
        GUI.color = new Color(0.05f, 0.045f, 0.04f, 0.82f);
        GUI.DrawTexture(tlo, biala);
        GUI.color = Color.white;
        GUI.Label(new Rect(x, y, szer, 28 * s), "Statystyki walki  <color=#A8A8A8><size=" + Mathf.RoundToInt(14 * s) + ">(T - schowaj)</size></color>", stylNaglowka);
        y += 34 * s;
        foreach (JednostkaBojowa j in lista)
        {
            string nazwa = j.statystyki.nazwa + (j.Gwiazdki > 1 ? " " + j.Gwiazdki + "★" : "") + (j.Zyje ? "" : "  <color=#FF8A80>(padł)</color>");
            GUI.Label(new Rect(x, y, szer, 20 * s), nazwa, styl);
            float pasek = szer - 70 * s;
            Pasek(new Rect(x, y + 20 * s, pasek * j.ZadaneWWalce / maks, 9 * s), new Color(1f, 0.6f, 0.15f));
            Pasek(new Rect(x, y + 31 * s, pasek * j.PrzyjeteWWalce / maks, 7 * s), new Color(0.35f, 0.6f, 1f));
            GUI.Label(new Rect(x + pasek + 6 * s, y + 15 * s, 64 * s, 16 * s), "<color=#FFB74D>" + Mathf.RoundToInt(j.ZadaneWWalce) + "</color>", stylLiczby);
            GUI.Label(new Rect(x + pasek + 6 * s, y + 27 * s, 64 * s, 16 * s), "<color=#90CAF9>" + Mathf.RoundToInt(j.PrzyjeteWWalce) + "</color>", stylLiczby);
            y += wiersz;
        }
    }

    static void Pasek(Rect r, Color c)
    {
        if (r.width < 1f)
            r.width = 1f;
        GUI.color = c;
        GUI.DrawTexture(r, biala);
        GUI.color = Color.white;
    }

    void Przygotuj(float s)
    {
        if (biala == null)
        {
            biala = new Texture2D(1, 1);
            biala.SetPixel(0, 0, Color.white);
            biala.Apply();
        }
        if (styl == null)
        {
            styl = new GUIStyle(GUI.skin.label) { richText = true };
            stylNaglowka = new GUIStyle(styl) { fontStyle = FontStyle.Bold };
            stylLiczby = new GUIStyle(styl) { fontStyle = FontStyle.Bold };
        }
        styl.fontSize = Mathf.RoundToInt(16 * s);
        stylNaglowka.fontSize = Mathf.RoundToInt(19 * s);
        stylLiczby.fontSize = Mathf.RoundToInt(13 * s);
    }
}
