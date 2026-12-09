using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Łup w meczu: z pokonanych przeciwników wypadają złote kule ze znakiem zapytania.
// Rundy z pionkami mają stały pakiet łupu (bez pecha): etap 1 - składnik + 1 zł na rundę, etapy 2-4 - 2 składniki
// + 2 zł, od etapu 5 - gotowy przedmiot + 3 zł; pakiet rozkłada się na pionki w kolejności padania (z niepokonanych
// pionków nic nie wypada). Walki z botem w Singleplayerze - losowo (szef częściej); w Multiplayerze łup tylko z pionków.
// Po zakończeniu walki kule po kolei lecą na ławkę gracza; po doleceniu dają złoto (dźwięk monety)
// albo składnik do ekwipunku (dźwięk wpadającego składnika). Własne dźwięki: Resources/Dzwieki/Moneta
// i Resources/Dzwieki/Skladnik (przycinane z ciszy i wyrównywane) - bez nich dźwięki są generowane w kodzie.
public class LupPrzeciwnikow : MonoBehaviour
{
    class Kula
    {
        public GameObject obiekt;
        public Transform napis;
        public int zloto;            // >0 - złoto
        public Przedmiot przedmiot;  // gdy zloto == 0 (składnik albo gotowy)
        public float faza;
    }

    readonly List<Kula> kule = new List<Kula>();

    // pakiet łupu rundy z pionkami: dla k-tego pokonanego pionka lista nagród (złoto > 0 albo przedmiot)
    class Nagroda
    {
        public int zloto;
        public Przedmiot przedmiot;
    }
    List<List<Nagroda>> pakiet;
    int pokonanych;
    Gra gra;
    AudioSource zrodlo;
    AudioClip moneta, wpadniecie;
    Font czcionka;
    bool leca;

    void Start()
    {
        gra = Gra.Instancja;
        czcionka = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        zrodlo = gameObject.AddComponent<AudioSource>();
        zrodlo.playOnAwake = false;
        zrodlo.spatialBlend = 0f;
        AudioClip m = Resources.Load<AudioClip>("Dzwieki/Moneta"), w = Resources.Load<AudioClip>("Dzwieki/Skladnik");
        moneta = m != null ? Przytnij(m) : DzwiekMonety();
        wpadniecie = w != null ? Przytnij(w) : DzwiekSkladnika();
        Walka.JednostkaPadla += Padla;
        Walka.NowaRundaGotowa += WydajReszte;
        Walka.WalkaRozpoczeta += Start_Walki;
    }

    void OnDestroy()
    {
        Walka.JednostkaPadla -= Padla;
        Walka.NowaRundaGotowa -= WydajReszte;
        Walka.WalkaRozpoczeta -= Start_Walki;
    }

    // start rundy z pionkami: pakiet łupu rozłożony na pionki
    void Start_Walki()
    {
        pakiet = null;
        pokonanych = 0;
        if (gra == null || !gra.RundaPvE)
            return;
        int pionki = 0;
        foreach (JednostkaBojowa j in JednostkaBojowa.Wszystkie)
            if (j.Druzyna == Walka.StronaRywala && !j.przywolany && j.Jednostka.Pole != null && !j.Jednostka.Pole.NaLawce)
                pionki++;
        if (pionki == 0)
            return;
        List<Nagroda> nagrody = new List<Nagroda>();
        Skladnik Losowy() { return (Skladnik)Random.Range(0, Przedmioty.Liczba); }
        if (gra.Etap <= 1)
        {
            nagrody.Add(new Nagroda { przedmiot = new Przedmiot(Losowy()) });
            nagrody.Add(new Nagroda { zloto = 1 });
        }
        else if (gra.Etap <= 4)
        {
            nagrody.Add(new Nagroda { przedmiot = new Przedmiot(Losowy()) });
            nagrody.Add(new Nagroda { przedmiot = new Przedmiot(Losowy()) });
            nagrody.Add(new Nagroda { zloto = 2 });
        }
        else
        {
            nagrody.Add(new Nagroda { przedmiot = new Przedmiot(Losowy(), Losowy()) });
            nagrody.Add(new Nagroda { zloto = 3 });
        }
        // rozłożenie: nagrody na kolejne pionki; więcej nagród niż pionków - ostatnie dokładają się od początku
        pakiet = new List<List<Nagroda>>();
        for (int i = 0; i < pionki; i++)
            pakiet.Add(new List<Nagroda>());
        // przemieszane miejsca, żeby złoto nie zawsze padało z tego samego pionka
        for (int i = 0; i < nagrody.Count; i++)
        {
            int k = Random.Range(i, nagrody.Count);
            Nagroda t = nagrody[i]; nagrody[i] = nagrody[k]; nagrody[k] = t;
        }
        for (int i = 0; i < nagrody.Count; i++)
            pakiet[i % pionki].Add(nagrody[i]);
    }

