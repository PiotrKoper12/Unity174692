using UnityEngine;

// Broń Krzycha: łuk w lewej dłoni (zwykłe ataki), a na ult (zdarzenie "Ult") łuk znika
// i w prawej dłoni pojawia się mini armata pirata. Po ulcie wraca łuk.
// Przy ataku (zdarzenie "Atak") prawa dłoń naciąga cięciwę ze strzałą aż do chwili strzału,
// potem cięciwa wraca i chwilę drga.
[RequireComponent(typeof(JednostkaBojowa))]
public class BronKrzycha : MonoBehaviour
{
    public GameObject luk, armata;
    public Material materialCieciwy;
    [Tooltip("Rozmiar łuku i armaty (jak skala postaci)")]
    public float skalaLuku = 1f, skalaArmaty = 1f;
    public Vector3 przesuniecieLuku = new Vector3(0f, 0.06f, 0f), obrotLuku = Vector3.zero;
    public Vector3 przesuniecieArmaty = new Vector3(0f, 0.07f, 0.02f), obrotArmaty = Vector3.zero;

    Transform uchwytLuku, uchwytArmaty, wylot;
    Transform prawaDlon, koniecGora, koniecDol, gryf;
    LineRenderer cieciwa;
    Transform strzala;
    float armataDo, naciagOd, naciagDo, drganieOd = -10f;

    // koniec lufy armaty (stąd leci kula)
    public Vector3 Wylot { get { return wylot != null ? wylot.position : transform.position + Vector3.up * 1f; } }

    void Awake()
    {
        Animator an = GetComponentInChildren<Animator>();
        if (an == null || !an.isHuman)
        {
            enabled = false;
            return;
        }
        uchwytLuku = Przypnij(luk, an.GetBoneTransform(HumanBodyBones.LeftHand), skalaLuku, przesuniecieLuku, obrotLuku);
        uchwytArmaty = Przypnij(armata, an.GetBoneTransform(HumanBodyBones.RightHand), skalaArmaty, przesuniecieArmaty, obrotArmaty);
        if (uchwytArmaty != null)
            wylot = Znajdz(uchwytArmaty, "Wylot");
        Pokaz(uchwytArmaty, false);

        prawaDlon = an.GetBoneTransform(HumanBodyBones.RightHand);
        if (uchwytLuku != null)
        {
            koniecGora = Znajdz(uchwytLuku, "Koniec_Gora");
            koniecDol = Znajdz(uchwytLuku, "Koniec_Dol");
            gryf = Znajdz(uchwytLuku, "Uchwyt");
        }
        if (koniecGora != null && koniecDol != null)
        {
            cieciwa = new GameObject("Cieciwa").AddComponent<LineRenderer>();
            cieciwa.transform.SetParent(transform, false);
            cieciwa.positionCount = 3;
            cieciwa.useWorldSpace = true;
            cieciwa.widthMultiplier = 0.008f;
            cieciwa.sharedMaterial = materialCieciwy;
            cieciwa.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            strzala = ZbudujStrzale();
        }
    }

    static Transform Znajdz(Transform t, string nazwa)
    {
        foreach (Transform c in t.GetComponentsInChildren<Transform>(true))
            if (c.name == nazwa)
                return c;
        return null;
    }

