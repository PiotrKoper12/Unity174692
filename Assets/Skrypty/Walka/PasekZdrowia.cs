using UnityEngine;

// Pasek nad jednostką jak w TFT: zdrowie (zielone nasze, czerwone wrogów)
// i cienki niebieski pasek postępu do ataku specjalnego. Zawsze patrzy w kamerę.
public class PasekZdrowia : MonoBehaviour
{
    const float Szerokosc = 1.1f, WysokoscHP = 0.13f, WysokoscMany = 0.05f;
    static Material matTlo, matGracz, matWrog, matMana, matTarcza;

    JednostkaBojowa jednostka;
    Transform zdrowie, mana, tarcza;
    Transform[] gwiazdki = new Transform[3];
    Renderer tloPaska;
    static Material matTloZlote;
    readonly Renderer[] ikonyPrzedmiotow = new Renderer[Przedmioty.MaksNaJednostce];
    static readonly System.Collections.Generic.Dictionary<Sprite, Material> matPrzedmiotow = new System.Collections.Generic.Dictionary<Sprite, Material>();
    Transform tabliczka;   // wywołany do tablicy (Czereśnia): mała tablica nad paskiem
    static Material matRamka, matTablica, matKreda;
    int pokazaneGwiazdki = -1;
    static Material matBraz, matSrebro, matZloto;
    Camera kamera;

    public static PasekZdrowia Stworz(JednostkaBojowa j)
    {
        GameObject obiekt = new GameObject("Pasek_Zdrowia_" + j.name);
        PasekZdrowia p = obiekt.AddComponent<PasekZdrowia>();
        p.jednostka = j;
        p.Zbuduj();
        return p;
    }

    // moja jednostka: strona jak moja w walce, a moja ławka zawsze (u gościa walki sieciowej moja drużyna ma stronę
    // Przeciwnik, ale kupieni w trakcie walki stoją na ławce jako Gracz)
    bool Nasz()
    {
        if (jednostka.Druzyna == Walka.MojaStrona)
            return true;
        Pole p = jednostka.Jednostka != null ? jednostka.Jednostka.Pole : null;
        return jednostka.Druzyna == Strona.Gracz && p != null && p.NaLawce;
    }

    bool pokazanyNasz;
    Renderer rendererZdrowia;

    // kolor zdrowia zgodny z tym, czyja jest jednostka teraz (zmienia się np. po walce ze zdjęć)
    void OdswiezKolor()
    {
        bool nasz = Nasz();
        if (nasz == pokazanyNasz || rendererZdrowia == null)
            return;
        pokazanyNasz = nasz;
        rendererZdrowia.sharedMaterial = nasz ? Material(ref matGracz, new Color(0.2f, 0.85f, 0.25f)) : Material(ref matWrog, new Color(0.9f, 0.2f, 0.2f));
    }