    // szanse na kulę i jej zawartość: pionki często (rozgrzewka daje pierwsze składniki), bot rzadziej, szef częściej
    void Padla(JednostkaBojowa j)
    {
        if (j == null || j.Druzyna != Walka.StronaRywala || j.przywolany || gra == null)
            return;
        bool pve = gra.RundaPvE, szef = gra.RundaSzefa;
        if (SiecMeczu.Aktywny && !pve)
            return;   // multi: łup tylko z pionków (jak w TFT)
        if (pve)
        {
            // pionki: kolejna część stałego pakietu
            if (pakiet == null || pokonanych >= pakiet.Count)
                return;
            List<Nagroda> moje = pakiet[pokonanych++];
            for (int n = 0; n < moje.Count; n++)
            {
                Kula kp = new Kula { faza = Random.value * 6f, zloto = moje[n].zloto, przedmiot = moje[n].przedmiot };
                kp.obiekt = StworzKule(j.transform.position + Vector3.up * (0.9f + 0.55f * n), out kp.napis);
                kule.Add(kp);
            }
            return;
        }
        float szansa = pve ? 0.6f : szef ? 0.45f : 0.22f;
        if (Random.value > szansa)
            return;
        float naSkladnik = pve ? 0.55f : szef ? 0.5f : 0.35f;
        Kula k = new Kula { faza = Random.value * 6f };
        if (Random.value < naSkladnik)
            k.przedmiot = new Przedmiot((Skladnik)Random.Range(0, 8));
        else
            k.zloto = Random.Range(1, gra.Etap >= 4 ? 4 : 3);
        k.obiekt = StworzKule(j.transform.position + Vector3.up * 0.9f, out k.napis);
        kule.Add(k);
    }

    GameObject StworzKule(Vector3 poz, out Transform napis)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        g.name = "Lup_Kula";
        Destroy(g.GetComponent<Collider>());
        g.transform.position = poz;
        g.transform.localScale = Vector3.one * 0.8f;
        Renderer r = g.GetComponent<Renderer>();
        Material m = Shadery.Material("Universal Render Pipeline/Lit");   // jawnie (domyślny materiał prymitywu w buildzie bywa różowy)
        Color zloty = new Color(1f, 0.78f, 0.18f);
        m.color = zloty;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", zloty);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.85f);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.6f);
        if (m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", zloty * 0.35f);
        }
        r.sharedMaterial = m;

