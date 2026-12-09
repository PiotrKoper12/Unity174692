using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Wygląd paneli opisu (w stylu TFT, prosto): panel bohatera i mały panel przedmiotu.
// Zaokrąglone tło z ramką w kolorze kosztu, portret, cechy, statystyki w dwóch kolumnach, ult, przedmioty.
// Logikę (kiedy pokazać, przypinanie) ma HudGry - tu tylko budowa i wypełnianie.
public class PanelOpisuUI
{
    const float SzerBohatera = 390f, SzerPrzedmiotu = 300f;
    static readonly Color Tlo = new Color(0.085f, 0.075f, 0.07f, 0.97f);
    static readonly Color Linia = new Color(1f, 1f, 1f, 0.1f);
    static readonly Color Jasny = new Color(0.9f, 0.9f, 0.9f);
    static readonly Color Szary = new Color(0.62f, 0.62f, 0.62f);
    static readonly Color Zloty = new Color(1f, 0.82f, 0.32f);
    static Sprite zaokraglony;
    static Sprite kolko;
    // koło do ikon cech (dopóki nie ma grafik)
    public static Sprite Kolko { get { if (kolko == null) kolko = ZrobZaokraglony(64, 32); return kolko; } }
    // zaokrąglony prostokąt do 9-slice (przyciski, panele)
    public static Sprite Zaokraglony { get { if (zaokraglony == null) zaokraglony = ZrobZaokraglony(64, 14); return zaokraglony; } }

    readonly Font czcionka;
    readonly Sprite moneta;
    readonly Canvas canvas;
    readonly RectTransform canvasRect;

    bool CzyWorldSpace { get { return canvas != null && canvas.renderMode == RenderMode.WorldSpace && canvasRect != null; } }

