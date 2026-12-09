using System.Collections.Generic;
using UnityEngine;

// Lektor: kwestie z Resources/Lektor nazwane "Grupa_N.mp3" (np. Wygrana_1..4) - Powiedz("Wygrana") losuje wersję
// (bez powtórki tej samej z rzędu). Kwestie idą po kolei (kolejka), nie nakładają się. Cisza na początku i końcu
// plików jest już przycięta w samych plikach. Efekty ("Efekt_*.mp3", np. awans poziomu) grają od razu, obok lektora.
// Głośność: własny suwak (Opcje -> Głośność lektora); efekty jak dźwięki gry. Żyje między scenami.
public class Lektor : MonoBehaviour
{
    static Lektor instancja;
    readonly Dictionary<string, List<AudioClip>> grupy = new Dictionary<string, List<AudioClip>>();
    readonly Dictionary<string, AudioClip> ostatnie = new Dictionary<string, AudioClip>();
    readonly Queue<AudioClip> kolejka = new Queue<AudioClip>();
    AudioSource glos, efekty;

    static Lektor Instancja
    {
        get
        {
            if (instancja == null)
            {
                GameObject g = new GameObject("Lektor");
                DontDestroyOnLoad(g);
                instancja = g.AddComponent<Lektor>();
            }
            return instancja;
        }
    }

    void Awake()
    {
        glos = gameObject.AddComponent<AudioSource>();
        efekty = gameObject.AddComponent<AudioSource>();
        foreach (AudioSource a in new[] { glos, efekty })
        {
            a.playOnAwake = false;
            a.spatialBlend = 0f;
        }
        glos.ignoreListenerVolume = true;   // lektor ma własny suwak (Opcje -> Głośność lektora)
        foreach (AudioClip c in Resources.LoadAll<AudioClip>("Lektor"))
        {
            int p = c.name.LastIndexOf('_');
            bool wersja = p > 0 && int.TryParse(c.name.Substring(p + 1), out int _);
            string grupa = wersja ? c.name.Substring(0, p) : c.name;
            List<AudioClip> l;
            if (!grupy.TryGetValue(grupa, out l))
                grupy[grupa] = l = new List<AudioClip>();
            l.Add(c);   // pliki są już przycięte z ciszy
        }
    }

    public static bool Ma(string grupa) { return Instancja.grupy.ContainsKey(grupa); }
    public static int Ile(string grupa) { List<AudioClip> l; return Instancja.grupy.TryGetValue(grupa, out l) ? l.Count : 0; }

    // kwestia lektora (w kolejce za tym, co właśnie mówi); brak nagrań grupy = cisza
    public static void Powiedz(string grupa)
    {
        AudioClip c = Instancja.Losuj(grupa);
        if (c == null)
            return;
        // nie zbieraj zaległości - najwyżej jedna kwestia czeka
        while (Instancja.kolejka.Count > 1)
            Instancja.kolejka.Dequeue();
        Instancja.kolejka.Enqueue(c);
    }

    // kwestia od razu (przerywa poprzednią i czyści kolejkę) - np. wynik walki
    public static void PowiedzTeraz(string grupa)
    {
        AudioClip c = Instancja.Losuj(grupa);
        if (c == null)
            return;
        Instancja.kolejka.Clear();
        Instancja.glos.Stop();
        Instancja.kolejka.Enqueue(c);
    }

    // krótki efekt (np. Efekt_PoziomWyzej) - gra od razu, obok lektora
    public static void Efekt(string nazwa)
    {
        AudioClip c = Instancja.Losuj(nazwa);
        if (c != null)
            Instancja.efekty.PlayOneShot(c, 0.9f);
    }

    AudioClip Losuj(string grupa)
    {
        List<AudioClip> l;
        if (!grupy.TryGetValue(grupa, out l) || l.Count == 0)
            return null;
        AudioClip ost;
        ostatnie.TryGetValue(grupa, out ost);
        AudioClip c;
        int proby = 0;
        do c = l[Random.Range(0, l.Count)]; while (l.Count > 1 && c == ost && ++proby < 10);
        ostatnie[grupa] = c;
        return c;
    }

    void Update()
    {
        glos.volume = Muzyka.GlosnoscLektora;
        if (!glos.isPlaying && kolejka.Count > 0)
        {
            glos.clip = kolejka.Dequeue();
            glos.Play();
        }
    }
}