    void Zbuduj()
    {
        bool nasz = Nasz();
        pokazanyNasz = nasz;
        // bez ulta (np. robot Spot) - sam pasek zdrowia, bez many
        bool zMana = jednostka.statystyki.maAtakSpecjalny;
        if (zMana)
            tloPaska = Kwadrat("Tlo", new Vector3(Szerokosc + 0.06f, WysokoscHP + WysokoscMany + 0.09f, 1f), new Vector3(0, -0.02f, 0.002f),
                Material(ref matTlo, new Color(0.05f, 0.05f, 0.06f))).GetComponent<Renderer>();
        else
            tloPaska = Kwadrat("Tlo", new Vector3(Szerokosc + 0.06f, WysokoscHP + 0.06f, 1f), new Vector3(0, 0.03f, 0.002f),
                Material(ref matTlo, new Color(0.05f, 0.05f, 0.06f))).GetComponent<Renderer>();
        zdrowie = Kwadrat("Zdrowie", new Vector3(Szerokosc, WysokoscHP, 1f), new Vector3(0, 0.03f, 0f),
            nasz ? Material(ref matGracz, new Color(0.2f, 0.85f, 0.25f)) : Material(ref matWrog, new Color(0.9f, 0.2f, 0.2f)));
        rendererZdrowia = zdrowie.GetComponent<Renderer>();
        // tarcza: biały kawałek doklejony za zdrowiem
        tarcza = Kwadrat("Tarcza", new Vector3(0f, WysokoscHP, 1f), new Vector3(0, 0.03f, -0.001f),
            Material(ref matTarcza, new Color(0.95f, 0.95f, 0.95f)));
        if (zMana)
            mana = Kwadrat("Mana", new Vector3(Szerokosc, WysokoscMany, 1f), new Vector3(0, -0.075f, 0f),
                Material(ref matMana, new Color(0.25f, 0.55f, 1f)));
        // gwiazdki nad paskiem: romby (brąz / srebro / złoto)
        for (int i = 0; i < 3; i++)
        {
            gwiazdki[i] = Kwadrat("Gwiazdka_" + i, new Vector3(0.1f, 0.1f, 1f), new Vector3(0f, 0.2f, 0f), null);
            gwiazdki[i].localRotation = Quaternion.Euler(0f, 0f, 45f);
        }
        for (int i = 0; i < ikonyPrzedmiotow.Length; i++)
            ikonyPrzedmiotow[i] = Kwadrat("Przedmiot_" + i, new Vector3(0.24f, 0.24f, 1f), new Vector3(0f, -0.25f, 0f), null).GetComponent<Renderer>();
        tabliczka = new GameObject("Tabliczka").transform;
        tabliczka.SetParent(transform, false);
        tabliczka.localPosition = new Vector3(0f, 0.36f, 0f);
        Kwadrat("Ramka", new Vector3(0.3f, 0.22f, 1f), new Vector3(0f, 0.36f, 0.002f), Material(ref matRamka, new Color(0.45f, 0.26f, 0.1f))).SetParent(tabliczka, true);
        Kwadrat("Plyta", new Vector3(0.24f, 0.16f, 1f), new Vector3(0f, 0.36f, 0.001f), Material(ref matTablica, new Color(0.1f, 0.3f, 0.18f))).SetParent(tabliczka, true);
        Kwadrat("Kreska1", new Vector3(0.14f, 0.022f, 1f), new Vector3(-0.01f, 0.39f, 0f), Material(ref matKreda, new Color(0.95f, 0.95f, 0.9f))).SetParent(tabliczka, true);
        Kwadrat("Kreska2", new Vector3(0.09f, 0.022f, 1f), new Vector3(-0.035f, 0.335f, 0f), Material(ref matKreda, new Color(0.95f, 0.95f, 0.9f))).SetParent(tabliczka, true);
        kamera = Camera.main;
    }

    void UstawGwiazdki(int ile)
    {
        pokazaneGwiazdki = ile;
        bool pokaz = !jednostka.przywolany && !jednostka.celTreningowy;
        Material m = ile >= 3 ? Material(ref matZloto, new Color(1f, 0.8f, 0.15f))
            : ile == 2 ? Material(ref matSrebro, new Color(0.85f, 0.88f, 0.95f))
            : Material(ref matBraz, new Color(0.78f, 0.5f, 0.25f));
        for (int i = 0; i < 3; i++)
        {
            bool jest = pokaz && i < ile;
            gwiazdki[i].gameObject.SetActive(jest);
            if (!jest)
                continue;
            gwiazdki[i].GetComponent<Renderer>().sharedMaterial = m;
            gwiazdki[i].localPosition = new Vector3((i - (ile - 1) * 0.5f) * 0.16f, 0.2f, 0f);
        }
    }

    Transform Kwadrat(string nazwa, Vector3 skala, Vector3 pozycja, Material m)
    {
        GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = nazwa;
        Destroy(q.GetComponent<Collider>());
        q.transform.SetParent(transform, false);
        q.transform.localScale = skala;
        q.transform.localPosition = pozycja;
        Renderer r = q.GetComponent<Renderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return q.transform;
    }

    static Material Material(ref Material zapamietany, Color kolor)
    {
        if (zapamietany != null)
            return zapamietany;
        zapamietany = Shadery.Material("Universal Render Pipeline/Unlit");
        zapamietany.name = "Pasek";
        zapamietany.SetColor("_BaseColor", kolor);
        zapamietany.color = kolor;
        return zapamietany;
    }

