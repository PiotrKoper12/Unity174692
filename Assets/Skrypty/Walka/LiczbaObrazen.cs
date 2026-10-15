using UnityEngine;

// Wyskakująca liczba obrażeń. Biała = zwykły, pomarańczowa = krytyk, złota i większa = złote X.
public class LiczbaObrazen : MonoBehaviour
{
    TextMesh tekst;
    float czas;
    Vector3 predkosc;
    Color kolor;

    public static void Pokaz(Vector3 pozycja, float obrazenia, bool krytyk, bool specjalny)
    {
        GameObject obiekt = new GameObject("Liczba_Obrazen");
        obiekt.transform.position = pozycja + new Vector3(Random.Range(-0.25f, 0.25f), 0, 0);
        LiczbaObrazen l = obiekt.AddComponent<LiczbaObrazen>();

        l.tekst = obiekt.AddComponent<TextMesh>();
        Font czcionka = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        l.tekst.font = czcionka;
        obiekt.GetComponent<MeshRenderer>().sharedMaterial = czcionka.material;
        l.tekst.text = Mathf.RoundToInt(obrazenia).ToString() + (krytyk ? "!" : "");
        l.tekst.anchor = TextAnchor.MiddleCenter;
        l.tekst.alignment = TextAlignment.Center;
        l.tekst.fontSize = 64;
        l.tekst.characterSize = specjalny ? 0.06f : 0.04f;
        l.tekst.fontStyle = FontStyle.Bold;

        if (specjalny)
            l.kolor = new Color(1f, 0.82f, 0.15f);
        else if (krytyk)
            l.kolor = new Color(1f, 0.55f, 0.15f);
        else
            l.kolor = Color.white;
        l.tekst.color = l.kolor;
        l.predkosc = new Vector3(0, specjalny ? 1.8f : 1.3f, 0);
    }

    void LateUpdate()
    {
        czas += Time.deltaTime;
        transform.position += predkosc * Time.deltaTime;
        predkosc *= 0.96f;
        if (Camera.main != null)
            transform.rotation = Camera.main.transform.rotation;
        Color c = kolor;
        c.a = Mathf.Clamp01(1.6f - czas * 1.6f);
        tekst.color = c;
        if (czas > 1f)
            Destroy(gameObject);
    }
}
