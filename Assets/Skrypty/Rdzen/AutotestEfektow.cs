using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Ukryty autotest zbudowanej gry (problemy widoczne tylko w buildzie: wycięte shadery, materiały efektów).
// Uruchomienie: "WMiI Fight Tactics.exe -batchmode -testefektow" - bez okna, ale z kartą graficzną.
// Scena Rozgrywka (Debug), postacie po obu stronach, ogłuszenie, fala, paski zdrowia, kula łupu; obraz kamery
// zapisany do Application.persistentDataPath/test_efektow.png, wyjątki policzone w logu, potem wyjście.
// Bez parametru -testefektow nic nie robi.
public class AutotestEfektow : MonoBehaviour
{
    int wyjatkow;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Uruchom()
    {
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-testefektow") < 0)
            return;
        GameObject g = new GameObject("Autotest_Efektow");
        DontDestroyOnLoad(g);
        g.AddComponent<AutotestEfektow>();
    }

    IEnumerator Start()
    {
        Application.logMessageReceived += (tekst, stos, typ) =>
        {
            if (typ == LogType.Exception || typ == LogType.Error)
                wyjatkow++;
        };
        UstawieniaMeczu.Wybrane = UstawieniaMeczu.Debug();
        SceneManager.LoadScene("Rozgrywka");
        for (int i = 0; i < 5; i++)
            yield return null;
        Gra gra = Gra.Instancja;
        gra.PrzygotujPule();
        // po trzech postaciach z każdej strony
        SkladGracza moi = new SkladGracza { strona = Strona.Gracz }, wrogowie = new SkladGracza { strona = Strona.Gracz };
        for (int i = 0; i < 3 && i + 3 < gra.pula.Count; i++)
        {
            moi.postacie.Add(new SkladGracza.Postac { prefab = gra.pula[i].name, wiersz = 3, kolumna = 2 + i, gwiazdki = 1 + i % 3 });
            wrogowie.postacie.Add(new SkladGracza.Postac { prefab = gra.pula[i + 3].name, wiersz = 3, kolumna = 2 + i });
        }
        moi.Postaw(Strona.Gracz, gra.pula, gra.rodzic);
        wrogowie.Postaw(Strona.Przeciwnik, gra.pula, gra.rodzic);
        for (int i = 0; i < 5; i++)
            yield return null;
        // efekty: ogłuszenie (gwiazdki), fala dźwięku
        foreach (JednostkaBojowa j in JednostkaBojowa.Wszystkie.ToArray())
        {
            j.Oglusz(30f);
            FalaDzwieku.Wypusc(j.transform.position, 1.2f, new Color(1f, 0.82f, 0.2f));
        }
        for (int i = 0; i < 20; i++)
            yield return null;
        string plik = System.IO.Path.Combine(Application.persistentDataPath, "test_efektow.png");
        Zrzut(plik);
        Debug.Log("[Autotest] zrzut: " + plik + " | wyjatkow: " + wyjatkow + " | jednostek: " + JednostkaBojowa.Wszystkie.Count);
        yield return null;
        Application.Quit();
    }

    static void Zrzut(string plik)
    {
        Camera kam = Camera.main;
        const int W = 1280, H = 720;
        RenderTexture rt = new RenderTexture(W, H, 24);
        kam.targetTexture = rt;
        kam.Render();
        RenderTexture.active = rt;
        Texture2D t = new Texture2D(W, H, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        t.Apply();
        kam.targetTexture = null;
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes(plik, t.EncodeToPNG());
    }
}
