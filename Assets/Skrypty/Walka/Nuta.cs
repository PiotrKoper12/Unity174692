using UnityEngine;

// Pojedyncza nutka lecąca w górę przy grze na akordeonie
public class Nuta : MonoBehaviour
{
    static readonly string[] Znaki = { "♪", "♫" };
    static readonly Color[] Kolory = { new Color(1f, 0.85f, 0.2f), new Color(0.4f, 0.85f, 1f), new Color(1f, 0.45f, 0.6f) };
    TextMesh tekst;
    Vector3 predkosc;
    float czas;

    public static void Wypusc(Vector3 pozycja, Vector3 przod)
    {
        GameObject g = new GameObject("Nuta");
        g.transform.position = pozycja + new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(0f, 0.15f), Random.Range(-0.1f, 0.1f));
        Nuta n = g.AddComponent<Nuta>();
        n.tekst = g.AddComponent<TextMesh>();
        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        n.tekst.font = f;
        g.GetComponent<MeshRenderer>().sharedMaterial = f.material;
        n.tekst.text = Znaki[Random.Range(0, Znaki.Length)];
        n.tekst.fontSize = 64;
        n.tekst.characterSize = 0.05f;
        n.tekst.anchor = TextAnchor.MiddleCenter;
        n.tekst.color = Kolory[Random.Range(0, Kolory.Length)];
        n.predkosc = Vector3.up * Random.Range(0.8f, 1.3f) + przod * 0.3f + Random.insideUnitSphere * 0.25f;
    }

    void LateUpdate()
    {
        czas += Time.deltaTime;
        transform.position += predkosc * Time.deltaTime;
        transform.position += Vector3.right * Mathf.Sin(czas * 6f) * 0.004f;
        if (WidokWalki.Kamera != null)
            transform.rotation = WidokWalki.Kamera.transform.rotation;
        Color c = tekst.color;
        c.a = Mathf.Clamp01(1.4f - czas);
        tekst.color = c;
        if (czas > 1.4f)
            Destroy(gameObject);
    }
}