    Vector2 EkranNaLokalnyCanvas(Vector2 punktEkranowy)
    {
        Camera kam = canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
        Vector2 lok;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, punktEkranowy, kam, out lok);
        return lok;
    }

    // panel bohatera
    public readonly RectTransform bohater;
    readonly Image bRamka, bPortretRamka, bPortret, bMinimapa;
    readonly Text bNazwa, bCechy, bKoszt, bLinia, bStatyL, bStatyP, bUltNazwa, bUltMana, bUlt, bNaglNoszone, bNaglPolecane;
    readonly Image bMonetaIkona;
    readonly GameObject bKoniecUlta, bSekcjaUlta, bSekcjaPrzedmiotow, bRzadNoszone, bRzadPolecane, bKreskaUlta, bKreskaPrzedmiotow;
    readonly List<Image> ikonyNoszonych = new List<Image>(), ikonyPolecanych = new List<Image>();
    readonly List<Przedmiot> noszone = new List<Przedmiot>(), polecane = new List<Przedmiot>();

    // panel przedmiotu
    public readonly RectTransform przedmiot;
    readonly Image pRamka, pIkona, pSkladA, pSkladB;
    readonly Text pNazwa, pTyp, pStaty, pEfekt;
    readonly GameObject pPrzepis;
    // opis cechy: popiersia wszystkich bohaterów z tą cechą (ramka + portret)
    readonly GameObject pRzadPortretow;
    readonly List<Image> pRamkiPortretow = new List<Image>(), pPortrety = new List<Image>();

    // bohater w opisie cechy: portret, czy jest na planszy, kolor kosztu
    public struct PortretCechy
    {
        public Sprite portret;
        public bool mam;
        public Color kolor;
    }

    public PanelOpisuUI(Transform canvas, Font czcionka, Sprite moneta)
    {
        this.canvas = canvas != null ? canvas.GetComponent<Canvas>() : null;
        this.canvasRect = canvas as RectTransform;
        this.czcionka = czcionka;
        this.moneta = moneta;
        if (zaokraglony == null)
            zaokraglony = ZrobZaokraglony(64, 14);

        // ---------- bohater ----------
        bohater = Panel(canvas, "Panel_Bohatera", SzerBohatera, out bRamka);

        RectTransform nagl = Kontener(bohater, "Naglowek", 68f);
        bPortretRamka = Obraz(nagl, "Portret_Ramka", zaokraglony, Color.white, new Rect(0, 0, 64, 64));
        Obraz(bPortretRamka.rectTransform, "Portret_Tlo", zaokraglony, new Color(0.16f, 0.15f, 0.14f), new Rect(3, 3, 58, 58));
        bPortret = Obraz(bPortretRamka.rectTransform, "Portret", null, Color.white, new Rect(4, 4, 56, 56));
        bPortret.preserveAspect = true;
        bNazwa = Napis(nagl, "Nazwa", 23, Color.white, FontStyle.Bold, TextAnchor.UpperLeft, new Rect(76, 0, 220, 30));
        bCechy = Napis(nagl, "Cechy", 14, Zloty, FontStyle.Normal, TextAnchor.UpperLeft, new Rect(76, 31, 220, 36));
        bMonetaIkona = Obraz(nagl, "Moneta", moneta, Color.white, new Rect(SzerBohatera - 28 - 62, 2, 20, 20));
        bMonetaIkona.preserveAspect = true;
        bKoszt = Napis(nagl, "Koszt", 20, Zloty, FontStyle.Bold, TextAnchor.UpperLeft, new Rect(SzerBohatera - 28 - 38, 0, 40, 26));
        bMinimapa = Obraz(nagl, "Minimapa", null, Color.white, new Rect(SzerBohatera - 28 - 54, 28, 54, 38));
        bMinimapa.preserveAspect = true;
        bLinia = Napis(nagl, "Linia", 12, new Color(0.5f, 0.9f, 0.95f), FontStyle.Normal, TextAnchor.MiddleRight, new Rect(SzerBohatera - 28 - 130, 36, 72, 24));

        Kreska(bohater);
        RectTransform staty = Kontener(bohater, "Staty", 98f);
        bStatyL = Napis(staty, "Lewa", 15, Jasny, FontStyle.Normal, TextAnchor.UpperLeft, new Rect(0, 0, 170, 98));
        bStatyP = Napis(staty, "Prawa", 15, Jasny, FontStyle.Normal, TextAnchor.UpperLeft, new Rect(176, 0, 190, 98));
        bStatyL.lineSpacing = bStatyP.lineSpacing = 1.12f;

        bKreskaUlta = Kreska(bohater);
        RectTransform ult = Kontener(bohater, "Ult_Naglowek", 24f);
        bSekcjaUlta = ult.gameObject;
        bUltNazwa = Napis(ult, "Nazwa", 18, Zloty, FontStyle.Bold, TextAnchor.MiddleLeft, new Rect(0, 0, 240, 24));
        bUltMana = Napis(ult, "Mana", 14, new Color(0.45f, 0.66f, 1f), FontStyle.Bold, TextAnchor.MiddleRight, new Rect(SzerBohatera - 28 - 120, 0, 120, 24));
        bUlt = TekstWarstwy(bohater, "Ult_Opis", 15, Jasny);
        bKoniecUlta = bUlt.gameObject;

        bKreskaPrzedmiotow = Kreska(bohater);
        bNaglNoszone = TekstWarstwy(bohater, "Naglowek_Noszone", 13, Szary);
        bNaglNoszone.text = "PRZEDMIOTY";
        bRzadNoszone = RzadIkon(bohater, "Noszone", Przedmioty.MaksNaJednostce, 40f, ikonyNoszonych);
        bNaglPolecane = TekstWarstwy(bohater, "Naglowek_Polecane", 13, Szary);
        bNaglPolecane.text = "POLECANE PRZEDMIOTY";
        bRzadPolecane = RzadIkon(bohater, "Polecane", 6, 40f, ikonyPolecanych);
        bSekcjaPrzedmiotow = bKreskaPrzedmiotow;
        bohater.gameObject.SetActive(false);

        // ---------- przedmiot ----------
        przedmiot = Panel(canvas, "Panel_Przedmiotu", SzerPrzedmiotu, out pRamka);
        RectTransform pn = Kontener(przedmiot, "Naglowek", 48f);
        pIkona = Obraz(pn, "Ikona", null, Color.white, new Rect(0, 0, 48, 48));
        pIkona.preserveAspect = true;
        pNazwa = Napis(pn, "Nazwa", 19, Color.white, FontStyle.Bold, TextAnchor.UpperLeft, new Rect(58, 2, SzerPrzedmiotu - 28 - 58, 26));
        pTyp = Napis(pn, "Typ", 13, Szary, FontStyle.Normal, TextAnchor.UpperLeft, new Rect(58, 28, SzerPrzedmiotu - 28 - 58, 20));
        Kreska(przedmiot);
        pStaty = TekstWarstwy(przedmiot, "Staty", 15, new Color(0.62f, 0.9f, 0.62f));
        pEfekt = TekstWarstwy(przedmiot, "Efekt", 15, new Color(1f, 0.88f, 0.55f));
        RectTransform przepis = Kontener(przedmiot, "Przepis", 28f);
        pPrzepis = przepis.gameObject;
        Napis(przepis, "Podpis", 13, Szary, FontStyle.Normal, TextAnchor.MiddleLeft, new Rect(0, 0, 80, 28)).text = "SKŁADNIKI";
        pSkladA = Obraz(przepis, "A", null, Color.white, new Rect(84, 0, 28, 28));
        Napis(przepis, "Plus", 16, Szary, FontStyle.Bold, TextAnchor.MiddleCenter, new Rect(112, 0, 22, 28)).text = "+";
        pSkladB = Obraz(przepis, "B", null, Color.white, new Rect(134, 0, 28, 28));
        // popiersia bohaterów cechy (maks. 8 w rzędzie)
        GameObject rp = new GameObject("Portrety", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        rp.transform.SetParent(przedmiot, false);
        rp.GetComponent<LayoutElement>().preferredHeight = 34f;
        HorizontalLayoutGroup hp = rp.GetComponent<HorizontalLayoutGroup>();
        hp.spacing = 3f;
        hp.childControlWidth = hp.childControlHeight = false;
        hp.childForceExpandWidth = hp.childForceExpandHeight = false;
        hp.childAlignment = TextAnchor.MiddleLeft;
        for (int i = 0; i < 8; i++)
        {
            Image ramka = new GameObject("Ramka_" + i, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            ramka.rectTransform.SetParent(rp.transform, false);
            ramka.rectTransform.sizeDelta = new Vector2(31f, 34f);
            ramka.sprite = zaokraglony;
            ramka.type = Image.Type.Sliced;
            ramka.raycastTarget = false;
            Image tlo = Obraz(ramka.rectTransform, "Tlo", zaokraglony, new Color(0.16f, 0.15f, 0.14f), new Rect(2, 2, 27, 30));
            Image portret = Obraz(ramka.rectTransform, "Portret", null, Color.white, new Rect(2, 2, 27, 30));
            portret.preserveAspect = true;
            pRamkiPortretow.Add(ramka);
            pPortrety.Add(portret);
        }
        pRzadPortretow = rp;
        przedmiot.gameObject.SetActive(false);
    }

    // ---------- wypełnianie ----------

    public void PokazBohatera(Statystyki st, JednostkaBojowa jb, string prefab, Sprite portret, Sprite minimapa, Color kolor, Vector2 punkt, bool nadKarta)
    {
        // robot (przywołany) i pionek: bez kosztu i polecanych przedmiotów
        bool robot = jb != null && (jb.przywolany || jb.celTreningowy);
        int gw = jb != null ? jb.Gwiazdki : 1;
        string gwiazdki = gw >= 3 ? "<color=#FFD030>★★★</color>" : gw == 2 ? "<color=#D8DCE8>★★</color>" : "<color=#C68040>★</color>";
        bRamka.color = kolor;
        bPortretRamka.color = kolor;
        bPortret.sprite = portret;
        bPortret.enabled = portret != null;
        bNazwa.text = st.nazwa + (jb != null && jb.przywolany ? " <size=15>(robot)</size>" : "") + "  <size=17>" + gwiazdki + "</size>";
        string cechy = OpisPostaci.Cechy(st);
        bCechy.text = cechy;
        bKoszt.text = robot ? "" : Mathf.Clamp(st.koszt, 1, 5).ToString();
        bMonetaIkona.enabled = !robot;
        bool tyl = st.zasieg > 1;
        bMinimapa.sprite = minimapa;
        bMinimapa.enabled = minimapa != null;
        bLinia.text = tyl ? "tył" : "przód";

        string l, p;
        OpisPostaci.Staty(st, jb, out l, out p);
        bStatyL.text = l;
        bStatyP.text = p;

        bool ult = st.maAtakSpecjalny;
        bKreskaUlta.SetActive(ult);
        bSekcjaUlta.SetActive(ult);
        bKoniecUlta.SetActive(ult);
        if (ult)
        {
            bUltNazwa.text = OpisPostaci.NazwaUlta(st.umiejetnosc);
            bUltMana.text = Mathf.RoundToInt(st.maksMana) + " many";
            bUlt.text = OpisPostaci.Ult(st, jb);
        }

        UstawIkony(ikonyNoszonych, jb != null ? jb.przedmioty : null, noszone, bNaglNoszone.gameObject, bRzadNoszone);
        UstawIkony(ikonyPolecanych, robot ? null : PolecanePrzedmioty.Dla(prefab, tyl), polecane, bNaglPolecane.gameObject, bRzadPolecane);
        bSekcjaPrzedmiotow.SetActive(noszone.Count > 0 || polecane.Count > 0);

        bohater.gameObject.SetActive(true);
        LayoutRebuilder.ForceRebuildLayoutImmediate(bohater);
        Ustaw(bohater, punkt, nadKarta);
    }

    // podpis - zamiast "Gotowy przedmiot" (np. przy podglądzie łączenia)
    public void PokazPrzedmiot(Przedmiot p, Vector2 punkt, RectTransform obokPanelu, string podpis = null)
    {
        bool gotowy = p.Zlozony;
        pRamka.color = gotowy ? new Color(0.85f, 0.7f, 0.3f) : new Color(0.55f, 0.55f, 0.55f);
        pIkona.sprite = Przedmioty.Ikona(p);
        pIkona.color = Color.white;
        pNazwa.text = Przedmioty.Nazwa(p);
        pTyp.text = podpis ?? (gotowy ? "Gotowy przedmiot" : "Składnik - połącz z drugim");
        pStaty.text = Przedmioty.Staty(p);
        string e = Przedmioty.Efekt(p);
        pEfekt.gameObject.SetActive(e != null);
        pEfekt.text = e;
        pPrzepis.SetActive(gotowy);
        pRzadPortretow.SetActive(false);
        if (gotowy)
        {
            pSkladA.sprite = Przedmioty.Ikona(new Przedmiot(p.a));
            pSkladB.sprite = Przedmioty.Ikona(new Przedmiot((Skladnik)p.b));
        }
        przedmiot.gameObject.SetActive(true);
        LayoutRebuilder.ForceRebuildLayoutImmediate(przedmiot);

        if (CzyWorldSpace)
        {
            Rect obszar = canvasRect.rect;
            Vector2 rozmiarL = przedmiot.rect.size;
            Vector2 lok = EkranNaLokalnyCanvas(punkt);
            Vector2 pozL;
            if (obokPanelu != null)
            {
                Vector3[] r = new Vector3[4];
                obokPanelu.GetWorldCorners(r);
                Vector3 lMin = canvasRect.InverseTransformPoint(r[0]);
                Vector3 lMax = canvasRect.InverseTransformPoint(r[2]);
                bool wPrawo = lMax.x + 10f + rozmiarL.x < obszar.xMax;
                przedmiot.pivot = new Vector2(wPrawo ? 0f : 1f, 0.5f);
                pozL = new Vector2(wPrawo ? lMax.x + 10f : lMin.x - 10f, lok.y);
            }
            else
            {
                przedmiot.pivot = new Vector2(0f, 0.5f);
                pozL = lok;
            }
            pozL.y = Mathf.Clamp(pozL.y, obszar.yMin + rozmiarL.y * 0.5f + 8f, obszar.yMax - rozmiarL.y * 0.5f - 8f);
            przedmiot.localPosition = new Vector3(pozL.x, pozL.y, -6f);
            przedmiot.localRotation = Quaternion.identity;
            return;
        }

        float skala = przedmiot.lossyScale.x;
        Vector2 rozmiar = przedmiot.rect.size * skala;
        Vector2 poz;
        if (obokPanelu != null)
        {
            // obok panelu bohatera, na wysokości ikony
            Vector3[] r = new Vector3[4];
            obokPanelu.GetWorldCorners(r);
            bool wPrawo = r[2].x + 10f + rozmiar.x < Screen.width;
            przedmiot.pivot = new Vector2(wPrawo ? 0f : 1f, 0.5f);
            poz = new Vector2(wPrawo ? r[2].x + 10f : r[0].x - 10f, punkt.y);
        }
        else
        {
            // obok punktu (np. kwadrat ekwipunku po lewej)
            przedmiot.pivot = new Vector2(0f, 0.5f);
            poz = punkt;
        }
        poz.y = Mathf.Clamp(poz.y, rozmiar.y * 0.5f + 8f, Screen.height - rozmiar.y * 0.5f - 8f);
        przedmiot.position = poz;
    }

    public void UkryjBohatera() { bohater.gameObject.SetActive(false); }
    public void UkryjPrzedmiot() { przedmiot.gameObject.SetActive(false); }
    public bool PrzedmiotWidoczny { get { return przedmiot.gameObject.activeSelf; } }
    // trzymany panel cechy łapie myszkę (klik w niego nie łapie jednostek pod spodem)
    public bool BlokujePrzedmiot { set { pRamka.raycastTarget = value; } }

    public bool NadPrzedmiotem(Vector2 mysz, float margines)
    {
        if (!PrzedmiotWidoczny)
            return false;
        if (WskaznikVR.CzyVR)
            return WskaznikVR.ZawieraPunkt(przedmiot, mysz);
        Vector3[] r = new Vector3[4];
        przedmiot.GetWorldCorners(r);
        return mysz.x >= r[0].x - margines && mysz.x <= r[2].x + margines && mysz.y >= r[0].y - margines && mysz.y <= r[2].y + margines;
    }

    // które popiersie w opisie cechy jest pod kursorem (-1 - żadne)
    public int PortretPod(Vector2 mysz)
    {
        if (!PrzedmiotWidoczny || !pRzadPortretow.activeSelf)
            return -1;
        for (int i = 0; i < pRamkiPortretow.Count; i++)
            if (pRamkiPortretow[i].gameObject.activeSelf && WskaznikVR.ZawieraPunkt(pRamkiPortretow[i].rectTransform, mysz))
                return i;
        return -1;
    }

    // opis cechy w panelu przedmiotu: kółko w kolorze progu zamiast ikony, panel na lewo od punktu
    public void PokazCeche(string nazwa, string podpis, string tresc, Color kolor, Vector2 punkt, List<PortretCechy> bohaterowie)
    {
        // bohaterowie cechy: na planszy w kolorze z ramką kosztu, reszta przyciemniona
        int n = bohaterowie != null ? bohaterowie.Count : 0;
        pRzadPortretow.SetActive(n > 0);
        for (int i = 0; i < pPortrety.Count; i++)
        {
            bool jest = i < n;
            pRamkiPortretow[i].gameObject.SetActive(jest);
            if (!jest)
                continue;
            PortretCechy b = bohaterowie[i];
            pPortrety[i].sprite = b.portret;
            pPortrety[i].enabled = b.portret != null;
            pPortrety[i].color = b.mam ? Color.white : new Color(0.32f, 0.32f, 0.32f, 0.9f);
            pRamkiPortretow[i].color = b.mam ? b.kolor : new Color(0.25f, 0.25f, 0.25f);
        }
        pRamka.color = kolor;
        pIkona.sprite = Kolko;
        pIkona.color = kolor;
        pNazwa.text = nazwa;
        pTyp.text = podpis;
        pStaty.text = tresc;
        pEfekt.gameObject.SetActive(false);
        pPrzepis.SetActive(false);
        przedmiot.gameObject.SetActive(true);
        LayoutRebuilder.ForceRebuildLayoutImmediate(przedmiot);
        if (CzyWorldSpace)
        {
            Rect obszar = canvasRect.rect;
            Vector2 rozmiarL = przedmiot.rect.size;
            Vector2 lok = EkranNaLokalnyCanvas(punkt);
            przedmiot.pivot = new Vector2(1f, 0.5f);
            lok.y = Mathf.Clamp(lok.y, obszar.yMin + rozmiarL.y * 0.5f + 8f, obszar.yMax - rozmiarL.y * 0.5f - 8f);
            przedmiot.localPosition = new Vector3(lok.x, lok.y, -6f);
            przedmiot.localRotation = Quaternion.identity;
            return;
        }
        float skala = przedmiot.lossyScale.x;
        Vector2 rozmiar = przedmiot.rect.size * skala;
        przedmiot.pivot = new Vector2(1f, 0.5f);
        punkt.y = Mathf.Clamp(punkt.y, rozmiar.y * 0.5f + 8f, Screen.height - rozmiar.y * 0.5f - 8f);
        przedmiot.position = punkt;
    }
    public bool BohaterWidoczny { get { return bohater.gameObject.activeSelf; } }

    // przypięty panel łapie myszkę (klik w niego nie łapie jednostek pod spodem)
    public bool Blokuje { set { bRamka.raycastTarget = value; } }

    public bool NadBohaterem(Vector2 mysz, float margines)
    {
        if (!BohaterWidoczny)
            return false;
        if (WskaznikVR.CzyVR)
            return WskaznikVR.ZawieraPunkt(bohater, mysz);
        Vector3[] r = new Vector3[4];
        bohater.GetWorldCorners(r);
        return mysz.x >= r[0].x - margines && mysz.x <= r[2].x + margines && mysz.y >= r[0].y - margines && mysz.y <= r[2].y + margines;
    }

    // ikona noszonego albo polecanego przedmiotu pod kursorem
    public bool IkonaPod(Vector2 mysz, out Przedmiot p, out Vector2 srodek)
    {
        p = default(Przedmiot);
        srodek = Vector2.zero;
        if (!BohaterWidoczny)
            return false;
        for (int lista = 0; lista < 2; lista++)
        {
            List<Image> ikony = lista == 0 ? ikonyNoszonych : ikonyPolecanych;
            List<Przedmiot> przedm = lista == 0 ? noszone : polecane;
            for (int i = 0; i < przedm.Count && i < ikony.Count; i++)
                if (ikony[i].gameObject.activeInHierarchy && WskaznikVR.ZawieraPunkt(ikony[i].rectTransform, mysz))
                {
                    p = przedm[i];
                    srodek = WskaznikVR.SwiatNaEkran(ikony[i].rectTransform.position, canvas);
                    return true;
                }
        }
        return false;
    }

    // ---------- budowa ----------

    void Ustaw(RectTransform panel, Vector2 punkt, bool nadKarta)
    {
        if (CzyWorldSpace)
        {
            Rect obszar = canvasRect.rect;
            Vector2 rozmiarL = panel.rect.size;
            Vector2 lok = EkranNaLokalnyCanvas(punkt);
            Vector2 pozL;
            if (nadKarta)
            {
                panel.pivot = new Vector2(0.5f, 0f);
                pozL = lok + new Vector2(0f, 12f);
                pozL.x = Mathf.Clamp(pozL.x, obszar.xMin + rozmiarL.x * 0.5f + 8f, obszar.xMax - rozmiarL.x * 0.5f - 8f);
                pozL.y = Mathf.Clamp(pozL.y, obszar.yMin + 8f, obszar.yMax - rozmiarL.y - 70f);
            }
            else
            {
                panel.pivot = new Vector2(0f, 0f);
                pozL = lok + new Vector2(24f, 24f);
                if (pozL.x + rozmiarL.x > obszar.xMax - 8f)
                    pozL.x = lok.x - 24f - rozmiarL.x;
                pozL.x = Mathf.Clamp(pozL.x, obszar.xMin + 8f, obszar.xMax - rozmiarL.x - 8f);
                pozL.y = Mathf.Clamp(pozL.y, obszar.yMin + 8f, obszar.yMax - rozmiarL.y - 70f);
            }
            panel.localPosition = new Vector3(pozL.x, pozL.y, -4f);
            panel.localRotation = Quaternion.identity;
            return;
        }

        float skala = panel.lossyScale.x;
        Vector2 rozmiar = panel.rect.size * skala;
        Vector2 poz;
        if (nadKarta)
        {
            panel.pivot = new Vector2(0.5f, 0f);
            poz = punkt + new Vector2(0f, 12f * skala);
            poz.x = Mathf.Clamp(poz.x, rozmiar.x * 0.5f + 8f, Screen.width - rozmiar.x * 0.5f - 8f);
        }
        else
        {
            panel.pivot = new Vector2(0f, 0f);
            poz = punkt + new Vector2(24f, 24f) * skala;
            if (poz.x + rozmiar.x > Screen.width - 8f)
                poz.x = punkt.x - 24f * skala - rozmiar.x;
            // u góry jest napis fazy rundy - panel go nie zasłania
            poz.y = Mathf.Clamp(poz.y, 8f, Screen.height - rozmiar.y - 70f * skala);
        }
        panel.position = poz;
    }

    // zaokrąglona ramka (kolor) + ciemne wnętrze; układ pionowy, wysokość z zawartości
    RectTransform Panel(Transform canvas, string nazwa, float szer, out Image ramka)
    {
        GameObject g = new GameObject(nazwa, typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        RectTransform rt = (RectTransform)g.transform;
        rt.SetParent(canvas, false);
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.sizeDelta = new Vector2(szer, 100f);
        ramka = g.GetComponent<Image>();
        ramka.sprite = zaokraglony;
        ramka.type = Image.Type.Sliced;
        ramka.raycastTarget = false;
        Shadow cien = g.AddComponent<Shadow>();
        cien.effectColor = new Color(0f, 0f, 0f, 0.45f);
        cien.effectDistance = new Vector2(4f, -5f);
        VerticalLayoutGroup v = g.GetComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(14, 14, 12, 14);
        v.spacing = 7f;
        v.childControlHeight = v.childControlWidth = true;
        v.childForceExpandHeight = v.childForceExpandWidth = false;
        g.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        // wnętrze 2 px od ramki (poza układem)
        Image w = new GameObject("Wnetrze", typeof(RectTransform), typeof(Image), typeof(LayoutElement)).GetComponent<Image>();
        w.GetComponent<LayoutElement>().ignoreLayout = true;
        w.rectTransform.SetParent(rt, false);
        w.rectTransform.anchorMin = Vector2.zero;
        w.rectTransform.anchorMax = Vector2.one;
        w.rectTransform.offsetMin = new Vector2(2f, 2f);
        w.rectTransform.offsetMax = new Vector2(-2f, -2f);
        w.sprite = zaokraglony;
        w.type = Image.Type.Sliced;
        w.color = Tlo;
        w.raycastTarget = false;
        return rt;
    }

    // kontener o stałej wysokości - dzieci ustawiane w pikselach od lewego górnego rogu
    RectTransform Kontener(RectTransform rodzic, string nazwa, float wys)
    {
        GameObject g = new GameObject(nazwa, typeof(RectTransform), typeof(LayoutElement));
        RectTransform rt = (RectTransform)g.transform;
        rt.SetParent(rodzic, false);
        g.GetComponent<LayoutElement>().preferredHeight = wys;
        return rt;
    }

    GameObject Kreska(RectTransform rodzic)
    {
        Image k = new GameObject("Kreska", typeof(RectTransform), typeof(Image), typeof(LayoutElement)).GetComponent<Image>();
        k.rectTransform.SetParent(rodzic, false);
        k.GetComponent<LayoutElement>().preferredHeight = 1f;
        k.color = Linia;
        k.raycastTarget = false;
        return k.gameObject;
    }

    static void Rogi(RectTransform rt, Rect r)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(r.x, -r.y);
        rt.sizeDelta = new Vector2(r.width, r.height);
    }

    Image Obraz(RectTransform rodzic, string nazwa, Sprite s, Color kolor, Rect r)
    {
        Image im = new GameObject(nazwa, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        im.rectTransform.SetParent(rodzic, false);
        Rogi(im.rectTransform, r);
        im.sprite = s;
        if (s == zaokraglony)
            im.type = Image.Type.Sliced;
        im.color = kolor;
        im.raycastTarget = false;
        return im;
    }

    Text Napis(RectTransform rodzic, string nazwa, int rozmiar, Color kolor, FontStyle styl, TextAnchor wyr, Rect r)
    {
        Text t = new GameObject(nazwa, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        t.rectTransform.SetParent(rodzic, false);
        Rogi(t.rectTransform, r);
        UstawTekst(t, rozmiar, kolor, styl, wyr);
        return t;
    }

    // tekst w układzie pionowym - wysokość z treści
    Text TekstWarstwy(RectTransform rodzic, string nazwa, int rozmiar, Color kolor)
    {
        Text t = new GameObject(nazwa, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        t.rectTransform.SetParent(rodzic, false);
        UstawTekst(t, rozmiar, kolor, FontStyle.Normal, TextAnchor.UpperLeft);
        t.lineSpacing = 1.1f;
        return t;
    }

    void UstawTekst(Text t, int rozmiar, Color kolor, FontStyle styl, TextAnchor wyr)
    {
        t.font = czcionka;
        t.fontSize = rozmiar;
        t.color = kolor;
        t.fontStyle = styl;
        t.alignment = wyr;
        t.supportRichText = true;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
    }

    GameObject RzadIkon(RectTransform rodzic, string nazwa, int ile, float bok, List<Image> ikony)
    {
        GameObject r = new GameObject("Rzad_" + nazwa, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        r.transform.SetParent(rodzic, false);
        r.GetComponent<LayoutElement>().preferredHeight = bok;
        HorizontalLayoutGroup h = r.GetComponent<HorizontalLayoutGroup>();
        h.spacing = 6f;
        h.childControlWidth = h.childControlHeight = false;
        h.childForceExpandWidth = h.childForceExpandHeight = false;
        h.childAlignment = TextAnchor.MiddleLeft;
        for (int i = 0; i < ile; i++)
        {
            Image im = new GameObject("Ikona_" + i, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            im.rectTransform.SetParent(r.transform, false);
            im.rectTransform.sizeDelta = new Vector2(bok, bok);
            im.preserveAspect = true;
            im.raycastTarget = false;
            ikony.Add(im);
        }
        return r;
    }

    static void UstawIkony(List<Image> ikony, List<Przedmiot> lista, List<Przedmiot> pokazane, GameObject naglowek, GameObject rzad)
    {
        pokazane.Clear();
        if (lista != null)
            pokazane.AddRange(lista);
        for (int i = 0; i < ikony.Count; i++)
        {
            bool jest = i < pokazane.Count;
            ikony[i].gameObject.SetActive(jest);
            if (jest)
                ikony[i].sprite = Przedmioty.Ikona(pokazane[i]);
        }
        naglowek.SetActive(pokazane.Count > 0);
        rzad.SetActive(pokazane.Count > 0);
    }

    // biały zaokrąglony prostokąt z wygładzonymi brzegami (do 9-slice)
    static Sprite ZrobZaokraglony(int bok, int promien)
    {
        Texture2D t = new Texture2D(bok, bok, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        Color32[] px = new Color32[bok * bok];
        for (int y = 0; y < bok; y++)
            for (int x = 0; x < bok; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, promien, bok - promien);
                float cy = Mathf.Clamp(y + 0.5f, promien, bok - promien);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                float a = Mathf.Clamp01(promien - d + 0.5f);
                px[y * bok + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        t.SetPixels32(px);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, bok, bok), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
            Vector4.one * Mathf.Min(promien + 2, bok / 2 - 1));
    }
}
