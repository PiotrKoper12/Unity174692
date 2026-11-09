using UnityEngine;

// Dym z sziszy Władka, robiony w kodzie jak rozprysk piwa (EfektPlynu):
// Wydech - chmura w stożku w stronę wrogów, Strumien - strużka od sziszy do ust przy wdechu,
// Oblok - kłęby nad głową zadymionego wroga, póki trwa spowolnienie.
public class EfektDymu : MonoBehaviour
{
    static Material matDymu;

    Transform sledzony;      // obłok leci za głową wroga
    Vector3 przesuniecie;
    ParticleSystem uklad;
    float stopDo;

    public static void Wydech(Vector3 pozycja, Vector3 kierunek, float zasieg)
    {
        GameObject g = new GameObject("Dym_Wydech");
        g.transform.SetPositionAndRotation(pozycja, Quaternion.LookRotation(kierunek));
        g.AddComponent<EfektDymu>();
        ParticleSystem ps = Uklad(g.transform, "Chmura");
        var m = ps.main;
        m.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.6f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(zasieg * 1.1f, zasieg * 1.6f);
        m.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.5f);
        m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.8f, 0.8f, 0.85f, 0.75f), new Color(0.97f, 0.97f, 1f, 0.85f));
        m.gravityModifier = -0.04f;   // dym lekko unosi się do góry
        m.maxParticles = 120;
        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 25), new ParticleSystem.Burst(0.08f, 20), new ParticleSystem.Burst(0.16f, 15) });
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 22f;
        sh.radius = 0.05f;
        // szybko wylatuje i hamuje - chmura zatrzymuje się na wrogach
        var hamowanie = ps.limitVelocityOverLifetime;
        hamowanie.enabled = true;
        hamowanie.limit = 0.3f;
        hamowanie.dampen = 0.06f;
        Zanik(ps, 0.4f, 3.2f);
        ps.Play();
        Destroy(g, 2f);
    }

    // strużka dymu z sziszy do ust
    public static void Strumien(Vector3 od, Vector3 doUst, float czas)
    {
        Vector3 d = doUst - od;
        float dl = Mathf.Max(0.05f, d.magnitude);
        GameObject g = new GameObject("Dym_Wdech");
        g.transform.SetPositionAndRotation(od, Quaternion.LookRotation(d / dl));
        g.AddComponent<EfektDymu>();
        ParticleSystem ps = Uklad(g.transform, "Struzka");
        var m = ps.main;
        m.duration = czas;
        m.startLifetime = 0.35f;
        m.startSpeed = dl / 0.35f;
        m.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.14f);
        m.startColor = new Color(0.9f, 0.9f, 0.93f, 0.7f);
        m.maxParticles = 60;
        var em = ps.emission;
        em.rateOverTime = 40f;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 4f;
        sh.radius = 0.02f;
        Zanik(ps, 1f, 0.5f);
        ps.Play();
        Destroy(g, czas + 0.5f);
    }

    // kłęby nad głową zadymionego wroga
    public static void Oblok(JednostkaBojowa wrog, float czas)
    {
        GameObject g = new GameObject("Dym_Oblok");
        EfektDymu e = g.AddComponent<EfektDymu>();
        e.sledzony = wrog.transform;
        e.przesuniecie = Vector3.up * (wrog.wysokoscCelowania * 1.75f);
        g.transform.position = wrog.transform.position + e.przesuniecie;
        ParticleSystem ps = Uklad(g.transform, "Kleby");
        var m = ps.main;
        m.loop = true;
        m.duration = 1f;
        m.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.3f);
        m.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.55f);
        m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 0.55f, 0.6f, 0.85f), new Color(0.75f, 0.75f, 0.8f, 0.9f));
        m.gravityModifier = -0.05f;
        m.simulationSpace = ParticleSystemSimulationSpace.Local;
        var em = ps.emission;
        em.rateOverTime = 16f;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = 0.2f;
        Zanik(ps, 0.6f, 1.6f);
        ps.Play();
        e.uklad = ps;
        e.stopDo = Time.time + czas;
        Destroy(g, czas + 1.2f);
    }

    void LateUpdate()
    {
        if (sledzony != null)
            transform.position = sledzony.position + przesuniecie;
        if (uklad != null && stopDo > 0f && Time.time >= stopDo)
        {
            uklad.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            stopDo = 0f;
        }
    }

    // kłąb rośnie i blednie do zera
    static void Zanik(ParticleSystem ps, float rozmiarOd, float rozmiarDo)
    {
        var kolor = ps.colorOverLifetime;
        kolor.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.7f, 0.6f), new GradientAlphaKey(0f, 1f) });
        kolor.color = g;
        var rozmiar = ps.sizeOverLifetime;
        rozmiar.enabled = true;
        rozmiar.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, rozmiarOd, 1f, rozmiarDo));
        var obrot = ps.rotationOverLifetime;
        obrot.enabled = true;
        obrot.z = new ParticleSystem.MinMaxCurve(-1f, 1f);
    }

    static ParticleSystem Uklad(Transform rodzic, string nazwa)
    {
        GameObject g = new GameObject(nazwa);
        g.transform.SetParent(rodzic, false);
        ParticleSystem ps = g.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = 0.3f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        ParticleSystemRenderer r = g.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = MaterialDymu();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return ps;
    }

    // miękki, okrągły kłąb (bardziej rozmyty niż kropla wody)
    static Material MaterialDymu()
    {
        if (matDymu != null)
            return matDymu;
        const int N = 64;
        Texture2D t = new Texture2D(N, N, TextureFormat.RGBA32, false);
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = (x + 0.5f) / N - 0.5f, dy = (y + 0.5f) / N - 0.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
                float a = Mathf.Clamp01(1f - d);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        t.Apply();
        Material m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        m.name = "Dym";
        m.SetTexture("_BaseMap", t);
        m.SetFloat("_Surface", 1f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = 3000;
        matDymu = m;
        return m;
    }
}
