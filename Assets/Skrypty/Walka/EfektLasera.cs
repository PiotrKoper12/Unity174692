using UnityEngine;

// Laser Sobczyńskiego: jasny rdzeń i szersza poświata (dwa LineRenderery), światło przy dłoniach
// i iskry na końcu promienia. JednostkaBojowa.Laser co klatkę ustawia początek i koniec.
// Jak przestanie (np. ogłuszenie przerwało cast), laser sam gaśnie.
public class EfektLasera : MonoBehaviour
{
    static Material mat;

    LineRenderer rdzen, poswiata;
    Light swiatlo;
    ParticleSystem iskry;
    float ostatnio, gasnie = -1f;
    Color kolor;

    public static EfektLasera Stworz(Color kolor)
    {
        GameObject g = new GameObject("Laser");
        EfektLasera e = g.AddComponent<EfektLasera>();
        e.kolor = kolor;
        e.poswiata = e.Linia("Poswiata", new Color(kolor.r, kolor.g, kolor.b, 0.55f));
        e.rdzen = e.Linia("Rdzen", Color.Lerp(kolor, Color.white, 0.75f));
        e.swiatlo = new GameObject("Swiatlo").AddComponent<Light>();
        e.swiatlo.transform.SetParent(g.transform, false);
        e.swiatlo.type = LightType.Point;
        e.swiatlo.color = kolor;
        e.swiatlo.range = 3f;
        e.swiatlo.intensity = 4f;
        e.iskry = e.Iskry();
        e.ostatnio = Time.time;
        return e;
    }

    public void Ustaw(Vector3 od, Vector3 doKonca)
    {
        rdzen.SetPosition(0, od);
        rdzen.SetPosition(1, doKonca);
        poswiata.SetPosition(0, od);
        poswiata.SetPosition(1, doKonca);
        swiatlo.transform.position = od;
        iskry.transform.position = doKonca;
        ostatnio = Time.time;
    }

    public void Zgas()
    {
        if (gasnie < 0f)
            gasnie = Time.time;
        iskry.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    void Update()
    {
        if (gasnie < 0f && Time.time - ostatnio > 0.15f)
            Zgas();
        float skala = 1f;
        if (gasnie >= 0f)
        {
            skala = 1f - (Time.time - gasnie) / 0.15f;
            if (skala <= 0f)
            {
                Destroy(gameObject);
                return;
            }
        }
        // promień lekko pulsuje
        float puls = 1f + Mathf.Sin(Time.time * 40f) * 0.12f + Mathf.Sin(Time.time * 13f) * 0.08f;
        rdzen.widthMultiplier = 0.16f * puls * skala;
        poswiata.widthMultiplier = 0.8f * puls * skala;
        swiatlo.intensity = 4f * puls * skala;
    }

    LineRenderer Linia(string nazwa, Color c)
    {
        LineRenderer l = new GameObject(nazwa).AddComponent<LineRenderer>();
        l.transform.SetParent(transform, false);
        l.positionCount = 2;
        l.useWorldSpace = true;
        l.sharedMaterial = MaterialLasera();
        l.startColor = c;
        l.endColor = c;
        l.numCapVertices = 4;
        l.textureMode = LineTextureMode.Stretch;
        l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        l.receiveShadows = false;
        return l;
    }

    ParticleSystem Iskry()
    {
        GameObject g = new GameObject("Iskry");
        g.transform.SetParent(transform, false);
        ParticleSystem ps = g.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = ps.main;
        m.loop = true;
        m.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f);
        m.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
        m.startColor = new ParticleSystem.MinMaxGradient(Color.Lerp(kolor, Color.white, 0.6f), kolor);
        m.gravityModifier = 0.8f;
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission;
        em.rateOverTime = 45f;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = 0.08f;
        ParticleSystemRenderer r = g.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = MaterialLasera();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();
        return ps;
    }

    // miękki brzeg w poprzek promienia, kolor dodawany (świeci)
    static Material MaterialLasera()
    {
        if (mat != null)
            return mat;
        const int N = 32;
        Texture2D t = new Texture2D(N, N, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                // v w poprzek linii, u wzdłuż - dla iskier też wychodzi okrągła plamka
                float dy = Mathf.Abs((y + 0.5f) / N - 0.5f) * 2f;
                float dx = Mathf.Abs((x + 0.5f) / N - 0.5f) * 2f;
                float a = Mathf.Clamp01(1f - dy);
                a *= Mathf.Clamp01((1f - dx) * 4f);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        t.Apply();
        Material m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        m.name = "Laser";
        m.SetTexture("_BaseMap", t);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 2f);   // dodawanie
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
        m.SetInt("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = 3000;
        mat = m;
        return m;
    }
}
