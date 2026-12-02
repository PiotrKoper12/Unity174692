using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Planer drużyn jak w TFT (Team Planner): okno nad grą, w którym składasz drużynę na sucho.
// Klikasz postacie (maks. 10), od razu widać, ile jakich cech jest aktywnych i co dają.
// Nic tu nie zmienia gry - to tylko pomoc w planowaniu.
public class PlanerDruzyn : MonoBehaviour
{
    const int MaksWlasnej = 10;

    static readonly Color Tlo = new Color(0.085f, 0.075f, 0.07f, 0.98f);
    static readonly Color Panel = new Color(0.13f, 0.115f, 0.105f);
    static readonly Color Linia = new Color(1f, 1f, 1f, 0.08f);
    static readonly Color Zloty = new Color(1f, 0.82f, 0.32f);
    static readonly Color Szary = new Color(0.62f, 0.62f, 0.62f);
    static readonly Color[] KoloryKosztu =
    {
        new Color(0.55f, 0.58f, 0.62f), new Color(0.2f, 0.65f, 0.3f), new Color(0.2f, 0.45f, 0.9f),
        new Color(0.6f, 0.25f, 0.8f), new Color(0.95f, 0.7f, 0.1f)
    };
    static readonly Color[] KoloryProgow = { new Color(0.3f, 0.3f, 0.32f), new Color(0.72f, 0.45f, 0.22f), new Color(0.75f, 0.78f, 0.85f), new Color(1f, 0.78f, 0.2f), new Color(0.45f, 0.95f, 1f) };

    Gra gra;
    Font czcionka;
    RectTransform okno, zakladkaWlasna;
    readonly List<GameObject> wlasna = new List<GameObject>();

    // własna drużyna
    RectTransform wlWybrani, wlCechy, wlSiatka;
    Text wlLicznik;
    readonly Dictionary<GameObject, Image> ramkiSiatki = new Dictionary<GameObject, Image>();

    // wiersze cech (do podpowiedzi po najechaniu) i ile postaci ma każdą cechę
    readonly List<RectTransform> wierszeCech = new List<RectTransform>();
    readonly List<Cecha> cechyWierszy = new List<Cecha>();
    Dictionary<Cecha, int> liczbyCech = new Dictionary<Cecha, int>();
    int trzymanaCecha = -1;

    public bool Otwarty { get { return okno != null && okno.gameObject.activeSelf; } }

    public static PlanerDruzyn Stworz(Transform canvas, Font czcionka, Gra gra)
    {
        PlanerDruzyn p = canvas.gameObject.AddComponent<PlanerDruzyn>();
        p.gra = gra;
        p.czcionka = czcionka;
        p.Zbuduj(canvas);
        return p;
    }

    public void Przelacz()
    {
        okno.gameObject.SetActive(!okno.gameObject.activeSelf);
        if (Otwarty)
            Odswiez();
    }

    // ---------- dane ----------

    List<GameObject> Bohaterowie()
    {
        List<GameObject> l = gra != null ? gra.pula.FindAll(p => p != null) : new List<GameObject>();
        l.Sort((a, b) => Koszt(a) != Koszt(b) ? Koszt(a).CompareTo(Koszt(b)) : string.Compare(Nazwa(a), Nazwa(b)));
        return l;
    }

    static Statystyki St(GameObject p) { return p.GetComponent<JednostkaBojowa>().statystyki; }
    static int Koszt(GameObject p) { return Mathf.Clamp(St(p).koszt, 1, 5); }
    static string Nazwa(GameObject p) { Statystyki s = St(p); return string.IsNullOrEmpty(s.nazwa) ? p.name : s.nazwa; }
    Sprite Portret(GameObject p) { return gra != null ? gra.Popiersie(p) : null; }

    static Dictionary<Cecha, int> Licz(List<GameObject> druzyna)
    {
        Dictionary<Cecha, int> d = new Dictionary<Cecha, int>();
        HashSet<string> byli = new HashSet<string>();
        foreach (GameObject p in druzyna)
        {
            if (p == null || !byli.Add(p.name))
                continue;
            foreach (Cecha c in St(p).cechy)
            {
                int n;
                d.TryGetValue(c, out n);
                d[c] = n + 1;
            }
        }
        return d;
    }

