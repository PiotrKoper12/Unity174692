using System.Collections.Generic;
using UnityEngine;

// Animacje Czeczka robione kodem (wózek nie ma szkieletu).
// Kręci kołami przy jeździe, buja się w miejscu, przy ataku robi wypad do przodu i z powrotem,
// przy szarży pochyla się do przodu, a po wygranej staje na tylnych kołach i kręci się w kółko.
// Śmierć (przewrócenie) robi już JednostkaBojowa, jak nie ma Animatora.
[RequireComponent(typeof(JednostkaBojowa))]
public class AnimacjaWozka : MonoBehaviour
{
    [Tooltip("Obiekt z modelem (dziecko), który się buja i wychyla")]
    public Transform model;
    [Tooltip("Jak daleko do przodu wyjeżdża przy ataku (m)")]
    public float wypadAtaku = 0.6f;
    [Tooltip("Kąt stania na tylnych kołach przy zwycięstwie")]
    public float katWheelie = 22f;

    class Kolo { public Transform t; public float promien; }

    JednostkaBojowa jb;
    readonly List<Kolo> kola = new List<Kolo>();
    Vector3 osTylnychKol;      // punkt obrotu przy wheelie, w układzie postaci
    Vector3 poprzedniaPozycja;
    float czasAtaku, dlugoscAtaku;
    bool zwyciestwo;
    float czasZwyciestwa;
    float pochylenie;

    void Awake()
    {
        jb = GetComponent<JednostkaBojowa>();
        if (model == null && transform.childCount > 0)
            model = transform.GetChild(0);
        Vector3 suma = Vector3.zero;
        int tylne = 0;
        foreach (Transform t in model.GetComponentsInChildren<Transform>())
        {
            if (!t.name.StartsWith("Kol"))
                continue;
            Renderer r = t.GetComponent<Renderer>();
            float promien = r != null ? r.bounds.extents.y : 0.2f;
            kola.Add(new Kolo { t = t, promien = Mathf.Max(0.05f, promien) });
            if (t.name.StartsWith("Kolo_Tyl"))
            {
                suma += transform.InverseTransformPoint(r != null ? r.bounds.center : t.position);
                tylne++;
            }
        }
        osTylnychKol = tylne > 0 ? suma / tylne : Vector3.zero;
        osTylnychKol.x = 0f;
        poprzedniaPozycja = transform.position;
    }

    void OnEnable() { GetComponent<JednostkaBojowa>().Animacja += NaZdarzenie; }
    void OnDisable() { GetComponent<JednostkaBojowa>().Animacja -= NaZdarzenie; }

    void NaZdarzenie(string nazwa, float czas)
    {
        switch (nazwa)
        {
            case "Atak":
                dlugoscAtaku = Mathf.Max(0.2f, czas);
                czasAtaku = 0f;
                break;
            case "Zwyciestwo":
                zwyciestwo = true;
                czasZwyciestwa = 0f;
                break;
            case "Reset":
                zwyciestwo = false;
                dlugoscAtaku = 0f;
                pochylenie = 0f;
                model.localPosition = Vector3.zero;
                model.localRotation = Quaternion.identity;
                poprzedniaPozycja = transform.position;
                break;
        }
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;

        // koła: obrót o tyle, ile przejechał (do przodu dodatnio)
        Vector3 ruch = transform.position - poprzedniaPozycja;
        poprzedniaPozycja = transform.position;
        float droga = Vector3.Dot(ruch, transform.forward);
        if (Mathf.Abs(droga) > 0.0001f)
        {
            foreach (Kolo k in kola)
                k.t.Rotate(transform.right, droga / k.promien * Mathf.Rad2Deg, Space.World);
        }

        if (!jb.Zyje)
            return; // przewraca go JednostkaBojowa

        Jednostka j = jb.Jednostka;
        float t = Time.time;
        Vector3 przesuniecie = Vector3.zero;
        float pochylDocelowy = 0f;

        // bujanie w miejscu (siedzi i oddycha)
        przesuniecie.y = Mathf.Sin(t * 2.2f) * 0.012f;
        float kolysanie = Mathf.Sin(t * 1.3f) * 1.2f;

        if (j.WRuchu)
        {
            // jazda: lekko do przodu, w szarży mocno i z podskakiwaniem
            pochylDocelowy = j.Szarzuje ? 14f : 5f;
            przesuniecie.y += Mathf.Abs(Mathf.Sin(t * (j.Szarzuje ? 22f : 12f))) * (j.Szarzuje ? 0.04f : 0.015f);
            kolysanie = 0f;
        }

        // atak: szybki wypad do przodu i wolniejszy powrót
        if (dlugoscAtaku > 0f)
        {
            czasAtaku += dt;
            float u = czasAtaku / dlugoscAtaku;
            if (u >= 1f)
                dlugoscAtaku = 0f;
            else
            {
                float wypad = u < 0.45f ? Mathf.SmoothStep(0f, 1f, u / 0.45f) : 1f - Mathf.SmoothStep(0f, 1f, (u - 0.45f) / 0.55f);
                przesuniecie.z += wypad * wypadAtaku;
                pochylDocelowy += wypad * 12f;
            }
        }

        pochylenie = Mathf.Lerp(pochylenie, pochylDocelowy, 1f - Mathf.Exp(-10f * dt));
        Quaternion obrot = Quaternion.Euler(pochylenie, 0f, kolysanie);

        // zwycięstwo: na tylnych kołach i obrót w kółko, w pętli
        if (zwyciestwo)
        {
            czasZwyciestwa += dt;
            float cykl = czasZwyciestwa % 3f;
            float wzniesienie = cykl < 0.4f ? cykl / 0.4f : cykl < 2.2f ? 1f : cykl < 2.6f ? 1f - (cykl - 2.2f) / 0.4f : 0f;
            wzniesienie = Mathf.SmoothStep(0f, 1f, wzniesienie);
            float obrotY = cykl >= 0.4f && cykl < 2.2f ? (cykl - 0.4f) / 1.8f * 360f : 0f;
            obrot = Quaternion.Euler(0f, obrotY, 0f) * Quaternion.Euler(-katWheelie * wzniesienie, 0f, 0f);
            przesuniecie = Vector3.zero;
        }

        // podrzucony przez wrogiego Czeczka
        if (jb.Podrzut > 0f || jb.ObrotPodrzutu != 0f)
        {
            obrot = Quaternion.Euler(jb.ObrotPodrzutu, 0f, 0f);
            przesuniecie = new Vector3(0f, jb.Podrzut, 0f);
        }

        // obrót wokół osi tylnych kół, żeby przy wheelie przód szedł w górę, a tył zostawał na ziemi
        model.localRotation = obrot;
        model.localPosition = osTylnychKol - obrot * osTylnychKol + przesuniecie;
    }
}
