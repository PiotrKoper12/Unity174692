using UnityEngine;

// Rozchodząca się fala dźwięku (pierścień przy ziemi) - ult Dominika.
public class FalaDzwieku : MonoBehaviour
{
    const int Punkty = 48;
    static Material material;
    LineRenderer linia;
    float promien, czas, czasTrwania = 0.5f;
    Color kolor;

    public static void Wypusc(Vector3 srodek, float promien, Color kolor)
    {
        GameObject g = new GameObject("Fala_Dzwieku");
        g.transform.position = srodek;
        FalaDzwieku f = g.AddComponent<FalaDzwieku>();
        f.promien = promien;
        f.kolor = kolor;
        f.linia = g.AddComponent<LineRenderer>();
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.name = "Fala";
            material.SetFloat("_Surface", 1f);   // przezroczysty
            material.SetFloat("_Blend", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = 3000;
        }
        f.linia.sharedMaterial = material;
        f.linia.loop = true;
        f.linia.useWorldSpace = false;
        f.linia.positionCount = Punkty;
        f.linia.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        f.linia.receiveShadows = false;
        f.Update();
    }

    void Update()
    {
        czas += Time.deltaTime;
        float u = Mathf.Clamp01(czas / czasTrwania);
        float r = Mathf.Lerp(0.3f, promien, 1f - (1f - u) * (1f - u));
        for (int i = 0; i < Punkty; i++)
        {
            float a = i * Mathf.PI * 2f / Punkty;
            linia.SetPosition(i, new Vector3(Mathf.Cos(a) * r, 0.15f + Mathf.Sin(a * 6f + czas * 20f) * 0.03f, Mathf.Sin(a) * r));
        }
        linia.widthMultiplier = Mathf.Lerp(0.18f, 0.04f, u);
        Color c = kolor;
        c.a = 1f - u;
        linia.startColor = linia.endColor = c;
        if (czas >= czasTrwania)
            Destroy(gameObject);
    }
}