    static Color KolorProgu(Cecha c, int poziom)
    {
        if (poziom == 0)
            return KoloryProgow[0];
        int progi = CechyDruzyny.Progi(c).Length;
        if (progi == 4 && poziom == 4)
            return KoloryProgow[4];
        if (poziom == progi)
            return KoloryProgow[3];
        return KoloryProgow[Mathf.Min(poziom, 2)];
    }

    // ---------- budowa ----------

    void Zbuduj(Transform canvas)
    {
        // przyciemnienie całego ekranu (łapie kliknięcia) i okno na środku
        okno = Obraz(canvas, "Planer", null, new Color(0f, 0f, 0f, 0.6f)).rectTransform;
        Rozciagnij(okno);
        okno.GetComponent<Image>().raycastTarget = true;
        RectTransform p = Obraz(okno, "Okno", PanelOpisuUI.Zaokraglony, Tlo).rectTransform;
        p.GetComponent<Image>().type = Image.Type.Sliced;
        p.GetComponent<Image>().raycastTarget = true;
        p.sizeDelta = new Vector2(1560, 860);

        Napis(p, "Tytul", "Planer drużyn", 34, Zloty, FontStyle.Bold, TextAnchor.MiddleLeft, new Rect(30, 18, 400, 50));
        Guzik(p, "Zamknij ✕", new Rect(1560 - 30 - 160, 22, 160, 44), Przelacz);
        Obraz(p, "Kreska", null, Linia).rectTransform.Ustaw(new Rect(24, 84, 1512, 1));

        zakladkaWlasna = Kontener(p, "Zakladka_Wlasna", new Rect(24, 100, 1512, 740));
        ZbudujWlasna();
        okno.gameObject.SetActive(false);
    }

    void Odswiez() { PokazWlasna(); }

    // ---------- podpowiedź cechy ----------

    // wołane co klatkę przez HUD, gdy planer jest otwarty: najechanie na cechę pokazuje jej opis
    // i wszystkie postacie z tą cechą (w kolorze te z planowanej drużyny, reszta szara)
    public void Podpowiedz(PanelOpisuUI opis, Vector2 mysz)
    {
        int nad = -1;
        for (int i = 0; i < wierszeCech.Count; i++)
            if (wierszeCech[i] != null && WskaznikVR.ZawieraPunkt(wierszeCech[i], mysz))
                nad = i;
        if (nad >= 0)
            trzymanaCecha = nad;
        else if (trzymanaCecha >= 0 && !opis.NadPrzedmiotem(mysz, 16f))
            trzymanaCecha = -1;
        opis.BlokujePrzedmiot = trzymanaCecha >= 0;
        if (trzymanaCecha < 0)
        {
            opis.UkryjPrzedmiot();
            return;
        }

        Cecha c = cechyWierszy[trzymanaCecha];
        int ile = liczbyCech[c], poz = CechyDruzyny.Poziom(c, ile);
        int[] progi = CechyDruzyny.Progi(c);
        string[] opisy = CechyDruzyny.OpisyProgow(c);
        System.Text.StringBuilder b = new System.Text.StringBuilder();
        b.Append("<color=#E6E6E6>").Append(CechyDruzyny.Opis(c)).Append("</color>\n");
        for (int i = 0; i < progi.Length; i++)
        {
            bool akt = poz == i + 1;
            b.Append('\n').Append(akt ? "<color=#FFFFFF><b>(" : "<color=#8A8A8A>(").Append(progi[i]).Append(") ").Append(opisy[i]).Append(akt ? "</b></color>" : "</color>");
        }
        List<GameObject> zCecha = Bohaterowie().FindAll(p => St(p).Ma(c));
        List<PanelOpisuUI.PortretCechy> portrety = new List<PanelOpisuUI.PortretCechy>();
        foreach (GameObject p in zCecha)
            portrety.Add(new PanelOpisuUI.PortretCechy { portret = Portret(p), mam = wlasna.Contains(p), kolor = KoloryKosztu[Koszt(p) - 1] });
        Vector3[] r = new Vector3[4];
        wierszeCech[trzymanaCecha].GetWorldCorners(r);
        Canvas cPlaner = okno != null ? okno.GetComponentInParent<Canvas>() : null;
        Vector2 lewyDol = WskaznikVR.SwiatNaEkran(r[0], cPlaner);
        Vector2 prawyGora = WskaznikVR.SwiatNaEkran(r[2], cPlaner);
        opis.PokazCeche(CechyDruzyny.Nazwa(c), ile + " / " + progi[progi.Length - 1] + " bohaterów", b.ToString(),
            KolorProgu(c, Mathf.Max(1, poz)), new Vector2(lewyDol.x - 12f, (lewyDol.y + prawyGora.y) * 0.5f), portrety);
        opis.przedmiot.SetAsLastSibling();   // nad oknem planera
    }

