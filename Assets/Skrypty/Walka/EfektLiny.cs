using UnityEngine;

// Lina Michała: brązowy, trochę krzywy sznur (LineRenderer z drgającymi punktami).
// Celowo nie za ładna - zwisa i się trzęsie. JednostkaBojowa.LejcieGo ustawia końce co klatkę.
public class EfektLiny : MonoBehaviour
{
    const int Punkty = 14;
    static Material mat;

    LineRenderer lina;
    Vector3[] szum = new Vector3[Punkty];
    float ostatnio, gasnie = -1f;

    public static EfektLiny Stworz()
    {
        GameObject g = new GameObject("Lina");
        EfektLiny e = g.AddComponent<EfektLiny>();
        e.lina = g.AddComponent<LineRenderer>();
        e.lina.positionCount = Punkty;
        e.lina.useWorldSpace = true;
        e.lina.sharedMaterial = MaterialLiny();
        e.lina.widthMultiplier = 0.045f;
        e.lina.numCornerVertices = 2;
        e.lina.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        Color brazowy = new Color(0.45f, 0.3f, 0.15f);
        e.lina.startColor = brazowy;
        e.lina.endColor = brazowy * 0.8f;
        for (int i = 0; i < Punkty; i++)
            e.szum[i] = Random.insideUnitSphere * 0.06f;
        e.ostatnio = Time.time;
        return e;
    }

    // lina od dłoni do celu: zwisa na środku i lekko się trzęsie
    public void Ustaw(Vector3 od, Vector3 doKonca, float zwis)
    {
        if (lina == null)
            return;   // lina już zgasła (np. po przerwie w grze) - nic nie rysujemy
        for (int i = 0; i < Punkty; i++)
        {
            float u = i / (float)(Punkty - 1);
            float s = Mathf.Sin(u * Mathf.PI);
            Vector3 p = Vector3.Lerp(od, doKonca, u) + Vector3.down * zwis * s;
            p += szum[i] * s + Random.insideUnitSphere * 0.015f * s;
            lina.SetPosition(i, p);
        }
        ostatnio = Time.time;
    }

    public void Zgas()
    {
        if (gasnie < 0f)
            gasnie = Time.time;
    }

    void Update()
    {
        if (gasnie < 0f && Time.time - ostatnio > 0.2f)
            Zgas();
        if (gasnie >= 0f)
        {
            float u = (Time.time - gasnie) / 0.2f;
            lina.widthMultiplier = 0.045f * (1f - u);
            if (u >= 1f)
                Destroy(gameObject);
        }
    }

    static Material MaterialLiny()
    {
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            mat.name = "Lina";
            mat.SetColor("_BaseColor", new Color(0.42f, 0.28f, 0.14f));   // Unlit nie bierze kolorów linii - brąz w materiale
        }
        return mat;
    }
}
