using UnityEngine;

// Rozprysk płynu i odłamki puszki przy rozbiciu piwa o głowę (ult Kondzia).
// Dwa systemy cząsteczek robione w kodzie: krople z pianą i żółte kawałki puszki.
public class EfektPlynu : MonoBehaviour
{
    static Material matKropel, matOdlamkow;

    public static void Rozbij(Vector3 pozycja, bool szklo = false)
    {
        GameObject g = new GameObject("Rozprysk_Piwa");
        g.transform.position = pozycja;
        g.AddComponent<EfektPlynu>();

        // krople: jasnoniebieskie i białe (piana), lecą na boki i opadają
        ParticleSystem krople = Uklad(g.transform, "Krople", MaterialKropel());
        var m = krople.main;
        m.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(2f, 4.8f);
        m.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.15f);
        m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.25f, 0.6f, 1f, 0.95f), new Color(0.8f, 0.95f, 1f, 1f));
        m.gravityModifier = 1.6f;
        m.maxParticles = 120;
        var em = krople.emission;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 90) });
        // krople rozciągnięte wzdłuż lotu - wyglądają jak strugi wody
        var rk = krople.GetComponent<ParticleSystemRenderer>();
        rk.renderMode = ParticleSystemRenderMode.Stretch;
        rk.velocityScale = 0.04f;
        rk.lengthScale = 1.2f;
        var ks = krople.shape;
        ks.shapeType = ParticleSystemShapeType.Hemisphere;
        ks.radius = 0.12f;
        ks.rotation = new Vector3(-90f, 0f, 0f);   // półkula do góry
        var rozmiar = krople.sizeOverLifetime;
        rozmiar.enabled = true;
        rozmiar.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));
        krople.Play();

        // mgiełka w miejscu uderzenia: kilka dużych, miękkich kłębów, szybko bledną
        ParticleSystem mgla = Uklad(g.transform, "Mgielka", MaterialKropel());
        var mm = mgla.main;
        mm.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.5f);
        mm.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.2f);
        mm.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
        mm.startColor = new Color(0.6f, 0.85f, 1f, 0.6f);
        var emg = mgla.emission;
        emg.SetBursts(new[] { new ParticleSystem.Burst(0f, 8) });
        var smg = mgla.shape;
        smg.shapeType = ParticleSystemShapeType.Sphere;
        smg.radius = 0.1f;
        var kmg = mgla.colorOverLifetime;
        kmg.enabled = true;
        Gradient zanik = new Gradient();
        zanik.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        kmg.color = zanik;
        var rmg = mgla.sizeOverLifetime;
        rmg.enabled = true;
        rmg.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.4f));
        mgla.Play();

        // odłamki: żółte kawałki puszki albo przezroczyste szkło butelki, koziołkują
        ParticleSystem odlamki = Uklad(g.transform, "Odlamki", MaterialOdlamkow());
        var mo = odlamki.main;
        mo.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1f);
        mo.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3f);
        mo.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.08f);
        mo.startColor = szklo
            ? new ParticleSystem.MinMaxGradient(new Color(0.85f, 0.95f, 1f, 0.75f), new Color(1f, 1f, 1f, 0.95f))
            : new ParticleSystem.MinMaxGradient(new Color(0.95f, 0.8f, 0.1f), new Color(0.75f, 0.75f, 0.75f));
        mo.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        mo.gravityModifier = 2f;
        var eo = odlamki.emission;
        eo.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(szklo ? 16 : 10)) });
        var so = odlamki.shape;
        so.shapeType = ParticleSystemShapeType.Sphere;
        so.radius = 0.08f;
        var ro = odlamki.rotationOverLifetime;
        ro.enabled = true;
        ro.z = new ParticleSystem.MinMaxCurve(-8f, 8f);
        odlamki.Play();

        Destroy(g, 1.5f);
    }

    static ParticleSystem Uklad(Transform rodzic, string nazwa, Material m)
    {
        GameObject g = new GameObject(nazwa);
        g.transform.SetParent(rodzic, false);
        ParticleSystem ps = g.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = 0.2f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        ParticleSystemRenderer r = g.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return ps;
    }

    // okrągła kropla z miękkim brzegiem
    static Material MaterialKropel()
    {
        if (matKropel != null)
            return matKropel;
        const int N = 32;
        Texture2D t = new Texture2D(N, N, TextureFormat.RGBA32, false);
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = (x + 0.5f) / N - 0.5f, dy = (y + 0.5f) / N - 0.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
                float a = Mathf.Clamp01((1f - d) * 3f);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        t.Apply();
        matKropel = Przezroczysty("Krople", t);
        return matKropel;
    }

    static Material MaterialOdlamkow()
    {
        if (matOdlamkow != null)
            return matOdlamkow;
        Texture2D t = new Texture2D(2, 2);
        t.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
        t.Apply();
        matOdlamkow = Przezroczysty("Odlamki", t);
        return matOdlamkow;
    }

    static Material Przezroczysty(string nazwa, Texture2D tekstura)
    {
        Shader s = Shadery.Znajdz("Universal Render Pipeline/Particles/Unlit");
        Material m = new Material(s);
        m.name = nazwa;
        m.SetTexture("_BaseMap", tekstura);
        m.SetFloat("_Surface", 1f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = 3000;
        return m;
    }
}