        GameObject t = new GameObject("Znak", typeof(TextMesh));   // TextMesh sam dodaje MeshRenderer
        t.transform.SetParent(g.transform, false);
        TextMesh tm = t.GetComponent<TextMesh>();
        tm.text = "?";
        tm.font = czcionka;
        tm.fontSize = 96;
        tm.characterSize = 0.045f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.fontStyle = FontStyle.Bold;
        tm.color = new Color(0.35f, 0.18f, 0.02f);
        t.GetComponent<MeshRenderer>().sharedMaterial = czcionka.material;
        napis = t.transform;
        return g;
    }

    void Update()
    {
        // kule unoszą się i obracają znakiem do kamery
        Camera kam = WidokWalki.Kamera;
        foreach (Kula k in kule)
        {
            if (k.obiekt == null)
                continue;
            k.faza += Time.deltaTime * 3f;
            if (!leca)
                k.obiekt.transform.position += Vector3.up * Mathf.Sin(k.faza) * 0.002f;
            if (kam != null)
                k.napis.rotation = Quaternion.LookRotation(k.napis.position - kam.transform.position);
            if (kam != null)
                k.napis.position = k.obiekt.transform.position + (kam.transform.position - k.obiekt.transform.position).normalized * 0.42f;
        }
        // po walce kule lecą na ławkę
        Walka w = Walka.Instancja;
        if (!leca && w != null && w.Faza == FazaRundy.Koniec && kule.Count > 0)
            StartCoroutine(LecNaLawke());
    }

    IEnumerator LecNaLawke()
    {
        leca = true;
        Plansza p = Plansza.Instancja;
        Vector3 cel = p != null && p.lawkaGracza.Count > 0 ? p.lawkaGracza[p.lawkaGracza.Count / 2].PozycjaNaPolu + Vector3.up * 0.8f : Vector3.zero;
        List<Kula> lista = new List<Kula>(kule);
        for (int i = 0; i < lista.Count; i++)
        {
            StartCoroutine(Lot(lista[i], cel));
            yield return new WaitForSeconds(0.18f);
        }
    }

    IEnumerator Lot(Kula k, Vector3 cel)
    {
        if (k.obiekt == null)
            yield break;
        Vector3 start = k.obiekt.transform.position;
        float czas = 0.9f, t = 0f;
        while (t < 1f && k.obiekt != null)
        {
            t += Time.deltaTime / czas;
            float s = Mathf.SmoothStep(0f, 1f, t);
            k.obiekt.transform.position = Vector3.Lerp(start, cel, s) + Vector3.up * Mathf.Sin(s * Mathf.PI) * 2.2f;
            yield return null;
        }
        Wydaj(k);
    }

    // nagroda z kuli: złoto albo składnik (pełny ekwipunek - 2 złota zamiast składnika)
    void Wydaj(Kula k)
    {
        if (!kule.Remove(k))
            return;
        if (k.obiekt != null)
        {
            FalaDzwieku.Wypusc(k.obiekt.transform.position, 0.8f, new Color(1f, 0.82f, 0.2f));
            Destroy(k.obiekt);
        }
        if (k.zloto > 0)
        {
            gra.DodajZloto(k.zloto);
            zrodlo.PlayOneShot(moneta, 0.8f);
        }
        else if (gra.DodajPrzedmiot(k.przedmiot))
            zrodlo.PlayOneShot(wpadniecie, 0.9f);
        else
        {
            gra.DodajZloto(2);
            zrodlo.PlayOneShot(moneta, 0.8f);
        }
        if (kule.Count == 0)
            leca = false;
    }

    // nowa runda, a coś jeszcze leci - wydaj od razu
    void WydajReszte()
    {
        StopAllCoroutines();
        foreach (Kula k in new List<Kula>(kule))
            Wydaj(k);
        leca = false;
    }

    // ---------- dźwięki ----------

    // własny plik: bez ciszy na początku i końcu, głośność wyrównana (szczyt 0,9)
    public static AudioClip Przytnij(AudioClip c)
    {
        if (!c.LoadAudioData() && c.loadState != AudioDataLoadState.Loaded)
            return c;
        int kan = c.channels;
        float[] d = new float[c.samples * kan];
        if (!c.GetData(d, 0))
            return c;
        const float prog = 0.01f;
        int pocz = -1, kon = -1;
        float szczyt = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float a = Mathf.Abs(d[i]);
            if (a > prog)
            {
                if (pocz < 0) pocz = i;
                kon = i;
            }
            szczyt = Mathf.Max(szczyt, a);
        }
        if (pocz < 0)
            return c;
        pocz = Mathf.Max(0, pocz / kan - c.frequency / 100);              // 10 ms zapasu
        kon = Mathf.Min(c.samples - 1, kon / kan + c.frequency / 20);   // 50 ms wybrzmienia
        int dl = kon - pocz + 1;
        float wzm = szczyt > 0f ? 0.9f / szczyt : 1f;
        float[] w = new float[dl * kan];
        for (int i = 0; i < w.Length; i++)
            w[i] = d[pocz * kan + i] * wzm;
        AudioClip n = AudioClip.Create(c.name + "_przyciety", dl, kan, c.frequency, false);
        n.SetData(w, 0);
        return n;
    }

    // ---------- dźwięki generowane w kodzie (gdy brak własnych plików) ----------

    // moneta: dwa jasne tony jeden po drugim (ba-ding) z szybkim wygaszeniem
    static AudioClip DzwiekMonety()
    {
        const int hz = 44100;
        float dl = 0.42f;
        float[] d = new float[(int)(hz * dl)];
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)hz;
            float a = t < 0.07f ? Ton(t, 1318.5f, 0.07f) : 0f;
            float b = t >= 0.07f ? Ton(t - 0.07f, 1975.5f, 0.35f) : 0f;
            d[i] = (a + b) * 0.45f;
        }
        AudioClip c = AudioClip.Create("Moneta", d.Length, 1, hz, false);
        c.SetData(d, 0);
        return c;
    }

    static float Ton(float t, float f, float dl)
    {
        float obw = Mathf.Exp(-t * 9f) * Mathf.Clamp01(t * 400f);
        return (Mathf.Sin(2f * Mathf.PI * f * t) + 0.35f * Mathf.Sin(2f * Mathf.PI * f * 2f * t)) * obw * (t < dl ? 1f : 0f);
    }

    // składnik: miękkie stuknięcie (niski ton z opadającą wysokością) i krótki szum
    static AudioClip DzwiekSkladnika()
    {
        const int hz = 44100;
        float[] d = new float[(int)(hz * 0.32f)];
        System.Random r = new System.Random(7);
        float faza = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)hz;
            float f = Mathf.Lerp(420f, 140f, Mathf.Clamp01(t / 0.12f));
            faza += 2f * Mathf.PI * f / hz;
            float ton = Mathf.Sin(faza) * Mathf.Exp(-t * 18f);
            float szum = ((float)r.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 60f) * 0.5f;
            float dzwonek = t > 0.05f ? Mathf.Sin(2f * Mathf.PI * 880f * t) * Mathf.Exp(-(t - 0.05f) * 25f) * 0.25f : 0f;
            d[i] = (ton + szum + dzwonek) * 0.6f * Mathf.Clamp01(t * 600f);
        }
        AudioClip c = AudioClip.Create("Skladnik", d.Length, 1, hz, false);
        c.SetData(d, 0);
        return c;
    }
}
