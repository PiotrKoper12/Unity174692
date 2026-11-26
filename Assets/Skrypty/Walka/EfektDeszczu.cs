using UnityEngine;

// Deszcz pocisków Dimy: czerwony okrąg na planszy (gdzie spadnie), potem z góry sypią się
// świecące kule ze smugą, przy ziemi iskry. Obrażenia liczy JednostkaBojowa.Deszcz.
public class EfektDeszczu : MonoBehaviour
{
    const float Wysokosc = 7f, Predkosc = 26f, NaSekunde = 45f;

    static Material matKuli, matIskier, matOkregu;

    Vector3 srodek;
    float promien, czasDeszczu, startDeszczu, koniec;
    float doNastepnej;
    LineRenderer okrag;
    ParticleSystem iskry;

    // okrąg widać od razu, kule lecą od 'zaIle' sekund przez 'czas' sekund
    public static EfektDeszczu Stworz(Vector3 srodek, float promien, float zaIle, float czas)
    {
        GameObject g = new GameObject("Deszcz_Pociskow");
        g.transform.position = srodek;
        EfektDeszczu e = g.AddComponent<EfektDeszczu>();
        e.srodek = srodek;
        e.promien = promien;
        e.startDeszczu = Time.time + zaIle;
        e.czasDeszczu = czas;
        e.koniec = e.startDeszczu + czas + 0.4f;
        e.okrag = e.Okrag();
        e.iskry = e.Iskry();
        return e;
    }

    void Update()
    {
        float t = Time.time;
        // okrąg pulsuje, na końcu blednie
        float alfa = t > koniec - 0.4f ? Mathf.Clamp01((koniec - t) / 0.4f) : 0.55f + 0.35f * Mathf.Sin(t * 10f);
        Color c = new Color(1f, 0.15f, 0.1f, alfa);
        okrag.startColor = c;
        okrag.endColor = c;

        if (t >= startDeszczu && t < startDeszczu + czasDeszczu)
        {
            doNastepnej -= Time.deltaTime * NaSekunde;
            while (doNastepnej <= 0f)
            {
                doNastepnej += 1f;
                Vector2 los = Random.insideUnitCircle * promien;
                Kula(srodek + new Vector3(los.x, 0f, los.y));
            }
        }
        if (t >= koniec)
            Destroy(gameObject);
    }

    // jedna spadająca kula ze smugą; przy ziemi - iskry
    void Kula(Vector3 cel)
    {
        GameObject k = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        Destroy(k.GetComponent<Collider>());
        k.name = "Kula";
        k.transform.SetParent(transform, true);
        k.transform.localScale = new Vector3(0.09f, 0.16f, 0.09f);
        Renderer r = k.GetComponent<Renderer>();
        r.sharedMaterial = MatKuli();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        TrailRenderer smuga = k.AddComponent<TrailRenderer>();
        smuga.time = 0.14f;
        smuga.startWidth = 0.1f;
        smuga.endWidth = 0f;
        smuga.sharedMaterial = MatIskier();
        smuga.startColor = new Color(1f, 0.85f, 0.3f, 0.9f);
        smuga.endColor = new Color(1f, 0.5f, 0.1f, 0f);
        smuga.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        SpadajacaKula s = k.AddComponent<SpadajacaKula>();
        s.cel = cel;
        s.predkosc = Predkosc;
        s.efekt = this;
        // lekko pod kątem, jak z nieba w stronę planszy
        k.transform.position = cel + new Vector3(Random.Range(-0.8f, 0.8f), Wysokosc, Random.Range(-0.8f, 0.8f));
    }

    public void Uderzenie(Vector3 gdzie)
    {
        var e = new ParticleSystem.EmitParams { position = gdzie + Vector3.up * 0.05f, applyShapeToPosition = true };
        iskry.Emit(e, 6);
    }

    LineRenderer Okrag()
    {
        LineRenderer l = gameObject.AddComponent<LineRenderer>();
        const int n = 48;
        l.positionCount = n;
        l.loop = true;
        l.useWorldSpace = true;
        l.widthMultiplier = 0.09f;
        l.sharedMaterial = MatOkregu();
        l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        for (int i = 0; i < n; i++)
        {
            float a = i * Mathf.PI * 2f / n;
            l.SetPosition(i, srodek + new Vector3(Mathf.Cos(a) * promien, 0.06f, Mathf.Sin(a) * promien));
        }
        return l;
    }

    ParticleSystem Iskry()
    {
        GameObject g = new GameObject("Iskry");
        g.transform.SetParent(transform, false);
        ParticleSystem ps = g.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = ps.main;
        m.loop = false;
        m.playOnAwake = false;
        m.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3f);
        m.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.14f);
        m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.9f, 0.4f), new Color(1f, 0.5f, 0.1f));
        m.gravityModifier = 1.5f;
        m.maxParticles = 400;
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission;
        em.rateOverTime = 0f;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Hemisphere;
        sh.radius = 0.05f;
        sh.rotation = new Vector3(-90f, 0f, 0f);
        ParticleSystemRenderer r = g.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = MatIskier();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();
        return ps;
    }

    static Material MatKuli()
    {
        if (matKuli == null)
        {
            matKuli = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            Color z = new Color(1f, 0.75f, 0.2f);
            matKuli.SetColor("_BaseColor", z);
            matKuli.EnableKeyword("_EMISSION");
            matKuli.SetColor("_EmissionColor", z * 2.5f);
        }
        return matKuli;
    }

    // świecące, dodawane (smugi i iskry)
    static Material MatIskier()
    {
        if (matIskier == null)
        {
            matIskier = Przezroczysty("Iskry", UnityEngine.Rendering.BlendMode.One);
        }
        return matIskier;
    }

    static Material MatOkregu()
    {
        if (matOkregu == null)
            matOkregu = Przezroczysty("Okrag", UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        return matOkregu;
    }

    static Material Przezroczysty(string nazwa, UnityEngine.Rendering.BlendMode docelowy)
    {
        Material m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        m.name = nazwa;
        m.SetTexture("_BaseMap", Texture2D.whiteTexture);
        m.SetFloat("_Surface", 1f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)docelowy);
        m.SetInt("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = 3000;
        return m;
    }
}