    static void Wypelnij(Transform pasek, float ile)
    {
        if (pasek == null)
            return;
        ile = Mathf.Clamp01(ile);
        Vector3 s = pasek.localScale;
        s.x = Szerokosc * ile;
        pasek.localScale = s;
        Vector3 p = pasek.localPosition;
        p.x = -Szerokosc * (1f - ile) * 0.5f;
        pasek.localPosition = p;
        pasek.gameObject.SetActive(ile > 0.001f);
    }

    void LateUpdate()
    {
        if (jednostka == null)
        {
            Destroy(gameObject);
            return;
        }
        bool widoczny = jednostka.Zyje && jednostka.gameObject.activeInHierarchy;
        OdswiezKolor();
        foreach (Transform c in transform)
            c.gameObject.SetActive(widoczny);
        if (!widoczny)
            return;

        transform.position = jednostka.transform.position + Vector3.up * jednostka.wysokoscPaska;
        Camera k = WidokWalki.Kamera;   // u gościa walki sieciowej - kamera obróconego obrazu
        if (k != null)
            transform.rotation = k.transform.rotation;
        float maks = jednostka.statystyki.zdrowie;
        // jak zdrowie + tarcza nie mieści się w pasku, wszystko się ściska
        float skala = Mathf.Min(1f, maks / Mathf.Max(1f, jednostka.Zdrowie + jednostka.Tarcza));
        float hp = jednostka.Zdrowie / maks * skala;
        Wypelnij(zdrowie, hp);
        WypelnijTarcze(hp, jednostka.Tarcza / maks * skala);
        if (mana != null)
            Wypelnij(mana, jednostka.PostepSpecjalnego);
        // co klatkę, bo wyżej wszystkie części pasków są włączane na nowo
        UstawGwiazdki(jednostka.Gwiazdki);
        if (tabliczka != null)
            tabliczka.gameObject.SetActive(jednostka.Sprowokowany);
        UstawPrzedmioty();
        // wzmocniona obrona - złota ramka paska
        if (tloPaska != null)
            tloPaska.sharedMaterial = jednostka.Wzmocniony ? Material(ref matTloZlote, new Color(1f, 0.78f, 0.15f)) : Material(ref matTlo, new Color(0.05f, 0.05f, 0.06f));
    }

    // pod paskiem: ikony noszonych składników, wyśrodkowane
    void UstawPrzedmioty()
    {
        int n = jednostka.przedmioty.Count;
        for (int i = 0; i < ikonyPrzedmiotow.Length; i++)
        {
            Material m = i < n ? MaterialPrzedmiotu(jednostka.przedmioty[i]) : null;
            ikonyPrzedmiotow[i].gameObject.SetActive(m != null);
            if (m == null)
                continue;
            ikonyPrzedmiotow[i].sharedMaterial = m;
            ikonyPrzedmiotow[i].transform.localPosition = new Vector3((i - (n - 1) * 0.5f) * 0.27f, -0.25f, 0f);
        }
    }

    static Material MaterialPrzedmiotu(Przedmiot s)
    {
        Sprite sp = Przedmioty.Ikona(s);
        if (sp == null)
            return null;
        Material m;
        if (matPrzedmiotow.TryGetValue(sp, out m) && m != null)
            return m;
        m = Shadery.Material("Universal Render Pipeline/Unlit");
        m.name = "Przedmiot_" + sp.name;
        m.SetTexture("_BaseMap", sp.texture);
        m.mainTexture = sp.texture;
        m.SetColor("_BaseColor", Color.white);
        m.color = Color.white;
        // przezroczyste rogi grafiki
        m.SetFloat("_AlphaClip", 1f);
        m.SetFloat("_Cutoff", 0.5f);
        m.EnableKeyword("_ALPHATEST_ON");
        matPrzedmiotow[sp] = m;
        return m;
    }

    void WypelnijTarcze(float od, float ile)
    {
        if (tarcza == null)
            return;
        ile = Mathf.Clamp(ile, 0f, 1f - od);
        Vector3 s = tarcza.localScale;
        s.x = Szerokosc * ile;
        tarcza.localScale = s;
        Vector3 p = tarcza.localPosition;
        p.x = -Szerokosc * 0.5f + Szerokosc * (od + ile * 0.5f);
        tarcza.localPosition = p;
        tarcza.gameObject.SetActive(ile > 0.001f);
    }
}
