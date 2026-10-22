using UnityEngine;

// Pasek nad jednostką jak w TFT: zdrowie (zielone nasze, czerwone wrogów)
// i cienki niebieski pasek postępu do ataku specjalnego. Zawsze patrzy w kamerę.
public class PasekZdrowia : MonoBehaviour
{
    const float Szerokosc = 1.1f, WysokoscHP = 0.13f, WysokoscMany = 0.05f;
    static Material matTlo, matGracz, matWrog, matMana, matTarcza;

    JednostkaBojowa jednostka;
    Transform zdrowie, mana, tarcza;
    Camera kamera;

    public static PasekZdrowia Stworz(JednostkaBojowa j)
    {
        GameObject obiekt = new GameObject("Pasek_Zdrowia_" + j.name);
        PasekZdrowia p = obiekt.AddComponent<PasekZdrowia>();
        p.jednostka = j;
        p.Zbuduj();
        return p;
    }

    void Zbuduj()
    {
        bool nasz = jednostka.Druzyna == Strona.Gracz;
        Kwadrat("Tlo", new Vector3(Szerokosc + 0.06f, WysokoscHP + WysokoscMany + 0.09f, 1f), new Vector3(0, -0.02f, 0.002f),
            Material(ref matTlo, new Color(0.05f, 0.05f, 0.06f)));
        zdrowie = Kwadrat("Zdrowie", new Vector3(Szerokosc, WysokoscHP, 1f), new Vector3(0, 0.03f, 0f),
            nasz ? Material(ref matGracz, new Color(0.2f, 0.85f, 0.25f)) : Material(ref matWrog, new Color(0.9f, 0.2f, 0.2f)));
        // tarcza: biały kawałek doklejony za zdrowiem
        tarcza = Kwadrat("Tarcza", new Vector3(0f, WysokoscHP, 1f), new Vector3(0, 0.03f, -0.001f),
            Material(ref matTarcza, new Color(0.95f, 0.95f, 0.95f)));
        mana = Kwadrat("Mana", new Vector3(Szerokosc, WysokoscMany, 1f), new Vector3(0, -0.075f, 0f),
            Material(ref matMana, new Color(0.25f, 0.55f, 1f)));
        kamera = Camera.main;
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
        zapamietany = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        zapamietany.name = "Pasek";
        zapamietany.SetColor("_BaseColor", kolor);
        return zapamietany;
    }

    static void Wypelnij(Transform pasek, float ile)
    {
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
        foreach (Transform c in transform)
            c.gameObject.SetActive(widoczny);
        if (!widoczny)
            return;

        transform.position = jednostka.transform.position + Vector3.up * jednostka.wysokoscPaska;
        if (kamera == null)
            kamera = Camera.main;
        if (kamera != null)
            transform.rotation = kamera.transform.rotation;
        float maks = jednostka.statystyki.zdrowie;
        // jak zdrowie + tarcza nie mieści się w pasku, wszystko się ściska
        float skala = Mathf.Min(1f, maks / Mathf.Max(1f, jednostka.Zdrowie + jednostka.Tarcza));
        float hp = jednostka.Zdrowie / maks * skala;
        Wypelnij(zdrowie, hp);
        WypelnijTarcze(hp, jednostka.Tarcza / maks * skala);
        Wypelnij(mana, jednostka.PostepSpecjalnego);
    }

    void WypelnijTarcze(float od, float ile)
    {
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
