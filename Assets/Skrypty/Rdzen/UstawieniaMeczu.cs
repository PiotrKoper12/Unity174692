public enum TrybGry { Debug, Singleplayer, Multiplayer }

// Ustawienia meczu - wszystkie tryby gry to ten sam rdzeń z innymi ustawieniami.
// Menu główne ustawia Wybrane przed załadowaniem sceny gry; bez tego (np. Play prosto w scenie) jest Debug.
[System.Serializable]
public class UstawieniaMeczu
{
    public TrybGry tryb = TrybGry.Debug;
    public int liczbaGraczy = 1;
    public float czasPlanowania = 0f;     // sekundy; 0 = bez limitu (SPACJA startuje walkę)
    public int ostatniEtap = 0;           // 0 = bez końca
    public int zycieNaStart = 0;          // 0 = jak w inspektorze Gra (Debug: 3)
    public bool szanse = false;           // każda przegrana = -1 życie (szansa), jak w Tocker's Trials; inaczej obrażenia jak w TFT
    public int[] rundWEtapach = null;     // ile rund ma etap 1, 2, ...; null = jak w TFT (3, potem po 6)
    public int[] rozmiarPuli = { 30, 25, 18, 10, 9 };   // kopie każdej postaci o koszcie 1..5 (3★ = 9 kopii)

    public static UstawieniaMeczu Wybrane;
    public static UstawieniaMeczu Aktualne { get { return Wybrane ?? Debug(); } }

    // obecna piaskownica: panel Debug, testowi przeciwnicy, bez zegara
    public static UstawieniaMeczu Debug()
    {
        return new UstawieniaMeczu();
    }

    // solo na bota (jak Tocker's Trials): 3 szanse, bot z gotowymi składami bez życia,
    // etapy 3/5/5/5/5/5/3 rundy, ostatnia runda etapu to szef, 7-3 to finał
    public static UstawieniaMeczu Singleplayer()
    {
        return new UstawieniaMeczu
        {
            tryb = TrybGry.Singleplayer, liczbaGraczy = 2, czasPlanowania = 0f, ostatniEtap = 7, zycieNaStart = 3, szanse = true,
            rundWEtapach = new[] { 3, 5, 5, 5, 5, 5, 3 },
            rozmiarPuli = new[] { 22, 18, 15, 11, 10 }
        };
    }

    public static UstawieniaMeczu Multiplayer(int gracze)
    {
        return new UstawieniaMeczu
        {
            tryb = TrybGry.Multiplayer, liczbaGraczy = UnityEngine.Mathf.Clamp(gracze, 2, 4), czasPlanowania = 30f,
            zycieNaStart = gracze <= 2 ? 70 : 100,   // pojedynek krótszy (~20 min), 3-4 graczy jak w TFT
            rozmiarPuli = PulaDla(gracze)
        };
    }

    // kopie każdej postaci w puli zależnie od liczby graczy. Tańsze: tyle, żeby dwóch graczy zbierających tę samą
    // postać realnie sobie przeszkadzało (przy 4 graczach dwie 3★ z kart za 1-2 mieszczą się na styk).
    // Za 4 i 5 zawsze 11 / 10 - 3★ (9 kopii) da się zrobić, ale rywal z 2-3 kopiami potrafi to zablokować.
    public static int[] PulaDla(int gracze)
    {
        switch (UnityEngine.Mathf.Clamp(gracze, 2, 4))
        {
            case 2: return new[] { 18, 15, 12, 11, 10 };
            case 3: return new[] { 20, 16, 13, 11, 10 };
            default: return new[] { 22, 18, 14, 11, 10 };
        }
    }
}
