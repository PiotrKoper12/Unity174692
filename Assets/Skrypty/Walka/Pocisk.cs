using UnityEngine;

public enum RodzajPocisku { Kartka, ZloteX }

// Rzucona kartka (zwykły atak) albo złote "X" (atak specjalny).
// Leci łukiem do celu i zadaje obrażenia jak doleci. Wygląd robiony w kodzie.
public class Pocisk : MonoBehaviour
{
    static Material materialKartki, materialZlota;

    JednostkaBojowa zrodlo, cel;
    float obrazenia;
    bool krytyk;
    RodzajPocisku rodzaj;
    Vector3 start, ostatniaPozycjaCelu;
    float czasLotu, postep, wysokoscLuku;
    Transform wyglad;

    public static Pocisk Wystrzel(RodzajPocisku rodzaj, Vector3 skad, JednostkaBojowa zrodlo, JednostkaBojowa cel, float obrazenia, bool krytyk, float predkosc = 14f)
    {
        GameObject obiekt = new GameObject(rodzaj == RodzajPocisku.Kartka ? "Pocisk_Kartka" : "Pocisk_ZloteX");
        Pocisk p = obiekt.AddComponent<Pocisk>();
        p.rodzaj = rodzaj;
        p.zrodlo = zrodlo;
        p.cel = cel;
        p.obrazenia = obrazenia;
        p.krytyk = krytyk;
        p.start = skad;
        p.ostatniaPozycjaCelu = cel.PunktCelowania;
        float odl = Vector3.Distance(skad, p.ostatniaPozycjaCelu);
        p.czasLotu = Mathf.Max(0.15f, odl / predkosc);
        p.wysokoscLuku = rodzaj == RodzajPocisku.Kartka ? odl * 0.12f : odl * 0.06f;
        obiekt.transform.position = skad;
        p.ZbudujWyglad();
        return p;
    }

    void ZbudujWyglad()
    {
        wyglad = new GameObject("Wyglad").transform;
        wyglad.SetParent(transform, false);
        if (rodzaj == RodzajPocisku.Kartka)
        {
            // kartka A4 w skali, trochę mniejsza
            Czesc("Kartka", wyglad, new Vector3(0.19f, 0.004f, 0.27f), Quaternion.identity, MaterialKartki());
        }
        else
        {
            Vector3 rozmiar = new Vector3(0.16f, 0.09f, 0.95f);
            Czesc("X_1", wyglad, rozmiar, Quaternion.Euler(0, 45, 0), MaterialZlota());
            Czesc("X_2", wyglad, rozmiar, Quaternion.Euler(0, -45, 0), MaterialZlota());
            Light blask = new GameObject("Blask").AddComponent<Light>();
            blask.transform.SetParent(wyglad, false);
            blask.type = LightType.Point;
            blask.color = new Color(1f, 0.8f, 0.2f);
            blask.range = 3f;
            blask.intensity = 3f;
        }
    }

    static void Czesc(string nazwa, Transform rodzic, Vector3 skala, Quaternion obrot, Material m)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = nazwa;
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(rodzic, false);
        g.transform.localScale = skala;
        g.transform.localRotation = obrot;
        Renderer r = g.GetComponent<Renderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    static Material MaterialKartki()
    {
        if (materialKartki != null)
            return materialKartki;
        materialKartki = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        materialKartki.name = "Kartka";
        materialKartki.SetColor("_BaseColor", new Color(0.97f, 0.97f, 0.94f));
        materialKartki.SetFloat("_Smoothness", 0.2f);
        return materialKartki;
    }

    static Material MaterialZlota()
    {
        if (materialZlota != null)
            return materialZlota;
        Color zloto = new Color(1f, 0.68f, 0.05f);
        materialZlota = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        materialZlota.name = "ZloteX";
        materialZlota.SetColor("_BaseColor", zloto);
        materialZlota.SetFloat("_Metallic", 0.6f);
        materialZlota.SetFloat("_Smoothness", 0.7f);
        materialZlota.EnableKeyword("_EMISSION");
        materialZlota.SetColor("_EmissionColor", zloto * 0.7f);
        return materialZlota;
    }

    void Update()
    {
        if (cel != null && cel.Zyje)
            ostatniaPozycjaCelu = cel.PunktCelowania;

        postep += Time.deltaTime / czasLotu;
        Vector3 p = Vector3.Lerp(start, ostatniaPozycjaCelu, postep);
        p.y += Mathf.Sin(Mathf.Clamp01(postep) * Mathf.PI) * wysokoscLuku;
        transform.position = p;

        if (rodzaj == RodzajPocisku.Kartka)
        {
            // kartka koziołkuje w locie
            wyglad.Rotate(new Vector3(420f, 720f, 180f) * Time.deltaTime, Space.Self);
        }
        else
        {
            // złote X leci płasko i wiruje
            Vector3 kierunek = ostatniaPozycjaCelu - start;
            kierunek.y = 0;
            if (kierunek.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(kierunek);
            wyglad.Rotate(Vector3.up, 900f * Time.deltaTime, Space.Self);
        }

        if (postep >= 1f)
        {
            if (cel != null && cel.Zyje)
                cel.OtrzymajObrazenia(obrazenia, zrodlo, krytyk, rodzaj == RodzajPocisku.ZloteX);
            Destroy(gameObject);
        }
    }
}
