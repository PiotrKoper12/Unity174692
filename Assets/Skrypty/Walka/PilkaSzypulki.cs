using UnityEngine;

// Piłka Szypułki do ulta: model piłki i jej rozmiar. Ult (JednostkaBojowa.Strzal) tworzy piłkę,
// trzyma ją w rękach, kładzie przed sobą i kopie w wroga.
[RequireComponent(typeof(JednostkaBojowa))]
public class PilkaSzypulki : MonoBehaviour
{
    public GameObject model;
    [Tooltip("Średnica piłki w metrach")]
    public float srednica = 0.4f;

    // nowa piłka w świecie, środek bryły w punkcie obiektu
    public Transform Stworz()
    {
        if (model == null)
            return null;
        Transform uchwyt = new GameObject("Pilka").transform;
        Transform m = Instantiate(model, uchwyt).transform;
        Renderer[] rendery = m.GetComponentsInChildren<Renderer>();
        if (rendery.Length > 0)
        {
            Bounds b = rendery[0].bounds;
            foreach (Renderer r in rendery)
                b.Encapsulate(r.bounds);
            m.position -= b.center;
            uchwyt.localScale = Vector3.one * srednica / Mathf.Max(0.01f, Mathf.Max(b.size.x, b.size.y, b.size.z));
        }
        foreach (Collider c in m.GetComponentsInChildren<Collider>())
            Destroy(c);
        // ult przerwany (ogłuszenie, śmierć, koniec rundy) - piłka i tak znika, nie zostaje na planszy
        Destroy(uchwyt.gameObject, 6f);
        return uchwyt;
    }

    public float Promien { get { return srednica * 0.5f; } }
}
