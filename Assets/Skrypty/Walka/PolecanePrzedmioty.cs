using System.Collections.Generic;

// 6 polecanych gotowych przedmiotów dla każdego bohatera (klucz = nazwa prefabu),
// dobrane do roli: tank, wojownik, strzelec od ataku, mag od ulta, wsparcie.
public static class PolecanePrzedmioty
{
    // zestawy dla bohatera spoza listy (pliki gotowych przedmiotów z Przedmioty.Gotowe)
    static readonly string[] Strzelec = { "Myszka", "Pisak", "ZestawStudenta", "ZawalSerca", "Maszt6G", "DzikiSad" };
    static readonly string[] Wojownik = { "L4", "JablkoDlugopis", "SesjaWToalecie", "DuszaZlodzieja", "Pisak", "KopiaZapasowa" };

    static readonly Dictionary<string, string[]> Bohaterowie = new Dictionary<string, string[]>
    {
        // koszt 1
        { "Wera", new[] { "KulaMocy", "StrojKortowski", "Eduroam", "KopiaZapasowa", "Zapora", "OwocZakazany" } },
        { "Piotr", new[] { "SesjaWToalecie", "L4", "JablkoDlugopis", "Myszka", "DuszaZlodzieja", "KopiaZapasowa" } },
        { "Adrian", new[] { "Myszka", "Pisak", "ZestawStudenta", "NapedPamieci", "Maszt6G", "DuszaZlodzieja" } },
        { "Dominika", new[] { "JablkoDlugopis", "MirekPlany", "OwocZakazany", "PieknaIBestia", "KufelBogow", "Kroplowka" } },
        { "Dima", new[] { "Myszka", "Pisak", "ZawalSerca", "Maszt6G", "ZestawStudenta", "DzikiSad" } },
        { "Wladek", new[] { "KufelBogow", "OwocZakazany", "Komputer", "Kroplowka", "Telefon", "ZestawProwadzacego" } },
        { "Wojtek", new[] { "Maszt6G", "DzikiSad", "ZawalSerca", "Pisak", "Myszka", "NapedPamieci" } },
        // koszt 2
        { "Kondziu", new[] { "L4", "SesjaWToalecie", "JablkoDlugopis", "Myszka", "KopiaZapasowa", "DuszaZlodzieja" } },
        { "Kamila", new[] { "Myszka", "Pisak", "DuszaZlodzieja", "SesjaWToalecie", "ZestawStudenta", "L4" } },
        { "Malina", new[] { "KufelBogow", "ZestawProwadzacego", "Amarena", "PucharCSA", "Komputer", "Cydr" } },
        { "Dioda", new[] { "L4", "Myszka", "SesjaWToalecie", "JablkoDlugopis", "KacMorderca", "KopiaZapasowa" } },
        { "Zakos", new[] { "KulaMocy", "StrojKortowski", "KacMorderca", "Zapora", "Eduroam", "SesjaWToalecie" } },
        // koszt 3
        { "Jackob", new[] { "Myszka", "Pisak", "ZestawStudenta", "Maszt6G", "DuszaZlodzieja", "NapedPamieci" } },
        { "Krzychu", new[] { "Myszka", "Pisak", "ZestawStudenta", "KufelBogow", "NapedPamieci", "DuszaZlodzieja" } },
        { "Karol", new[] { "OstatniaWieczerza", "KulaMocy", "Zapora", "Eduroam", "KacMorderca", "StrojKortowski" } },
        { "Sobczynski", new[] { "Cydr", "Laptop", "Amarena", "KufelBogow", "PieknaIBestia", "MirekPlany" } },
        { "PaniZDziekanatu", new[] { "KufelBogow", "ZestawProwadzacego", "KulaBrzekula", "PucharCSA", "Amarena", "Komputer" } },
        { "Czeresnia", new[] { "KulaMocy", "Zapora", "StrojKortowski", "OstatniaWieczerza", "Kroplowka", "OwocZakazany" } },
        // koszt 4
        { "Dominik", new[] { "JablkoDlugopis", "MirekPlany", "OwocZakazany", "Cydr", "KufelBogow", "Kroplowka" } },
        { "Szypulka", new[] { "Myszka", "Pisak", "L4", "SesjaWToalecie", "DuszaZlodzieja", "ZestawStudenta" } },
        { "Szczypiorek", new[] { "KufelBogow", "ZestawProwadzacego", "PucharCSA", "KulaBrzekula", "Komputer", "Amarena" } },
        // koszt 5
        { "Czeczek", new[] { "L4", "SesjaWToalecie", "KopiaZapasowa", "JablkoDlugopis", "Kroplowka", "DuszaZlodzieja" } },
        { "PioJas", new[] { "DzikiSad", "GranatDymny", "Myszka", "ZawalSerca", "DuszaZlodzieja", "Maszt6G" } },
        { "Dziekan", new[] { "Kroplowka", "KulaMocy", "Zapora", "KacMorderca", "OwocZakazany", "Eduroam" } },
        { "Michal", new[] { "L4", "KacMorderca", "SesjaWToalecie", "JablkoDlugopis", "KopiaZapasowa", "Zapora" } },
    };

    // polecane dla prefabu; nieznany bohater - zestaw wg zasięgu
    public static List<Przedmiot> Dla(string prefab, bool dystans)
    {
        string[] pliki;
        if (prefab == null || !Bohaterowie.TryGetValue(prefab, out pliki))
            pliki = dystans ? Strzelec : Wojownik;
        List<Przedmiot> wynik = new List<Przedmiot>();
        foreach (string plik in pliki)
            foreach (Przedmiot p in Przedmioty.Gotowe())
                if (Przedmioty.Plik(p) == plik)
                {
                    wynik.Add(p);
                    break;
                }
        return wynik;
    }
}
