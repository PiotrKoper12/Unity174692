using UnityEngine;

// Akordeon Dominika. Trzy części z modelu: klawiatura (prawa ręka), miech, basy (lewa ręka).
// Co klatkę po animacji ustawia akordeon między dłońmi i rozciąga miech na odległość rąk,
// więc w każdej animacji (chód, cios, zwycięstwo) wygląda, jakby go trzymał.
// W trakcie ulta (zdarzenie "Ult") gra: akordeon przed klatką, miech pompuje, lecą nutki.
[RequireComponent(typeof(JednostkaBojowa))]
public class AkordeonDominika : MonoBehaviour
{
    [Tooltip("Model z trzema częściami: Akordeon_Klawiatura, Akordeon_Miech, Akordeon_Basy")]
    public GameObject model;
    [Tooltip("Skala akordeonu (jak skala modelu postaci)")]
    public float skala = 0.76f;
    [Tooltip("Jak daleko przed klatką ma być tył akordeonu")]
    public float odstepOdKlatki = 0.22f;
    [Tooltip("Granice rozciągnięcia miechu względem spoczynku")]
    public float minMiech = 0.6f, maxMiech = 2.4f;

    const float SzerokoscMiechu = 0.175f;   // w modelu
    const float ChwytKlawiatury = 0.18f;    // środek klawiatury od krawędzi miechu
    const float ChwytBasow = 0.09f;
    const float GlebokoscTylu = 0.30f;      // tył akordeonu za punktem zaczepienia (oś Z)

    JednostkaBojowa jb;
    Animator animator;
    Transform lewaDlon, prawaDlon, klatka;
    Transform uchwyt, klawiatura, miech, basy;
    Quaternion obrotUchwytu;
    float graDo, graCzas;
    float scisk;                              // krótkie ściśnięcie miechu przy ciosie
    float nastepnaNuta;

    void Awake()
    {
        jb = GetComponent<JednostkaBojowa>();
        animator = GetComponentInChildren<Animator>();
        if (animator != null && animator.isHuman)
        {
            lewaDlon = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            prawaDlon = animator.GetBoneTransform(HumanBodyBones.RightHand);
            klatka = animator.GetBoneTransform(HumanBodyBones.UpperChest) ?? animator.GetBoneTransform(HumanBodyBones.Chest);
        }
        if (model == null || lewaDlon == null || prawaDlon == null)
        {
            enabled = false;
            return;
        }
        uchwyt = new GameObject("Akordeon").transform;
        uchwyt.SetParent(transform, false);
        GameObject a = Instantiate(model, uchwyt);
        a.name = "Akordeon_Model";
        a.transform.localPosition = Vector3.zero;
        a.transform.localRotation = Quaternion.identity;
        a.transform.localScale = Vector3.one;
        klawiatura = a.transform.Find("Akordeon_Klawiatura");
        miech = a.transform.Find("Akordeon_Miech");
        basy = a.transform.Find("Akordeon_Basy");
        foreach (Collider c in a.GetComponentsInChildren<Collider>())
            Destroy(c);
    }

    void OnEnable() { GetComponent<JednostkaBojowa>().Animacja += NaZdarzenie; }
    void OnDisable() { GetComponent<JednostkaBojowa>().Animacja -= NaZdarzenie; }

    void NaZdarzenie(string nazwa, float czas)
    {
        if (nazwa == "Ult")
        {
            graDo = Time.time + Mathf.Max(0.5f, czas);
            graCzas = 0f;
        }
        else if (nazwa == "Atak")
            scisk = 1f;
        else if (nazwa == "Reset" || nazwa == "Zwyciestwo")
            graDo = 0f;
    }

    public bool Gra { get { return Time.time < graDo; } }

    void LateUpdate()
    {
        if (uchwyt == null)
            return;
        float s = skala;
        Vector3 przod = transform.forward;
        Vector3 pL = lewaDlon.position, pR = prawaDlon.position;
        Vector3 doKlatki = klatka != null ? klatka.position : transform.position + Vector3.up * 1f;

        Vector3 srodek, wPrawo;
        float rozciagniecie;
        if (Gra)
        {
            // gra: przed klatką, miech pompuje, akordeon lekko się kołysze
            graCzas += Time.deltaTime;
            float pompa = Mathf.Sin(graCzas * 7f);
            rozciagniecie = Mathf.Lerp(0.9f, 2.0f, 0.5f + 0.5f * pompa);
            srodek = doKlatki + przod * (odstepOdKlatki + GlebokoscTylu * s) + Vector3.down * 0.18f;
            wPrawo = Quaternion.AngleAxis(Mathf.Sin(graCzas * 3.5f) * 12f, przod) * transform.right;
            if (Time.time >= nastepnaNuta)
            {
                nastepnaNuta = Time.time + 0.18f;
                Nuta.Wypusc(srodek + Vector3.up * 0.25f, przod);
            }
        }
        else
        {
            // trzyma w dłoniach: miech wypełnia odległość między rękami
            wPrawo = pR - pL;
            float odleglosc = wPrawo.magnitude;
            wPrawo = odleglosc > 0.001f ? wPrawo / odleglosc : transform.right;
            float miechM = odleglosc - (ChwytKlawiatury + ChwytBasow) * s;
            rozciagniecie = Mathf.Clamp(miechM / (SzerokoscMiechu * s), minMiech, maxMiech);
            // środek miechu: tak, żeby chwyty wypadły na dłoniach
            float polowaMiechu = rozciagniecie * SzerokoscMiechu * s * 0.5f;
            Vector3 chwytP = pR, chwytL = pL;
            srodek = (chwytP - wPrawo * (ChwytKlawiatury * s + polowaMiechu) + chwytL + wPrawo * (ChwytBasow * s + polowaMiechu)) * 0.5f;
            // nie może wejść w brzuch: tył akordeonu przed klatką
            float minPrzod = Vector3.Dot(doKlatki - transform.position, przod) + odstepOdKlatki + GlebokoscTylu * s;
            float teraz = Vector3.Dot(srodek - transform.position, przod);
            if (teraz < minPrzod)
                srodek += przod * (minPrzod - teraz);
        }

        // przy ciosie miech na chwilę się ściska
        if (scisk > 0f)
        {
            scisk = Mathf.Max(0f, scisk - Time.deltaTime * 3f);
            rozciagniecie *= 1f - 0.35f * Mathf.Sin(scisk * Mathf.PI);
        }

        Vector3 doPrzodu = Vector3.ProjectOnPlane(przod, wPrawo).normalized;
        if (doPrzodu.sqrMagnitude < 0.001f)
            doPrzodu = przod;
        Vector3 doGory = Vector3.Cross(doPrzodu, wPrawo);
        uchwyt.SetPositionAndRotation(srodek, Quaternion.LookRotation(doPrzodu, doGory));
        uchwyt.localScale = Vector3.one * s;

        float pol = rozciagniecie * SzerokoscMiechu * 0.5f;
        miech.localPosition = Vector3.zero;
        miech.localScale = new Vector3(rozciagniecie, 1f, 1f);
        klawiatura.localPosition = new Vector3(pol, 0f, 0f);
        basy.localPosition = new Vector3(-pol, 0f, 0f);
    }
}
