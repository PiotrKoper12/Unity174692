using System.Collections.Generic;
using UnityEngine;

public enum RodzajPocisku { Kartka, ZloteX, Myszka, Komputer, Fala, Frisbee, Pendrive, Pieczatka, Plusik, Kula, Strzala, KulaArmatnia }

// Pocisk jednostki dystansowej: kartka, złote X, myszka, komputer, fala cięcia, frisbee, pendrive, pieczątka.
// Leci łukiem do celu i zadaje obrażenia jak doleci. Wygląd robiony w kodzie.
// Plusik (ult Pani z Dziekanatu) leci do sojusznika i zamiast ranić - leczy o 'obrazenia'.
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
            case RodzajPocisku.Plusik: predkosc = 7f; luk = 0.35f; break;
            case RodzajPocisku.Kula: predkosc = 30f; luk = 0f; break; // pistolet - szybko i prosto
            case RodzajPocisku.Strzala: predkosc = 18f; luk = 0.08f; break;
            case RodzajPocisku.KulaArmatnia: predkosc = 15f; luk = 0.1f; break; // wolno, wysokim łukiem - widać, że leci do swoich
        }
        p.czasLotu = Mathf.Max(0.15f, odl / predkosc);
        p.wysokoscLuku = odl * luk;
        if (rodzaj == RodzajPocisku.Plusik)
        {
            // wszystkie plusiki z jednego ulta dolatują w tej samej chwili, też ten do niej samej
            p.czasLotu = 0.8f;
            p.wysokoscLuku = Mathf.Max(1.2f, odl * luk);
        }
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

            case RodzajPocisku.Pendrive:
                // pendrive: granatowa obudowa, metalowy wtyk USB i zielona dioda
                Czesc("Obudowa", PrimitiveType.Cube, Vector3.zero, new Vector3(0.07f, 0.025f, 0.15f), Quaternion.identity, Mat(new Color(0.1f, 0.16f, 0.4f)));
                Czesc("Wtyk", PrimitiveType.Cube, new Vector3(0f, 0f, 0.1f), new Vector3(0.05f, 0.017f, 0.055f), Quaternion.identity, Mat(new Color(0.8f, 0.8f, 0.82f), null, 0.8f));
                Czesc("Dioda", PrimitiveType.Cube, new Vector3(0f, 0.014f, -0.05f), new Vector3(0.014f, 0.006f, 0.014f), Quaternion.identity,
                    Mat(new Color(0.2f, 1f, 0.3f), new Color(0.2f, 1f, 0.3f) * 2f));
                break;

            case RodzajPocisku.Pieczatka:
                // pieczątka: czerwona stopka, drewniana rączka z gałką
                Material drewno = Mat(new Color(0.45f, 0.27f, 0.12f));
                Czesc("Stopka", PrimitiveType.Cube, Vector3.zero, new Vector3(0.11f, 0.035f, 0.08f), Quaternion.identity, Mat(new Color(0.75f, 0.1f, 0.12f)));
                Czesc("Tusz", PrimitiveType.Cube, new Vector3(0f, -0.02f, 0f), new Vector3(0.1f, 0.006f, 0.07f), Quaternion.identity, Mat(new Color(0.1f, 0.15f, 0.55f)));
                Czesc("Raczka", PrimitiveType.Cylinder, new Vector3(0f, 0.065f, 0f), new Vector3(0.035f, 0.05f, 0.035f), Quaternion.identity, drewno);
                Czesc("Galka", PrimitiveType.Sphere, new Vector3(0f, 0.125f, 0f), new Vector3(0.06f, 0.06f, 0.06f), Quaternion.identity, drewno);
                break;

            case RodzajPocisku.Kula:
                // kula z pistoletu: mała, świecąca, wydłużona; przy lufie krótki błysk
                Color mosiadz = new Color(1f, 0.78f, 0.25f);
                Czesc("Kula", PrimitiveType.Capsule, Vector3.zero, new Vector3(0.04f, 0.07f, 0.04f), Quaternion.Euler(90f, 0f, 0f), Mat(mosiadz, mosiadz * 2.5f));
                Light blysk = new GameObject("Blysk_Lufy").AddComponent<Light>();
                blysk.transform.position = transform.position;
                blysk.type = LightType.Point;
                blysk.color = new Color(1f, 0.8f, 0.4f);
                blysk.range = 2.5f;
                blysk.intensity = 6f;
                Destroy(blysk.gameObject, 0.06f);
                break;

            case RodzajPocisku.Strzala:
                // drzewce, grot i czerwone lotki - wzdłuż osi Z (przód = grot)
                Material drzewce = Mat(new Color(0.55f, 0.38f, 0.2f));
                Czesc("Drzewce", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.018f, 0.3f, 0.018f), Quaternion.Euler(90f, 0f, 0f), drzewce);
                Czesc("Grot", PrimitiveType.Cube, new Vector3(0f, 0f, 0.31f), new Vector3(0.04f, 0.04f, 0.06f), Quaternion.Euler(0f, 0f, 45f), Mat(new Color(0.55f, 0.57f, 0.6f), null, 0.7f));
                Material lotki = Mat(new Color(0.85f, 0.15f, 0.12f));
                Czesc("Lotka_1", PrimitiveType.Cube, new Vector3(0f, 0f, -0.26f), new Vector3(0.005f, 0.06f, 0.09f), Quaternion.identity, lotki);
                Czesc("Lotka_2", PrimitiveType.Cube, new Vector3(0f, 0f, -0.26f), new Vector3(0.06f, 0.005f, 0.09f), Quaternion.identity, lotki);
                break;

            case RodzajPocisku.KulaArmatnia:
                // czarna żeliwna kula ze smugą dymu
                Czesc("Kula", PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.22f, Quaternion.identity, Mat(new Color(0.08f, 0.08f, 0.09f), null, 0.6f));
                TrailRenderer smuga = wyglad.gameObject.AddComponent<TrailRenderer>();
                smuga.time = 0.35f;
                smuga.startWidth = 0.22f;
                smuga.endWidth = 0.05f;
                smuga.sharedMaterial = Mat(new Color(0.6f, 0.6f, 0.62f));
                smuga.startColor = new Color(0.7f, 0.7f, 0.72f);
                smuga.endColor = new Color(0.5f, 0.5f, 0.52f);
                break;

            case RodzajPocisku.Plusik:
                // zielony plus, świeci
                Color ziel = new Color(0.25f, 1f, 0.35f);
                Material mp = Mat(ziel, ziel * 1.6f);
                Czesc("Plus_1", PrimitiveType.Cube, Vector3.zero, new Vector3(0.28f, 0.08f, 0.08f), Quaternion.identity, mp);
                Czesc("Plus_2", PrimitiveType.Cube, Vector3.zero, new Vector3(0.08f, 0.28f, 0.08f), Quaternion.identity, mp);
                Blask(ziel, 1.5f);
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
        Vector3 poprzednia = transform.position;
        Vector3 p = Vector3.Lerp(start, ostatniaPozycjaCelu, postep);
        p.y += Mathf.Sin(Mathf.Clamp01(postep) * Mathf.PI) * wysokoscLuku;
        transform.position = p;

        Vector3 kierunek = ostatniaPozycjaCelu - start;
        kierunek.y = 0;
        switch (rodzaj)
        {
            case RodzajPocisku.Kartka:
            case RodzajPocisku.Myszka:
            case RodzajPocisku.Pendrive:
            case RodzajPocisku.Pieczatka:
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
            case RodzajPocisku.Kula:
                if (kierunek.sqrMagnitude > 0.001f)
                    transform.rotation = Quaternion.LookRotation(kierunek);
                break;
            case RodzajPocisku.Strzala:
                // grotem w stronę lotu (z łukiem w górę i w dół)
                Vector3 lot = p - poprzednia;
                if (lot.sqrMagnitude > 0.000001f)
                    transform.rotation = Quaternion.LookRotation(lot);
                break;
            case RodzajPocisku.KulaArmatnia:
                if (kierunek.sqrMagnitude > 0.001f)
                    transform.rotation = Quaternion.LookRotation(kierunek);
                wyglad.Rotate(Vector3.right, 600f * Time.deltaTime, Space.Self);
                break;
            case RodzajPocisku.Plusik:
                // stoi pionowo i kręci się wokół pionu
                wyglad.Rotate(Vector3.up, 360f * Time.deltaTime, Space.World);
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
            if (cel != null && cel.Zyje && rodzaj == RodzajPocisku.Plusik)
                cel.Ulecz(obrazenia);
            else if (cel != null && cel.Zyje)
            {
                // ult zatrzymany osłoną - bez efektów po trafieniu
                if (cel.OtrzymajObrazenia(obrazenia, zrodlo, krytyk, specjalny) && poTrafieniu != null)
                    poTrafieniu(cel);
            }
            Destroy(gameObject);
        }
    }
}
