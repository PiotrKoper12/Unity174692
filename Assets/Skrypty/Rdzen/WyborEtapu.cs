using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Wybór składnika na start etapu (zamiast karuzeli z TFT): od etapu 2, w planowaniu pierwszej rundy etapu, nad
// planszą pojawiają się 3 losowe składniki - klik bierze jeden do ekwipunku (pełny ekwipunek - 2 zł). Kto nie
// wybierze do startu walki, dostaje losowy z pokazanych. Stypendium socjalne (Multiplayer, najmniej życia) dokłada
// 4. opcję i drugi wybór. Singleplayer i Multiplayer (Debug bez tego). Dodawany przez Gra.
public class WyborEtapu : MonoBehaviour
{
    const float Szer = 150f, Wys = 150f, Odstep = 18f;

    Gra gra;
    Font czcionka;
    RectTransform panel, rzad;
    Text naglowek;
    readonly List<Skladnik> opcje = new List<Skladnik>();
    readonly List<GameObject> guziki = new List<GameObject>();
    int zostaloWyborow;
    int ostatniEtap = 1;

    public bool Otwarty { get { return panel != null && panel.gameObject.activeSelf; } }

    void Start()
    {
        gra = GetComponent<Gra>();
        czcionka = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Zbuduj();
        Walka.NowaRundaGotowa += NowaRunda;
        Walka.WalkaRozpoczeta += Start_Walki;
    }

    void OnDestroy()
    {
        Walka.NowaRundaGotowa -= NowaRunda;
        Walka.WalkaRozpoczeta -= Start_Walki;
    }

    void NowaRunda()
    {
        if (gra == null || gra.KoniecGry || gra.KoniecMeczu)
            return;
        if (gra.Etap >= 2 && gra.Runda == 1 && gra.Etap != ostatniEtap)
        {
            ostatniEtap = gra.Etap;
            Otworz(3, 1);
        }
    }

    // walka rusza, a wybór nie zrobiony - losowy z pokazanych
    void Start_Walki()
    {
        while (Otwarty && zostaloWyborow > 0 && opcje.Count > 0)
            Wybierz(Random.Range(0, opcje.Count));
        Zamknij();
    }

    // stypendium socjalne: +1 opcja i +1 wybór; false - panel zamknięty (stypendium da się inaczej)
    public bool DodajStypendium()
    {
        if (!Otwarty)
            return false;
        opcje.Add(Losowy());
        zostaloWyborow++;
        Odswiez();
        return true;
    }

    void Otworz(int ile, int wyborow)
    {
        opcje.Clear();
        for (int i = 0; i < ile; i++)
            opcje.Add(Losowy());
        zostaloWyborow = wyborow;
        panel.gameObject.SetActive(true);
        Odswiez();
    }

    void Zamknij()
    {
        opcje.Clear();
        zostaloWyborow = 0;
        if (panel != null)
            panel.gameObject.SetActive(false);
    }

    static Skladnik Losowy() { return (Skladnik)Random.Range(0, Przedmioty.Liczba); }

    void Wybierz(int i)
    {
        if (i < 0 || i >= opcje.Count || zostaloWyborow <= 0)
            return;
        Skladnik s = opcje[i];
        opcje.RemoveAt(i);
        zostaloWyborow--;
        if (!gra.DodajPrzedmiot(new Przedmiot(s)))
            gra.DodajZloto(2);   // pełny ekwipunek
        if (zostaloWyborow <= 0 || opcje.Count == 0)
            Zamknij();
        else
            Odswiez();
    }

    // ---------- UI ----------