    // ---------- własna drużyna ----------

    void ZbudujWlasna()
    {
        Napis(zakladkaWlasna, "Podpowiedz", "Kliknij postać, żeby dodać ją do drużyny albo z niej usunąć (maks. " + MaksWlasnej + ").", 18, Szary, FontStyle.Normal, TextAnchor.UpperLeft, new Rect(0, 0, 900, 28));
        wlLicznik = Napis(zakladkaWlasna, "Licznik", "", 20, Zloty, FontStyle.Bold, TextAnchor.UpperRight, new Rect(900, 0, 420, 28));
        Guzik(zakladkaWlasna, "Wyczyść", new Rect(1352, -6, 160, 40), () => { wlasna.Clear(); PokazWlasna(); });
        wlWybrani = Kontener(zakladkaWlasna, "Wybrani", new Rect(0, 40, 1512, 110));
        Obraz(zakladkaWlasna, "Kreska", null, Linia).rectTransform.Ustaw(new Rect(0, 160, 1512, 1));
        wlSiatka = Kontener(zakladkaWlasna, "Siatka", new Rect(0, 176, 780, 560));
        Napis(zakladkaWlasna, "Naglowek_Cechy", "CECHY DRUŻYNY", 15, Szary, FontStyle.Bold, TextAnchor.UpperLeft, new Rect(800, 176, 700, 24));
        wlCechy = Kontener(zakladkaWlasna, "Cechy", new Rect(800, 204, 712, 530));

        // wszystkie postacie w rzędach według kosztu
        List<GameObject> wszyscy = Bohaterowie();
        for (int k = 1; k <= 5; k++)
        {
            List<GameObject> rzad = wszyscy.FindAll(p => Koszt(p) == k);
            Napis(wlSiatka, "Koszt_" + k, k + "", 22, KoloryKosztu[k - 1], FontStyle.Bold, TextAnchor.MiddleCenter, new Rect(0, (k - 1) * 110 + 30, 30, 40));
            for (int i = 0; i < rzad.Count; i++)
            {
                GameObject p = rzad[i];
                Image ramka = KafelekPostaci(wlSiatka, p, new Rect(40 + i * 104, (k - 1) * 110, 96, 104), () => Przelacz(p));
                ramkiSiatki[p] = ramka;
            }
        }
    }

    void Przelacz(GameObject p)
    {
        if (wlasna.Contains(p))
            wlasna.Remove(p);
        else if (wlasna.Count < MaksWlasnej)
            wlasna.Add(p);
        PokazWlasna();
    }

    void PokazWlasna()
    {
        wlLicznik.text = wlasna.Count + " / " + MaksWlasnej + " postaci";
        foreach (KeyValuePair<GameObject, Image> kv in ramkiSiatki)
        {
            bool jest = wlasna.Contains(kv.Key);
            kv.Value.color = jest ? Zloty : KoloryKosztu[Koszt(kv.Key) - 1] * new Color(1f, 1f, 1f, 0.55f);
            // wybrany: ciepłe tło i znaczek, niewybrany: zwykłe ciemne tło
            kv.Value.transform.Find("Tlo").GetComponent<Image>().color = jest ? new Color(0.42f, 0.32f, 0.14f) : new Color(0.14f, 0.13f, 0.12f);
            kv.Value.transform.Find("Portret").GetComponent<Image>().color = jest || wlasna.Count == 0 ? Color.white : new Color(0.75f, 0.75f, 0.75f);
        }
        RysujPostacie(wlWybrani, wlasna, 92, Przelacz);
        if (wlasna.Count == 0)
            Napis(wlWybrani, "Pusto", "Drużyna jest pusta. Kliknij postacie poniżej.", 20, Szary, FontStyle.Italic, TextAnchor.MiddleLeft, new Rect(0, 30, 800, 40));
        RysujCechy(wlCechy, wlasna, 2);
    }

