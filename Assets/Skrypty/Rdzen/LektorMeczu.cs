using UnityEngine;

// Kiedy lektor mówi w meczu (Singleplayer, Multiplayer; Debug bez lektora). Dodawany przez Gra.
// Start walki: losowo "Walka" albo "Przepowiednia" (Wydaje mi się, że wygrasz) - po przepowiedni na koniec
// "Miałem rację" / "Pomyliłem się" zamiast zwykłego wyniku. Wynik: seria (3. i 5. z rzędu), szanse
// w Singleplayerze (zostały 2 / 1), inaczej Wygrana / Przegrana. Nowy etap, 50+ złota, mało życia (multi).
public class LektorMeczu : MonoBehaviour
{
    Gra gra;
    bool przepowiednia, bogaty, maloZycia;
    int etap;

    void Start()
    {
        gra = GetComponent<Gra>();
        etap = gra.Etap;
        Walka.WalkaRozpoczeta += Start_Walki;
        Walka.WalkaZakonczona += Koniec_Walki;
        Walka.NowaRundaGotowa += NowaRunda;
        Lektor.Powiedz("StartMeczu");
    }

    void OnDestroy()
    {
        Walka.WalkaRozpoczeta -= Start_Walki;
        Walka.WalkaZakonczona -= Koniec_Walki;
        Walka.NowaRundaGotowa -= NowaRunda;
    }

    void Start_Walki()
    {
        przepowiednia = false;
        if (gra.RundaFinalu && Lektor.Ma("Final"))
        {
            Lektor.PowiedzTeraz("Final");
            return;
        }
        // losowo spośród wszystkich nagrań "Walka" i przepowiedni (każde nagranie z równą szansą)
        // multi, walka z graczem: dochodzą nagrania "Rywal" (poznaj swojego rywala)
        int wersjiWalki = Lektor.Ile("Walka"), wersjiPrzepowiedni = Lektor.Ile("Przepowiednia");
        int wersjiRywala = SiecMeczu.Aktywny && !gra.RundaPvE ? Lektor.Ile("Rywal") : 0;
        int razem = wersjiWalki + wersjiPrzepowiedni + wersjiRywala;
        if (razem == 0)
            return;
        int los = Random.Range(0, razem);
        przepowiednia = los < wersjiPrzepowiedni;
        Lektor.PowiedzTeraz(przepowiednia ? "Przepowiednia" : los < wersjiPrzepowiedni + wersjiRywala ? "Rywal" : "Walka");
    }

    void Koniec_Walki(bool wygrana)
    {
        if (gra.KoniecGry)
            return;
        if (przepowiednia)
        {
            Lektor.Powiedz(wygrana ? "MialemRacje" : "Pomylilem");
            przepowiednia = false;
            return;
        }
        // seria po tej walce (wynik zapisze się dopiero przy następnej rundzie)
        int s = gra.Seria;
        int nowa = gra.RundaPvE ? s : wygrana ? (s > 0 ? s + 1 : 1) : (s < 0 ? s - 1 : -1);   // trening nie zmienia serii
        // Singleplayer: ile szans zostanie (rozgrzewka z pionkami ich nie zabiera)
        if (!wygrana && gra.Ustawienia.szanse && !gra.RundaPvE)
        {
            int zostanie = gra.Zycie - 1;
            if (zostanie == 2 && Lektor.Ma("Szanse2")) { Lektor.Powiedz("Szanse2"); return; }
            if (zostanie == 1 && Lektor.Ma("Szanse1")) { Lektor.Powiedz("Szanse1"); return; }
            if (zostanie <= 0) return;   // koniec meczu - powie Pojedynek
        }
        if ((nowa == 3 || nowa == 5) && Lektor.Ma("SeriaWygranych")) { Lektor.Powiedz("SeriaWygranych"); return; }
        if ((nowa == -3 || nowa == -5) && Lektor.Ma("SeriaPrzegranych")) { Lektor.Powiedz("SeriaPrzegranych"); return; }
        Lektor.Powiedz(wygrana ? "Wygrana" : "Przegrana");
    }

    void NowaRunda()
    {
        if (gra.KoniecMeczu)
            return;
        if (gra.Etap != etap)
        {
            etap = gra.Etap;
            if (etap >= 2)
                Lektor.Powiedz("NowyEtap");
        }
        if (!bogaty && gra.Zloto >= 50)
        {
            bogaty = true;
            Lektor.Powiedz("Bogaty");
        }
        if (!maloZycia && !gra.Ustawienia.szanse && gra.Zycie < 20)
        {
            maloZycia = true;
            Lektor.Powiedz("MaloZycia");
        }
    }
}
