using UnityEngine;
using UnityEngine.SceneManagement;

// Muzyka gry: sama wie, co grać. Menu - "Belfer WMiI", przygotowanie do walki - playlista "Przygotowanie_*",
// walka - playlista "Walka_*". Przy zmianie fazy jeden utwór spokojnie się wycisza, a drugi wchodzi (przenikanie).
// Utwory z Resources/Muzyka. Istnieje sama od startu gry i przeżywa zmianę sceny.
public class Muzyka : MonoBehaviour
{
    public enum Tryb { Brak, Menu, Przygotowanie, Walka }

    const float CzasPrzenikania = 2.5f;
    const string KluczMuzyki = "glosnoscMuzyki", KluczGry = "glosnoscGry";

    public static Muzyka Instancja { get; private set; }

    // głośność 0-1, zapamiętana między uruchomieniami
    public static float GlosnoscMuzyki
    {
        get { return PlayerPrefs.GetFloat(KluczMuzyki, 0.6f); }
        set { PlayerPrefs.SetFloat(KluczMuzyki, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
    }

    // lektor (niezależnie od dźwięków gry i muzyki)
    public static float GlosnoscLektora
    {
        get { return PlayerPrefs.GetFloat("glosnoscLektora", 1f); }
        set { PlayerPrefs.SetFloat("glosnoscLektora", Mathf.Clamp01(value)); PlayerPrefs.Save(); }
    }

    // dźwięki gry (na razie całość dźwięku poza muzyką i lektorem)
    public static float GlosnoscGry
    {
        get { return PlayerPrefs.GetFloat(KluczGry, 1f); }
        set { PlayerPrefs.SetFloat(KluczGry, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
    }

    AudioClip[] menu, przygotowanie, walka;
    AudioSource[] zrodla = new AudioSource[2];
    int aktywne;              // które źródło gra teraz
    float[] glosnosc = new float[2];   // względna głośność źródeł (0-1) przy przenikaniu
    Tryb tryb = Tryb.Brak;
    AudioClip ostatni;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Uruchom()
    {
        if (Instancja != null)
            return;
        GameObject g = new GameObject("Muzyka");
        DontDestroyOnLoad(g);
        g.AddComponent<Muzyka>();
    }

    void Awake()
    {
        Instancja = this;
        menu = Resources.LoadAll<AudioClip>("Muzyka");
        System.Collections.Generic.List<AudioClip> m = new System.Collections.Generic.List<AudioClip>(),
            p = new System.Collections.Generic.List<AudioClip>(), w = new System.Collections.Generic.List<AudioClip>();
        foreach (AudioClip c in menu)
        {
            if (c.name.StartsWith("Menu")) m.Add(c);
            else if (c.name.StartsWith("Przygotowanie")) p.Add(c);
            else if (c.name.StartsWith("Walka")) w.Add(c);
        }
        menu = m.ToArray();
        przygotowanie = p.ToArray();
        walka = w.ToArray();
        for (int i = 0; i < 2; i++)
        {
            zrodla[i] = gameObject.AddComponent<AudioSource>();
            zrodla[i].playOnAwake = false;
            zrodla[i].loop = false;
            zrodla[i].spatialBlend = 0f;
            zrodla[i].ignoreListenerVolume = true;   // głośność gry nie ścisza muzyki
        }
        AudioListener.volume = GlosnoscGry;
    }

    // co grać teraz: w scenie gry według fazy rundy, gdzie indziej muzyka menu
    Tryb Potrzebny()
    {
        Walka w = Walka.Instancja;
        if (w != null)
            return w.Faza == FazaRundy.Planowanie ? Tryb.Przygotowanie : Tryb.Walka;
        return Tryb.Menu;
    }

    AudioClip[] Lista(Tryb t) { return t == Tryb.Menu ? menu : t == Tryb.Przygotowanie ? przygotowanie : walka; }

    void Update()
    {
        AudioListener.volume = GlosnoscGry;
        Tryb potrzebny = Potrzebny();
        if (potrzebny != tryb)
        {
            tryb = potrzebny;
            Zagraj(Losuj(Lista(tryb)));
        }
        else if (!zrodla[aktywne].isPlaying && Lista(tryb).Length > 0 && Application.isFocused)
        {
            // utwór się skończył - następny z tej samej listy (menu gra w kółko)
            Zagraj(Losuj(Lista(tryb)));
        }

        // przenikanie: aktywne rośnie, drugie gaśnie
        float krok = Time.unscaledDeltaTime / CzasPrzenikania;
        for (int i = 0; i < 2; i++)
        {
            glosnosc[i] = Mathf.MoveTowards(glosnosc[i], i == aktywne ? 1f : 0f, krok);
            zrodla[i].volume = glosnosc[i] * GlosnoscMuzyki;
            if (i != aktywne && glosnosc[i] <= 0f && zrodla[i].isPlaying)
                zrodla[i].Stop();
        }
    }

    // losowo, bez powtórek: każda lista ma swój "worek" utworów; gdy się skończy - nowy, przetasowany
    // (pierwszy z nowego worka nie jest tym, który właśnie grał)
    readonly System.Collections.Generic.Dictionary<AudioClip[], System.Collections.Generic.List<AudioClip>> worki =
        new System.Collections.Generic.Dictionary<AudioClip[], System.Collections.Generic.List<AudioClip>>();

    AudioClip Losuj(AudioClip[] lista)
    {
        if (lista == null || lista.Length == 0)
            return null;
        System.Collections.Generic.List<AudioClip> worek;
        if (!worki.TryGetValue(lista, out worek) || worek.Count == 0)
        {
            worek = new System.Collections.Generic.List<AudioClip>(lista);
            for (int i = worek.Count - 1; i > 0; i--)
            {
                int k = Random.Range(0, i + 1);
                AudioClip t = worek[i]; worek[i] = worek[k]; worek[k] = t;
            }
            if (worek.Count > 1 && worek[worek.Count - 1] == ostatni)
            {
                AudioClip t = worek[0]; worek[0] = worek[worek.Count - 1]; worek[worek.Count - 1] = t;
            }
            worki[lista] = worek;
        }
        AudioClip c = worek[worek.Count - 1];
        worek.RemoveAt(worek.Count - 1);
        ostatni = c;
        return c;
    }

    void Zagraj(AudioClip c)
    {
        if (c == null)
            return;
        aktywne = 1 - aktywne;
        AudioSource z = zrodla[aktywne];
        z.clip = c;
        z.time = 0f;
        z.Play();
    }
}
