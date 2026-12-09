using UnityEngine;

// Podgląd planszy innego gracza w meczu sieciowym (klik w jego ikonkę na pasku graczy, tylko w planowaniu).
// Moja drużyna (plansza i ławka) jest zapisywana i zdejmowana, w jej miejscu stoi kopia drużyny tamtego gracza
// - widać jego ustawienie, ławkę, przedmioty i cechy. Kupować i przestawiać nie można. Powrót: klik we własną
// ikonkę albo sam koniec planowania (przed zdjęciem plansz do walki moja drużyna zawsze wraca).
public static class PodgladPlanszy
{
    static SkladGracza moja;

    public static bool Aktywny { get { return moja != null; } }
    public static string Czyja { get; private set; } = "";
    // moja drużyna zapisana na czas podglądu (gdy ktoś ogląda mnie, a ja oglądam kogoś)
    public static string MojaJson { get { return moja != null ? moja.DoJson() : ""; } }

    public static void Pokaz(string json, string nick)
    {
        Walka w = Walka.Instancja;
        Gra g = Gra.Instancja;
        if (w == null || g == null || w.Faza != FazaRundy.Planowanie)
            return;   // odpadli też mogą oglądać
        if (moja == null)
            moja = SkladGracza.Zapisz(Strona.Gracz, true, g.Poziom);
        UsunDruzyne();
        SkladGracza.ZJson(json).Postaw(Strona.Gracz, g.pula, g.rodzic);
        Czyja = nick;
    }

    public static void Zakoncz()
    {
        if (moja == null)
            return;
        UsunDruzyne();
        Gra g = Gra.Instancja;
        if (g != null)
            moja.Postaw(Strona.Gracz, g.pula, g.rodzic);
        moja = null;
        Czyja = "";
    }

    // nowa scena / wyjście z meczu; też na starcie gry (w edytorze stan statyczny przechodzi między sesjami Play)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Wyczysc()
    {
        moja = null;
        Czyja = "";
    }

    // powrót do meczu: drużyna z kopii u sędziego zastępuje to, co stoi
    public static void UsunMojaDruzyne() { UsunDruzyne(); }

    static void UsunDruzyne()
    {
        foreach (JednostkaBojowa j in Object.FindObjectsByType<JednostkaBojowa>(FindObjectsInactive.Include))
        {
            if (j.Druzyna != Strona.Gracz || j.Jednostka == null)
                continue;
            if (j.Jednostka.Pole != null)
                j.Jednostka.ZejdzZPola();
            j.gameObject.SetActive(false);
            Object.Destroy(j.gameObject);
        }
    }
}
