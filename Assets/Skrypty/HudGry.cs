using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

// Interfejs rozgrywki zrobiony na grafice Hud_Tlo (1917x1078): wszystko ustawiane w pikselach
// tej grafiki, więc przy innej rozdzielczości dalej trafia w swoje miejsca.
// Góra: runda "1 - 1", serce z życiem. Dół: złoto, seria, poziom z PD, przyciski PD i "Odśwież sklep",
// 4 miejsca na karty w sklepie: karta z cieniem i ramką w kolorze kosztu, po najechaniu unosi się.
// Najechanie na kartę albo na bohatera na planszy pokazuje panel opisu (jak w TFT).
// Lewe kwadraty: ekwipunek składników - przeciąga się je na bohatera (maks. 3 na bohatera).
// Prawy panel na razie tylko z grafiki.
public class HudGry : MonoBehaviour
{
    public Sprite tlo, moneta, ogien, woda;
    [Tooltip("Minimapki 3x2 do panelu bohatera: gdzie stawiać (podświetlony przód albo tył)")]
    public Sprite liniaPrzod, liniaTyl;
    public Font czcionka;

    const float W = 1917f, H = 1078f;
    static readonly Color Zloty = new Color(0.86f, 0.7f, 0.2f);
    static readonly Rect[] MiejscaKart =
    {
        new Rect(534, 947, 260, 123), new Rect(810, 947, 260, 123), new Rect(1086, 947, 260, 123), new Rect(1362, 947, 260, 123)
    };
    static readonly Color[] KoloryKosztu =
    {
        new Color(0.55f, 0.58f, 0.62f), new Color(0.2f, 0.65f, 0.3f), new Color(0.2f, 0.45f, 0.9f),
        new Color(0.6f, 0.25f, 0.8f), new Color(0.95f, 0.7f, 0.1f)
    };

    Gra gra;
    Canvas hudCanvas;
    RectTransform obszar;
    Text runda, zycie, zloto, poziom, seria, napisPD;
    Image paskPD;                // wypełnienie paska PD pod medalionem poziomu
    // wnętrze rowka paska PD na grafice tła; czesc 0-1 = ile wypełnione
    static Rect PasekPD(float czesc) { return new Rect(306, 1046, Mathf.Max(10f, 94f * czesc), 10); }
    RectTransform obszarEtapu;
    Image ikonaSerii, pigulka;
    Button przyciskPD, przyciskOdswiez;
    readonly List<Karta> karty = new List<Karta>();
    PanelOpisuUI opis;           // wygląd paneli bohatera i przedmiotu
    PlanerDruzyn planer;
    RectTransform monetaHud;     // ikona złota (podpowiedź dochodu po najechaniu)
    Image podpowiedz;            // co dają PD / odświeżenie sklepu (po najechaniu)
    Text podpowiedzTekst;
    // cechy drużyny: kółka w prawym panelu (do 8), odświeżane co chwilę
    class KolkoCechy { public Image kolko; public Text skrot, licznik; public Cecha cecha; public int ile, poziom; }
    readonly List<KolkoCechy> kolkaCech = new List<KolkoCechy>();
    float zegarCech;
    int trzymanaCecha = -1;                                  // panel cechy zostaje, póki mysz jest na kółku albo na panelu
    readonly List<GameObject> bohaterowieCechy = new List<GameObject>();   // w kolejności popiersi w panelu
    static readonly Color[] KoloryProgow = { new Color(0.3f, 0.3f, 0.32f), new Color(0.72f, 0.45f, 0.22f), new Color(0.75f, 0.78f, 0.85f), new Color(1f, 0.78f, 0.2f), new Color(0.45f, 0.95f, 1f) };
    int trzymanaKarta = -1;      // panel karty ze sklepu zostaje, póki mysz jest na karcie albo na panelu
    PrzeciaganieJednostek przeciaganie;
    // ekwipunek: 9 kwadratów po lewej (40x40 px grafiki, co 50 px)
    readonly List<Image> slotyPrzedmiotow = new List<Image>();
    // usuwaczka: stały "przedmiot" nad ekwipunkiem - przeciągnięta na bohatera zdejmuje mu przedmioty do ekwipunku,
    // sama się nie zużywa
    Image usuwaczka;
    bool niesieUsuwaczke;
    Image niesionyPrzedmiot;      // ikona pod kursorem przy przeciąganiu
    int niesionyZ = -1;           // z którego miejsca ekwipunku
    JednostkaBojowa podNiesionym; // na kogo trafi po puszczeniu
    // podgląd łączenia przy przeciąganiu: co powstanie i gdzie pokazać opis
    bool jestWynik;
    Przedmiot wynikLaczenia;
    Vector2 punktWyniku;

    // klik w bohatera przypina panel: zostaje, póki mysz nie zjedzie z panelu (żeby najechać na przedmioty)
    JednostkaBojowa przypiety, ostatniPod, klikBohater;
    Vector2 przypietyPunkt, klikStart;
    bool weszloWPanel, zKlikniecia;
    readonly List<UnityEngine.EventSystems.RaycastResult> trafieniaUI = new List<UnityEngine.EventSystems.RaycastResult>();
    readonly Dictionary<GameObject, Statystyki> statyKart = new Dictionary<GameObject, Statystyki>();
    static readonly Color ZlotaPoswiata = new Color(1f, 0.85f, 0.2f);

    class Karta
    {
        public Button przycisk;
        public RectTransform slot, wnetrze;
        public Image trafienie, cien, obwodka, portret, pasek, gotowa;
        public Text nazwa, koszt;
        public CanvasGroup grupa;
        public float najechanie;   // 0..1, płynnie
    }

    void Start()
    {
        gra = Gra.Instancja;
        przeciaganie = FindAnyObjectByType<PrzeciaganieJednostek>();
        if (czcionka == null)
            czcionka = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Zbuduj();
        gameObject.AddComponent<MenuPauzy>();   // ESC: pauza, ustawienia, wyjście
        if (gra != null)
            gra.Zmiana += Odswiez;
        Walka.WalkaRozpoczeta += OdswiezCechy;   // cechy z planszy, na której właśnie startuje walka
        Odswiez();
    }

    void OnDestroy()
    {
        if (gra != null)
            gra.Zmiana -= Odswiez;
        Walka.WalkaRozpoczeta -= OdswiezCechy;
    }

    // ---------- budowa ----------

    void Zbuduj()
    {
        GameObject c = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        c.transform.SetParent(transform, false);
        Canvas canvas = c.GetComponent<Canvas>();
        hudCanvas = canvas;
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        CanvasScaler sk = c.GetComponent<CanvasScaler>();
        sk.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sk.referenceResolution = new Vector2(W, H);
        sk.matchWidthOrHeight = 0.5f;
        if (FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));

        // obszar = cały ekran; współrzędne niżej w pikselach grafiki tła (od lewego górnego rogu)
        obszar = (RectTransform)new GameObject("Obszar", typeof(RectTransform)).transform;
        obszar.SetParent(c.transform, false);
        obszar.anchorMin = Vector2.zero;
        obszar.anchorMax = Vector2.one;
        obszar.offsetMin = obszar.offsetMax = Vector2.zero;

        Image t = Obraz("Tlo", new Rect(0, 0, W, H), tlo, Color.white);
        t.raycastTarget = false;

        runda = Napis("Runda", new Rect(700, 0, 300, 44), 34, Zloty, TextAnchor.MiddleLeft, FontStyle.Bold);
        // obszar najechania na numer etapu (podpowiedź: rundy etapu, co dalej) - bez paska graczy obok
        obszarEtapu = Obraz("Etap_Najechanie", new Rect(690, 0, 135, 46), null, new Color(1f, 1f, 1f, 0f)).rectTransform;
        zycie = Napis("Zycie", new Rect(1718, 40, 165, 110), 62, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);

        Image ikona = Obraz("Moneta", new Rect(936, 886, 32, 32), moneta, Color.white);
        monetaHud = ikona.rectTransform;
        ikona.raycastTarget = false;
        ikona.preserveAspect = true;
        // żółta liczba z ciemnym obrysem, jak na grafice złota
        zloto = Napis("Zloto", new Rect(972, 885, 90, 34), 27, new Color(1f, 0.84f, 0.3f), TextAnchor.MiddleLeft, FontStyle.Bold);
        Outline obrys = zloto.gameObject.AddComponent<Outline>();
        obrys.effectColor = new Color(0.25f, 0.13f, 0.05f);
        obrys.effectDistance = new Vector2(2f, -2f);

