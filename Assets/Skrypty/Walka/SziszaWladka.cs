using UnityEngine;

// Szisza Władka: cały czas lewituje za jego plecami i lekko się buja.
// Na ult (zdarzenie "Ult") podlatuje do twarzy, Władek bierze bucha (strużka dymu do ust),
// a potem szisza wraca za plecy - chmurę wydmuchuje JednostkaBojowa.Buch.
[RequireComponent(typeof(JednostkaBojowa))]
public class SziszaWladka : MonoBehaviour
{
    public GameObject model;
    [Tooltip("Skala sziszy (model ma ok. 1,5 m)")]
    public float skala = 0.55f;
    [Tooltip("Gdzie wisi względem postaci: x w prawo, y w górę, z do przodu (w metrach)")]
    public Vector3 zaPlecami = new Vector3(0.25f, 0.8f, -0.45f);
    public float bujanie = 0.06f;

    const float Dolot = 0.3f, Wdech = 0.9f;   // jak w JednostkaBojowa.Buch

    Transform uchwyt, glowa;
    float wysokosc;          // wysokość sziszy po przeskalowaniu
    float ultOd = -10f, ultCzas;
    bool strumien;
    Vector3 pozycja;

    void Awake()
    {
        Animator an = GetComponentInChildren<Animator>();
        if (an != null && an.isHuman)
            glowa = an.GetBoneTransform(HumanBodyBones.Head);
        if (model == null)
        {
            enabled = false;
            return;
        }
        uchwyt = new GameObject("Szisza").transform;
        uchwyt.SetParent(transform, false);
        uchwyt.localScale = Vector3.one * skala;
        Transform m = Instantiate(model, uchwyt).transform;
        // środek bryły w środku uchwytu (punkt zaczepienia w FBX może być gdzie indziej)
        Renderer[] rendery = m.GetComponentsInChildren<Renderer>();
        if (rendery.Length > 0)
        {
            Bounds b = rendery[0].bounds;
            foreach (Renderer r in rendery)
                b.Encapsulate(r.bounds);
            m.localPosition -= uchwyt.InverseTransformPoint(b.center);
            wysokosc = b.size.y;
        }
        foreach (Collider c in m.GetComponentsInChildren<Collider>())
            Destroy(c);
        pozycja = Spoczynek();
    }

    void OnEnable() { GetComponent<JednostkaBojowa>().Animacja += NaZdarzenie; }
    void OnDisable() { GetComponent<JednostkaBojowa>().Animacja -= NaZdarzenie; }

    void NaZdarzenie(string nazwa, float czas)
    {
        if (nazwa == "Ult")
        {
            ultOd = Time.time;
            ultCzas = Mathf.Max(Wdech + 0.3f, czas);
            strumien = false;
        }
        else if (nazwa == "Reset")
            ultOd = -10f;
    }

    Vector3 Spoczynek()
    {
        float t = Time.time;
        Vector3 p = transform.TransformPoint(zaPlecami);
        return p + Vector3.up * Mathf.Sin(t * 1.7f) * bujanie;
    }

    // przy twarzy, z boku, góra sziszy na wysokości ust
    Vector3 PrzyTwarzy()
    {
        Vector3 usta = Usta();
        return usta + transform.right * 0.32f + transform.forward * 0.12f + Vector3.down * wysokosc * 0.42f;
    }

    Vector3 Usta()
    {
        Vector3 g = glowa != null ? glowa.position : transform.position + Vector3.up * 1.4f;
        return g + transform.forward * 0.15f;
    }

    void LateUpdate()
    {
        if (uchwyt == null)
            return;
        float t = Time.time - ultOd;
        Vector3 cel;
        if (t >= 0f && t < ultCzas)
        {
            // dolot, buch, powrót
            float doTwarzy = t < Dolot ? Mathf.SmoothStep(0f, 1f, t / Dolot)
                : t < Wdech ? 1f
                : 1f - Mathf.SmoothStep(0f, 1f, (t - Wdech) / Mathf.Max(0.1f, ultCzas - Wdech));
            cel = Vector3.Lerp(Spoczynek(), PrzyTwarzy(), doTwarzy);
            if (!strumien && t >= Dolot)
            {
                strumien = true;
                EfektDymu.Strumien(PrzyTwarzy() + Vector3.up * wysokosc * 0.5f, Usta(), Wdech - Dolot);
            }
        }
        else
            cel = Spoczynek();

        // płynnie dogania punkt (przy chodzie i obrotach nie skacze)
        pozycja = Vector3.Lerp(pozycja, cel, 1f - Mathf.Exp(-Time.deltaTime * 10f));
        uchwyt.position = pozycja;
        float kolysanie = Mathf.Sin(Time.time * 1.3f) * 6f;
        uchwyt.rotation = Quaternion.Euler(kolysanie, transform.eulerAngles.y + Time.time * 20f, 0f);
    }
}
