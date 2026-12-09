using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

// Pasek graczy meczu sieciowego w panelu etapu (na prawo od numeru etapu): ikonka każdego gracza (inicjały,
// ramka - złota to ja), pod nią pasek życia; po najechaniu nick, życie, poziom, złoto i seria.
// Klik w ikonkę w planowaniu - podgląd planszy tego gracza (własna ikonka - powrót). Odpadli: szara ramka i miejsce.
// Dane z SiecMeczu.gracze. Tworzony przez SiecMeczu.
public class PasekGraczy : MonoBehaviour
{
    const float Odstep = 52f;

    class Ikona
    {
        public RectTransform rt;
        public Image ramka, pasek;
        public Text inicjaly;
    }

    readonly List<Ikona> ikony = new List<Ikona>();
    Font czcionka;
    RectTransform canvas, podpowiedz;
    Text podpowiedzTekst;

    void Start()
    {
        czcionka = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        GameObject c = new GameObject("Pasek_Graczy_UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        c.transform.SetParent(transform, false);
        Canvas cv = c.GetComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay;
        cv.sortingOrder = 20;
        CanvasScaler sk = c.GetComponent<CanvasScaler>();
        sk.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sk.referenceResolution = new Vector2(1920, 1080);
        sk.matchWidthOrHeight = 0.5f;
        canvas = (RectTransform)c.transform;

        Image tp = Obraz(canvas, "Podpowiedz", PanelOpisuUI.Zaokraglony, new Color(0.07f, 0.065f, 0.06f, 0.96f));
        tp.type = Image.Type.Sliced;
        podpowiedz = tp.rectTransform;
        podpowiedz.anchorMin = podpowiedz.anchorMax = podpowiedz.pivot = new Vector2(0f, 1f);
        podpowiedz.sizeDelta = new Vector2(290, 180);
        podpowiedzTekst = Napis(podpowiedz, 18);
        podpowiedzTekst.rectTransform.anchorMin = Vector2.zero;
        podpowiedzTekst.rectTransform.anchorMax = Vector2.one;
        podpowiedzTekst.rectTransform.offsetMin = new Vector2(12, 10);
        podpowiedzTekst.rectTransform.offsetMax = new Vector2(-12, -10);
        podpowiedz.gameObject.SetActive(false);
    }

    void Update()
    {
        SiecMeczu s = SiecMeczu.Instancja;
        if (s == null || !s.IsSpawned || canvas == null)
            return;
        while (ikony.Count < s.gracze.Count)
            ikony.Add(NowaIkona(ikony.Count));
        ulong ja = s.NetworkManager != null ? s.NetworkManager.LocalClientId : 0;
        Vector2 mysz = Mouse.current != null ? Mouse.current.position.ReadValue() : new Vector2(-1f, -1f);
        int nad = -1;
        for (int i = 0; i < ikony.Count; i++)
        {
            bool jest = i < s.gracze.Count;
            ikony[i].rt.gameObject.SetActive(jest);
            if (!jest)
                continue;
            GraczSieci g = s.gracze[i];
            string nick = g.nick.ToString();
            ikony[i].inicjaly.text = g.miejsce > 0 ? "#" + g.miejsce : nick.Length >= 2 ? nick.Substring(0, 2).ToUpper() : nick.ToUpper();
            bool ogladam = PodgladPlanszy.Aktywny && PodgladPlanszy.Czyja == nick && g.klient != ja;
            bool odpadl = g.miejsce > 1 || g.zycie <= 0;
            ikony[i].inicjaly.color = g.rozlaczony ? new Color(0.6f, 0.6f, 0.6f) : Color.white;
            ikony[i].ramka.color = odpadl ? new Color(0.3f, 0.3f, 0.3f) : g.klient == ja ? new Color(1f, 0.82f, 0.32f) : ogladam ? new Color(0.5f, 1f, 0.6f) : new Color(0.45f, 0.6f, 0.9f);
            float czesc = Mathf.Clamp01(g.zycie / (float)Mathf.Max(1, s.maksZycia.Value));
            ikony[i].pasek.rectTransform.anchorMax = new Vector2(czesc, 1f);
            ikony[i].pasek.color = Color.Lerp(new Color(0.9f, 0.3f, 0.25f), new Color(0.35f, 0.8f, 0.35f), czesc);
            if (RectTransformUtility.RectangleContainsScreenPoint(ikony[i].rt, mysz, null))
                nad = i;
        }
        // klik albo klawisz 1-4: podgląd planszy gracza; SPACJA - powrót do swojej
        if (nad >= 0 && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            s.ProsbaPodglad(s.gracze[nad].klient);
        Keyboard kb = Keyboard.current;
        if (kb != null && !MenuPauzy.Otwarte)
        {
            Key[] klawisze = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 };
            for (int k = 0; k < klawisze.Length && k < s.gracze.Count; k++)
                if (kb[klawisze[k]].wasPressedThisFrame)
                    s.ProsbaPodglad(s.gracze[k].klient);
            if (kb.spaceKey.wasPressedThisFrame && PodgladPlanszy.Aktywny)
                s.ZakonczPodglad();
        }
        podpowiedz.gameObject.SetActive(nad >= 0);
        if (nad >= 0)
        {
            GraczSieci g = s.gracze[nad];
            string seria = g.seria > 1 ? g.seria + " wygrane z rzędu" : g.seria < -1 ? (-g.seria) + " przegrane z rzędu" : "-";
            string walka = g.rywal.Length == 0 ? "" : "\nWalka: " + g.rywal + " - " + (g.wynik == 1 ? "<color=#A5D6A7>wygrana</color>" :
                g.wynik == 2 ? "remis" : g.wynik == 3 ? "<color=#FF8A80>przegrana</color>" : "trwa");
            podpowiedzTekst.text = "<b>" + g.nick + "</b>" + (g.klient == ja ? "  <color=#FFD54F>(ty)</color>" : "") +
                "\nŻycie: <color=#FF8A80><b>" + g.zycie + " / " + s.maksZycia.Value + "</b></color>\nPoziom: <b>" + g.poziom + "</b>   Złoto: <color=#FFD54F><b>" + g.zloto +
                "</b></color>\nSeria: " + seria + walka +
                (g.rozlaczony && g.miejsce == 0 ? "\n<color=#9E9E9E>rozłączony - gra duch</color>" :
                 g.miejsce > 1 ? "\n<color=#FF8A80>Odpadł - miejsce " + g.miejsce + "</color>" : g.miejsce == 1 ? "\n<color=#FFD54F>Prymus roku!</color>" :
                 g.klient != ja ? "\n<color=#9E9E9E>klik albo " + (nad + 1) + " - podgląd planszy</color>" : "");
            podpowiedz.anchoredPosition = new Vector2(812 + nad * Odstep, -100);
        }
    }

    Ikona NowaIkona(int i)
    {
        Ikona k = new Ikona();
        k.rt = new GameObject("Gracz_" + i, typeof(RectTransform)).GetComponent<RectTransform>();
        k.rt.SetParent(canvas, false);
        k.rt.anchorMin = k.rt.anchorMax = k.rt.pivot = new Vector2(0f, 1f);
        k.rt.anchoredPosition = new Vector2(840 + i * Odstep, -1);
        k.rt.sizeDelta = new Vector2(46, 46);
        k.ramka = Obraz(k.rt, "Ramka", PanelOpisuUI.Kolko, Color.white);
        Ustaw(k.ramka.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -1), new Vector2(34, 34));
        Image w = Obraz(k.ramka.rectTransform, "Ikona", PanelOpisuUI.Kolko, new Color(0.18f, 0.16f, 0.15f));
        w.rectTransform.anchorMin = Vector2.zero;
        w.rectTransform.anchorMax = Vector2.one;
        w.rectTransform.offsetMin = new Vector2(3, 3);
        w.rectTransform.offsetMax = new Vector2(-3, -3);
        k.inicjaly = Napis(w.rectTransform, 12);
        k.inicjaly.alignment = TextAnchor.MiddleCenter;
        k.inicjaly.fontStyle = FontStyle.Bold;
        k.inicjaly.rectTransform.anchorMin = Vector2.zero;
        k.inicjaly.rectTransform.anchorMax = Vector2.one;
        k.inicjaly.rectTransform.offsetMin = k.inicjaly.rectTransform.offsetMax = Vector2.zero;
        Image tlo = Obraz(k.rt, "Pasek_Tlo", PanelOpisuUI.Zaokraglony, new Color(0.2f, 0.17f, 0.15f));
        tlo.type = Image.Type.Sliced;
        tlo.pixelsPerUnitMultiplier = 6f;
        Ustaw(tlo.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 2), new Vector2(44, 7));
        k.pasek = Obraz(tlo.rectTransform, "Pasek", PanelOpisuUI.Zaokraglony, Color.green);
        k.pasek.type = Image.Type.Sliced;
        k.pasek.pixelsPerUnitMultiplier = 6f;
        k.pasek.rectTransform.anchorMin = Vector2.zero;
        k.pasek.rectTransform.anchorMax = Vector2.one;
        k.pasek.rectTransform.offsetMin = k.pasek.rectTransform.offsetMax = Vector2.zero;
        return k;
    }

    static void Ustaw(RectTransform rt, Vector2 kotwica, Vector2 poz, Vector2 rozmiar)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = kotwica;
        rt.anchoredPosition = poz;
        rt.sizeDelta = rozmiar;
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
        t.color = Color.white;
        t.supportRichText = true;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        Outline o = t.gameObject.AddComponent<Outline>();
        o.effectColor = new Color(0f, 0f, 0f, 0.75f);
        o.effectDistance = new Vector2(1.5f, -1.5f);
        return t;
    }
}