        // seria: szara pigułka z płomieniem (wygrane) albo kroplą (przegrane) i liczbą
        pigulka = Obraz("Seria", new Rect(1070, 875, 64, 30), null, new Color(0.85f, 0.85f, 0.85f));
        pigulka.raycastTarget = false;
        ikonaSerii = Obraz("Seria_Ikona", new Rect(1074, 877, 26, 26), ogien, Color.white);
        ikonaSerii.raycastTarget = false;
        seria = Napis("Seria_Liczba", new Rect(1100, 875, 32, 30), 20, new Color(0.25f, 0.25f, 0.25f), TextAnchor.MiddleCenter, FontStyle.Bold);

        // poziom: duża cyfra w medalionie z biretem (grafika tła), pod nią pasek PD
        poziom = Napis("Poziom", new Rect(318, 976, 68, 40), 34, new Color(1f, 0.93f, 0.7f), TextAnchor.MiddleCenter, FontStyle.Bold);
        poziom.raycastTarget = false;
        Outline obrysPoziomu = poziom.gameObject.AddComponent<Outline>();
        obrysPoziomu.effectColor = new Color(0.05f, 0.06f, 0.15f);
        obrysPoziomu.effectDistance = new Vector2(2f, -2f);
        Text etykietaPoziomu = Napis("Poziom_Etykieta", new Rect(318, 1012, 68, 14), 10, new Color(0.95f, 0.82f, 0.45f), TextAnchor.MiddleCenter, FontStyle.Bold);
        etykietaPoziomu.text = "POZIOM";
        etykietaPoziomu.raycastTarget = false;
        paskPD = Obraz("Poziom_PD", PasekPD(0f), PanelOpisuUI.Zaokraglony, new Color(0.38f, 0.78f, 1f));
        paskPD.type = Image.Type.Sliced;
        paskPD.pixelsPerUnitMultiplier = 3f;
        paskPD.raycastTarget = false;
        napisPD = Napis("Poziom_PD_Napis", new Rect(305, 1043, 96, 16), 12, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
        napisPD.raycastTarget = false;
        Outline obrysPD = napisPD.gameObject.AddComponent<Outline>();
        obrysPD.effectColor = new Color(0f, 0f, 0f, 0.8f);
        obrysPD.effectDistance = new Vector2(1f, -1f);
        przyciskPD = Przycisk("PD", new Rect(421, 950, 85, 48), "Kup PD", 18, () => gra.KupPD());
        przyciskOdswiez = Przycisk("Odswiez", new Rect(421, 1015, 85, 47), "Odśwież", 18, () => gra.Odswiez());
        // koszt pod napisem: moneta i liczba złota
        KosztPrzycisku(przyciskPD, new Rect(421, 950, 85, 48), gra != null ? gra.kosztPD : 4);
        KosztPrzycisku(przyciskOdswiez, new Rect(421, 1015, 85, 47), gra != null ? gra.kosztOdswiezenia : 2);

        for (int i = 0; i < MiejscaKart.Length; i++)
            karty.Add(ZbudujKarte(i));
        usuwaczka = Obraz("Usuwaczka", new Rect(14, 290, 38, 38), Resources.Load<Sprite>("Ikony/Usuwaczka"), Color.white);
        usuwaczka.preserveAspect = true;
        usuwaczka.raycastTarget = true;
        for (int i = 0; i < Przedmioty.MaksWEkwipunku; i++)
        {
            Image s = Obraz("Przedmiot_" + i, new Rect(14, 345 + 50 * i, 38, 38), null, Color.white);
            s.preserveAspect = true;
            slotyPrzedmiotow.Add(s);
        }
        opis = new PanelOpisuUI(c.transform, czcionka, moneta);
        ZbudujCechy();
        niesionyPrzedmiot = new GameObject("Niesiony_Przedmiot", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        niesionyPrzedmiot.rectTransform.SetParent(c.transform, false);
        niesionyPrzedmiot.rectTransform.anchorMin = niesionyPrzedmiot.rectTransform.anchorMax = Vector2.zero;
        niesionyPrzedmiot.rectTransform.sizeDelta = new Vector2(56f, 56f);
        niesionyPrzedmiot.raycastTarget = false;
        niesionyPrzedmiot.preserveAspect = true;
        niesionyPrzedmiot.gameObject.SetActive(false);

        // przycisk planera drużyn: między panelem etapu a sercem
        Image tp = Obraz("Planer_Przycisk", new Rect(1432, 18, 230, 58), PanelOpisuUI.Zaokraglony, new Color(0.45f, 0.29f, 0.21f, 0.95f));
        tp.type = Image.Type.Sliced;
        Button bp = tp.gameObject.AddComponent<Button>();
        ColorBlock cbp = bp.colors;
        cbp.highlightedColor = new Color(1.3f, 1.25f, 1.2f);
        cbp.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        bp.colors = cbp;
        Text np = new GameObject("Napis", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        np.rectTransform.SetParent(tp.transform, false);
        np.rectTransform.anchorMin = Vector2.zero;
        np.rectTransform.anchorMax = Vector2.one;
        np.rectTransform.offsetMin = np.rectTransform.offsetMax = Vector2.zero;
        UstawNapis(np, 24, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
        np.text = "Planer drużyn";
        // podpowiedź nad przyciskami PD i odświeżania
        podpowiedz = new GameObject("Podpowiedz_Przycisku", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        podpowiedz.rectTransform.SetParent(obszar, false);
        podpowiedz.sprite = PanelOpisuUI.Zaokraglony;
        podpowiedz.type = Image.Type.Sliced;
        podpowiedz.color = new Color(0.09f, 0.08f, 0.075f, 0.96f);
        podpowiedz.raycastTarget = false;
        podpowiedz.rectTransform.pivot = Vector2.zero;
        podpowiedz.rectTransform.anchorMin = podpowiedz.rectTransform.anchorMax = new Vector2(421f / W, 1f - 938f / H);
        podpowiedz.rectTransform.pivot = Vector2.zero;
        podpowiedzTekst = new GameObject("Tekst", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        podpowiedzTekst.rectTransform.SetParent(podpowiedz.rectTransform, false);
        podpowiedzTekst.rectTransform.anchorMin = Vector2.zero;
        podpowiedzTekst.rectTransform.anchorMax = Vector2.one;
        podpowiedzTekst.rectTransform.offsetMin = new Vector2(16f, 12f);
        podpowiedzTekst.rectTransform.offsetMax = new Vector2(-16f, -12f);
        UstawNapis(podpowiedzTekst, 18, Color.white, TextAnchor.UpperLeft, FontStyle.Normal);
        podpowiedzTekst.supportRichText = true;
        podpowiedz.gameObject.SetActive(false);

        planer = PlanerDruzyn.Stworz(c.transform, czcionka, gra);
        bp.onClick.AddListener(() => planer.Przelacz());

        // HUD w VR wisi przed graczem w centrum widzenia i płynnie podąża za wzrokiem w osi poziomej
        WskaznikVR.DostosujCanvasDoVR(canvas, 2.75f, 0.00175f, -0.05f, 6f);
    }

    Karta ZbudujKarte(int i)
    {
        Rect r = MiejscaKart[i];
        Karta k = new Karta();
        GameObject g = new GameObject("Karta_" + i, typeof(RectTransform), typeof(CanvasGroup));
        k.slot = (RectTransform)g.transform;
        k.slot.SetParent(obszar, false);
        Ustaw(k.slot, r);
        k.grupa = g.GetComponent<CanvasGroup>();
        // niewidzialny obszar kliknięcia na cały slot
        k.trafienie = DodajObraz(k.slot, "Trafienie", new Rect(0, 0, r.width, r.height), null, Color.clear);
        k.trafienie.raycastTarget = true;
        // wnętrze unosi się po najechaniu (cień zostaje niżej)
        k.wnetrze = (RectTransform)new GameObject("Wnetrze", typeof(RectTransform)).transform;
        k.wnetrze.SetParent(k.slot, false);
        k.wnetrze.anchorMin = Vector2.zero;
        k.wnetrze.anchorMax = Vector2.one;
        k.wnetrze.offsetMin = k.wnetrze.offsetMax = Vector2.zero;
        // karta (263x132) przykrywa cały zielony slot - trochę wystaje na boki
        Rect karta = new Rect(-4, -6, r.width + 8, r.height + 12);
        k.cien = DodajObraz(k.wnetrze, "Cien", new Rect(karta.x + 5, karta.y + 7, karta.width, karta.height), null, new Color(0f, 0f, 0f, 0.55f));
        k.obwodka = DodajObraz(k.wnetrze, "Obwodka", new Rect(karta.x - 3, karta.y - 3, karta.width + 6, karta.height + 6), null, Color.white);
        // karta złożona z popiersia (gdy brak grafiki)
        k.portret = DodajObraz(k.wnetrze, "Portret", new Rect(6, 4, r.height - 8, r.height - 8), null, Color.white);
        k.portret.preserveAspect = true;
        k.nazwa = DodajNapis(k.wnetrze, "Nazwa", new Rect(r.height - 2, 10, r.width - r.height - 6, 60), 20, Color.white, TextAnchor.UpperLeft, FontStyle.Bold);
        k.koszt = DodajNapis(k.wnetrze, "Koszt", new Rect(r.height - 2, r.height - 42, r.width - r.height - 10, 34), 22, new Color(1f, 0.85f, 0.15f), TextAnchor.LowerRight, FontStyle.Bold);
        k.pasek = DodajObraz(k.wnetrze, "Pasek", new Rect(0, r.height - 6, r.width, 6), null, Color.white);
        k.gotowa = DodajObraz(k.wnetrze, "Gotowa", karta, null, Color.white);
        k.przycisk = g.AddComponent<Button>();
        k.przycisk.targetGraphic = k.trafienie;
        k.przycisk.transition = Selectable.Transition.None;
        int miejsce = i;
        k.przycisk.onClick.AddListener(() => { if (gra != null) gra.Kup(miejsce); });
        return k;
    }

    // ---------- cechy w prawym panelu ----------

    // prawy panel grafiki: x 1811-1879, y 261-809 - kółka jedno pod drugim
    void ZbudujCechy()
    {
        for (int i = 0; i < 8; i++)
        {
            KolkoCechy k = new KolkoCechy();
            k.kolko = Obraz("Cecha_" + i, new Rect(1819, 272 + i * 66, 52, 52), PanelOpisuUI.Kolko, Color.white);
            k.kolko.raycastTarget = true;
            k.skrot = Napis("Cecha_Skrot_" + i, new Rect(1815, 272 + i * 66, 60, 52), 13, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            k.licznik = Napis("Cecha_Licznik_" + i, new Rect(1811, 322 + i * 66, 68, 14), 12, new Color(0.92f, 0.88f, 0.8f), TextAnchor.MiddleCenter, FontStyle.Bold);
            k.skrot.horizontalOverflow = HorizontalWrapMode.Overflow;
            kolkaCech.Add(k);
        }
        OdswiezCechy();
    }

    // aktywne najpierw (wyższy próg, więcej bohaterów), potem zaczęte
    void OdswiezCechy()
    {
        Dictionary<Cecha, int> ile = CechyDruzyny.Policz(Walka.MojaStrona);
        List<Cecha> lista = new List<Cecha>(ile.Keys);
        lista.Sort((a, b) =>
        {
            int pa = CechyDruzyny.Poziom(a, ile[a]), pb = CechyDruzyny.Poziom(b, ile[b]);
            return pa != pb ? pb.CompareTo(pa) : ile[b].CompareTo(ile[a]);
        });
        for (int i = 0; i < kolkaCech.Count; i++)
        {
            KolkoCechy k = kolkaCech[i];
            bool jest = i < lista.Count;
            k.kolko.gameObject.SetActive(jest);
            k.skrot.gameObject.SetActive(jest);
            k.licznik.gameObject.SetActive(jest);
            if (!jest)
                continue;
            k.cecha = lista[i];
            k.ile = ile[k.cecha];
            k.poziom = CechyDruzyny.Poziom(k.cecha, k.ile);
            int[] progi = CechyDruzyny.Progi(k.cecha);
            k.kolko.color = KolorProgu(k.cecha, k.poziom);
            k.skrot.text = CechyDruzyny.Skrot(k.cecha);
            k.skrot.color = k.poziom == 0 ? new Color(0.75f, 0.75f, 0.75f) : k.poziom >= 2 ? new Color(0.12f, 0.1f, 0.08f) : Color.white;
            // ile / następny próg (albo najwyższy)
            int nast = k.poziom < progi.Length ? progi[k.poziom] : progi[progi.Length - 1];
            k.licznik.text = k.ile + " / " + nast;
        }
    }

    static Color KolorProgu(Cecha c, int poziom)
    {
        if (poziom == 0)
            return KoloryProgow[0];
        int progi = CechyDruzyny.Progi(c).Length;
        // ostatni próg złoty (przy 4 progach ostatni pryzmatyczny), wcześniejsze brąz / srebro
        if (progi == 4 && poziom == 4)
            return KoloryProgow[4];
        if (poziom == progi)
            return KoloryProgow[3];
        return KoloryProgow[Mathf.Min(poziom, 2)];
    }

    // najechanie na kółko cechy: opis z progami (osiągnięty podświetlony) i popiersiami;
    // panel zostaje, gdy mysz przejdzie z kółka na panel
    bool OpisCechyPod(Vector2 mysz)
    {
        int nad = -1;
        for (int i = 0; i < kolkaCech.Count; i++)
            if (kolkaCech[i].kolko.gameObject.activeSelf && WskaznikVR.ZawieraPunkt(kolkaCech[i].kolko.rectTransform, mysz))
                nad = i;
        if (nad >= 0)
            trzymanaCecha = nad;
        else if (trzymanaCecha >= 0 && !opis.NadPrzedmiotem(mysz, 16f))
            trzymanaCecha = -1;
        if (trzymanaCecha < 0 || !kolkaCech[trzymanaCecha].kolko.gameObject.activeSelf)
        {
            trzymanaCecha = -1;
            return false;
        }
        {
            KolkoCechy k = kolkaCech[trzymanaCecha];
            int[] progi = CechyDruzyny.Progi(k.cecha);
            string[] opisy = CechyDruzyny.OpisyProgow(k.cecha);
            System.Text.StringBuilder b = new System.Text.StringBuilder();
            b.Append("<color=#E6E6E6>").Append(CechyDruzyny.Opis(k.cecha)).Append("</color>\n");
            for (int i = 0; i < progi.Length; i++)
            {
                bool akt = k.poziom == i + 1;
                b.Append('\n').Append(akt ? "<color=#FFFFFF><b>(" : "<color=#8A8A8A>(").Append(progi[i]).Append(") ").Append(opisy[i]).Append(akt ? "</b></color>" : "</color>");
            }
            // wszyscy bohaterowie z tą cechą (od najtańszych); w kolorze ci na planszy
            HashSet<string> naPlanszy = new HashSet<string>();
            foreach (JednostkaBojowa j in JednostkaBojowa.Wszystkie)
                if (j.Druzyna == Strona.Gracz && !j.przywolany && j.Jednostka.Pole != null && !j.Jednostka.Pole.NaLawce)
                    naPlanszy.Add(j.name);
            List<GameObject> zCecha = gra.pula.FindAll(p => p != null && p.GetComponent<JednostkaBojowa>().statystyki.Ma(k.cecha));
            zCecha.Sort((x, y) => Gra.Koszt(x) != Gra.Koszt(y) ? Gra.Koszt(x).CompareTo(Gra.Koszt(y)) : string.Compare(x.name, y.name));
            List<PanelOpisuUI.PortretCechy> portrety = new List<PanelOpisuUI.PortretCechy>();
            bohaterowieCechy.Clear();
            bohaterowieCechy.AddRange(zCecha);
            foreach (GameObject p in zCecha)
                portrety.Add(new PanelOpisuUI.PortretCechy { portret = gra.Popiersie(p), mam = naPlanszy.Contains(p.name), kolor = KoloryKosztu[Mathf.Clamp(Gra.Koszt(p), 1, 5) - 1] });
            Vector3[] r = new Vector3[4];
            k.kolko.rectTransform.GetWorldCorners(r);
            Vector2 r0 = WskaznikVR.SwiatNaEkran(r[0], hudCanvas);
            Vector2 r2 = WskaznikVR.SwiatNaEkran(r[2], hudCanvas);
            opis.PokazCeche(CechyDruzyny.Nazwa(k.cecha), k.ile + " / " + progi[progi.Length - 1] + " bohaterów", b.ToString(),
                KolorProgu(k.cecha, Mathf.Max(1, k.poziom)), new Vector2(r0.x - 12f, (r0.y + r2.y) * 0.5f), portrety);
            return true;
        }
    }

    // panel bohatera; prefab - nazwa prefabu (portret, polecane przedmioty)
    void PokazOpis(Statystyki st, JednostkaBojowa jb, Vector2 punkt, bool nadKarta, string prefab)
    {
        if (st == null)
        {
            opis.UkryjBohatera();
            return;
        }
        Sprite portret = gra != null ? gra.popiersia.Find(x => x != null && x.name == prefab) : null;
        int koszt = Mathf.Clamp(st.koszt, 1, 5);
        opis.PokazBohatera(st, jb, prefab, portret, st.zasieg > 1 ? liniaTyl : liniaPrzod, KoloryKosztu[koszt - 1], punkt, nadKarta);
    }

    // ---------- odświeżanie ----------

    void Update()
    {
        // przyciski wyszarzone, gdy nie stać albo trwa walka
        if (gra == null)
            return;
        if (planer != null && planer.Otwarty)
        {
            // planer zasłania grę: bez podpowiedzi pod spodem
            opis.UkryjBohatera();
            opis.Blokuje = false;
            planer.Podpowiedz(opis, WskaznikVR.PozycjaEkranowa);
            return;
        }
        // sklep, PD i odświeżanie działają też w trakcie walki (jak w TFT) - nie w podglądzie cudzej planszy i po odpadnięciu
        bool planowanie = !PodgladPlanszy.Aktywny && !gra.KoniecGry;
        przyciskPD.interactable = planowanie && gra.Zloto >= gra.kosztPD && gra.PDDoNastepnego > 0;
        przyciskOdswiez.interactable = planowanie && gra.Zloto >= gra.kosztOdswiezenia;
        Vector2 mysz = WskaznikVR.PozycjaEkranowa;
        PodpowiedzPrzyciskow(mysz, planowanie);
        bool trzyma = przeciaganie != null && przeciaganie.Trzyma;
        int nadKarta = -1;
        for (int i = 0; i < karty.Count; i++)
        {
            Karta k = karty[i];
            GameObject p = i < gra.Sklep.Length ? gra.Sklep[i] : null;
            bool stac = planowanie && p != null && gra.Zloto >= Gra.Koszt(p);
            k.przycisk.interactable = stac;
            if (p != null)
                k.grupa.alpha = stac ? 1f : 0.45f;
            bool nad = p != null && !trzyma && WskaznikVR.ZawieraPunkt(k.slot, mysz);
            if (nad)
                nadKarta = i;
            // W VR: wciśnięcie i przytrzymanie spustu na karcie w sklepie od razu kupuje ją i łapie pod laser, żeby postawić na planszy!
            if (nad && stac && WskaznikVR.CzyVR && WskaznikVR.Klik)
            {
                Jednostka kupiona;
                if (gra.Kup(i, out kupiona) && kupiona != null && przeciaganie != null)
                {
                    przeciaganie.ZlapKupiona(kupiona);
                    trzyma = true;
                }
            }
            // unosi się, rośnie, cień się oddala, karta się rozjaśnia
            k.najechanie = Mathf.MoveTowards(k.najechanie, nad ? 1f : 0f, Time.unscaledDeltaTime * 8f);
            float h = Mathf.SmoothStep(0f, 1f, k.najechanie);
            k.wnetrze.anchoredPosition = new Vector2(0f, 10f * h);
            k.wnetrze.localScale = Vector3.one * (1f + 0.05f * h);
            k.cien.rectTransform.anchoredPosition = new Vector2(4f * h, -8f * h);
            k.cien.color = new Color(0f, 0f, 0f, 0.5f + 0.15f * h);
            k.gotowa.color = Color.Lerp(new Color(0.9f, 0.9f, 0.9f), Color.white, h);
            // kupno da gwiazdkę - ramka pulsuje na złoto i jest grubsza
            if (p != null)
            {
                bool gwiazdka = gra.DaGwiazdke(p);
                Color koszt = KoloryKosztu[Mathf.Clamp(Gra.Koszt(p), 1, 5) - 1];
                float puls = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
                k.obwodka.color = gwiazdka ? Color.Lerp(ZlotaPoswiata, Color.white, puls * 0.6f) : koszt;
                k.obwodka.rectTransform.localScale = Vector3.one * (gwiazdka ? 1.03f + 0.015f * puls : 1f);
            }
        }

        zegarCech -= Time.unscaledDeltaTime;
        // w walce i zaraz po niej liczniki zostają jak na starcie (polegli dalej się liczą) - odświeżanie tylko w planowaniu
        if (zegarCech <= 0f && (Walka.Instancja == null || Walka.Instancja.Faza == FazaRundy.Planowanie))
        {
            zegarCech = 0.25f;
            OdswiezCechy();
        }
        int nadPrzedmiotem = ObslugaPrzedmiotow(mysz, trzyma);
        bool pokazPrzypiety = ObslugaPrzypiecia(mysz, trzyma);
        // panel cechy (przed panelem bohatera - popiersie w nim pokazuje bohatera)
        bool pokazCeche = niesionyZ < 0 && !pokazPrzypiety && OpisCechyPod(mysz);
        int portret = pokazCeche ? opis.PortretPod(mysz) : -1;
        GameObject bohaterCechy = portret >= 0 && portret < bohaterowieCechy.Count ? bohaterowieCechy[portret] : null;

        // karta w sklepie: panel stoi nad kartą i zostaje, gdy mysz przejdzie z karty na panel
        if (pokazPrzypiety || niesionyZ >= 0)
            trzymanaKarta = -1;
        else if (nadKarta >= 0)
            trzymanaKarta = nadKarta;
        else if (trzymanaKarta >= 0 && !opis.NadBohaterem(mysz, 16f))
            trzymanaKarta = -1;
        if (trzymanaKarta >= 0 && (trzymanaKarta >= gra.Sklep.Length || gra.Sklep[trzymanaKarta] == null))
            trzymanaKarta = -1;

        // panel bohatera: przypięty / najechany bohater, bohater pod niesionym przedmiotem albo karta w sklepie
        if (pokazPrzypiety)
        {
            // pokazany w ObslugaPrzypiecia
        }
        else if (niesionyZ >= 0 && podNiesionym != null)
            PokazOpis(podNiesionym.statystyki, podNiesionym, mysz, false, podNiesionym.name);
        else if (trzymanaKarta >= 0)
        {
            RectTransform slot = karty[trzymanaKarta].slot;
            Vector3[] rogi = new Vector3[4];
            slot.GetWorldCorners(rogi);
            Vector2 r1 = WskaznikVR.SwiatNaEkran(rogi[1], hudCanvas);
            Vector2 r2 = WskaznikVR.SwiatNaEkran(rogi[2], hudCanvas);
            GameObject p = gra.Sklep[trzymanaKarta];
            PokazOpis(StatyKarty(p), null, new Vector2((r1.x + r2.x) * 0.5f, r1.y), true, p.name);
        }
        else if (bohaterCechy != null)
        {
            // na lewo od panelu cechy, na wysokości popiersia
            Vector3[] r = new Vector3[4];
            opis.przedmiot.GetWorldCorners(r);
            Vector2 r0 = WskaznikVR.SwiatNaEkran(r[0], hudCanvas);
            PokazOpis(StatyKarty(bohaterCechy), null, new Vector2(r0.x, mysz.y - 120f), false, bohaterCechy.name);
        }
        else
            opis.UkryjBohatera();
        opis.Blokuje = pokazPrzypiety || trzymanaKarta >= 0;
        opis.BlokujePrzedmiot = pokazCeche;

        // panel przedmiotu: ikona w panelu bohatera albo przedmiot w ekwipunku
        Przedmiot ip;
        Vector2 srodekIkony;
        if (niesionyZ >= 0 && jestWynik)
        {
            string podpis = "Połączenie: " + Przedmioty.Nazwa(new Przedmiot(wynikLaczenia.a)) + " + " + Przedmioty.Nazwa(new Przedmiot((Skladnik)wynikLaczenia.b));
            if (podNiesionym != null && opis.BohaterWidoczny)
            {
                // obok panelu bohatera, na jego wysokości
                Vector3[] r = new Vector3[4];
                opis.bohater.GetWorldCorners(r);
                Vector2 r0 = WskaznikVR.SwiatNaEkran(r[0], hudCanvas);
                Vector2 r2 = WskaznikVR.SwiatNaEkran(r[2], hudCanvas);
                opis.PokazPrzedmiot(wynikLaczenia, new Vector2(0f, (r0.y + r2.y) * 0.5f), opis.bohater, podpis);
            }
            else
                opis.PokazPrzedmiot(wynikLaczenia, podNiesionym != null ? mysz + new Vector2(30f, 0f) : punktWyniku, null, podpis);
        }
        else if (niesionyZ < 0 && (pokazPrzypiety || trzymanaKarta >= 0) && opis.IkonaPod(mysz, out ip, out srodekIkony))
            opis.PokazPrzedmiot(ip, srodekIkony, opis.bohater);
        else if (pokazCeche)
        {
            // pokazany w OpisCechyPod
        }
        else if (niesionyZ < 0 && nadPrzedmiotem >= 0)
        {
            Vector3[] r = new Vector3[4];
            slotyPrzedmiotow[nadPrzedmiotem].rectTransform.GetWorldCorners(r);
            Vector2 r0 = WskaznikVR.SwiatNaEkran(r[0], hudCanvas);
            Vector2 r2 = WskaznikVR.SwiatNaEkran(r[2], hudCanvas);
            opis.PokazPrzedmiot(gra.Ekwipunek[nadPrzedmiotem], new Vector2(r2.x + 10f, (r0.y + r2.y) * 0.5f), null);
        }
        else
            opis.UkryjPrzedmiot();
    }

    // panel bohatera stoi przy bohaterze (nie przy myszce), więc można w niego wjechać myszką i najechać na przedmioty.
    // Najechanie: panel trzyma się, póki mysz jest nad bohaterem albo nad panelem.
    // Klik (bez przeciągania): panel zostaje, póki mysz nie wjedzie w niego i z niego nie zjedzie (albo klik obok).
    bool ObslugaPrzypiecia(Vector2 mysz, bool trzyma)
    {
        bool nadPanelem = przypiety != null && opis.NadBohaterem(mysz, 0f);
        if (niesionyZ < 0)
        {
            if (WskaznikVR.Klik)
            {
                klikStart = mysz;
                // bohater sprzed kliknięcia (przeciąganie zaraz wyłącza mu collidery)
                klikBohater = nadPanelem ? null : ostatniPod;
                if (!nadPanelem && klikBohater == null)
                    przypiety = null;   // klik obok odpina
            }
            if (WskaznikVR.Puszczony)
            {
                if (klikBohater != null && klikBohater.Zyje && (mysz - klikStart).sqrMagnitude < 64f)
                    Przypnij(klikBohater, true);
                klikBohater = null;
            }
        }
        ostatniPod = trzyma ? null : BohaterPodKursorem(mysz);

        if (przypiety != null && (!przypiety.Zyje || !przypiety.gameObject.activeInHierarchy || trzyma))
            przypiety = null;
        // najechanie na innego bohatera (nie przez panel) - panel przeskakuje do niego
        if (ostatniPod != null && ostatniPod != przypiety && !nadPanelem && !(przypiety != null && zKlikniecia && weszloWPanel))
            Przypnij(ostatniPod, false);
        if (przypiety == null)
            return false;
        PokazOpis(przypiety.statystyki, przypiety, przypietyPunkt, false, przypiety.name);

        bool nad = opis.NadBohaterem(mysz, 14f);
        if (nad)
            weszloWPanel = true;
        bool nadBohaterem = ostatniPod == przypiety;
        bool zostaje;
        if (zKlikniecia)
            zostaje = nad || (!weszloWPanel && (mysz - przypietyPunkt).magnitude < 220f * opis.bohater.lossyScale.x);
        else
            // po drodze z bohatera do panelu jest mała przerwa - przed wejściem większy margines
            zostaje = nad || nadBohaterem || (!weszloWPanel && opis.NadBohaterem(mysz, 45f));
        if (!zostaje)
        {
            przypiety = null;
            opis.UkryjBohatera();
            return false;
        }
        return true;
    }

    void Przypnij(JednostkaBojowa jb, bool klik)
    {
        przypiety = jb;
        zKlikniecia = klik;
        weszloWPanel = false;
        // przy bohaterze: punkt nad jego środkiem
        Camera kam = WidokWalki.Kamera;
        Vector3 p = kam != null ? kam.WorldToScreenPoint(jb.PunktCelowania + Vector3.up * 0.3f) : Vector3.zero;
        przypietyPunkt = p.z > 0f ? (Vector2)p : WskaznikVR.PozycjaEkranowa;
    }

    // ekwipunek: najechanie (zwraca miejsce pod kursorem), złapanie i upuszczenie na bohatera
    // usuwaczka: przeciąganie na bohatera; true - trzymana (reszta obsługi przedmiotów czeka)
    bool ObslugaUsuwaczki(Vector2 mysz, bool trzymaJednostke)
    {
        if (usuwaczka == null || (!WskaznikVR.CzyVR && Mouse.current == null))
            return false;
        bool nad = WskaznikVR.ZawieraPunkt(usuwaczka.rectTransform, mysz);
        if (!niesieUsuwaczke)
        {
            if (nad && niesionyZ < 0 && !trzymaJednostke && WskaznikVR.Klik)
            {
                niesieUsuwaczke = true;
                niesionyPrzedmiot.sprite = usuwaczka.sprite;
                niesionyPrzedmiot.gameObject.SetActive(true);
                usuwaczka.color = new Color(1f, 1f, 1f, 0.3f);
            }
            else if (nad && niesionyZ < 0)
                PokazPodpowiedz("<size=22><b>Usuwaczka</b></size>\nPrzeciągnij na bohatera, żeby zdjąć jego przedmioty do ekwipunku. " +
                    "Nie zużywa się.\n<color=#A8A8A8>W walce działa tylko na bohaterów na ławce.</color>", new Vector2(14f, 284f));   // nad ikoną
            return niesieUsuwaczke;
        }
        if (hudCanvas != null && hudCanvas.renderMode == RenderMode.WorldSpace)
        {
            Vector3 pozSwiata;
            Camera kam = hudCanvas.worldCamera != null ? hudCanvas.worldCamera : Camera.main;
            if (RectTransformUtility.ScreenPointToWorldPointInRectangle((RectTransform)hudCanvas.transform, mysz, kam, out pozSwiata))
                niesionyPrzedmiot.rectTransform.position = pozSwiata;
        }
        else
            niesionyPrzedmiot.rectTransform.position = mysz;
        JednostkaBojowa jb = BohaterPodKursorem(mysz, true);
        bool mozna = jb != null && gra.MoznaZdjacPrzedmioty(jb);
        niesionyPrzedmiot.color = jb != null && !mozna ? new Color(1f, 0.45f, 0.45f) : Color.white;
        if (!WskaznikVR.Trzymany)
        {
            if (mozna)
            {
                FalaDzwieku.Wypusc(jb.transform.position, 0.9f, new Color(1f, 0.55f, 0.6f));
                gra.ZdejmijPrzedmioty(jb);
            }
            niesieUsuwaczke = false;
            niesionyPrzedmiot.gameObject.SetActive(false);
            niesionyPrzedmiot.color = Color.white;
            usuwaczka.color = Color.white;
            OdswiezPrzedmioty();
        }
        return true;
    }

    int ObslugaPrzedmiotow(Vector2 mysz, bool trzymaJednostke)
    {
        if (ObslugaUsuwaczki(mysz, trzymaJednostke))
            return -1;
        int nad = -1;
        for (int i = 0; i < slotyPrzedmiotow.Count && i < gra.Ekwipunek.Count; i++)
            if (WskaznikVR.ZawieraPunkt(slotyPrzedmiotow[i].rectTransform, mysz))
                nad = i;
        if (!WskaznikVR.CzyVR && Mouse.current == null)
            return nad;
        if (niesionyZ < 0)
        {
            if (nad >= 0 && !trzymaJednostke && WskaznikVR.Klik)
            {
                niesionyZ = nad;
                niesionyPrzedmiot.sprite = Przedmioty.Ikona(gra.Ekwipunek[nad]);
                niesionyPrzedmiot.gameObject.SetActive(true);
                slotyPrzedmiotow[nad].color = new Color(1f, 1f, 1f, 0.3f);
            }
            return nad;
        }

        if (hudCanvas != null && hudCanvas.renderMode == RenderMode.WorldSpace)
        {
            Vector3 pozSwiata;
            Camera kam = hudCanvas.worldCamera != null ? hudCanvas.worldCamera : Camera.main;
            if (RectTransformUtility.ScreenPointToWorldPointInRectangle((RectTransform)hudCanvas.transform, mysz, kam, out pozSwiata))
                niesionyPrzedmiot.rectTransform.position = pozSwiata;
        }
        else
            niesionyPrzedmiot.rectTransform.position = mysz;
        Przedmiot niesiony = gra.Ekwipunek[niesionyZ];
        // nad innym składnikiem w ekwipunku - połączą się
        int naSlot = -1;
        for (int i = 0; i < slotyPrzedmiotow.Count && i < gra.Ekwipunek.Count; i++)
            if (i != niesionyZ && WskaznikVR.ZawieraPunkt(slotyPrzedmiotow[i].rectTransform, mysz))
                naSlot = i;
        bool laczy = naSlot >= 0 && !niesiony.Zlozony && !gra.Ekwipunek[naSlot].Zlozony;
        JednostkaBojowa jb = naSlot >= 0 ? null : BohaterPodKursorem(mysz, true);
        podNiesionym = jb != null && jb.MozeDostacPrzedmiot(niesiony) ? jb : null;
        // czerwonawa ikona: nad bohaterem albo przedmiotem, z którym się nie da
        bool zle = (jb != null && podNiesionym == null) || (naSlot >= 0 && !laczy);
        niesionyPrzedmiot.color = zle ? new Color(1f, 0.45f, 0.45f) : Color.white;
        // podgląd: składnik na składniku w ekwipunku albo na bohaterze z niesparowanym składnikiem
        jestWynik = false;
        if (laczy)
        {
            jestWynik = true;
            wynikLaczenia = new Przedmiot(gra.Ekwipunek[naSlot].a, niesiony.a);
            Vector3[] r = new Vector3[4];
            slotyPrzedmiotow[naSlot].rectTransform.GetWorldCorners(r);
            Vector2 r0 = WskaznikVR.SwiatNaEkran(r[0], hudCanvas);
            Vector2 r2 = WskaznikVR.SwiatNaEkran(r[2], hudCanvas);
            punktWyniku = new Vector2(r2.x + 10f, (r0.y + r2.y) * 0.5f);
        }
        else if (podNiesionym != null && podNiesionym.WynikPolaczenia(niesiony, out wynikLaczenia))
            jestWynik = true;
        if (!WskaznikVR.Trzymany)
        {
            if (podNiesionym != null)
            {
                FalaDzwieku.Wypusc(podNiesionym.transform.position, 0.9f, new Color(1f, 0.9f, 0.5f));
                gra.DajPrzedmiot(niesionyZ, podNiesionym);
            }
            else if (laczy)
                gra.PolaczWEkwipunku(niesionyZ, naSlot);
            niesionyZ = -1;
            podNiesionym = null;
            jestWynik = false;
            niesionyPrzedmiot.gameObject.SetActive(false);
            OdswiezPrzedmioty();
        }
        return -1;
    }

    void OdswiezPrzedmioty()
    {
        for (int i = 0; i < slotyPrzedmiotow.Count; i++)
        {
            bool jest = gra != null && i < gra.Ekwipunek.Count;
            slotyPrzedmiotow[i].sprite = jest ? Przedmioty.Ikona(gra.Ekwipunek[i]) : null;
            slotyPrzedmiotow[i].color = jest ? Color.white : Color.clear;
            slotyPrzedmiotow[i].raycastTarget = jest;
        }
    }

    // statystyki karty w sklepie: 1★ z mnożnikiem kosztu (jak po kupnie)
    Statystyki StatyKarty(GameObject prefab)
    {
        Statystyki s;
        if (statyKart.TryGetValue(prefab, out s) && s != null)
            return s;
        JednostkaBojowa jb = prefab.GetComponent<JednostkaBojowa>();
        if (jb == null || jb.statystyki == null)
            return null;
        s = jb.statystyki.ZGwiazdkami(1);
        statyKart[prefab] = s;
        return s;
    }

    JednostkaBojowa BohaterPodKursorem(Vector2 mysz, bool mimoUI = false)
    {
        Camera kam = WidokWalki.Kamera;
        if (kam == null || (!WskaznikVR.CzyVR && mysz.x < 0f))
            return null;
        // kursor nad interfejsem (przyciski, karty) - nie patrzymy na planszę pod spodem
        if (!mimoUI && WskaznikVR.NadUI)
            return null;
        UnityEngine.EventSystems.EventSystem es = UnityEngine.EventSystems.EventSystem.current;
        if (es != null && !mimoUI)
        {
            trafieniaUI.Clear();
            es.RaycastAll(new UnityEngine.EventSystems.PointerEventData(es) { position = mysz }, trafieniaUI);
            if (trafieniaUI.Count > 0)
                return null;
        }
        RaycastHit hit;
        if (!Physics.Raycast(WskaznikVR.Promien(kam), out hit, 500f))
            return null;
        JednostkaBojowa jb = hit.collider.GetComponentInParent<JednostkaBojowa>();
        if (jb == null)
        {
            Pole pole = hit.collider.GetComponentInParent<Pole>();
            if (pole != null && pole.Jednostka != null)
                jb = pole.Jednostka.GetComponent<JednostkaBojowa>();
        }
        // pionki (cele treningowe) też - po najechaniu widać ich życie i statystyki; w Debug zostają bez opisu
        return jb != null && jb.Zyje && jb.statystyki != null && (!jb.celTreningowy || (gra != null && gra.Mecz)) ? jb : null;
    }

    void Odswiez()
    {
        if (gra == null)
            return;
        runda.text = gra.Etap + " - " + gra.Runda;
        zycie.text = gra.Zycie.ToString();
        zloto.text = gra.Zloto.ToString();
        poziom.text = gra.Poziom.ToString();
        bool maks = gra.PDDoNastepnego <= 0;
        float czesc = maks ? 1f : Mathf.Clamp01((float)gra.PD / gra.PDDoNastepnego);
        Ustaw(paskPD.rectTransform, PasekPD(czesc));
        paskPD.enabled = czesc > 0f;
        paskPD.color = maks ? new Color(1f, 0.8f, 0.3f) : new Color(0.38f, 0.78f, 1f);
        napisPD.text = maks ? "MAX" : gra.PD + "/" + gra.PDDoNastepnego + " PD";
        int s = gra.Seria;
        bool jestSeria = Mathf.Abs(s) >= 2;
        pigulka.enabled = ikonaSerii.enabled = seria.enabled = jestSeria;
        ikonaSerii.sprite = s > 0 ? ogien : woda;
        seria.text = Mathf.Abs(s).ToString();
        if (niesionyZ < 0)
            OdswiezPrzedmioty();

        for (int i = 0; i < karty.Count; i++)
        {
            Karta k = karty[i];
            GameObject p = i < gra.Sklep.Length ? gra.Sklep[i] : null;
            k.grupa.alpha = p != null ? 1f : 0f;
            k.grupa.blocksRaycasts = p != null;
            if (p == null)
                continue;
            Sprite gotowa = gra.Karta(p);
            k.gotowa.sprite = gotowa;
            k.gotowa.enabled = gotowa != null;
            k.portret.gameObject.SetActive(gotowa == null);
            k.nazwa.gameObject.SetActive(gotowa == null);
            k.koszt.gameObject.SetActive(gotowa == null);
            k.pasek.gameObject.SetActive(gotowa == null);
            Color kolor = KoloryKosztu[Mathf.Clamp(Gra.Koszt(p), 1, 5) - 1];
            k.pasek.color = kolor;
            // cień i ramka mają kształt karty (zaokrąglone rogi z grafiki)
            k.cien.sprite = gotowa;
            k.obwodka.sprite = gotowa;
            k.obwodka.color = kolor;
            k.portret.sprite = gra.Popiersie(p);
            k.portret.enabled = k.portret.sprite != null;
            k.nazwa.text = Gra.Nazwa(p);
            k.koszt.text = Gra.Koszt(p) + "$";
        }
    }

    // ---------- pomocnicze: prostokąty w pikselach grafiki ----------

    void Ustaw(RectTransform rt, Rect r)
    {
        // r: x, y od lewego górnego rogu grafiki tła
        rt.anchorMin = new Vector2(r.xMin / W, 1f - r.yMax / H);
        rt.anchorMax = new Vector2(r.xMax / W, 1f - r.yMin / H);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    Image Obraz(string nazwa, Rect r, Sprite s, Color kolor)
    {
        GameObject g = new GameObject(nazwa, typeof(RectTransform), typeof(Image));
        RectTransform rt = (RectTransform)g.transform;
        rt.SetParent(obszar, false);
        Ustaw(rt, r);
        Image im = g.GetComponent<Image>();
        im.sprite = s;
        im.color = kolor;
        return im;
    }

    Text Napis(string nazwa, Rect r, int rozmiar, Color kolor, TextAnchor wyrownanie, FontStyle styl)
    {
        GameObject g = new GameObject(nazwa, typeof(RectTransform), typeof(Text));
        RectTransform rt = (RectTransform)g.transform;
        rt.SetParent(obszar, false);
        Ustaw(rt, r);
        return UstawNapis(g.GetComponent<Text>(), rozmiar, kolor, wyrownanie, styl);
    }

    Text UstawNapis(Text t, int rozmiar, Color kolor, TextAnchor wyrownanie, FontStyle styl)
    {
        t.font = czcionka;
        t.fontSize = rozmiar;
        t.color = kolor;
        t.alignment = wyrownanie;
        t.fontStyle = styl;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    // dzieci karty: prostokąt względem karty (od jej lewego górnego rogu)
    Image DodajObraz(RectTransform rodzic, string nazwa, Rect r, Sprite s, Color kolor)
    {
        GameObject g = new GameObject(nazwa, typeof(RectTransform), typeof(Image));
        RectTransform rt = (RectTransform)g.transform;
        rt.SetParent(rodzic, false);
        UstawWKarcie(rt, rodzic, r);
        Image im = g.GetComponent<Image>();
        im.sprite = s;
        im.color = kolor;
        im.raycastTarget = false;
        return im;
    }

    Text DodajNapis(RectTransform rodzic, string nazwa, Rect r, int rozmiar, Color kolor, TextAnchor wyrownanie, FontStyle styl)
    {
        GameObject g = new GameObject(nazwa, typeof(RectTransform), typeof(Text));
        RectTransform rt = (RectTransform)g.transform;
        rt.SetParent(rodzic, false);
        UstawWKarcie(rt, rodzic, r);
        return UstawNapis(g.GetComponent<Text>(), rozmiar, kolor, wyrownanie, styl);
    }

    static void UstawWKarcie(RectTransform rt, RectTransform rodzic, Rect r)
    {
        // karta ma 260x123 px grafiki - kotwice w ułamkach karty
        Rect k = new Rect(0, 0, 260, 123);
        rt.anchorMin = new Vector2(r.xMin / k.width, 1f - r.yMax / k.height);
        rt.anchorMax = new Vector2(r.xMax / k.width, 1f - r.yMin / k.height);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    // napis przycisku w górnej części, pod nim moneta i koszt
    void KosztPrzycisku(Button b, Rect r, int koszt)
    {
        Text n = b.GetComponentInChildren<Text>();
        n.alignment = TextAnchor.UpperCenter;
        n.rectTransform.offsetMax = new Vector2(0f, -3f);
        Image m = Obraz(b.name + "_Moneta", new Rect(r.x + r.width * 0.5f - 21f, r.y + r.height - 23f, 18f, 18f), moneta, Color.white);
        m.preserveAspect = true;
        m.raycastTarget = false;
        Text t = Napis(b.name + "_Koszt", new Rect(r.x + r.width * 0.5f, r.y + r.height - 25f, 30f, 22f), 18, new Color(1f, 0.84f, 0.3f), TextAnchor.MiddleLeft, FontStyle.Bold);
        t.text = koszt.ToString();
        Outline o = t.gameObject.AddComponent<Outline>();
        o.effectColor = new Color(0.25f, 0.13f, 0.05f);
        o.effectDistance = new Vector2(1.5f, -1.5f);
    }

    // podpowiedź po najechaniu na "Kup PD" albo "Odśwież": koszt, co da, ile brakuje
    void PodpowiedzPrzyciskow(Vector2 mysz, bool planowanie)
    {
        bool nadPD = WskaznikVR.ZawieraPunkt((RectTransform)przyciskPD.transform, mysz);
        bool nadOdsw = !nadPD && WskaznikVR.ZawieraPunkt((RectTransform)przyciskOdswiez.transform, mysz);
        bool nadZlotem = !nadPD && !nadOdsw && (WskaznikVR.ZawieraPunkt(zloto.rectTransform, mysz)
            || (monetaHud != null && WskaznikVR.ZawieraPunkt(monetaHud, mysz)));
        if (obszarEtapu != null && WskaznikVR.ZawieraPunkt(obszarEtapu, mysz))
        {
            PokazPodpowiedz(OpisEtapu(), new Vector2(690f, 112f), true);   // pod napisem rundy
            return;
        }
        if (nadZlotem)
        {
            PokazPodpowiedz(OpisZlota(), new Vector2(936f, 892f));
            return;
        }
        if (!nadPD && !nadOdsw)
        {
            podpowiedz.gameObject.SetActive(false);
            return;
        }
        podpowiedz.rectTransform.anchorMin = podpowiedz.rectTransform.anchorMax = new Vector2(421f / W, 1f - 938f / H);
        System.Text.StringBuilder b = new System.Text.StringBuilder();
        int koszt = nadPD ? gra.kosztPD : gra.kosztOdswiezenia;
        b.Append("<size=22><b>").Append(nadPD ? "Kup PD" : "Odśwież sklep").Append("</b></size>   <color=#FFD54F><b>")
            .Append(koszt).Append(" złota</b></color>\n");
        if (nadPD)
        {
            if (gra.PDDoNastepnego == 0)
                b.Append("Masz już maksymalny poziom (").Append(gra.Poziom).Append(").");
            else
            {
                int po = gra.PD + gra.ilePD, kupien = Mathf.CeilToInt((gra.PDDoNastepnego - gra.PD) / (float)gra.ilePD);
                b.Append("+").Append(gra.ilePD).Append(" PD (doświadczenia).\n");
                b.Append("Poziom ").Append(gra.Poziom).Append(": <b>").Append(gra.PD).Append(" → ").Append(Mathf.Min(po, gra.PDDoNastepnego))
                    .Append(" / ").Append(gra.PDDoNastepnego).Append(" PD</b>\n");
                b.Append(po >= gra.PDDoNastepnego ? "<color=#8EE58E>Awans na poziom " + (gra.Poziom + 1) + " od razu!</color>"
                    : "Do poziomu " + (gra.Poziom + 1) + ": jeszcze " + kupien + (kupien < 5 ? " kupna" : " kupień") + ".");
                b.Append("\n<color=#A8A8A8>Wyższy poziom: więcej bohaterów na planszy i droższe postacie w sklepie. Po każdej rundzie +2 PD za darmo.</color>");
            }
        }
        else
        {
            b.Append("Nowe postacie w sklepie, niekupione wracają do puli.\n");
            b.Append("Szanse na poziomie ").Append(gra.Poziom).Append(":\n");
            int[] sz = gra.SzanseSklepu();
            string[] kolory = { "#B8BCC4", "#4CC768", "#4A8CFF", "#B565E8", "#FFC21A" };
            for (int k = 0; k < 5; k++)
                b.Append("<color=").Append(kolory[k]).Append("><b>").Append(k + 1).Append("</b> ●</color> ")
                    .Append(sz[k] > 0 ? "<b>" + sz[k] + "%</b>" : "<color=#6A6A6A>0%</color>").Append(k < 4 ? "    " : "");
        }
        if (!planowanie)
            b.Append("\n<color=#FF7A6A>Niedostępne podczas podglądu cudzej planszy i po odpadnięciu.</color>");
        else if (gra.Zloto < koszt && !(nadPD && gra.PDDoNastepnego == 0))
            b.Append("\n<color=#FF7A6A>Brakuje ").Append(koszt - gra.Zloto).Append(" złota.</color>");
        podpowiedzTekst.text = b.ToString();
        float szer = 420f;
        float wys = podpowiedzTekst.cachedTextGenerator.GetPreferredHeight(podpowiedzTekst.text, podpowiedzTekst.GetGenerationSettings(new Vector2(szer - 32f, 0f))) / podpowiedzTekst.pixelsPerUnit;
        podpowiedz.rectTransform.sizeDelta = new Vector2(szer, wys + 26f);
        podpowiedz.gameObject.SetActive(true);
        podpowiedz.transform.SetAsLastSibling();
    }

    // dochód po rundzie: skąd ile złota (podstawa, odsetki, seria, Prezes), seria i co dalej
    string OpisZlota()
    {
        System.Text.StringBuilder b = new System.Text.StringBuilder();
        int zl = gra.Zloto;
        int odsetki = Mathf.Min(gra.maksOdsetki, zl / 10);
        Dictionary<Cecha, int> cechy = CechyDruzyny.Policz(Strona.Gracz);
        int prezesow;
        cechy.TryGetValue(Cecha.Prezes, out prezesow);
        int prezes = CechyDruzyny.Poziom(Cecha.Prezes, prezesow);
        int s = gra.Seria;
        // premia za serię liczona po wyniku następnej walki (jak w grze): seria trwa dalej albo zaczyna się od nowa
        int dalejWyg = s > 0 ? s + 1 : 1, dalejPrz = s < 0 ? s - 1 : -1;
        // runda treningowa nie zmienia serii
        if (gra.RundaPvE)
            dalejWyg = dalejPrz = s;
        int premiaWyg = Gra.PremiaZaSerie(dalejWyg), premiaPrz = Gra.PremiaZaSerie(dalejPrz);
        b.Append("<size=22><b>Złoto</b></size>   <color=#FFD54F><b>").Append(zl).Append("</b></color>\n");
        b.Append("Po rundzie dostaniesz:\n");
        b.Append("  • podstawa  <color=#FFD54F><b>+").Append(gra.dochodZaRunde).Append("</b></color>\n");
        b.Append("  • odsetki  <color=#FFD54F><b>+").Append(odsetki).Append("</b></color>  <color=#A8A8A8>(1 za każde 10 złota, maks. ").Append(gra.maksOdsetki).Append(")</color>\n");
        if (prezes > 0)
            b.Append("  • Prezes  <color=#FFD54F><b>+").Append(prezes).Append("</b></color>  <color=#A8A8A8>(").Append(prezesow).Append(" na planszy)</color>\n");
        b.Append("  • seria  <color=#FFD54F><b>+").Append(premiaWyg).Append("</b></color> po wygranej / <color=#FFD54F><b>+").Append(premiaPrz).Append("</b></color> po przegranej\n");
        int bez = gra.dochodZaRunde + odsetki + prezes;
        b.Append("Razem: <color=#FFD54F><b>").Append(bez + premiaWyg).Append("</b></color> po wygranej, <color=#FFD54F><b>").Append(bez + premiaPrz).Append("</b></color> po przegranej\n");
        b.Append("\nSeria: ").Append(s > 0 ? "<color=#8EE58E><b>" + s + " " + (s == 1 ? "wygrana" : s < 5 ? "wygrane" : "wygranych") + " z rzędu</b></color>"
            : s < 0 ? "<color=#FF8A80><b>" + (-s) + " " + (-s == 1 ? "przegrana" : -s < 5 ? "przegrane" : "przegranych") + " z rzędu</b></color>" : "brak");
        if (odsetki < gra.maksOdsetki)
            b.Append("\n<color=#A8A8A8>Do kolejnej złotówki odsetek brakuje ").Append(10 - zl % 10).Append(" złota.</color>");
        else
            b.Append("\n<color=#8EE58E>Masz maksymalne odsetki.</color>");
        b.Append("\n<color=#A8A8A8>Wygrane z rzędu 2-3: +1, 4: +2, 5+: +3.\nPrzegrane z rzędu 3-4: +1, 5+: +2.\nRundy treningowe nie zmieniają serii.</color>");
        if (gra.Mecz && gra.Ustawienia.tryb == TrybGry.Singleplayer)
            b.Append("\n<color=#A8A8A8>Do tego złoto ze złotych kul z pokonanych przeciwników.</color>");
        return b.ToString();
    }

    // podpowiedź etapu: rundy tego etapu (która teraz), obrażenia za przegraną, co dalej
    string OpisEtapu()
    {
        System.Text.StringBuilder b = new System.Text.StringBuilder();
        if (!gra.Mecz)
            return "<size=22><b>Debug</b></size>\nPiaskownica - bez etapów. SPACJA: walka, R: nowa runda.";
        bool solo = gra.Ustawienia.tryb == TrybGry.Singleplayer;
        int e = gra.Etap, ile = gra.RundWEtapie(e), ost = gra.Ustawienia.ostatniEtap;
        b.Append("<size=22><b>Etap ").Append(e).Append("</b></size>   runda <b>").Append(gra.Runda).Append(" z ").Append(ile).Append("</b>");
        if (ost > 0)
            b.Append("   <color=#A8A8A8>(etapów: ").Append(ost).Append(")</color>");
        b.Append("\n");
        for (int r = 1; r <= ile; r++)
        {
            bool teraz = r == gra.Runda;
            b.Append(teraz ? "<color=#FFD54F><b>▶ " : "   ").Append(e).Append("-").Append(r).Append("  ").Append(RodzajRundy(e, r, solo)).Append(teraz ? "</b></color>" : "").Append("\n");
        }
        if (solo)
            b.Append("Przegrana zabiera szansę (w treningu - nie). Zostało szans: <color=#FF8A80><b>").Append(gra.Zycie).Append("</b></color>\n");
        else
        {
            int podstawa = gra.ObrazeniaPorazki(false, 0);
            b.Append("Przegrana: <color=#FF8A80><b>").Append(podstawa).Append("</b></color> + żywe jednostki rywala\n");
            b.Append("<color=#A8A8A8>Po rundzie treningowej najsłabszy dostaje stypendium socjalne.</color>\n");
        }
        if (ost <= 0 || e < ost)
        {
            b.Append("<color=#A8A8A8>Następny etap ").Append(e + 1).Append(": ").Append(gra.RundWEtapie(e + 1)).Append(" rund, na start wybór składnika.");
            if (!solo)
                b.Append(" Przegrana: ").Append(gra.ObrazeniaPorazki(false, 0) + PodstawaNastepnego(e + 1)).Append(" + żywi.");
            b.Append("</color>");
        }
        else
            b.Append("<color=#FFD54F>Ostatni etap!</color>");
        return b.ToString();
    }

    // podstawa obrażeń kolejnego etapu (różnica względem obecnego - ObrazeniaPorazki liczy dla bieżącego etapu)
    int PodstawaNastepnego(int etap)
    {
        int[] p = { 0, 2, 5, 8, 10, 12, 15 };
        int teraz = p[Mathf.Clamp(gra.Etap - 1, 0, p.Length - 1)], potem = p[Mathf.Clamp(etap - 1, 0, p.Length - 1)];
        return potem - teraz;
    }

    string RodzajRundy(int e, int r, bool solo)
    {
        int ile = gra.RundWEtapie(e), ost = gra.Ustawienia.ostatniEtap;
        if (e == 1)
            return "runda treningowa <color=#A8A8A8>(łup: składnik + złoto)</color>";
        if (solo)
        {
            if (ost > 0 && e == ost && r == ile)
                return "<color=#FFD54F>FINAŁ</color> - wygraj i koniec gry";
            if (r == ile)
                return "<color=#FFB74D>szef etapu</color> <color=#A8A8A8>(więcej łupu)</color>";
            return "bot" + (r == 1 ? " <color=#A8A8A8>(wybór składnika)</color>" : "");
        }
        if (r == ile && (ost <= 0 || e < ost))
            return "runda treningowa" + (e >= 2 ? ": słaba drużyna" : "") + " <color=#A8A8A8>(łup: " + (e <= 4 ? "2 składniki + 2 zł" : "gotowy przedmiot + 3 zł") + ")</color>";
        return "walka z graczem" + (r == 1 ? " <color=#A8A8A8>(wybór składnika)</color>" : "");
    }


    // wspólny dymek: tekst nad podanym punktem HUD (piksele grafiki tła), dopasowana wysokość
    void PokazPodpowiedz(string tekst, Vector2 punktDolnyLewy, bool wDol = false)
    {
        podpowiedz.rectTransform.pivot = wDol ? new Vector2(0f, 1f) : Vector2.zero;   // wDol: punkt to lewy GÓRNY róg
        podpowiedz.rectTransform.anchorMin = podpowiedz.rectTransform.anchorMax = new Vector2(punktDolnyLewy.x / W, 1f - punktDolnyLewy.y / H);
        podpowiedzTekst.text = tekst;
        float szer = 440f;
        float wys = podpowiedzTekst.cachedTextGenerator.GetPreferredHeight(tekst, podpowiedzTekst.GetGenerationSettings(new Vector2(szer - 32f, 0f))) / podpowiedzTekst.pixelsPerUnit;
        podpowiedz.rectTransform.sizeDelta = new Vector2(szer, wys + 26f);
        podpowiedz.gameObject.SetActive(true);
        podpowiedz.transform.SetAsLastSibling();
    }

    Button Przycisk(string nazwa, Rect r, string napis, int rozmiar, System.Action klik)
    {
        // przycisk przezroczysty - kolor ma grafika tła, tu tylko napis i podświetlenie
        Image im = Obraz(nazwa, r, null, new Color(1f, 1f, 1f, 0f));
        Button b = im.gameObject.AddComponent<Button>();
        ColorBlock cb = b.colors;
        cb.normalColor = new Color(1f, 1f, 1f, 0f);
        cb.highlightedColor = new Color(1f, 1f, 1f, 0.18f);
        cb.pressedColor = new Color(0f, 0f, 0f, 0.2f);
        cb.disabledColor = new Color(0f, 0f, 0f, 0.35f);
        b.colors = cb;
        b.onClick.AddListener(() => { if (gra != null) klik(); });
        Text t = new GameObject("Napis", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        RectTransform rt = (RectTransform)t.transform;
        rt.SetParent(im.transform, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        UstawNapis(t, rozmiar, Color.white, TextAnchor.MiddleCenter, FontStyle.Normal);
        t.text = napis;
        return b;
    }
}
