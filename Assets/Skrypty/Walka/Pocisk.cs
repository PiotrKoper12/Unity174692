using System.Collections.Generic;
using UnityEngine;

public enum RodzajPocisku { Kartka, ZloteX, Myszka, Komputer, Fala, Frisbee }

// Pocisk jednostki dystansowej: kartka, złote X, myszka, komputer, fala cięcia, frisbee.
// Leci łukiem do celu i zadaje obrażenia jak doleci. Wygląd robiony w kodzie.
public class Pocisk : MonoBehaviour
{
    static Dictionary<string, Material> materialy = new Dictionary<string, Material>();

    static readonly Color Zloto = new Color(1f, 0.68f, 0.05f);

    JednostkaBojowa zrodlo, cel;
    float obrazenia;
    bool krytyk, specjalny;
    System.Action<JednostkaBojowa> poTrafieniu;
    RodzajPocisku rodzaj;
    Vector3 start, ostatniaPozycjaCelu;
    float czasLotu, postep, wysokoscLuku;
    Transform wyglad;

    // poTrafieniu - dodatkowy efekt po dolocie (np. ogłuszenie), dostaje cel
    public static Pocisk Wystrzel(RodzajPocisku rodzaj, Vector3 skad, JednostkaBojowa zrodlo, JednostkaBojowa cel, float obrazenia, bool krytyk,
        bool specjalny, System.Action<JednostkaBojowa> poTrafieniu = null)
    {
        GameObject obiekt = new GameObject("Pocisk_" + rodzaj);
        Pocisk p = obiekt.AddComponent<Pocisk>();
        p.rodzaj = rodzaj;
        p.zrodlo = zrodlo;
        p.cel = cel;
        p.obrazenia = obrazenia;
        p.krytyk = krytyk;
        p.specjalny = specjalny;
        p.poTrafieniu = poTrafieniu;
        p.start = skad;
        p.ostatniaPozycjaCelu = cel.PunktCelowania;
        float odl = Vector3.Distance(skad, p.ostatniaPozycjaCelu);

        float predkosc = 14f, luk = 0.12f;
        switch (rodzaj)
        {
            case RodzajPocisku.ZloteX: luk = 0.06f; break;
            case RodzajPocisku.Komputer: predkosc = 9f; luk = 0.22f; break; // ciężki, leci wolniej i wyżej
            case RodzajPocisku.Fala: predkosc = 16f; luk = 0f; break;
            case RodzajPocisku.Frisbee: predkosc = 12f; luk = 0.05f; break;
        }
        p.czasLotu = Mathf.Max(0.15f, odl / predkosc);
        p.wysokoscLuku = odl * luk;
        obiekt.transform.position = skad;
        p.ZbudujWyglad();
        return p;
    }

