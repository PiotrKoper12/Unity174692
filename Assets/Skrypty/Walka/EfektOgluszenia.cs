using UnityEngine;

// Gwiazdki krążące nad głową ogłuszonej jednostki. Tworzy i usuwa je JednostkaBojowa.
public class EfektOgluszenia : MonoBehaviour
{
    const int LiczbaGwiazdek = 3;
    const float Promien = 0.28f;
    static Material material;

    JednostkaBojowa jednostka;
    Transform[] gwiazdki = new Transform[LiczbaGwiazdek];

    public static EfektOgluszenia Stworz(JednostkaBojowa j)
    {
        GameObject obiekt = new GameObject("Ogluszenie_" + j.name);
        EfektOgluszenia e = obiekt.AddComponent<EfektOgluszenia>();
        e.jednostka = j;
        if (material == null)
        {
            Color zolty = new Color(1f, 0.85f, 0.1f);
            material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.name = "Gwiazdka";
            material.SetColor("_BaseColor", zolty);
        }
        for (int i = 0; i < LiczbaGwiazdek; i++)
        {
            // gwiazdka = dwa skrzyżowane kwadraciki
            Transform g = new GameObject("Gwiazdka_" + i).transform;
            g.SetParent(obiekt.transform, false);
            for (int k = 0; k < 2; k++)
            {
                GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(c.GetComponent<Collider>());
                c.transform.SetParent(g, false);
                c.transform.localScale = Vector3.one * 0.09f;
                c.transform.localRotation = Quaternion.Euler(0, 0, k * 45f);
                Renderer r = c.GetComponent<Renderer>();
                r.sharedMaterial = material;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            e.gwiazdki[i] = g;
        }
        e.LateUpdate();
        return e;
    }

    void LateUpdate()
    {
        if (jednostka == null)
        {
            Destroy(gameObject);
            return;
        }
        transform.position = jednostka.transform.position + Vector3.up * (jednostka.wysokoscPaska - 0.25f);
        float kat = Time.time * 300f;
        for (int i = 0; i < LiczbaGwiazdek; i++)
        {
            float a = (kat + i * 360f / LiczbaGwiazdek) * Mathf.Deg2Rad;
            gwiazdki[i].localPosition = new Vector3(Mathf.Cos(a) * Promien, Mathf.Sin(a * 2f) * 0.04f, Mathf.Sin(a) * Promien);
            gwiazdki[i].localRotation = Quaternion.Euler(0, 0, kat * 2f);
        }
    }
}