    // ---------- wspólne: cechy i postacie ----------

    // cechy drużyny: kółko w kolorze progu, nazwa, licznik i co daje osiągnięty (albo najbliższy) próg
    void RysujCechy(RectTransform cel, List<GameObject> druzyna, int kolumny)
    {
        Wyczysc(cel);
        Dictionary<Cecha, int> d = Licz(druzyna);
        liczbyCech = d;
        wierszeCech.Clear();
        cechyWierszy.Clear();
        trzymanaCecha = -1;
        List<Cecha> lista = new List<Cecha>(d.Keys);
        lista.Sort((a, b) =>
        {
            int pa = CechyDruzyny.Poziom(a, d[a]), pb = CechyDruzyny.Poziom(b, d[b]);
            return pa != pb ? pb.CompareTo(pa) : d[b].CompareTo(d[a]);
        });
        if (lista.Count == 0)
        {
            Napis(cel, "Brak", "Dodaj postacie, a pojawią się tu ich cechy.", 18, Szary, FontStyle.Italic, TextAnchor.UpperLeft, new Rect(0, 0, 560, 30));
            return;
        }
        float szer = (cel.rect.width - (kolumny - 1) * 12) / kolumny, wys = 64;
        for (int i = 0; i < lista.Count; i++)
        {
            Cecha c = lista[i];
            int ile = d[c], poz = CechyDruzyny.Poziom(c, ile);
            int[] progi = CechyDruzyny.Progi(c);
            string[] opisy = CechyDruzyny.OpisyProgow(c);
            float x = (i % kolumny) * (szer + 12), y = (i / kolumny) * (wys + 6);
            Image tlo = Obraz(cel, "Cecha_" + c, PanelOpisuUI.Zaokraglony, Panel);
            tlo.type = Image.Type.Sliced;
            tlo.rectTransform.Ustaw(new Rect(x, y, szer, wys));
            wierszeCech.Add(tlo.rectTransform);
            cechyWierszy.Add(c);
            Image kolko = Obraz(tlo.rectTransform, "Kolko", PanelOpisuUI.Kolko, KolorProgu(c, poz));
            kolko.rectTransform.Ustaw(new Rect(8, 8, 46, 46));
            Napis(kolko.rectTransform, "Skrot", CechyDruzyny.Skrot(c), 11, poz >= 2 ? new Color(0.12f, 0.1f, 0.08f) : Color.white, FontStyle.Bold, TextAnchor.MiddleCenter, new Rect(-4, 0, 54, 46))
                .horizontalOverflow = HorizontalWrapMode.Overflow;
            // progi: osiągnięty jasny, pozostałe szare
            string paski = "";
            for (int k = 0; k < progi.Length; k++)
                paski += (k > 0 ? " / " : "") + (poz == k + 1 ? "<color=#FFFFFF><b>" + progi[k] + "</b></color>" : "<color=#7A7A7A>" + progi[k] + "</color>");
            Napis(tlo.rectTransform, "Nazwa", "<b>" + CechyDruzyny.Nazwa(c) + "</b>  <color=#E8C25A>" + ile + "</color>   " + paski, 17, Color.white, FontStyle.Normal, TextAnchor.UpperLeft, new Rect(64, 7, szer - 70, 24));
            string co = poz > 0 ? opisy[poz - 1] : "brakuje " + (progi[0] - ile) + " do pierwszego progu";
            Napis(tlo.rectTransform, "Opis", co, 13, poz > 0 ? new Color(0.62f, 0.9f, 0.62f) : Szary, FontStyle.Normal, TextAnchor.UpperLeft, new Rect(64, 30, szer - 70, 32));
        }
    }

