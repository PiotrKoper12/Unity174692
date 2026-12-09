using UnityEngine;

// Wyskakująca liczba obrażeń. Biała = zwykły, pomarańczowa = krytyk, złota i większa = złote X.
public class LiczbaObrazen : MonoBehaviour
{
    TextMesh tekst;
    float czas, zycie = 1f;
    Vector3 predkosc;
    Color kolor;

    public static void Pokaz(Vector3 pozycja, float obrazenia, bool krytyk, bool specjalny)
    {
        Color kolor;
        if (specjalny)
            kolor = new Color(1f, 0.82f, 0.15f);
        else if (krytyk)
            kolor = new Color(1f, 0.55f, 0.15f);
        else
            kolor = Color.white;
        Stworz(pozycja, Mathf.RoundToInt(obrazenia).ToString() + (krytyk ? "!" : ""), kolor, specjalny);
    }

    // zielone "+ile" przy leczeniu
    public static void PokazLeczenie(Vector3 pozycja, float ile)
    {
        Stworz(pozycja, "+" + Mathf.RoundToInt(ile), new Color(0.3f, 1f, 0.35f), true);
    }

    // okrzyk nad postacią (np. "Lejcie Go!" Michała): duży, czerwony, wisi dłużej
    public static void PokazOkrzyk(Vector3 pozycja, string napis)
    {
        LiczbaObrazen l = Stworz(pozycja, napis, new Color(1f, 0.25f, 0.15f), true);
        l.transform.position = pozycja;
        l.tekst.characterSize = 0.09f;
        l.predkosc = new Vector3(0, 0.9f, 0);
        l.zycie = 1.8f;
    }

    static LiczbaObrazen Stworz(Vector3 pozycja, string napis, Color kolor, bool duzy)
    {
        GameObject obiekt = new GameObject("Liczba_Obrazen");
        obiekt.transform.position = pozycja + new Vector3(Random.Range(-0.25f, 0.25f), 0, 0);
        LiczbaObrazen l = obiekt.AddComponent<LiczbaObrazen>();

        l.tekst = obiekt.AddComponent<TextMesh>();
        Font czcionka = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        l.tekst.font = czcionka;
        obiekt.GetComponent<MeshRenderer>().sharedMaterial = czcionka.material;
        l.tekst.text = napis;
        l.tekst.anchor = TextAnchor.MiddleCenter;
        l.tekst.alignment = TextAlignment.Center;
        l.tekst.fontSize = 64;
        l.tekst.characterSize = duzy ? 0.06f : 0.04f;
        l.tekst.fontStyle = FontStyle.Bold;
        l.kolor = kolor;
        l.tekst.color = kolor;
        l.predkosc = new Vector3(0, duzy ? 1.8f : 1.3f, 0);
        return l;
    }

    void LateUpdate()
    {
        czas += Time.deltaTime;
        transform.position += predkosc * Time.deltaTime;
        predkosc *= 0.96f;
        if (WidokWalki.Kamera != null)
            transform.rotation = WidokWalki.Kamera.transform.rotation;
        Color c = kolor;
        c.a = Mathf.Clamp01(1.6f - czas / zycie * 1.6f);
        tekst.color = c;
        if (czas > zycie)
            Destroy(gameObject);
    }
}
