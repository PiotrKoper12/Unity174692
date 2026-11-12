using System.Collections;
using UnityEngine;

// Rekwizyt trzymany w dłoni (np. puszka Kondzia). Przypina model do kości dłoni po starcie.
// Na zdarzenie "Rozbicie" znika (rozbity o głowę wroga) i po chwili pojawia się nowy.
[RequireComponent(typeof(JednostkaBojowa))]
public class RekwizytWDloni : MonoBehaviour
{
    public GameObject model;
    public HumanBodyBones kosc = HumanBodyBones.RightHand;
    [Tooltip("Położenie względem kości dłoni (w metrach świata)")]
    public Vector3 przesuniecie = new Vector3(0f, 0.08f, 0.03f);
    public Vector3 obrot = Vector3.zero;
    [Tooltip("Skala rekwizytu (jak skala modelu postaci)")]
    public float skala = 0.76f;
    [Tooltip("Po ilu sekundach po rozbiciu pojawia się nowy")]
    public float czasOdnowienia = 3f;

    Transform rekwizyt;
    Coroutine odnowienie;

    void Awake()
    {
        Animator an = GetComponentInChildren<Animator>();
        Transform dlon = an != null && an.isHuman ? an.GetBoneTransform(kosc) : null;
        if (model == null || dlon == null)
        {
            enabled = false;
            return;
        }
        rekwizyt = new GameObject("Rekwizyt_" + model.name).transform;
        rekwizyt.SetParent(dlon, false);
        // kość ma swoją skalę (model postaci jest przeskalowany) - liczymy w metrach świata
        float skalaKosci = dlon.lossyScale.x;
        rekwizyt.localPosition = przesuniecie / Mathf.Max(0.0001f, skalaKosci);
        rekwizyt.localRotation = Quaternion.Euler(obrot);
        rekwizyt.localScale = Vector3.one * skala / Mathf.Max(0.0001f, skalaKosci);

        // środek bryły w punkcie chwytu (punkt zaczepienia w FBX bywa daleko od siatki)
        Transform m = Instantiate(model, rekwizyt).transform;
        Renderer[] rendery = m.GetComponentsInChildren<Renderer>();
        if (rendery.Length > 0)
        {
            Bounds b = rendery[0].bounds;
            foreach (Renderer r in rendery)
                b.Encapsulate(r.bounds);
            m.localPosition -= rekwizyt.InverseTransformPoint(b.center);
        }
        foreach (Collider c in rekwizyt.GetComponentsInChildren<Collider>())
            Destroy(c);
    }

    void OnEnable() { GetComponent<JednostkaBojowa>().Animacja += NaZdarzenie; }
    void OnDisable() { GetComponent<JednostkaBojowa>().Animacja -= NaZdarzenie; }

    void NaZdarzenie(string nazwa, float czas)
    {
        if (rekwizyt == null)
            return;
        if (nazwa == "Rozbicie")
        {
            Pokaz(false);
            if (odnowienie != null)
                StopCoroutine(odnowienie);
            odnowienie = StartCoroutine(Odnow());
        }
        else if (nazwa == "Rzut")
        {
            // poleciał jak bumerang - wraca zdarzeniem "Powrot"
            if (odnowienie != null)
                StopCoroutine(odnowienie);
            Pokaz(false);
        }
        else if (nazwa == "Powrot")
        {
            if (odnowienie != null)
                StopCoroutine(odnowienie);
            rekwizyt.localScale = DocelowaSkala();
            Pokaz(true);
        }
        else if (nazwa == "Reset")
        {
            if (odnowienie != null)
                StopCoroutine(odnowienie);
            rekwizyt.localScale = DocelowaSkala();
            Pokaz(true);
        }
    }

    // rekwizyt w dłoni (np. skąd wylatuje bumerang)
    public Transform Rekwizyt { get { return rekwizyt; } }

    // osobna kopia w świecie, taka jak w dłoni (np. lecący bumerang)
    public GameObject Kopia()
    {
        if (rekwizyt == null || rekwizyt.childCount == 0)
            return null;
        GameObject k = Instantiate(rekwizyt.gameObject, rekwizyt.position, rekwizyt.rotation);
        k.transform.localScale = rekwizyt.lossyScale;
        foreach (Renderer r in k.GetComponentsInChildren<Renderer>(true))
            r.enabled = true;
        return k;
    }

    Vector3 DocelowaSkala()
    {
        return Vector3.one * skala / Mathf.Max(0.0001f, rekwizyt.parent.lossyScale.x);
    }

    // nowa puszka "wyskakuje" do dłoni
    IEnumerator Odnow()
    {
        yield return new WaitForSeconds(czasOdnowienia);
        Vector3 cel = DocelowaSkala();
        Pokaz(true);
        for (float t = 0f; t < 1f; t += Time.deltaTime * 4f)
        {
            float u = 1f + Mathf.Sin(t * Mathf.PI) * 0.25f;
            rekwizyt.localScale = cel * t * u;
            yield return null;
        }
        rekwizyt.localScale = cel;
        odnowienie = null;
    }

    void Pokaz(bool tak)
    {
        foreach (Renderer r in rekwizyt.GetComponentsInChildren<Renderer>(true))
            r.enabled = tak;
    }
}
