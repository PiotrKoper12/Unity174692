using System.Collections.Generic;
using UnityEngine;

// Kij Kamili rzucony jak bumerang: leci łukiem do najdalszego wroga, wirując,
// trafia go i każdego wroga po drodze, po czym zawraca drugim łukiem do jej dłoni.
// W drodze powrotnej trafia jeszcze raz (słabiej). Cel dostaje kijem w głowę i jest ogłuszony.
// Po złapaniu kij wraca do ręki (zdarzenie "Powrot"), a Kamila łapie rytm: szybsze ataki i leczenie z zadanych obrażeń.
public class BumerangKamili : MonoBehaviour
{
    const float Predkosc = 9f;          // m/s
    const float Wygiecie = 0.35f;       // jak mocno łuk odchodzi w bok (część długości lotu)
    const float Obroty = 2.5f;          // obroty na sekundę
    const float PromienTrafienia = 0.8f;
    const float WysokoscLotu = 1.1f;
    const float ObrazeniaPowrotu = 0.5f;

    JednostkaBojowa rzucajacy, cel;
    Transform dlon;
    float obr;
    bool krytyk;
    Vector3 start, koniec, bok;
    float t, czasTam;
    bool wraca;
    Vector3 startPowrotu;
    float czasPowrotu;
    readonly HashSet<JednostkaBojowa> trafieni = new HashSet<JednostkaBojowa>();
    float zadane;   // ile obrażeń zadał (do leczenia po złapaniu)

    public static void Rzuc(JednostkaBojowa rzucajacy, JednostkaBojowa cel, RekwizytWDloni kij, float obr, bool krytyk)
    {
        GameObject g = kij != null ? kij.Kopia() : null;
        if (g == null)
        {
            // bez modelu kija: po prostu trafia
            cel.OtrzymajObrazenia(obr, rzucajacy, krytyk, true);
            return;
        }
        g.name = "Bumerang";
        BumerangKamili b = g.AddComponent<BumerangKamili>();
        b.rzucajacy = rzucajacy;
        b.cel = cel;
        b.dlon = kij.Rekwizyt != null ? kij.Rekwizyt.parent : rzucajacy.transform;
        b.obr = obr;
        b.krytyk = krytyk;
        b.start = g.transform.position;
        b.koniec = cel.PunktCelowania;
        Vector3 d = b.koniec - b.start;
        d.y = 0f;
        b.bok = Vector3.Cross(Vector3.up, d.normalized);
        b.czasTam = Mathf.Max(0.25f, Vector3.Distance(b.start, b.koniec) / Predkosc);
    }

    void Update()
    {
        // koniec rundy w trakcie lotu - kij i tak wraca do ręki (zdarzenie "Reset")
        if (rzucajacy == null || Walka.Instancja == null || !Walka.Instancja.TrwaWalka)
        {
            Destroy(gameObject);
            return;
        }
        t += Time.deltaTime;
        transform.Rotate(Vector3.up, 360f * Obroty * Time.deltaTime, Space.World);

        if (!wraca)
        {
            // cel się rusza / ginie - lecimy do miejsca, gdzie jest (był)
            if (cel != null && cel.Zyje)
                koniec = cel.PunktCelowania;
            float u = Mathf.Clamp01(t / czasTam);
            transform.position = Luk(start, koniec, u, 1f);
            TrafPoDrodze(1f);
            if (u >= 1f)
            {
                if (cel != null && cel.Zyje && !trafieni.Contains(cel))
                    Traf(cel, 1f);
                wraca = true;
                trafieni.Clear();
                t = 0f;
                startPowrotu = transform.position;
                czasPowrotu = czasTam;
            }
        }
        else
        {
            Vector3 cel = dlon != null ? dlon.position : rzucajacy.PunktCelowania;
            float u = Mathf.Clamp01(t / czasPowrotu);
            // drugi łuk po drugiej stronie - razem kształt bumerangu
            transform.position = Luk(startPowrotu, cel, u, -1f);
            TrafPoDrodze(ObrazeniaPowrotu);
            if (u >= 1f || rzucajacy == null || !rzucajacy.Zyje)
                Zlap();
        }
    }

    Vector3 Luk(Vector3 a, Vector3 b, float u, float strona)
    {
        float dl = Vector3.Distance(a, b);
        float s = Mathf.Sin(u * Mathf.PI);
        return Vector3.Lerp(a, b, u) + bok * (strona * s * dl * Wygiecie) + Vector3.up * (s * WysokoscLotu * 0.3f);
    }

    void TrafPoDrodze(float mnoznik)
    {
        if (rzucajacy == null)
            return;
        foreach (JednostkaBojowa j in JednostkaBojowa.Wszystkie)
        {
            if (j.Druzyna == rzucajacy.Druzyna || !j.Zyje || trafieni.Contains(j))
                continue;
            if (j.Jednostka.Pole == null || j.Jednostka.Pole.NaLawce)
                continue;
            Vector3 d = j.PunktCelowania - transform.position;
            d.y *= 0.5f;
            if (d.magnitude <= PromienTrafienia)
                Traf(j, mnoznik);
        }
    }

    void Traf(JednostkaBojowa j, float mnoznik)
    {
        trafieni.Add(j);
        float hp = j.Zdrowie + j.Tarcza;
        if (j.OtrzymajObrazenia(obr * mnoznik, rzucajacy, krytyk, true))
        {
            zadane += Mathf.Max(0f, hp - (j.Zdrowie + j.Tarcza));
            // główny cel dostaje kijem w głowę
            if (j == cel && !wraca)
                j.Oglusz(rzucajacy.statystyki.czasOgluszenia);
        }
    }

    void Zlap()
    {
        rzucajacy.ZlapanoBumerang();
        if (rzucajacy.Zyje)
        {
            rzucajacy.Przyspiesz(0.4f, 4f);
            rzucajacy.Ulecz(zadane * 0.2f);
        }
        Destroy(gameObject);
    }
}