    void ZbudujWyglad()
    {
        wyglad = new GameObject("Wyglad").transform;
        wyglad.SetParent(transform, false);
        switch (rodzaj)
        {
            case RodzajPocisku.Kartka:
                // kartka A4 w skali, trochę mniejsza
                Czesc("Kartka", PrimitiveType.Cube, Vector3.zero, new Vector3(0.19f, 0.004f, 0.27f), Quaternion.identity, Mat(new Color(0.97f, 0.97f, 0.94f)));
                break;

            case RodzajPocisku.ZloteX:
                Vector3 rozmiar = new Vector3(0.16f, 0.09f, 0.95f);
                Czesc("X_1", PrimitiveType.Cube, Vector3.zero, rozmiar, Quaternion.Euler(0, 45, 0), Mat(Zloto, Zloto * 0.7f, 0.6f));
                Czesc("X_2", PrimitiveType.Cube, Vector3.zero, rozmiar, Quaternion.Euler(0, -45, 0), Mat(Zloto, Zloto * 0.7f, 0.6f));
                Blask(Zloto, 3f);
                break;

            case RodzajPocisku.Myszka:
                // myszka komputerowa: korpus, dwa przyciski i kółko
                Material korpus = Mat(new Color(0.12f, 0.12f, 0.14f));
                Czesc("Korpus", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.09f, 0.05f, 0.13f), Quaternion.identity, korpus);
                Czesc("Przycisk_L", PrimitiveType.Cube, new Vector3(-0.022f, 0.02f, 0.035f), new Vector3(0.04f, 0.012f, 0.05f), Quaternion.identity, Mat(new Color(0.2f, 0.2f, 0.23f)));
                Czesc("Przycisk_P", PrimitiveType.Cube, new Vector3(0.022f, 0.02f, 0.035f), new Vector3(0.04f, 0.012f, 0.05f), Quaternion.identity, Mat(new Color(0.2f, 0.2f, 0.23f)));
                Czesc("Kolko", PrimitiveType.Cube, new Vector3(0f, 0.027f, 0.035f), new Vector3(0.008f, 0.012f, 0.02f), Quaternion.identity,
                    Mat(new Color(0.1f, 0.6f, 1f), new Color(0.1f, 0.6f, 1f)));
                break;

            case RodzajPocisku.Komputer:
                // monitor na nóżce - prosty, ale widać co to
                Material obudowa = Mat(new Color(0.08f, 0.08f, 0.09f));
                Color ekran = new Color(0.25f, 0.6f, 1f);
                Czesc("Obudowa", PrimitiveType.Cube, new Vector3(0f, 0.12f, 0f), new Vector3(0.6f, 0.4f, 0.06f), Quaternion.identity, obudowa);
                Czesc("Ekran", PrimitiveType.Cube, new Vector3(0f, 0.13f, -0.032f), new Vector3(0.54f, 0.32f, 0.01f), Quaternion.identity, Mat(ekran, ekran * 0.9f));
                Czesc("Ikona", PrimitiveType.Cube, new Vector3(0f, 0.13f, -0.038f), new Vector3(0.08f, 0.08f, 0.005f), Quaternion.Euler(0, 0, 45), Mat(Color.white, Color.white * 0.8f));
                Czesc("Noga", PrimitiveType.Cube, new Vector3(0f, -0.14f, 0.01f), new Vector3(0.06f, 0.14f, 0.04f), Quaternion.identity, obudowa);
                Czesc("Podstawa", PrimitiveType.Cube, new Vector3(0f, -0.21f, 0f), new Vector3(0.26f, 0.02f, 0.16f), Quaternion.identity, obudowa);
                Blask(ekran, 1.5f);
                break;

            case RodzajPocisku.Fala:
                // półksiężyc cięcia z kilku płaskich kawałków
                Color fala = specjalny ? Zloto : new Color(0.55f, 0.85f, 1f);
                Material mf = Mat(fala, fala * 1.2f);
                for (int i = -2; i <= 2; i++)
                {
                    float kat = i * 22f;
                    Vector3 poz = Quaternion.Euler(0, kat, 0) * new Vector3(0, 0, 0.25f) - new Vector3(0, 0, 0.2f);
                    Czesc("Fala_" + (i + 2), PrimitiveType.Cube, poz, new Vector3(0.12f, 0.03f, 0.05f) * (1f - Mathf.Abs(i) * 0.18f),
                        Quaternion.Euler(0, kat + 90f, 0), mf);
                }
                Blask(fala, 1.5f);
                break;

            case RodzajPocisku.Frisbee:
                Color dysk = specjalny ? Zloto : new Color(0.9f, 0.2f, 0.15f);
                Czesc("Dysk", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.3f, 0.015f, 0.3f), Quaternion.identity,
                    specjalny ? Mat(dysk, dysk * 0.7f, 0.6f) : Mat(dysk));
                Czesc("Srodek", PrimitiveType.Cylinder, new Vector3(0, 0.012f, 0), new Vector3(0.12f, 0.004f, 0.12f), Quaternion.identity, Mat(Color.white));
                if (specjalny)
                    Blask(dysk, 3f);
                break;
        }
    }

    void Blask(Color kolor, float sila)
    {
        Light blask = new GameObject("Blask").AddComponent<Light>();
        blask.transform.SetParent(wyglad, false);
        blask.type = LightType.Point;
        blask.color = kolor;
        blask.range = 3f;
        blask.intensity = sila;
    }

    void Czesc(string nazwa, PrimitiveType ksztalt, Vector3 pozycja, Vector3 skala, Quaternion obrot, Material m)
    {
        GameObject g = GameObject.CreatePrimitive(ksztalt);
        g.name = nazwa;
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(wyglad, false);
        g.transform.localPosition = pozycja;
        g.transform.localScale = skala;
        g.transform.localRotation = obrot;
        Renderer r = g.GetComponent<Renderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // materiały robione raz na kolor
    static Material Mat(Color kolor, Color? emisja = null, float metal = 0f)
    {
        string klucz = kolor + "|" + emisja + "|" + metal;
        Material m;
        if (materialy.TryGetValue(klucz, out m) && m != null)
            return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.name = "Pocisk";
        m.SetColor("_BaseColor", kolor);
        m.SetFloat("_Metallic", metal);
        m.SetFloat("_Smoothness", metal > 0 ? 0.7f : 0.35f);
        if (emisja.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emisja.Value);
        }
        materialy[klucz] = m;
        return m;
    }

    void Update()
    {
        if (cel != null && cel.Zyje)
            ostatniaPozycjaCelu = cel.PunktCelowania;

        postep += Time.deltaTime / czasLotu;
        Vector3 p = Vector3.Lerp(start, ostatniaPozycjaCelu, postep);
        p.y += Mathf.Sin(Mathf.Clamp01(postep) * Mathf.PI) * wysokoscLuku;
        transform.position = p;

        Vector3 kierunek = ostatniaPozycjaCelu - start;
        kierunek.y = 0;
        switch (rodzaj)
        {
            case RodzajPocisku.Kartka:
            case RodzajPocisku.Myszka:
                // koziołkuje w locie
                wyglad.Rotate(new Vector3(420f, 720f, 180f) * Time.deltaTime, Space.Self);
                break;
            case RodzajPocisku.Komputer:
                // leci ekranem do celu i powoli się przewraca
                if (kierunek.sqrMagnitude > 0.001f)
                    transform.rotation = Quaternion.LookRotation(-kierunek);
                wyglad.Rotate(Vector3.right, -260f * Time.deltaTime, Space.Self);
                break;
            case RodzajPocisku.Fala:
                if (kierunek.sqrMagnitude > 0.001f)
                    transform.rotation = Quaternion.LookRotation(kierunek);
                break;
            default:
                // złote X i frisbee lecą płasko i wirują
                if (kierunek.sqrMagnitude > 0.001f)
                    transform.rotation = Quaternion.LookRotation(kierunek);
                wyglad.Rotate(Vector3.up, 900f * Time.deltaTime, Space.Self);
                break;
        }

        if (postep >= 1f)
        {
            if (cel != null && cel.Zyje)
            {
                cel.OtrzymajObrazenia(obrazenia, zrodlo, krytyk, specjalny);
                if (poTrafieniu != null)
                    poTrafieniu(cel);
            }
            Destroy(gameObject);
        }
    }
}
