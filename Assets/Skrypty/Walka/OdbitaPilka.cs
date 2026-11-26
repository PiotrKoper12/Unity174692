using UnityEngine;

// Piłka Szypułki po strzale: odbija się od trafionego, skacze po planszy (nie wpada pod podłogę),
// turla się, a na koniec maleje i znika.
public class OdbitaPilka : MonoBehaviour
{
    const float Grawitacja = 14f, Sprezystosc = 0.5f, Tarcie = 0.6f, Zycie = 1.6f;

    Vector3 predkosc;
    float podloga, promien, czas;
    Vector3 skala;

    public static void Odbij(Transform pilka, Vector3 predkosc, float podloga, float promien)
    {
        OdbitaPilka o = pilka.gameObject.AddComponent<OdbitaPilka>();
        o.predkosc = predkosc;
        o.podloga = podloga;
        o.promien = promien;
        o.skala = pilka.localScale;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        czas += dt;
        predkosc.y -= Grawitacja * dt;
        Vector3 p = transform.position + predkosc * dt;
        float dol = podloga + promien;
        if (p.y < dol)
        {
            // odbicie od planszy
            p.y = dol;
            predkosc.y = Mathf.Abs(predkosc.y) * Sprezystosc;
            predkosc.x *= Tarcie;
            predkosc.z *= Tarcie;
        }
        transform.position = p;
        // toczy się w stronę ruchu
        Vector3 poziomo = new Vector3(predkosc.x, 0f, predkosc.z);
        if (poziomo.sqrMagnitude > 0.0001f)
            transform.Rotate(Vector3.Cross(Vector3.up, poziomo.normalized), poziomo.magnitude / Mathf.Max(0.05f, promien) * Mathf.Rad2Deg * dt, Space.World);
        if (czas > Zycie - 0.3f)
            transform.localScale = skala * Mathf.Clamp01((Zycie - czas) / 0.3f);
        if (czas >= Zycie)
            Destroy(gameObject);
    }
}