    void Zbuduj()
    {
        GameObject c = new GameObject("Wybor_Etapu_UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        c.transform.SetParent(transform, false);
        Canvas cv = c.GetComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay;
        cv.sortingOrder = 9;   // pod HUD-em (podpowiedzi HUD-u mają być nad panelem)
        CanvasScaler sk = c.GetComponent<CanvasScaler>();
        sk.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sk.referenceResolution = new Vector2(1920, 1080);
        sk.matchWidthOrHeight = 0.5f;

        Image tlo = Obraz(c.transform, "Panel", PanelOpisuUI.Zaokraglony, new Color(0.07f, 0.065f, 0.06f, 0.93f));
        tlo.type = Image.Type.Sliced;
        tlo.raycastTarget = true;
        panel = tlo.rectTransform;
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 1f);
        panel.anchoredPosition = new Vector2(0, -150);
        naglowek = Napis(panel, 24);
        RectTransform nr = naglowek.rectTransform;
        nr.anchorMin = new Vector2(0f, 1f);
        nr.anchorMax = new Vector2(1f, 1f);
        nr.pivot = new Vector2(0.5f, 1f);
        nr.anchoredPosition = new Vector2(0, -10);
        nr.sizeDelta = new Vector2(0, 34);
        rzad = new GameObject("Opcje", typeof(RectTransform)).GetComponent<RectTransform>();
        rzad.SetParent(panel, false);
        rzad.anchorMin = rzad.anchorMax = rzad.pivot = new Vector2(0.5f, 0f);
        rzad.anchoredPosition = new Vector2(0, 16);
        panel.gameObject.SetActive(false);

        WskaznikVR.DostosujCanvasDoVR(cv, 2.72f, 0.00173f, -0.05f, 6f);
    }

    void Odswiez()
    {
        foreach (GameObject g in guziki)
            Destroy(g);
        guziki.Clear();
        int n = opcje.Count;
        float szer = n * Szer + (n - 1) * Odstep;
        panel.sizeDelta = new Vector2(Mathf.Max(420f, szer + 40f), Wys + 70f);
        rzad.sizeDelta = new Vector2(szer, Wys);
        naglowek.text = zostaloWyborow > 1 ? "Nowy etap - wybierz <color=#FFD54F>" + zostaloWyborow + "</color> składniki" : "Nowy etap - wybierz składnik";
        for (int i = 0; i < n; i++)
        {
            int nr = i;
            Przedmiot p = new Przedmiot(opcje[i]);
            Image g = Obraz(rzad, "Opcja_" + i, PanelOpisuUI.Zaokraglony, new Color(0.3f, 0.22f, 0.16f));
            g.type = Image.Type.Sliced;
            g.raycastTarget = true;
            RectTransform rt = g.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(i * (Szer + Odstep), 0);
            rt.sizeDelta = new Vector2(Szer, Wys);
            Button b = g.gameObject.AddComponent<Button>();
            ColorBlock cb = b.colors;
            cb.highlightedColor = new Color(1.35f, 1.25f, 1.05f);
            b.colors = cb;
            b.onClick.AddListener(() => Wybierz(nr));
            Image ik = Obraz(rt, "Ikona", Przedmioty.Ikona(p), Color.white);
            ik.preserveAspect = true;
            ik.rectTransform.anchorMin = ik.rectTransform.anchorMax = ik.rectTransform.pivot = new Vector2(0.5f, 1f);
            ik.rectTransform.anchoredPosition = new Vector2(0, -12);
            ik.rectTransform.sizeDelta = new Vector2(88, 88);
            Text t = Napis(rt, 17);
            t.text = Przedmioty.Nazwa(p);
            t.rectTransform.anchorMin = new Vector2(0f, 0f);
            t.rectTransform.anchorMax = new Vector2(1f, 0f);
            t.rectTransform.pivot = new Vector2(0.5f, 0f);
            t.rectTransform.anchoredPosition = new Vector2(0, 10);
            t.rectTransform.sizeDelta = new Vector2(-10, 40);
            guziki.Add(g.gameObject);
        }
    }

    Image Obraz(Transform rodzic, string nazwa, Sprite s, Color kolor)
    {
        Image im = new GameObject(nazwa, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        im.rectTransform.SetParent(rodzic, false);
        im.sprite = s;
        im.color = kolor;
        im.raycastTarget = false;
        return im;
    }

    Text Napis(Transform rodzic, int rozmiar)
    {
        Text t = new GameObject("Napis", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        t.rectTransform.SetParent(rodzic, false);
        t.font = czcionka;
        t.fontSize = rozmiar;
        t.fontStyle = FontStyle.Bold;
        t.color = Color.white;
        t.alignment = TextAnchor.MiddleCenter;
        t.supportRichText = true;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        Outline o = t.gameObject.AddComponent<Outline>();
        o.effectColor = new Color(0f, 0f, 0f, 0.75f);
        o.effectDistance = new Vector2(1.5f, -1.5f);
        return t;
    }
}