    // rząd kafelków postaci (portret, nazwa, ramka w kolorze kosztu); klik - opcjonalnie
    void RysujPostacie(RectTransform cel, List<GameObject> druzyna, float bok, System.Action<GameObject> klik)
    {
        Wyczysc(cel);
        for (int i = 0; i < druzyna.Count; i++)
        {
            GameObject p = druzyna[i];
            KafelekPostaci(cel, p, new Rect(i * (bok + 10), 0, bok, bok + 10), klik != null ? () => klik(p) : (System.Action)null);
        }
    }

    Image KafelekPostaci(RectTransform rodzic, GameObject p, Rect r, System.Action klik)
    {
        Image ramka = Obraz(rodzic, "Postac_" + p.name, PanelOpisuUI.Zaokraglony, KoloryKosztu[Koszt(p) - 1]);
        ramka.type = Image.Type.Sliced;
        ramka.rectTransform.Ustaw(r);
        Image tlo = Obraz(ramka.rectTransform, "Tlo", PanelOpisuUI.Zaokraglony, new Color(0.14f, 0.13f, 0.12f));
        tlo.type = Image.Type.Sliced;
        tlo.rectTransform.Ustaw(new Rect(3, 3, r.width - 6, r.height - 6));
        Image portret = Obraz(ramka.rectTransform, "Portret", Portret(p), Color.white);
        portret.preserveAspect = true;
        portret.rectTransform.Ustaw(new Rect(8, 4, r.width - 16, r.height - 30));
        Text n = Napis(ramka.rectTransform, "Nazwa", Nazwa(p), 13, Color.white, FontStyle.Bold, TextAnchor.LowerCenter, new Rect(2, r.height - 26, r.width - 4, 22));
        n.resizeTextForBestFit = true;
        n.resizeTextMinSize = 9;
        n.resizeTextMaxSize = 13;
        if (klik != null)
        {
            ramka.raycastTarget = true;
            Button b = ramka.gameObject.AddComponent<Button>();
            b.targetGraphic = tlo;
            b.onClick.AddListener(() => klik());
        }
        return ramka;
    }

    // ---------- pomocnicze ----------

    static void Wyczysc(RectTransform rt)
    {
        for (int i = rt.childCount - 1; i >= 0; i--)
            Destroy(rt.GetChild(i).gameObject);
    }

    static void Rozciagnij(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    RectTransform Kontener(RectTransform rodzic, string nazwa, Rect r)
    {
        RectTransform rt = new GameObject(nazwa, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(rodzic, false);
        rt.Ustaw(r);
        return rt;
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

    Text Napis(RectTransform rodzic, string nazwa, string tekst, int rozmiar, Color kolor, FontStyle styl, TextAnchor wyr, Rect r)
    {
        Text t = new GameObject(nazwa, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        t.rectTransform.SetParent(rodzic, false);
        t.rectTransform.Ustaw(r);
        t.font = czcionka;
        t.fontSize = rozmiar;
        t.color = kolor;
        t.fontStyle = styl;
        t.alignment = wyr;
        t.supportRichText = true;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.text = tekst;
        return t;
    }

    Image Guzik(RectTransform rodzic, string tekst, Rect r, System.Action klik)
    {
        Image im = Obraz(rodzic, "Przycisk_" + tekst, PanelOpisuUI.Zaokraglony, new Color(0.3f, 0.24f, 0.2f));
        im.type = Image.Type.Sliced;
        im.raycastTarget = true;
        im.rectTransform.Ustaw(r);
        Button b = im.gameObject.AddComponent<Button>();
        ColorBlock cb = b.colors;
        cb.highlightedColor = new Color(1.3f, 1.25f, 1.2f);
        cb.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        b.colors = cb;
        b.onClick.AddListener(() => klik());
        Text t = Napis(im.rectTransform, "Napis", tekst, 20, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter, new Rect(0, 0, r.width, r.height));
        return im;
    }
}

// prostokąt w pikselach od lewego górnego rogu rodzica
static class RectTransformRozszerzenia
{
    public static void Ustaw(this RectTransform rt, Rect r)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(r.x, -r.y);
        rt.sizeDelta = new Vector2(r.width, r.height);
    }
}
