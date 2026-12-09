using UnityEngine;
using UnityEngine.UI;

// Ekran końca meczu sieciowego: odpadłem (miejsce 2-4) albo wygrałem (1. miejsce - prymus roku).
// Po odpadnięciu można oglądać dalej (pasek graczy, podgląd plansz) albo wyjść do menu; gdy mecz się
// skończy, ekran pokazuje zwycięzcę. Tworzony przez SiecMeczu.
public class EkranKoncaSieci : MonoBehaviour
{
    static readonly Color Zloty = new Color(1f, 0.82f, 0.32f);

    Font czcionka;
    RectTransform ekran;
    Text tytul, opis;
    GameObject guzikOgladaj, guzikMenu;
    int mojeMiejsce;

    void Awake()
    {
        czcionka = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        GameObject c = new GameObject("Koniec_Meczu_UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        c.transform.SetParent(transform, false);
        Canvas cv = c.GetComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay;
        cv.sortingOrder = 90;   // nad HUD-em i paskiem graczy, pod menu ESC
        CanvasScaler sk = c.GetComponent<CanvasScaler>();
        sk.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sk.referenceResolution = new Vector2(1920, 1080);
        sk.matchWidthOrHeight = 0.5f;

        Image zaslona = Obraz(c.transform, "Zaslona", null, new Color(0f, 0f, 0f, 0.72f));
        zaslona.raycastTarget = true;
        ekran = zaslona.rectTransform;
        ekran.anchorMin = Vector2.zero;
        ekran.anchorMax = Vector2.one;
        ekran.offsetMin = ekran.offsetMax = Vector2.zero;
        tytul = Napis(ekran, 96, Zloty);
        Umiesc(tytul.rectTransform, new Vector2(0, 170), new Vector2(1400, 130));
        opis = Napis(ekran, 30, Color.white);
        Umiesc(opis.rectTransform, new Vector2(0, 40), new Vector2(1400, 130));
        guzikOgladaj = Guzik("Oglądaj dalej", new Vector2(-180, -110), () => ekran.gameObject.SetActive(false));
        guzikMenu = Guzik("Menu główne", new Vector2(180, -110), DoMenu);
        ekran.gameObject.SetActive(false);

        WskaznikVR.DostosujCanvasDoVR(cv, 2.66f, 0.00169f, -0.05f, 6f);
    }

    // odpadłem (miejsce > 1) albo wygrałem (1)
    public void Pokaz(int miejsce, int graczy)
    {
        mojeMiejsce = miejsce;
        bool wygrana = miejsce == 1;
        tytul.text = wygrana ? "PRYMUS ROKU!" : "MIEJSCE " + miejsce;
        tytul.color = wygrana ? Zloty : miejsce == 2 ? new Color(0.85f, 0.88f, 0.95f) : new Color(1f, 0.55f, 0.4f);
        opis.text = wygrana ? "Wygrałeś mecz! Pokonałeś wszystkich rywali z roku."
            : "Odpadłeś z meczu - " + miejsce + ". miejsce na " + graczy + " graczy.\nMożesz oglądać dalej albo wrócić do menu.";
        UstawGuziki(!wygrana);
        ekran.gameObject.SetActive(true);
    }

    // mecz się skończył (ja odpadłem wcześniej) - kto wygrał
    public void Zwyciezca(string nick)
    {
        if (mojeMiejsce == 1)
            return;
        opis.text = "Mecz zakończony. Wygrał(a): <color=#FFD54F><b>" + nick + "</b></color>\nTwoje miejsce: " + mojeMiejsce + ".";
        UstawGuziki(false);
        ekran.gameObject.SetActive(true);
    }

    // sam "Menu główne" - na środku
    void UstawGuziki(bool ogladaj)
    {
        guzikOgladaj.SetActive(ogladaj);
        ((RectTransform)guzikMenu.transform).anchoredPosition = new Vector2(ogladaj ? 180 : 0, -110);
    }

    // utracone połączenie z gospodarzem
    public void Rozlaczono()
    {
        mojeMiejsce = 0;
        tytul.text = "ROZŁĄCZONO";
        tytul.color = new Color(1f, 0.55f, 0.4f);
        opis.text = "Połączenie z gospodarzem zostało zerwane - mecz przerwany.";
        UstawGuziki(false);
        ekran.gameObject.SetActive(true);
    }

    void DoMenu()
    {
        PolaczenieSieciowe.WyjdzDoMenu();
    }

    GameObject Guzik(string tekst, Vector2 poz, UnityEngine.Events.UnityAction klik)
    {
        Image im = Obraz(ekran, "Przycisk_" + tekst, PanelOpisuUI.Zaokraglony, new Color(0.45f, 0.29f, 0.21f));
        im.type = Image.Type.Sliced;
        im.raycastTarget = true;
        Umiesc(im.rectTransform, poz, new Vector2(320, 72));
        Button b = im.gameObject.AddComponent<Button>();
        ColorBlock cb = b.colors;
        cb.highlightedColor = new Color(1.25f, 1.2f, 1.1f);
        b.colors = cb;
        b.onClick.AddListener(klik);
        Text t = Napis(im.rectTransform, 30, Color.white);
        t.text = tekst;
        t.rectTransform.anchorMin = Vector2.zero;
        t.rectTransform.anchorMax = Vector2.one;
        t.rectTransform.offsetMin = t.rectTransform.offsetMax = Vector2.zero;
        return im.gameObject;
    }

    static void Umiesc(RectTransform rt, Vector2 poz, Vector2 rozmiar)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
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

    Text Napis(Transform rodzic, int rozmiar, Color kolor)
    {
        Text t = new GameObject("Napis", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        t.rectTransform.SetParent(rodzic, false);
        t.font = czcionka;
        t.fontSize = rozmiar;
        t.fontStyle = FontStyle.Bold;
        t.color = kolor;
        t.alignment = TextAnchor.MiddleCenter;
        t.supportRichText = true;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        Outline o = t.gameObject.AddComponent<Outline>();
        o.effectColor = new Color(0f, 0f, 0f, 0.8f);
        o.effectDistance = new Vector2(2f, -2f);
        return t;
    }
}