    // strzała na cięciwie (jak pocisk Strzala): drzewce, grot, czerwone lotki; przód = +Z
    Transform ZbudujStrzale()
    {
        Transform s = new GameObject("Strzala_Na_Cieciwie").transform;
        s.SetParent(transform, false);
        Czesc(s, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.3f), new Vector3(0.016f, 0.3f, 0.016f), new Vector3(90f, 0f, 0f), new Color(0.55f, 0.38f, 0.2f));
        Czesc(s, PrimitiveType.Cube, new Vector3(0f, 0f, 0.62f), new Vector3(0.035f, 0.035f, 0.05f), new Vector3(0f, 0f, 45f), new Color(0.55f, 0.57f, 0.6f));
        Czesc(s, PrimitiveType.Cube, new Vector3(0f, 0f, 0.05f), new Vector3(0.005f, 0.05f, 0.08f), Vector3.zero, new Color(0.85f, 0.15f, 0.12f));
        Czesc(s, PrimitiveType.Cube, new Vector3(0f, 0f, 0.05f), new Vector3(0.05f, 0.005f, 0.08f), Vector3.zero, new Color(0.85f, 0.15f, 0.12f));
        s.gameObject.SetActive(false);
        return s;
    }

    static void Czesc(Transform rodzic, PrimitiveType ksztalt, Vector3 poz, Vector3 skala, Vector3 obrot, Color kolor)
    {
        GameObject g = GameObject.CreatePrimitive(ksztalt);
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(rodzic, false);
        g.transform.localPosition = poz;
        g.transform.localScale = skala;
        g.transform.localRotation = Quaternion.Euler(obrot);
        Renderer r = g.GetComponent<Renderer>();
        Material m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", kolor);
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // jak RekwizytWDloni: uchwyt w kości, środek bryły w punkcie chwytu, wymiary w metrach świata
    Transform Przypnij(GameObject model, Transform kosc, float skala, Vector3 przesuniecie, Vector3 obrot)
    {
        if (model == null || kosc == null)
            return null;
        Transform uchwyt = new GameObject("Bron_" + model.name).transform;
        uchwyt.SetParent(kosc, false);
        float s = Mathf.Max(0.0001f, kosc.lossyScale.x);
        uchwyt.localPosition = przesuniecie / s;
        uchwyt.localRotation = Quaternion.Euler(obrot);
        uchwyt.localScale = Vector3.one * skala / s;
        Transform m = Instantiate(model, uchwyt).transform;
        m.name = "Model";
        Renderer[] rendery = m.GetComponentsInChildren<Renderer>();
        if (rendery.Length > 0)
        {
            Bounds b = rendery[0].bounds;
            foreach (Renderer r in rendery)
                b.Encapsulate(r.bounds);
            m.localPosition -= uchwyt.InverseTransformPoint(b.center);
        }
        foreach (Collider c in m.GetComponentsInChildren<Collider>())
            Destroy(c);
        return uchwyt;
    }

    void OnEnable() { GetComponent<JednostkaBojowa>().Animacja += NaZdarzenie; }
    void OnDisable() { GetComponent<JednostkaBojowa>().Animacja -= NaZdarzenie; }

    void NaZdarzenie(string nazwa, float czas)
    {
        if (nazwa == "Ult")
            armataDo = Time.time + Mathf.Max(0.5f, czas);
        else if (nazwa == "Atak")
        {
            // naciąga od ok. 1/4 animacji do chwili strzału (momentWyrzutu)
            float strzal = czas * GetComponent<JednostkaBojowa>().momentWyrzutu;
            naciagOd = Time.time + strzal * 0.3f;
            naciagDo = Time.time + strzal;
        }
        else if (nazwa == "Reset" || nazwa == "Zwyciestwo")
        {
            armataDo = 0f;
            naciagDo = 0f;
        }
    }

    void LateUpdate()
    {
        bool armataTeraz = Time.time < armataDo;
        Pokaz(uchwytArmaty, armataTeraz);
        Pokaz(uchwytLuku, !armataTeraz);
        Cieciwa(!armataTeraz);
    }

    void Cieciwa(bool widoczna)
    {
        if (cieciwa == null)
            return;
        cieciwa.enabled = widoczna;
        float t = Time.time;
        bool naciaga = widoczna && t >= naciagOd && t < naciagDo && prawaDlon != null;
        if (naciagDo > 0f && t >= naciagDo && drganieOd < naciagDo)
            drganieOd = t;   // właśnie puścił
        Vector3 gora = koniecGora.position, dol = koniecDol.position;
        Vector3 spoczynek = (gora + dol) * 0.5f;
        Vector3 srodek = spoczynek;
        if (naciaga)
        {
            // cięciwa w dłoni, ale nie dalej niż długość strzały od łuku
            Vector3 cel = prawaDlon.position;
            float wejscie = Mathf.Clamp01((t - naciagOd) / 0.25f);
            Vector3 odGryfu = cel - spoczynek;
            if (odGryfu.magnitude > 0.7f)
                cel = spoczynek + odGryfu.normalized * 0.7f;
            srodek = Vector3.Lerp(spoczynek, cel, wejscie);
        }
        else if (t - drganieOd < 0.3f)
        {
            // po strzale cięciwa drga
            Vector3 bok = Vector3.Cross(gora - dol, transform.up).normalized;
            srodek += bok * Mathf.Sin((t - drganieOd) * 70f) * 0.03f * (1f - (t - drganieOd) / 0.3f);
        }
        cieciwa.SetPosition(0, gora);
        cieciwa.SetPosition(1, srodek);
        cieciwa.SetPosition(2, dol);

        // strzała leży na cięciwie, grotem przez łuk
        bool pokazStrzale = naciaga && gryf != null;
        if (strzala.gameObject.activeSelf != pokazStrzale)
            strzala.gameObject.SetActive(pokazStrzale);
        if (pokazStrzale)
        {
            Vector3 kier = gryf.position - srodek;
            if (kier.sqrMagnitude < 0.0004f)
                kier = transform.forward;
            strzala.position = srodek;
            strzala.rotation = Quaternion.LookRotation(kier.normalized, transform.up);
        }
    }

    static void Pokaz(Transform t, bool tak)
    {
        if (t == null)
            return;
        foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true))
            r.enabled = tak;
    }
}
