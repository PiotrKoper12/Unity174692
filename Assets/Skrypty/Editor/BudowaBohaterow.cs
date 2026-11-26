using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Składa bohaterów z plików Mixamo: ustawienia importu (Humanoid, przycięcie klipów),
// animator, statystyki i prefab. Menu: WMiI Fight Tactics > Zbuduj bohaterów.
// Można puszczać wiele razy - nadpisuje animatory i prefaby, statystyk nie rusza jak już są.
public static class BudowaBohaterow
{
    const string Folder = "Assets/Modele/Bohaterowie/";
    const string FolderPrefabow = "Assets/Prefaby/";
    const string FolderStatystyk = "Assets/Dane/Statystyki/";
    const float WysokoscDocelowa = 1.75f; // jak Adrian

    // jeden klip: plik, klatki (-1 = cały), pętla, czy zostaje w miejscu (taniec chodzący po planszy)
    class Klip
    {
        public string plik;
        public int od = -1, doKlatki = -1;
        public bool petla, wMiejscu, opada;
        public Klip(string plik) { this.plik = plik; }
    }

    class Bohater
    {
        public string nazwa, folder, prefiks, model;
        public Klip bezczynnosc, chod, atak, ult, smierc, zwyciestwo;
        public float momentAtaku, momentUlta;
        public float[] momentyCiosow;   // seria: kilka trafień w jednej animacji ataku
        public bool dystansowy;
        public bool ultWPetli; // ult kręci się w kółko aż gra go wyłączy (UltTrwa)
        public System.Action<GameObject, Transform> dodatki; // rekwizyty itp. (prefab, model)
        public RodzajPocisku pocisk = RodzajPocisku.Kartka, pociskSpecjalny = RodzajPocisku.ZloteX;
        public System.Action<Statystyki> statystyki;
    }

    static Klip K(string plik, int od = -1, int doKlatki = -1) { return new Klip(plik) { od = od, doKlatki = doKlatki }; }

    // koszt i cechy (klasy) z tabeli składu - nadpisują to, co jest w statystykach
    static readonly Dictionary<string, KeyValuePair<int, Cecha[]>> Sklad = new Dictionary<string, KeyValuePair<int, Cecha[]>>
    {
        { "Czeczek", K2(5, Cecha.Specjalista, Cecha.Matematyk) },
        { "Wera", K2(1, Cecha.Kujon, Cecha.Matematyk) },
        { "Piotr", K2(1, Cecha.RWSS, Cecha.Siatkarz) },
        { "Dominik", K2(4, Cecha.RWSS, Cecha.Imprezowicz) },
        { "PioJas", K2(5, Cecha.Wykladowca, Cecha.SerceWydzialu) },
        { "Dziekan", K2(5, Cecha.Dziekanat, Cecha.Wykladowca, Cecha.SerceWydzialu) },
        { "Adrian", K2(1, Cecha.Wykladowca, Cecha.WiecznyStudent) },
        { "Kondziu", K2(2, Cecha.Imprezowicz, Cecha.RWSS) },
        { "Jackob", K2(3, Cecha.WiecznyStudent, Cecha.Specjalista) },
        { "Michal", K2(5, Cecha.Prezes, Cecha.Tequila, Cecha.RWSS) },
        { "Kamila", K2(2, Cecha.RWSS, Cecha.Matematyk) },
        { "Krzychu", K2(3, Cecha.Imprezowicz, Cecha.Specjalista) },
        { "Karol", K2(3, Cecha.RWSS, Cecha.Tequila) },
        { "Malina", K2(2, Cecha.Specjalista, Cecha.Kujon) },
        { "Szypulka", K2(4, Cecha.Siatkarz, Cecha.Wykladowca, Cecha.Imprezowicz) },
        { "Dioda", K2(2, Cecha.Siatkarz, Cecha.Wykladowca) },
        { "Czeresnia", K2(3, Cecha.WiecznyStudent, Cecha.Wykladowca, Cecha.Matematyk) },
        { "Szczypiorek", K2(4, Cecha.Dziekanat, Cecha.Wykladowca, Cecha.Matematyk) },
        { "Sobczynski", K2(3, Cecha.Prezes, Cecha.Kujon) },
        { "Dominika", K2(1, Cecha.Prezes, Cecha.Kujon) },
        { "Dima", K2(1, Cecha.Imprezowicz, Cecha.RWSS) },
        { "Wladek", K2(1, Cecha.Imprezowicz, Cecha.Siatkarz) },
        { "PaniZDziekanatu", K2(3, Cecha.Dziekanat, Cecha.SerceWydzialu) },
        { "Wojtek", K2(1, Cecha.RWSS, Cecha.Tequila) },
        { "Zakos", K2(2, Cecha.Imprezowicz, Cecha.Tequila) },
    };

    static KeyValuePair<int, Cecha[]> K2(int koszt, params Cecha[] cechy) { return new KeyValuePair<int, Cecha[]>(koszt, cechy); }

    // koszt many do ulta i mana na start (jak w TFT: mocne ulty drożej, wsparcie i słabsi taniej)
    static readonly Dictionary<string, Vector2> Mana = new Dictionary<string, Vector2>
    {
        { "Adrian", new Vector2(70, 0) }, { "Dima", new Vector2(50, 0) }, { "Dominika", new Vector2(50, 10) },
        { "Piotr", new Vector2(60, 0) }, { "Wera", new Vector2(60, 10) }, { "Wladek", new Vector2(50, 0) }, { "Wojtek", new Vector2(60, 20) },
        { "Dioda", new Vector2(50, 0) }, { "Kamila", new Vector2(60, 0) }, { "Kondziu", new Vector2(60, 0) }, { "Malina", new Vector2(70, 20) },
        { "Zakos", new Vector2(60, 0) }, { "Czeresnia", new Vector2(80, 10) }, { "Jackob", new Vector2(60, 0) }, { "Karol", new Vector2(60, 0) },
        { "Krzychu", new Vector2(60, 0) }, { "PaniZDziekanatu", new Vector2(50, 10) }, { "Sobczynski", new Vector2(50, 10) },
        { "Dominik", new Vector2(60, 0) }, { "Szczypiorek", new Vector2(60, 0) }, { "Szypulka", new Vector2(60, 0) },
        { "Czeczek", new Vector2(70, 0) }, { "Dziekan", new Vector2(60, 0) }, { "Michal", new Vector2(80, 0) }, { "PioJas", new Vector2(80, 20) },
    };

    static void UstawCechy(Statystyki st, string nazwa)
    {
        KeyValuePair<int, Cecha[]> wpis;
        if (st == null || !Sklad.TryGetValue(nazwa, out wpis))
            return;
        st.koszt = wpis.Key;
        st.cechy = wpis.Value;
        Vector2 mana;
        if (Mana.TryGetValue(nazwa, out mana))
        {
            st.maksMana = mana.x;
            st.manaNaStart = mana.y;
        }
        EditorUtility.SetDirty(st);
    }

    // cechy i koszty z tabeli dla już zbudowanych bohaterów (bez przebudowy)
    public static string UstawCechyWszystkim()
    {
        string log = "";
        foreach (string guid in AssetDatabase.FindAssets("t:Statystyki", new[] { FolderStatystyk.TrimEnd('/') }))
        {
            string sciezka = AssetDatabase.GUIDToAssetPath(guid);
            Statystyki st = AssetDatabase.LoadAssetAtPath<Statystyki>(sciezka);
            string nazwa = Path.GetFileNameWithoutExtension(sciezka);
            if (!Sklad.ContainsKey(nazwa))
                continue;
            UstawCechy(st, nazwa);
            log += nazwa + "=" + st.koszt + " [" + string.Join(",", st.cechy) + "] ";
        }
        AssetDatabase.SaveAssets();
        return log;
    }

    static List<Bohater> Lista()
    {
        return new List<Bohater>
        {
            new Bohater
            {
                nazwa = "Jackob", folder = "Jackob", prefiks = "jackob_mixamo@", model = "Breathing Idle",
                bezczynnosc = K("Breathing Idle"), chod = K("Walking"),
                atak = K("Martelo 2"), momentAtaku = 0.31f,
                ult = K("Throw Object", 30, 100), momentUlta = 0.6f,
                smierc = K("Standing React Death Backward"), zwyciestwo = K("Victory"),
                dystansowy = true, pocisk = RodzajPocisku.Myszka, pociskSpecjalny = RodzajPocisku.Komputer,
                statystyki = s => { s.koszt = 3; s.zdrowie = 660; s.pancerz = 25; s.obrazenia = 60; s.szybkoscAtaku = 0.7f; s.zasieg = 5;
                    s.umiejetnosc = RodzajUmiejetnosci.MocnyAtak; s.mnoznikSpecjalnego = 2.8f; }
            },
            new Bohater
            {
                nazwa = "Piotr", folder = "Piotr", prefiks = "piotr_mixamo@", model = "Crouched Walking (1)",
                bezczynnosc = K("Happy Idle"), chod = K("Crouched Walking (1)"),
                atak = K("Standing Melee Attack Horizontal", 10, 55), momentAtaku = 0.42f,
                smierc = K("Standing Death Left 01"), zwyciestwo = K("Chicken Dance"),
                // wręcz (Siatkarz = przód drużyny); ult: zamach w 3 wrogów obok
                statystyki = s => { s.koszt = 1; s.zdrowie = 750; s.pancerz = 35; s.obrazenia = 50; s.szybkoscAtaku = 0.75f; s.zasieg = 1;
                    s.umiejetnosc = RodzajUmiejetnosci.TrzyCele; s.liczbaCelow = 3; s.mnoznikSpecjalnego = 1f; }
            },
            new Bohater
            {
                nazwa = "Wera", folder = "Wera", prefiks = "werka_mixamo@", model = "Walking",
                bezczynnosc = K("Idle"), chod = K("Walking"),
                atak = K("Mma Kick"), momentAtaku = 0.38f,
                ult = K("Drop Kick", 10, 70), momentUlta = 0.57f,
                smierc = K("Standing Death Left 02"), zwyciestwo = K("Golf Putt Victory"),
                statystyki = s => { s.koszt = 1; s.zdrowie = 750; s.pancerz = 35; s.obrazenia = 55; s.szybkoscAtaku = 0.8f; s.zasieg = 1;
                    s.umiejetnosc = RodzajUmiejetnosci.Odrzut; s.mnoznikSpecjalnego = 1.5f; s.czasOgluszenia = 1.5f; }
            },
            new Bohater
            {
                nazwa = "Dominik", folder = "Dominik", prefiks = "dominik_mixamo@", model = "Cross Punch",
                bezczynnosc = K("Idle"), chod = K("Brutal To Happy Walking"),
                atak = K("Cross Punch", 10, 50), momentAtaku = 0.48f,
                smierc = K("Sword And Shield Death"), zwyciestwo = K("Chicken Dance"),
                statystyki = s => { s.koszt = 4; s.zdrowie = 800; s.pancerz = 30; s.obrazenia = 60; s.szybkoscAtaku = 0.7f; s.zasieg = 1;
                    s.umiejetnosc = RodzajUmiejetnosci.Biesiada; s.leczenie = 0.1f; s.mnoznikSpecjalnego = 1f; s.liczbaFal = 2; s.obrazeniaFali = 0.6f; },
                dodatki = DodajAkordeon
            },
            new Bohater
            {
                nazwa = "Kondziu", folder = "Kondziu", prefiks = "kondziu_mixamo@", model = "Idle",
                bezczynnosc = K("Idle"), chod = K("Orc Walk"),
                atak = K("Punching"), momentAtaku = 0.48f,
                ult = K("Zombie Punching", 5, 60), momentUlta = 0.55f,
                smierc = K("Standing Death Left 02"), zwyciestwo = K("Twist Dance"),
                // wręcz; puszka Mocny Full w prawej dłoni, ult: rozbija ją o głowę wroga
                statystyki = s => { s.koszt = 2; s.zdrowie = 700; s.pancerz = 30; s.obrazenia = 50; s.szybkoscAtaku = 0.75f; s.zasieg = 1;
                    s.umiejetnosc = RodzajUmiejetnosci.RozbiciePiwa; s.mnoznikSpecjalnego = 2f; s.czasOgluszenia = 1f; },
                dodatki = DodajPiwo
            },
            new Bohater
            {
                nazwa = "Karol", folder = "Karol", prefiks = "karol_mixamo@", model = "Drunk Walk",
                bezczynnosc = K("Drunk Idle"), chod = K("Drunk Walk"),
                atak = K("Hook", 0, 36), momentAtaku = 0.42f,       // lewy sierpowy
                ult = K("Right Hook"), momentUlta = 0.3f,           // prawa z flaszką
                smierc = K("Standing Death Right 02"), zwyciestwo = K("Thriller Part 3"),
                // wręcz (tank); flaszka Ojczystej w prawej dłoni, ult: rozbija ją o wroga, obrywają wszyscy obok, tarcza
                statystyki = s => { s.koszt = 3; s.zdrowie = 850; s.pancerz = 40; s.obrazenia = 55; s.szybkoscAtaku = 0.7f; s.zasieg = 1;
                    s.umiejetnosc = RodzajUmiejetnosci.Wejscie; s.mnoznikSpecjalnego = 1.5f; s.tarcza = 0.2f; s.czasTarczy = 4f; },
                dodatki = DodajFlache
            },
            new Bohater
            {
                nazwa = "Dioda", folder = "Profesor Dioda", prefiks = "profesor_dioda_mixamo@", model = "Ninja Idle",
                bezczynnosc = K("Ninja Idle"), chod = K("Sneak Walk"),
                atak = K("Zombie Punching"), momentAtaku = 0.65f,
                // wyskok w miejscu (bez przesunięcia do przodu, które na końcu przeskakiwało z powrotem)
                ult = new Klip("Jump Attack") { od = 0, doKlatki = 80, wMiejscu = true }, momentUlta = 0.66f,
                smierc = K("Death From The Front"), zwyciestwo = K("Belly Dance"),
                // wręcz (Siatkarz); ult: zbicie z wyskoku - wróg wylatuje w górę i leży ogłuszony
                statystyki = s => { s.nazwa = "Profesor Dioda"; s.koszt = 2; s.zdrowie = 700; s.pancerz = 35; s.obrazenia = 56; s.szybkoscAtaku = 0.75f; s.zasieg = 1;
                    s.umiejetnosc = RodzajUmiejetnosci.Zbicie; s.mnoznikSpecjalnego = 1.8f; s.czasOgluszenia = 1.75f; }
            },
            new Bohater
            {
                nazwa = "Wladek", folder = "Wladek", prefiks = "wladek_mixamo@", model = "Walking",
                bezczynnosc = K("Idle"), chod = K("Walking"),
                atak = K("Punch Combo", 6, 44), momentAtaku = 0.54f,   // seria ciosów, trafienie przy mocnym prawym
                smierc = K("Two Handed Sword Death"), zwyciestwo = K("Tut Hip Hop Dance"),
                // wręcz; szisza lewituje za plecami, ult bez animacji: buch i chmura dymu w wrogów
                statystyki = s => { s.nazwa = "Władek"; s.koszt = 1; s.zdrowie = 650; s.pancerz = 30; s.obrazenia = 50; s.szybkoscAtaku = 0.75f; s.zasieg = 1;
                    s.umiejetnosc = RodzajUmiejetnosci.Buch; s.mnoznikSpecjalnego = 0.8f; s.zasiegDymu = 2; s.czasDymu = 2f; s.spowolnienieDymu = 0.5f; },
                dodatki = DodajSzisze
            },
            new Bohater
            {
                nazwa = "Kamila", folder = "Kamila", prefiks = "kamila_mixamo@", model = "Two Handed Sword Death",
                bezczynnosc = K("Sad Idle"), chod = K("Dwarf Walk"),
                atak = K("Punching"), momentAtaku = 0.47f,
                ult = K("Goalie Throw", 15, 80), momentUlta = 0.55f,   // zamach i wyrzut kija
                smierc = K("Two Handed Sword Death"), zwyciestwo = K("Slide Hip Hop Dance"),
                // wręcz; kij w prawej dłoni, ult: rzuca nim jak bumerangiem w najdalszego wroga
                statystyki = s => { s.koszt = 2; s.zdrowie = 700; s.pancerz = 35; s.obrazenia = 50; s.szybkoscAtaku = 0.75f; s.zasieg = 1;
                    s.umiejetnosc = RodzajUmiejetnosci.Bumerang; s.mnoznikSpecjalnego = 2.5f; s.czasOgluszenia = 1.25f; },
                dodatki = DodajKij
            },
            new Bohater
            {
                nazwa = "Sobczynski", folder = "Sobczynski", prefiks = "sobczynski_mixamo@", model = "Frisbee Throw",
                bezczynnosc = K("Idle"), chod = K("Walking"),
                atak = K("Frisbee Throw", 10, 75), momentAtaku = 0.49f,
                ult = K("Casting Spell", 140, 210), momentUlta = 0.3f,   // końcówka castu - ręka wychodzi do przodu
                smierc = K("Standing React Death Backward"), zwyciestwo = K("Locking Hip Hop Dance"),
                // dystans: rzuca pendrive'ami, ult: laser przez cały cast aż do krawędzi planszy
                dystansowy = true, pocisk = RodzajPocisku.Pendrive, pociskSpecjalny = RodzajPocisku.Pendrive,
                statystyki = s => { s.nazwa = "Sobczyński"; s.koszt = 3; s.zdrowie = 700; s.pancerz = 25; s.obrazenia = 58; s.szybkoscAtaku = 0.7f; s.zasieg = 5;
                    s.umiejetnosc = RodzajUmiejetnosci.Laser; s.mnoznikSpecjalnego = 2.8f; s.czasOgluszenia = 1.25f; s.tarcza = 0.2f; }
            },
            new Bohater
            {
                nazwa = "PaniZDziekanatu", folder = "PanizDziekanatu", prefiks = "pani_dziekanat_mixamo@", model = "Idle",
                bezczynnosc = K("Idle"), chod = K("Walking"),
                atak = K("Throw", 0, 48), momentAtaku = 0.55f,   // wyrzut prawą ręką
                ult = K("Breakdance Uprock"), momentUlta = 0.5f,
                smierc = K("Death"), zwyciestwo = K("Chicken Dance"),
                // dystans: rzuca pieczątkami, ult: breakdance - plusiki lecą do wszystkich sojuszników i leczą 5% maks. HP
                dystansowy = true, pocisk = RodzajPocisku.Pieczatka, pociskSpecjalny = RodzajPocisku.Pieczatka,
                statystyki = s => { s.nazwa = "Pani z Dziekanatu"; s.koszt = 3; s.zdrowie = 720; s.pancerz = 25; s.obrazenia = 45; s.szybkoscAtaku = 0.7f; s.zasieg = 5;
                    s.umiejetnosc = RodzajUmiejetnosci.Plusiki; s.leczenie = 0.12f; s.tarcza = 0.12f; s.czasTarczy = 4f; s.mnoznikSpecjalnego = 1f; }
            },
            new Bohater
            {
                nazwa = "Michal", folder = "Michal", prefiks = "michal_mixamo@", model = "Idle",
                bezczynnosc = K("Idle"), chod = K("Crouched Walking"),
                atak = K("Punching"), momentAtaku = 0.4f,
                ult = K("Grab And Slam", 12, 118), momentUlta = 0.13f,   // chwyt na początku, zamach przez plecy ok. 3/4
                smierc = K("Death"), zwyciestwo = K("Dancing"),
                // wręcz (Prezes, Tequila, RWSS); ult: lina - przerzut bitego wroga za plecy, osłabienie, "Lejcie Go!" dla RWSS
                statystyki = s => { s.nazwa = "Michał"; s.koszt = 5; s.zdrowie = 850; s.pancerz = 50; s.obrazenia = 65; s.szybkoscAtaku = 0.75f; s.zasieg = 1;
                    s.umiejetnosc = RodzajUmiejetnosci.LejcieGo; s.mnoznikSpecjalnego = 1.5f; s.czasOgluszenia = 1f; s.czasOslabienia = 3f; s.oslabienie = 0.4f; }
            },
            new Bohater
            {
                nazwa = "Szypulka", folder = "Szypulka", prefiks = "szypulka_mixamo@", model = "Standing React Death Backward",
                bezczynnosc = K("Goalkeeper Idle"), chod = K("Strut Walking"),
                atak = K("Uppercut"), momentAtaku = 0.35f,
                ult = K("Goalkeeper Placing Ball", 0, 76), momentUlta = 0.79f,   // kładzie piłkę ok. 2 s, potem strzał w kodzie
                smierc = K("Standing React Death Backward"), zwyciestwo = K("Locking Hip Hop Dance"),
                // wręcz (Siatkarz, Wykładowca, Imprezowicz); ult: piłka - strzał, odrzut o 2 pola, ogłuszenie 3 s, zderzeni 2 s
                statystyki = s => { s.nazwa = "Szypułka"; s.koszt = 4; s.zdrowie = 900; s.pancerz = 45; s.obrazenia = 55; s.szybkoscAtaku = 0.75f; s.zasieg = 1;
                    s.umiejetnosc = RodzajUmiejetnosci.Strzal; s.mnoznikSpecjalnego = 1.8f; s.czasOgluszenia = 2.5f; s.odrzutPol = 2; s.ogluszenieZderzenia = 2f; },
                dodatki = DodajPilke
            },
            new Bohater
            {
                nazwa = "Dima", folder = "Dima", prefiks = "dima_mixamo@", model = "Idle",
                bezczynnosc = K("Idle"), chod = K("Walking"),
                atak = K("Shooting"), momentAtaku = 0.3f,
                ult = K("Standing 1H Magic Attack 03"), momentUlta = 0.45f,   // ręka w górę - deszcz rusza
                smierc = K("Sword And Shield Death"), zwyciestwo = K("Slide Hip Hop Dance"),
                // dystans (Imprezowicz, RWSS): strzela z prowizorycznego pistoletu, ult: deszcz pocisków w największe skupisko
                dystansowy = true, pocisk = RodzajPocisku.Kula, pociskSpecjalny = RodzajPocisku.Kula,
                statystyki = s => { s.koszt = 1; s.zdrowie = 600; s.pancerz = 20; s.obrazenia = 57; s.szybkoscAtaku = 0.75f; s.zasieg = 5;
                    s.umiejetnosc = RodzajUmiejetnosci.Deszcz; s.mnoznikSpecjalnego = 2.2f; s.czasDeszczu = 1.5f; },
                dodatki = DodajPistolet
            },
            new Bohater
            {
                nazwa = "Krzychu", folder = "Krzychu", prefiks = "krzychu_mixamo@", model = "Walking",
                bezczynnosc = K("Idle"), chod = K("Walking"),
                atak = K("Shooting Arrow", 60, 132), momentAtaku = 0.86f,   // naciąg i strzał
                ult = K("Aiming Gun"), momentUlta = 0.75f,                    // celuje z armaty i strzela
                smierc = K("Death"), zwyciestwo = K("Dancing"),
                // dystans (Imprezowicz, Specjalista): strzela z łuku, ult: mini armata pirata - kula za duże obrażenia
                dystansowy = true, pocisk = RodzajPocisku.Strzala, pociskSpecjalny = RodzajPocisku.KulaArmatnia,
                statystyki = s => { s.koszt = 3; s.zdrowie = 660; s.pancerz = 25; s.obrazenia = 60; s.szybkoscAtaku = 0.75f; s.zasieg = 5;
                    s.umiejetnosc = RodzajUmiejetnosci.Armata; s.mnoznikSpecjalnego = 3f; },
                dodatki = DodajBronKrzycha
            },
            new Bohater
            {
                nazwa = "Malina", folder = "Malina", prefiks = "malina_mixamo@", model = "Idle",
                bezczynnosc = K("Gaming"), chod = K("Walking"),
                atak = K("Gaming"), momentAtaku = 0.5f,
                ult = K("Salute"), momentUlta = 0.35f,   // ręka przy czole - robot się pojawia
                smierc = K("Death"), zwyciestwo = K("Wave Hip Hop Dance"),
                // dystans (Specjalista, Kujon): nie atakuje, steruje robotami Spot; ult (salut) - kolejny robot albo naprawa
                statystyki = s => { s.koszt = 2; s.zdrowie = 450; s.pancerz = 15; s.obrazenia = 0; s.szybkoscAtaku = 0.75f; s.zasieg = 5;
                    s.umiejetnosc = RodzajUmiejetnosci.Roboty; s.maksMana = 60f; s.manaNaStart = 20f; s.maksRobotow = 3;
                    s.naprawaRobotow = 0.3f; s.przyspieszenieRobotow = 0.3f; s.czasPrzyspieszenia = 3f; },
                dodatki = DodajMaline
            },
            new Bohater
            {
                nazwa = "Szczypiorek", folder = "Szczypiorek", prefiks = "szczypiorek_mixamo@", model = "Throw Object",
                bezczynnosc = K("Idle"), chod = K("Walking"),
                atak = K("Throw Object", 50, 95), momentAtaku = 0.5f,   // sam zamach i wyrzut
                ult = K("Quick Informal Bow"), momentUlta = 0.4f,
                smierc = K("Standing Death Left 02"), zwyciestwo = K("Northern Soul Spin Combo"),
                // dystans (Dziekanat, Wykładowca, Matematyk): rzuca kartkami, ult Osłona - tarcza i osłona przed ultem dla najsłabszego
                dystansowy = true, pocisk = RodzajPocisku.Kartka, pociskSpecjalny = RodzajPocisku.Kartka,
                statystyki = s => { s.koszt = 4; s.zdrowie = 700; s.pancerz = 25; s.obrazenia = 55; s.szybkoscAtaku = 0.7f; s.zasieg = 5;
                    s.umiejetnosc = RodzajUmiejetnosci.Ochrona; s.mnoznikSpecjalnego = 4f; s.czasOchrony = 1.5f; }
            },
            new Bohater
            {
                nazwa = "Wojtek", folder = "Wojtek", prefiks = "wojtek_mixamo@", model = "Walking",
                bezczynnosc = K("Idle"), chod = K("Walking"),
                atak = K("Shooting"), momentAtaku = 0.3f,
                ult = K("Gunplay"), momentUlta = 0.5f,
                smierc = K("Standing React Death Backward"), zwyciestwo = K("House Dancing"),
                // dystans (RWSS, Tequila): strzela z kija za 0 aż do pierwszego ulta; potem atak 1,5× postaci za 1, ult laser przez planszę
                dystansowy = true, pocisk = RodzajPocisku.Kula, pociskSpecjalny = RodzajPocisku.Kula,
                statystyki = s => { s.koszt = 1; s.zdrowie = 550; s.pancerz = 20; s.obrazenia = 75; s.szybkoscAtaku = 0.75f; s.zasieg = 5;
                    s.manaNaStart = 20f; s.umiejetnosc = RodzajUmiejetnosci.Gunplay; s.mnoznikSpecjalnego = 2.5f; },
                dodatki = DodajKijWojtka
            },
            new Bohater
            {
                nazwa = "Zakos", folder = "Zakos", prefiks = "zakos_mixamo@", model = "Fighting Idle",
                bezczynnosc = K("Fighting Idle"), chod = K("Walking"),
                atak = K("Fist Fight B"), momentAtaku = 0.5f, momentyCiosow = new[] { 0.27f, 0.5f, 0.77f },   // cała seria, 3 trafienia prawą
                ult = K("Kicking"), momentUlta = 0.5f,
                smierc = K("Death From Right"), zwyciestwo = K("Ymca Dance"),
                // wręcz (Imprezowicz, Tequila) - tank za 2: pięści, ult z rozbiegu - kopnięcie, tarcza i wzmocniona obrona
                statystyki = s => { s.nazwa = "Żakoś"; s.koszt = 2; s.zdrowie = 800; s.pancerz = 45; s.odpornoscNaMagie = 35; s.obrazenia = 45; s.szybkoscAtaku = 0.7f; s.zasieg = 1;
                    s.umiejetnosc = RodzajUmiejetnosci.Rozbieg; s.mnoznikSpecjalnego = 1.8f; s.czasOgluszenia = 0.5f; s.tarcza = 0.25f; s.czasTarczy = 4f; s.wzmocnienieObrony = 40f; }
            },
            new Bohater
            {
                nazwa = "Czeresnia", folder = "Czeresnia", prefiks = "czeresnia_mixamo@", model = "Punching",
                bezczynnosc = K("Sword And Shield Idle"), chod = K("Sword And Shield Walk"),
                atak = K("Sword And Shield Attack"), momentAtaku = 0.47f,
                ult = K("Sword And Shield Casting"), momentUlta = 0.59f,
                smierc = K("Sword And Shield Death"), zwyciestwo = K("Northern Soul Spin Combo"),
                // wręcz (Wieczny Student, Wykładowca, Matematyk) - tank za 3: ekierka i tablica-tarcza,
                // ult Do tablicy - prowokacja wrogów obok, obrażenia i tarcza
                statystyki = s => { s.nazwa = "Czereśnia"; s.koszt = 3; s.zdrowie = 950; s.pancerz = 50; s.odpornoscNaMagie = 40; s.obrazenia = 55; s.szybkoscAtaku = 0.65f; s.zasieg = 1;
                    s.umiejetnosc = RodzajUmiejetnosci.Prowokacja; s.mnoznikSpecjalnego = 1.5f; s.tarcza = 0.18f; s.czasTarczy = 4f; s.czasProwokacji = 1.75f; s.zasiegProwokacji = 2; },
                dodatki = DodajRekwizytyCzeresni
            },
            new Bohater
            {
                nazwa = "Dominika", folder = "dominika", prefiks = "dominika_mixamo@", model = "Walking (1)",
                bezczynnosc = K("Idle (1)"), chod = K("Walking (1)"),
                atak = K("Mma Kick"), momentAtaku = 0.4f,
                ult = K("House Dancing"), momentUlta = 0.5f,
                smierc = K("Standing Death Backward 01"), zwyciestwo = K("House Dancing"),
                // wręcz (Prezes, Kujon): kopnięcia, ult Oberek - tańczy i wiruje, rani wrogów obok i spowalnia ich
                statystyki = s => { s.koszt = 1; s.zdrowie = 700; s.pancerz = 35; s.obrazenia = 50; s.szybkoscAtaku = 0.75f; s.zasieg = 1;
                    s.umiejetnosc = RodzajUmiejetnosci.Oberek; s.mnoznikSpecjalnego = 1.5f; s.czasOberka = 2f; s.spowolnienieOberka = 0.3f; s.czasSpowolnienia = 2f; }
            },
            new Bohater
            {
                nazwa = "Dziekan", folder = "Dziekan", prefiks = "dziekan_mixamo@", model = "Boxing",
                bezczynnosc = K("Idle"), chod = K("Walking"),
                atak = K("Boxing"), momentAtaku = 0.19f,
                ult = K("Mma Kick"), momentUlta = 0.38f,
                smierc = K("Standing React Death Backward"), zwyciestwo = K("Hip Hop Dancing"),
                statystyki = s => { s.koszt = 5; s.zdrowie = 900; s.pancerz = 45; s.obrazenia = 50; s.szybkoscAtaku = 0.65f; s.zasieg = 1;
                    s.umiejetnosc = RodzajUmiejetnosci.OgluszenieITarcza; s.mnoznikSpecjalnego = 1.2f;
                    s.czasOgluszenia = 1.5f; s.tarcza = 0.2f; s.czasTarczy = 4f; }
            },
            new Bohater
            {
                nazwa = "PioJas", folder = "Profesor P", prefiks = "profesor_p_mixamo@", model = "Walking",
                bezczynnosc = K("Idle"), chod = K("Walking"),
                atak = K("Frisbee Throw", 5, 49), momentAtaku = 0.77f,
                ult = K("Head Spinning"), momentUlta = 0.5f, ultWPetli = true,
                smierc = K("Death From The Back"), zwyciestwo = K("Wave Hip Hop Dance"),
                dystansowy = true, pocisk = RodzajPocisku.Frisbee, pociskSpecjalny = RodzajPocisku.Frisbee,
                statystyki = s => { s.nazwa = "PioJas"; s.koszt = 5; s.zdrowie = 680; s.pancerz = 30; s.obrazenia = 50; s.szybkoscAtaku = 0.75f; s.zasieg = 5;
                    s.umiejetnosc = RodzajUmiejetnosci.Wirowanie; s.mnoznikSpecjalnego = 1f;
                    s.czasWirowania = 4f; s.przyspieszenieWirowania = 2.2f; s.leczenieZObrazen = 0.25f; }
            },
        };
    }

    [MenuItem("WMiI Fight Tactics/Zbuduj bohaterów")]
    public static void ZbudujMenu()
    {
        Debug.Log(ZbudujWszystkich());
    }

    public static string ZbudujWszystkich()
    {
        System.Text.StringBuilder log = new System.Text.StringBuilder();
        AssetDatabase.Refresh();
        foreach (Bohater b in Lista())
        {
            try
            {
                log.AppendLine(Zbuduj(b));
            }
            catch (System.Exception e)
            {
                log.AppendLine(b.nazwa + ": BŁĄD " + e.Message);
            }
        }
        try
        {
            log.AppendLine(ZbudujCzeczka());
        }
        catch (System.Exception e)
        {
            log.AppendLine("Czeczek: BŁĄD " + e.Message);
        }
        AssetDatabase.SaveAssets();
        return log.ToString();
    }

    public static string Zbuduj(string nazwa)
    {
        if (nazwa == "Czeczek")
            return ZbudujCzeczka();
        Bohater b = Lista().Find(x => x.nazwa == nazwa);
        return b == null ? "nie ma bohatera " + nazwa : Zbuduj(b);
    }

    // Czeczek jeździ na wózku - bez szkieletu i Mixamo, animuje go AnimacjaWozka
    public static string ZbudujCzeczka()
    {
        string sciezkaModelu = Folder + "Czeczek/czeczek.fbx";
        ModelImporter mi = (ModelImporter)AssetImporter.GetAtPath(sciezkaModelu);
        if (mi == null)
            return "Czeczek: brak " + sciezkaModelu;
        mi.animationType = ModelImporterAnimationType.None;
        mi.importAnimation = false;
        mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
        mi.SaveAndReimport();
        bool podmiana = false;
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(sciezkaModelu))
        {
            Material m = o as Material;
            Material zamiennik = m != null ? MaterialKayKit(m.name) : null;
            if (zamiennik != null)
            {
                mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), m.name), zamiennik);
                podmiana = true;
            }
        }
        if (podmiana)
            mi.SaveAndReimport();

        string sciezkaStat = FolderStatystyk + "Czeczek.asset";
        Statystyki st = AssetDatabase.LoadAssetAtPath<Statystyki>(sciezkaStat);
        if (st == null)
        {
            st = ScriptableObject.CreateInstance<Statystyki>();
            st.nazwa = "Czeczek";
            st.koszt = 2;
            st.zdrowie = 850; st.pancerz = 40; st.odpornoscNaMagie = 30;
            st.obrazenia = 60; st.szybkoscAtaku = 0.8f; st.zasieg = 1;
            st.predkoscRuchu = 3f;
            st.maAtakSpecjalny = true;
            st.umiejetnosc = RodzajUmiejetnosci.Szarza;
            st.mnoznikSpecjalnego = 2f;
            st.zasiegSzarzy = 3;
            AssetDatabase.CreateAsset(st, sciezkaStat);
        }
        UstawCechy(st, "Czeczek");

        GameObject korzen = new GameObject("Czeczek");
        try
        {
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(sciezkaModelu));
            model.name = "Model";
            model.transform.SetParent(korzen.transform, false);
            // ta sama skala co reszta postaci KayKit (Dziekan, Dominik, PioJas)
            model.transform.localScale = Vector3.one * 0.8f;
            float wysokosc = 0f;
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
                wysokosc = Mathf.Max(wysokosc, r.bounds.max.y);

            Jednostka j = korzen.AddComponent<Jednostka>();
            j.druzyna = Strona.Gracz;
            j.predkosc = 12f;
            JednostkaBojowa jb = korzen.AddComponent<JednostkaBojowa>();
            jb.statystyki = st;
            jb.dystansowy = false;
            jb.dlugoscAnimacjiAtaku = 0.7f;
            jb.momentWyrzutu = 0.45f;
            jb.wysokoscPaska = wysokosc + 0.25f;
            jb.wysokoscCelowania = wysokosc * 0.5f;
            AnimacjaWozka aw = korzen.AddComponent<AnimacjaWozka>();
            aw.model = model.transform;

            CapsuleCollider kol = korzen.AddComponent<CapsuleCollider>();
            kol.center = new Vector3(0, wysokosc * 0.5f, 0);
            kol.radius = 0.45f;
            kol.height = wysokosc;

            PrefabUtility.SaveAsPrefabAsset(korzen, FolderPrefabow + "Czeczek.prefab");
            DodajDoPanelu(FolderPrefabow + "Czeczek.prefab");
            return "Czeczek: ok, wysokość " + wysokosc.ToString("0.00");
        }
        finally
        {
            Object.DestroyImmediate(korzen);
        }
    }

    static string Sciezka(Bohater b, Klip k) { return Folder + b.folder + "/" + b.prefiks + k.plik + ".fbx"; }

    static string Zbuduj(Bohater b)
    {
        if (b.model == null)
            return b.nazwa + ": pominięty - brak pliku z modelem (pobierz z Mixamo animację \"With Skin\")";
        string sciezkaModelu = Folder + b.folder + "/" + b.prefiks + b.model + ".fbx";

        // 1. model: Humanoid z własnym avatarem
        ModelImporter mi = (ModelImporter)AssetImporter.GetAtPath(sciezkaModelu);
        mi.animationType = ModelImporterAnimationType.Human;
        mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
        mi.SaveAndReimport();

        // KayKitowe postacie po Mixamo nie mają tekstury - podpinamy materiał z teksturą z folderu Tekstury
        bool podmiana = false;
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(sciezkaModelu))
        {
            Material m = o as Material;
            Material zamiennik = m != null ? MaterialKayKit(m.name) : null;
            if (zamiennik != null)
            {
                mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), m.name), zamiennik);
                podmiana = true;
            }
        }
        if (podmiana)
            mi.SaveAndReimport();

        Avatar avatar = AssetDatabase.LoadAssetAtPath<Avatar>(sciezkaModelu);
        if (avatar == null || !avatar.isHuman)
            return b.nazwa + ": BŁĄD - nie wyszedł avatar Humanoid z " + sciezkaModelu;

        // 2. klipy: Humanoid z avatarem modelu, przycięte i nazwane po polsku
        Dictionary<string, AnimationClip> klipy = new Dictionary<string, AnimationClip>();
        var stany = new (string stan, Klip k)[] {
            ("Bezczynnosc", b.bezczynnosc), ("Chod", b.chod), ("Atak", b.atak), ("Ult", b.ult), ("Smierc", b.smierc), ("Zwyciestwo", b.zwyciestwo) };
        b.bezczynnosc.petla = true;
        b.chod.petla = true;
        if (b.ult != null)
            b.ult.petla = b.ultWPetli;
        b.smierc.opada = true;
        b.zwyciestwo.wMiejscu = true;
        foreach (var (stan, k) in stany)
        {
            if (k == null)
                continue;
            klipy[stan] = UstawKlip(b, k, stan, avatar, sciezkaModelu);
        }

        // 3. animator
        string folderBohatera = Folder + b.folder + "/";
        AnimatorController kontroler = ZbudujAnimator(folderBohatera + b.nazwa + "_Animator.controller", klipy, b.ultWPetli);

        // 4. statystyki (tworzone raz, potem można je stroić ręcznie)
        string sciezkaStat = FolderStatystyk + b.nazwa + ".asset";
        Statystyki st = AssetDatabase.LoadAssetAtPath<Statystyki>(sciezkaStat);
        if (st == null)
        {
            st = ScriptableObject.CreateInstance<Statystyki>();
            st.nazwa = b.nazwa;
            st.maAtakSpecjalny = true;
            b.statystyki(st);
            AssetDatabase.CreateAsset(st, sciezkaStat);
        }
        UstawCechy(st, b.nazwa);

        // 5. prefab
        float wysokosc = ZbudujPrefab(b, sciezkaModelu, kontroler, st, klipy);
        return b.nazwa + ": ok, klipy " + klipy.Count + ", wysokość modelu " + wysokosc.ToString("0.00");
    }

    // "mage.004" -> Tekstury/mage_texture.png -> materiał Tekstury/KayKit_mage.mat
    static Material MaterialKayKit(string nazwaMaterialu)
    {
        string rodzaj = nazwaMaterialu.Split('.')[0];
        string folder = Folder + "Tekstury/";
        Texture2D tekstura = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + rodzaj + "_texture.png");
        if (tekstura == null)
            return null;
        string sciezka = folder + "KayKit_" + rodzaj + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(sciezka);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetTexture("_BaseMap", tekstura);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", 0.2f);
            AssetDatabase.CreateAsset(m, sciezka);
        }
        return m;
    }

    static AnimationClip UstawKlip(Bohater b, Klip k, string stan, Avatar avatar, string sciezkaModelu)
    {
        string sciezka = Sciezka(b, k);
        ModelImporter mi = (ModelImporter)AssetImporter.GetAtPath(sciezka);
        if (mi == null)
            throw new System.Exception("brak pliku " + sciezka);
        if (sciezka != sciezkaModelu)
        {
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            mi.sourceAvatar = avatar;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
        }
        ModelImporterClipAnimation domyslny = mi.defaultClipAnimations[0];
        ModelImporterClipAnimation c = domyslny;
        c.name = b.nazwa + "_" + stan;
        if (k.od >= 0) c.firstFrame = k.od;
        if (k.doKlatki >= 0) c.lastFrame = k.doKlatki;
        c.loopTime = k.petla;
        c.loopPose = false;
        // obrót i wysokość zapieczone w pozie (jak u Adriana), śmierć może opaść na ziemię
        c.lockRootRotation = true;
        c.keepOriginalOrientation = true;
        c.lockRootHeightY = !k.opada;
        c.keepOriginalPositionY = true;
        // tańce chodzące po planszy zostają w miejscu (ruch idzie w root motion, który wyłączamy)
        c.lockRootPositionXZ = !k.wMiejscu;
        c.keepOriginalPositionXZ = !k.wMiejscu;

        // ten sam plik może służyć dwóm stanom (np. chód = plik z modelem) - zostawiamy po jednym klipie na plik
        mi.clipAnimations = new[] { c };
        mi.SaveAndReimport();

        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(sciezka))
        {
            AnimationClip ac = o as AnimationClip;
            if (ac != null && !ac.name.StartsWith("__preview__"))
                return ac;
        }
        throw new System.Exception("brak klipu w " + sciezka);
    }

    static AnimatorController ZbudujAnimator(string sciezka, Dictionary<string, AnimationClip> klipy, bool ultWPetli)
    {
        // istniejący czyścimy zamiast kasować - kasowanie psuje odwołania w prefabach
        AnimatorController ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(sciezka);
        if (ac == null)
            ac = AnimatorController.CreateAnimatorControllerAtPath(sciezka);
        else
        {
            AnimatorStateMachine stara = ac.layers[0].stateMachine;
            foreach (AnimatorStateTransition t0 in stara.anyStateTransitions)
                stara.RemoveAnyStateTransition(t0);
            foreach (ChildAnimatorState s0 in stara.states)
                stara.RemoveState(s0.state);
            while (ac.parameters.Length > 0)
                ac.RemoveParameter(0);
        }
        ac.AddParameter("Predkosc", AnimatorControllerParameterType.Float);
        ac.AddParameter("Atak", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Ult", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("UltTrwa", AnimatorControllerParameterType.Bool);
        ac.AddParameter("SzybkoscAtaku", AnimatorControllerParameterType.Float);
        ac.AddParameter("Smierc", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Zwyciestwo", AnimatorControllerParameterType.Trigger);
        AnimatorControllerParameter[] p = ac.parameters;
        foreach (AnimatorControllerParameter par in p)
            if (par.name == "SzybkoscAtaku")
                par.defaultFloat = 1f;
        ac.parameters = p;

        AnimatorStateMachine sm = ac.layers[0].stateMachine;
        AnimatorState bezczynnosc = Stan(sm, "Bezczynnosc", klipy, new Vector3(300, 0));
        AnimatorState chod = Stan(sm, "Chod", klipy, new Vector3(300, 100));
        sm.defaultState = bezczynnosc;

        AnimatorStateTransition t = bezczynnosc.AddTransition(chod);
        t.hasExitTime = false; t.duration = 0.15f;
        t.AddCondition(AnimatorConditionMode.Greater, 0.5f, "Predkosc");
        t = chod.AddTransition(bezczynnosc);
        t.hasExitTime = false; t.duration = 0.15f;
        t.AddCondition(AnimatorConditionMode.Less, 0.5f, "Predkosc");

        foreach (string nazwa in new[] { "Atak", "Ult" })
        {
            if (!klipy.ContainsKey(nazwa))
                continue;
            AnimatorState s = Stan(sm, nazwa, klipy, new Vector3(600, nazwa == "Atak" ? 0 : 100));
            s.speedParameter = "SzybkoscAtaku";
            s.speedParameterActive = true;
            AnimatorStateTransition wejscie = sm.AddAnyStateTransition(s);
            wejscie.hasExitTime = false; wejscie.duration = 0.05f; wejscie.canTransitionToSelf = true;
            wejscie.AddCondition(AnimatorConditionMode.If, 0, nazwa);
            AnimatorStateTransition wyjscie = s.AddTransition(bezczynnosc);
            wyjscie.duration = 0.2f;
            if (nazwa == "Ult" && ultWPetli)
            {
                wyjscie.hasExitTime = false;
                wyjscie.AddCondition(AnimatorConditionMode.IfNot, 0, "UltTrwa");
            }
            else
            {
                wyjscie.hasExitTime = true;
                wyjscie.exitTime = 1f;
            }
        }

        foreach (string nazwa in new[] { "Smierc", "Zwyciestwo" })
        {
            AnimatorState s = Stan(sm, nazwa, klipy, new Vector3(600, nazwa == "Smierc" ? 220 : 320));
            AnimatorStateTransition wejscie = sm.AddAnyStateTransition(s);
            wejscie.hasExitTime = false; wejscie.duration = 0.1f; wejscie.canTransitionToSelf = false;
            wejscie.AddCondition(AnimatorConditionMode.If, 0, nazwa);
        }
        EditorUtility.SetDirty(ac);
        return ac;
    }

    static AnimatorState Stan(AnimatorStateMachine sm, string nazwa, Dictionary<string, AnimationClip> klipy, Vector3 pozycja)
    {
        AnimatorState s = sm.AddState(nazwa, pozycja);
        AnimationClip c;
        if (klipy.TryGetValue(nazwa, out c))
            s.motion = c;
        return s;
    }

    static float ZbudujPrefab(Bohater b, string sciezkaModelu, AnimatorController kontroler, Statystyki st, Dictionary<string, AnimationClip> klipy)
    {
        GameObject korzen = new GameObject(b.nazwa);
        try
        {
            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(sciezkaModelu);
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
            model.name = "Model";
            model.transform.SetParent(korzen.transform, false);

            // KayKitowe postacie są ok. 2,2 m - zmniejszamy do wzrostu reszty
            float wysokosc = 0f;
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
                wysokosc = Mathf.Max(wysokosc, r.bounds.max.y);
            float skala = wysokosc > 1.95f ? WysokoscDocelowa / wysokosc : 1f;
            model.transform.localScale = Vector3.one * skala;
            wysokosc *= skala;

            Animator an = model.GetComponent<Animator>();
            if (an == null)
                an = model.AddComponent<Animator>();
            an.runtimeAnimatorController = kontroler;
            an.avatar = AssetDatabase.LoadAssetAtPath<Avatar>(sciezkaModelu);
            an.applyRootMotion = false;
            an.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            Jednostka j = korzen.AddComponent<Jednostka>();
            j.druzyna = Strona.Gracz;
            j.predkosc = 12f;

            JednostkaBojowa jb = korzen.AddComponent<JednostkaBojowa>();
            jb.statystyki = st;
            jb.dystansowy = b.dystansowy;
            jb.pocisk = b.pocisk;
            jb.pociskSpecjalny = b.pociskSpecjalny;
            jb.dlugoscAnimacjiAtaku = klipy["Atak"].length;
            jb.momentWyrzutu = b.momentAtaku;
            jb.momentyCiosow = b.momentyCiosow;
            jb.osobnaAnimacjaUlta = klipy.ContainsKey("Ult");
            if (jb.osobnaAnimacjaUlta)
            {
                jb.dlugoscAnimacjiUlta = klipy["Ult"].length;
                jb.momentUlta = b.momentUlta;
            }
            jb.wysokoscPaska = wysokosc + 0.25f;
            jb.wysokoscCelowania = wysokosc * 0.5f;
            Transform dlon = ZnajdzKosc(model.transform, "RightHand");
            if (b.dystansowy && dlon != null)
                jb.punktRzutu = dlon;

            CapsuleCollider kol = korzen.AddComponent<CapsuleCollider>();
            kol.center = new Vector3(0, wysokosc * 0.5f, 0);
            kol.radius = 0.4f;
            kol.height = wysokosc;

            Directory.CreateDirectory(FolderPrefabow);
            if (b.dodatki != null)
                b.dodatki(korzen, model.transform);
            PrefabUtility.SaveAsPrefabAsset(korzen, FolderPrefabow + b.nazwa + ".prefab");
            DodajDoPanelu(FolderPrefabow + b.nazwa + ".prefab");
            return wysokosc;
        }
        finally
        {
            Object.DestroyImmediate(korzen);
        }
    }

    // Dominik: akordeon trzymany w dłoniach (AkordeonDominika); materiał z teksturą KayKit
    static void DodajAkordeon(GameObject korzen, Transform model)
    {
        string sciezka = Folder + "Dominik/Rekwizyt_Akordeon.fbx";
        ModelImporter mi = (ModelImporter)AssetImporter.GetAtPath(sciezka);
        if (mi == null)
            return;
        mi.animationType = ModelImporterAnimationType.None;
        mi.importAnimation = false;
        Material kaykit = MaterialKayKit("mage");
        if (kaykit != null)
        {
            mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "akk"), kaykit);
            mi.SaveAndReimport();
        }
        AkordeonDominika a = korzen.AddComponent<AkordeonDominika>();
        a.model = AssetDatabase.LoadAssetAtPath<GameObject>(sciezka);
        a.skala = model.localScale.x;
    }

    // Władek: szisza lewitująca za plecami (SziszaWladka); materiał z teksturą KayKit
    static void DodajSzisze(GameObject korzen, Transform model)
    {
        string sciezka = Folder + "Wladek/Rekwizyt_Szisza.fbx";
        ModelImporter mi = (ModelImporter)AssetImporter.GetAtPath(sciezka);
        if (mi == null)
            return;
        mi.animationType = ModelImporterAnimationType.None;
        mi.importAnimation = false;
        Material kaykit = MaterialKayKit("mage");
        if (kaykit != null)
        {
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(sciezka))
            {
                Material zFbx = o as Material;
                if (zFbx != null)
                    mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), zFbx.name), kaykit);
            }
        }
        mi.SaveAndReimport();
        SziszaWladka s = korzen.AddComponent<SziszaWladka>();
        s.model = AssetDatabase.LoadAssetAtPath<GameObject>(sciezka);
        s.skala = 0.55f * model.localScale.x / 0.76f;
    }

    // Dima: prowizoryczny pistolet z kawałków (zamek, lufa, drewniana rękojeść owinięta taśmą, gumka recepturka)
    static void DodajPistolet(GameObject korzen, Transform model)
    {
        string folder = Folder + "Dima/";
        Material metal = MaterialRekwizytu(folder + "Pistolet_Metal.mat", new Color(0.32f, 0.33f, 0.36f), 0.7f, 0.5f);
        Material drewno = MaterialRekwizytu(folder + "Pistolet_Drewno.mat", new Color(0.42f, 0.26f, 0.12f), 0f, 0.2f);
        Material tasma = MaterialRekwizytu(folder + "Pistolet_Tasma.mat", new Color(0.78f, 0.78f, 0.8f), 0.3f, 0.6f);
        Material gumka = MaterialRekwizytu(folder + "Pistolet_Gumka.mat", new Color(0.85f, 0.15f, 0.1f), 0f, 0.3f);

        // lufa wzdłuż +Z, rękojeść w dół (-Y)
        GameObject p = new GameObject("Rekwizyt_Pistolet");
        CzescRekwizytu(p, PrimitiveType.Cube, new Vector3(0f, 0.03f, 0.07f), new Vector3(0.035f, 0.045f, 0.17f), Vector3.zero, metal);       // zamek
        CzescRekwizytu(p, PrimitiveType.Cylinder, new Vector3(0f, 0.035f, 0.17f), new Vector3(0.022f, 0.04f, 0.022f), new Vector3(90f, 0f, 0f), metal); // lufa
        CzescRekwizytu(p, PrimitiveType.Cube, new Vector3(0f, -0.04f, 0f), new Vector3(0.03f, 0.1f, 0.045f), new Vector3(-15f, 0f, 0f), drewno);   // rękojeść
        CzescRekwizytu(p, PrimitiveType.Cube, new Vector3(0f, -0.02f, 0.005f), new Vector3(0.034f, 0.025f, 0.05f), new Vector3(-15f, 0f, 0f), tasma);
        CzescRekwizytu(p, PrimitiveType.Cube, new Vector3(0f, -0.065f, -0.008f), new Vector3(0.034f, 0.02f, 0.05f), new Vector3(-15f, 0f, 0f), tasma);
        CzescRekwizytu(p, PrimitiveType.Cube, new Vector3(0f, 0.03f, 0.12f), new Vector3(0.04f, 0.05f, 0.008f), Vector3.zero, gumka);               // gumka recepturka
        CzescRekwizytu(p, PrimitiveType.Cube, new Vector3(0f, -0.005f, 0.035f), new Vector3(0.008f, 0.022f, 0.008f), Vector3.zero, metal);          // spust
        CzescRekwizytu(p, PrimitiveType.Cube, new Vector3(0f, 0.058f, 0.15f), new Vector3(0.008f, 0.012f, 0.012f), Vector3.zero, metal);           // muszka
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(p, folder + "Rekwizyt_Pistolet.prefab");
        Object.DestroyImmediate(p);

        RekwizytWDloni r = korzen.AddComponent<RekwizytWDloni>();
        r.model = prefab;
        r.kosc = HumanBodyBones.RightHand;
        r.skala = 1.4f;   // kreskówkowo większy
        r.przesuniecie = new Vector3(0f, 0.06f, 0.02f);
        r.obrot = new Vector3(-90f, 0f, 180f);   // lufa wzdłuż palców, rękojeść w dłoni
    }

    // Krzychu: łuk (lewa dłoń) i mini armata pirata na ult (prawa dłoń), oba z kawałków jak pistolet Dimy
    static void DodajBronKrzycha(GameObject korzen, Transform model)
    {
        string folder = Folder + "Krzychu/";
        Material drewno = MaterialRekwizytu(folder + "Luk_Drewno.mat", new Color(0.5f, 0.3f, 0.13f), 0f, 0.3f);
        Material owijka = MaterialRekwizytu(folder + "Luk_Owijka.mat", new Color(0.25f, 0.15f, 0.08f), 0f, 0.2f);
        Material cieciwa = MaterialRekwizytu(folder + "Luk_Cieciwa.mat", new Color(0.92f, 0.9f, 0.82f), 0f, 0.2f);
        Material braz = MaterialRekwizytu(folder + "Armata_Braz.mat", new Color(0.55f, 0.36f, 0.16f), 0.85f, 0.55f);
        Material zelazo = MaterialRekwizytu(folder + "Armata_Zelazo.mat", new Color(0.12f, 0.12f, 0.13f), 0.8f, 0.4f);
        Material lont = MaterialRekwizytu(folder + "Armata_Lont.mat", new Color(0.85f, 0.75f, 0.5f), 0f, 0.2f);

        // łuk: ramiona wzdłuż Y wygięte w stronę +Z, cięciwa prosto między końcami
        GameObject luk = new GameObject("Rekwizyt_Luk");
        const int odcinki = 10;
        const float polowa = 0.45f, wygiecie = 0.13f;
        Vector3 Punkt(float u) { float y = Mathf.Lerp(-polowa, polowa, u); return new Vector3(0f, y, wygiecie * (1f - (y / polowa) * (y / polowa))); }
        for (int i = 0; i < odcinki; i++)
        {
            Vector3 p1 = Punkt(i / (float)odcinki), p2 = Punkt((i + 1) / (float)odcinki);
            Vector3 srodek = (p1 + p2) * 0.5f, d = p2 - p1;
            float grubosc = Mathf.Lerp(0.03f, 0.018f, Mathf.Abs(srodek.y) / polowa);
            GameObject seg = CzescRekwizytu(luk, PrimitiveType.Cylinder, srodek, new Vector3(grubosc, d.magnitude * 0.5f + 0.004f, grubosc), Vector3.zero, drewno);
            seg.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
        }
        CzescRekwizytu(luk, PrimitiveType.Cylinder, new Vector3(0f, 0f, wygiecie), new Vector3(0.036f, 0.06f, 0.036f), Vector3.zero, owijka);   // uchwyt
        // cięciwę rysuje BronKrzycha (naciąga ją prawa dłoń) - tu tylko punkty: końce łuku i miejsce na strzałę
        foreach (var (nazwa, poz) in new[] { ("Koniec_Gora", new Vector3(0f, polowa, 0f)), ("Koniec_Dol", new Vector3(0f, -polowa, 0f)), ("Uchwyt", new Vector3(0f, 0f, wygiecie)) })
        {
            GameObject punkt = new GameObject(nazwa);
            punkt.transform.SetParent(luk.transform, false);
            punkt.transform.localPosition = poz;
        }
        GameObject prefabLuku = PrefabUtility.SaveAsPrefabAsset(luk, folder + "Rekwizyt_Luk.prefab");
        Object.DestroyImmediate(luk);

        // mini armata: lufa wzdłuż +Z z pierścieniami, zamek z kulką, drewniane łoże i lont
        GameObject armata = new GameObject("Rekwizyt_Armata");
        CzescRekwizytu(armata, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.2f), new Vector3(0.13f, 0.22f, 0.13f), new Vector3(90f, 0f, 0f), braz);      // lufa
        CzescRekwizytu(armata, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.41f), new Vector3(0.16f, 0.025f, 0.16f), new Vector3(90f, 0f, 0f), braz);    // pierścień u wylotu
        CzescRekwizytu(armata, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.43f), new Vector3(0.09f, 0.01f, 0.09f), new Vector3(90f, 0f, 0f), zelazo);   // otwór lufy
        CzescRekwizytu(armata, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.05f), new Vector3(0.15f, 0.02f, 0.15f), new Vector3(90f, 0f, 0f), braz);     // pierścień z tyłu
        CzescRekwizytu(armata, PrimitiveType.Sphere, new Vector3(0f, 0f, -0.02f), new Vector3(0.13f, 0.13f, 0.13f), Vector3.zero, braz);                  // zamek
        CzescRekwizytu(armata, PrimitiveType.Cube, new Vector3(0f, -0.06f, -0.06f), new Vector3(0.07f, 0.06f, 0.26f), new Vector3(-10f, 0f, 0f), drewno); // łoże
        CzescRekwizytu(armata, PrimitiveType.Cylinder, new Vector3(0f, 0.07f, 0.02f), new Vector3(0.012f, 0.03f, 0.012f), new Vector3(20f, 0f, 0f), lont); // lont
        GameObject wylot = new GameObject("Wylot");
        wylot.transform.SetParent(armata.transform, false);
        wylot.transform.localPosition = new Vector3(0f, 0f, 0.46f);
        GameObject prefabArmaty = PrefabUtility.SaveAsPrefabAsset(armata, folder + "Rekwizyt_Armata.prefab");
        Object.DestroyImmediate(armata);

        BronKrzycha bron = korzen.AddComponent<BronKrzycha>();
        bron.luk = prefabLuku;
        bron.materialCieciwy = cieciwa;
        bron.armata = prefabArmaty;
        bron.skalaLuku = 1f;
        bron.skalaArmaty = 1.1f;
        bron.przesuniecieLuku = new Vector3(0f, 0.06f, 0f);
        bron.obrotLuku = new Vector3(0f, 0f, 90f);
        bron.przesuniecieArmaty = new Vector3(0f, 0.07f, 0.02f);
        bron.obrotArmaty = new Vector3(-90f, 0f, 180f);
    }

    // Malina: joystick w dłoniach i robot Spot, którym steruje (OperatorRobotow)
    static void DodajMaline(GameObject korzen, Transform model)
    {
        string sciezka = Folder + "Malina/Rekwizyt_Joystick.fbx";
        ModelImporter mi = (ModelImporter)AssetImporter.GetAtPath(sciezka);
        if (mi != null)
        {
            mi.animationType = ModelImporterAnimationType.None;
            mi.importAnimation = false;
            Material kaykit = MaterialKayKit("mage");
            if (kaykit != null)
                foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(sciezka))
                {
                    Material zFbx = o as Material;
                    if (zFbx != null)
                        mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), zFbx.name), kaykit);
                }
            mi.SaveAndReimport();
            RekwizytWDloni r = korzen.AddComponent<RekwizytWDloni>();
            r.model = AssetDatabase.LoadAssetAtPath<GameObject>(sciezka);
            r.kosc = HumanBodyBones.RightHand;
            r.skala = 0.55f;   // joystick 0,5 m w Blenderze - pad w dłoniach
            r.przesuniecie = new Vector3(0f, 0.06f, 0.02f);
            r.obrot = new Vector3(0f, 0f, 0f);
        }
        OperatorRobotow op = korzen.AddComponent<OperatorRobotow>();
        op.robot = ZbudujSpota();
    }

    // Spot: robot-pies Maliny. Jeden plik z dwiema animacjami (chód, atak); bezczynność = pierwsza klatka chodu
    static GameObject ZbudujSpota()
    {
        string folder = Folder + "Malina/";
        string sciezka = folder + "Spot.fbx";
        ModelImporter mi = (ModelImporter)AssetImporter.GetAtPath(sciezka);
        if (mi == null)
            return null;
        string takeChod = null, takeAtak = null;
        foreach (TakeInfo t in mi.importedTakeInfos)
        {
            if (t.name.Contains("Chodzenie")) takeChod = t.name;
            if (t.name.Contains("Atak")) takeAtak = t.name;
        }
        ModelImporterClipAnimation Klip(string nazwa, string take, int od, int doKlatki, bool petla)
        {
            return new ModelImporterClipAnimation { name = nazwa, takeName = take, firstFrame = od, lastFrame = doKlatki, loopTime = petla };
        }
        mi.animationType = ModelImporterAnimationType.Generic;
        mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        mi.clipAnimations = new[]
        {
            Klip("Spot_Bezczynnosc", takeChod, 0, 1, true),
            Klip("Spot_Chod", takeChod, 0, 48, true),
            Klip("Spot_Atak", takeAtak, 0, 49, false),
        };
        mi.SaveAndReimport();
        Dictionary<string, AnimationClip> klipy = new Dictionary<string, AnimationClip>();
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(sciezka))
        {
            AnimationClip c = o as AnimationClip;
            if (c == null || c.name.StartsWith("__"))
                continue;
            if (c.name == "Spot_Bezczynnosc") { klipy["Bezczynnosc"] = c; klipy["Smierc"] = c; }
            if (c.name == "Spot_Chod") { klipy["Chod"] = c; klipy["Zwyciestwo"] = c; }
            if (c.name == "Spot_Atak") klipy["Atak"] = c;
        }
        AnimatorController kontroler = ZbudujAnimator(folder + "Spot_Animator.controller", klipy, false);

        string sciezkaStat = FolderStatystyk + "Spot.asset";
        Statystyki st = AssetDatabase.LoadAssetAtPath<Statystyki>(sciezkaStat);
        if (st == null)
        {
            st = ScriptableObject.CreateInstance<Statystyki>();
            st.nazwa = "Spot";
            st.koszt = 1;
            st.zdrowie = 450; st.pancerz = 25; st.odpornoscNaMagie = 20;
            st.obrazenia = 35; st.szybkoscAtaku = 0.8f; st.zasieg = 1;
            st.predkoscRuchu = 3f;
            st.maAtakSpecjalny = false;
            st.manaDlaOperatora = 5f;
            AssetDatabase.CreateAsset(st, sciezkaStat);
        }

        GameObject korzen = new GameObject("Spot");
        try
        {
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(sciezka));
            model.name = "Model";
            model.transform.SetParent(korzen.transform, false);
            model.transform.localScale = Vector3.one * 1.2f;   // trochę większy, żeby było go widać przy postaciach
            // animacje trzymają szkielet tam, gdzie pies stał w Blenderze - przesuwamy model,
            // żeby w pozie spoczynkowej stał na środku pola
            klipy["Bezczynnosc"].SampleAnimation(model, 0f);
            Renderer[] rr = model.GetComponentsInChildren<Renderer>();
            Bounds b = rr[0].bounds;
            foreach (Renderer r in rr)
                b.Encapsulate(r.bounds);
            model.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);
            float wysokosc = b.size.y;
            Animator an = model.GetComponent<Animator>() ?? model.AddComponent<Animator>();
            an.runtimeAnimatorController = kontroler;
            an.avatar = AssetDatabase.LoadAssetAtPath<Avatar>(sciezka);
            an.applyRootMotion = false;
            an.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            Jednostka j = korzen.AddComponent<Jednostka>();
            j.druzyna = Strona.Gracz;
            j.predkosc = 12f;
            j.stanNaNajblizszymPolu = false;
            JednostkaBojowa jb = korzen.AddComponent<JednostkaBojowa>();
            jb.statystyki = st;
            jb.dlugoscAnimacjiAtaku = klipy["Atak"].length;
            jb.momentWyrzutu = 0.5f;
            jb.przywolany = true;
            jb.wysokoscPaska = wysokosc + 0.25f;
            jb.wysokoscCelowania = wysokosc * 0.5f;
            CapsuleCollider kol = korzen.AddComponent<CapsuleCollider>();
            kol.center = new Vector3(0, wysokosc * 0.5f, 0);
            kol.radius = 0.4f;
            kol.height = Mathf.Max(0.8f, wysokosc);
            Directory.CreateDirectory(FolderPrefabow + "Przywolane");
            return PrefabUtility.SaveAsPrefabAsset(korzen, FolderPrefabow + "Przywolane/Spot.prefab");
        }
        finally
        {
            Object.DestroyImmediate(korzen);
        }
    }

    static Material MaterialRekwizytu(string sciezka, Color kolor, float metal, float gladkosc)
    {
        Material m = AssetDatabase.LoadAssetAtPath<Material>(sciezka);
        if (m != null)
            return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", kolor);
        m.SetFloat("_Metallic", metal);
        m.SetFloat("_Smoothness", gladkosc);
        AssetDatabase.CreateAsset(m, sciezka);
        return m;
    }

    static GameObject CzescRekwizytu(GameObject rodzic, PrimitiveType ksztalt, Vector3 pozycja, Vector3 skala, Vector3 obrot, Material m)
    {
        GameObject g = GameObject.CreatePrimitive(ksztalt);
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(rodzic.transform, false);
        g.transform.localPosition = pozycja;
        g.transform.localScale = skala;
        g.transform.localRotation = Quaternion.Euler(obrot);
        g.GetComponent<Renderer>().sharedMaterial = m;
        return g;
    }

    // Szypułka: piłka do ulta (PilkaSzypulki); materiał z teksturą KayKit
    static void DodajPilke(GameObject korzen, Transform model)
    {
        string sciezka = Folder + "Szypulka/piłka.fbx";
        ModelImporter mi = (ModelImporter)AssetImporter.GetAtPath(sciezka);
        if (mi == null)
            return;
        mi.animationType = ModelImporterAnimationType.None;
        mi.importAnimation = false;
        Material kaykit = MaterialKayKit("mage");
        if (kaykit != null)
        {
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(sciezka))
            {
                Material zFbx = o as Material;
                if (zFbx != null)
                    mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), zFbx.name), kaykit);
            }
        }
        mi.SaveAndReimport();
        PilkaSzypulki p = korzen.AddComponent<PilkaSzypulki>();
        p.model = AssetDatabase.LoadAssetAtPath<GameObject>(sciezka);
        p.srednica = 0.4f;
    }

    // Kamila: kij w prawej dłoni (RekwizytWDloni) - na ulcie leci jak bumerang; materiał z teksturą KayKit
    static void DodajKij(GameObject korzen, Transform model)
    {
        string sciezka = Folder + "Kamila/Rekwizyt_Kij.fbx";
        ModelImporter mi = (ModelImporter)AssetImporter.GetAtPath(sciezka);
        if (mi == null)
            return;
        mi.animationType = ModelImporterAnimationType.None;
        mi.importAnimation = false;
        Material kaykit = MaterialKayKit("mage");
        if (kaykit != null)
        {
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(sciezka))
            {
                Material zFbx = o as Material;
                if (zFbx != null)
                    mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), zFbx.name), kaykit);
            }
        }
        mi.SaveAndReimport();
        RekwizytWDloni r = korzen.AddComponent<RekwizytWDloni>();
        r.model = AssetDatabase.LoadAssetAtPath<GameObject>(sciezka);
        r.kosc = HumanBodyBones.RightHand;
        // kij ma 77 cm jak przy postaciach KayKit - skala modelu postaci
        r.skala = model.localScale.x;
        r.przesuniecie = new Vector3(0f, 0.07f, 0.02f);
        r.obrot = new Vector3(0f, 0f, 90f);   // w poprzek pięści, jak pałka
    }

    // Wojtek: kij-pistolet z odgałęzieniem jako rękojeścią, sękami i listkami (Blender/rekwizyt_kij_wojtka.blend)
    // - rośnie po pierwszym ulcie
    static void DodajKijWojtka(GameObject korzen, Transform model)
    {
        string sciezka = Folder + "Wojtek/Rekwizyt_Kij.fbx";
        ModelImporter mi = (ModelImporter)AssetImporter.GetAtPath(sciezka);
        if (mi == null)
            return;
        mi.animationType = ModelImporterAnimationType.None;
        mi.importAnimation = false;
        string f = Folder + "Wojtek/";
        var kolory = new Dictionary<string, Material>
        {
            { "Kora", MaterialRekwizytu(f + "Kij_Kora.mat", new Color(0.33f, 0.2f, 0.1f), 0f, 0.25f) },
            { "Sek", MaterialRekwizytu(f + "Kij_Sek.mat", new Color(0.2f, 0.11f, 0.05f), 0f, 0.2f) },
            { "Przekroj", MaterialRekwizytu(f + "Kij_Przekroj.mat", new Color(0.82f, 0.66f, 0.43f), 0f, 0.15f) },
            { "Lisc", MaterialRekwizytu(f + "Kij_Lisc.mat", new Color(0.3f, 0.6f, 0.18f), 0f, 0.35f) },
        };
        foreach (var kv in kolory)
            mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
        mi.SaveAndReimport();
        RekwizytWDloni r = korzen.AddComponent<RekwizytWDloni>();
        r.model = AssetDatabase.LoadAssetAtPath<GameObject>(sciezka);
        r.kosc = HumanBodyBones.RightHand;
        r.skala = model.localScale.x * 0.9f;
        r.jakLufa = true;   // celuje kijem jak lufą w wroga
    }

    // Kondziu: puszka Mocny Full w prawej dłoni (RekwizytWDloni), tekstura z folderu Tekstury
    static void DodajPiwo(GameObject korzen, Transform model)
    {
        RekwizytWDloni r = DodajRekwizyt(korzen, Folder + "Kondziu/Rekwizyt_Piwo.fbx",
            Folder + "Tekstury/Piwo_MocnyFull.mat", Folder + "Tekstury/mocny_full.png", 0.4f, 0.55f);
        if (r == null)
            return;
        // puszka była robiona przy postaciach KayKit (2,2 m) - przy Kondziu (1,7 m) trochę mniejsza
        r.skala = 0.8f * model.localScale.x;
        r.przesuniecie = new Vector3(0f, 0.07f, 0.02f);
        r.obrot = new Vector3(0f, 0f, 90f);   // puszka w poprzek pięści
    }

    // Karol: flaszka Ojczystej w prawej dłoni
    // Czereśnia: ekierka tablicowa w prawej ręce, tablica kredowa jako tarcza w lewej
    static void DodajRekwizytyCzeresni(GameObject korzen, Transform model)
    {
        string f = Folder + "Czeresnia/";
        var kolory = new Dictionary<string, Material>
        {
            { "Drewno", MaterialRekwizytu(f + "Czer_Drewno.mat", new Color(0.8f, 0.58f, 0.3f), 0f, 0.3f) },
            { "Podzialka", MaterialRekwizytu(f + "Czer_Podzialka.mat", new Color(0.12f, 0.08f, 0.05f), 0f, 0.2f) },
            { "Raczka", MaterialRekwizytu(f + "Czer_Raczka.mat", new Color(0.45f, 0.25f, 0.1f), 0f, 0.3f) },
            { "Rama", MaterialRekwizytu(f + "Czer_Rama.mat", new Color(0.42f, 0.24f, 0.1f), 0f, 0.3f) },
            { "Tablica", MaterialRekwizytu(f + "Czer_Tablica.mat", new Color(0.1f, 0.26f, 0.17f), 0f, 0.1f) },
            { "Kreda", MaterialRekwizytu(f + "Czer_Kreda.mat", new Color(0.95f, 0.95f, 0.92f), 0f, 0.05f) },
        };
        foreach (string plik in new[] { "Rekwizyt_Ekierka.fbx", "Rekwizyt_Tablica.fbx" })
        {
            ModelImporter mi = (ModelImporter)AssetImporter.GetAtPath(f + plik);
            if (mi == null)
                return;
            mi.animationType = ModelImporterAnimationType.None;
            mi.importAnimation = false;
            foreach (var kv in kolory)
                mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
            mi.SaveAndReimport();
        }
        RekwizytWDloni ek = korzen.AddComponent<RekwizytWDloni>();
        ek.model = AssetDatabase.LoadAssetAtPath<GameObject>(f + "Rekwizyt_Ekierka.fbx");
        ek.kosc = HumanBodyBones.RightHand;
        ek.skala = model.localScale.x;
        // trzymana za rączkę (punkt w układzie modelu), trójkąt wystaje z pięści na zewnątrz
        ek.chwytWlasny = true;
        ek.chwyt = new Vector3(-0.17f, 0.056f, -0.15f);
        ek.przesuniecie = new Vector3(0f, 0.04f, 0f);
        ek.obrot = new Vector3(25.8f, 39.6f, 199.8f);
        RekwizytWDloni tb = korzen.AddComponent<RekwizytWDloni>();
        tb.model = AssetDatabase.LoadAssetAtPath<GameObject>(f + "Rekwizyt_Tablica.fbx");
        tb.kosc = HumanBodyBones.LeftHand;
        tb.skala = model.localScale.x;
        // za uchwyt z tyłu, tablica przed pięścią napisem do wroga
        tb.chwytWlasny = true;
        tb.chwyt = new Vector3(0f, -0.12f, 0f);
        tb.przesuniecie = new Vector3(0f, 0.05f, 0f);
        tb.obrot = new Vector3(354.6f, 271.7f, 75.7f);
    }

    static void DodajFlache(GameObject korzen, Transform model)
    {
        RekwizytWDloni r = DodajRekwizyt(korzen, Folder + "Karol/flacha.fbx",
            Folder + "Karol/Flacha_Ojczysta.mat", Folder + "Karol/ojczysta_texture.png", 0f, 0.8f);
        if (r == null)
            return;
        // w FBX ma 44 cm - w dłoni ok. 33 cm
        r.skala = 0.75f * model.localScale.x;
        r.przesuniecie = new Vector3(0f, 0.07f, 0.02f);
        r.obrot = new Vector3(0f, 0f, 90f);
    }

    // rekwizyt z FBX (bez animacji) z własnym materiałem z tekstury, przypięty do prawej dłoni
    static RekwizytWDloni DodajRekwizyt(GameObject korzen, string sciezka, string sciezkaMat, string tekstura, float metal, float gladkosc)
    {
        ModelImporter mi = (ModelImporter)AssetImporter.GetAtPath(sciezka);
        if (mi == null)
            return null;
        mi.animationType = ModelImporterAnimationType.None;
        mi.importAnimation = false;
        Material m = AssetDatabase.LoadAssetAtPath<Material>(sciezkaMat);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tekstura));
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Metallic", metal);
            m.SetFloat("_Smoothness", gladkosc);
            AssetDatabase.CreateAsset(m, sciezkaMat);
        }
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(sciezka))
        {
            Material zFbx = o as Material;
            if (zFbx != null)
                mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), zFbx.name), m);
        }
        mi.SaveAndReimport();
        RekwizytWDloni r = korzen.AddComponent<RekwizytWDloni>();
        r.model = AssetDatabase.LoadAssetAtPath<GameObject>(sciezka);
        r.kosc = HumanBodyBones.RightHand;
        return r;
    }

    // nowy bohater od razu w panelu postaci na scenie (PanelPostaci)
    static void DodajDoPanelu(string sciezka)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(sciezka);
        PanelPostaci panel = Object.FindAnyObjectByType<PanelPostaci>();
        if (prefab == null || panel == null || panel.bohaterowie.Contains(prefab))
            return;
        panel.bohaterowie.Add(prefab);
        EditorUtility.SetDirty(panel);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(panel.gameObject.scene);
    }

    static Transform ZnajdzKosc(Transform t, string koncowka)
    {
        if (t.name.EndsWith(koncowka))
            return t;
        foreach (Transform c in t)
        {
            Transform w = ZnajdzKosc(c, koncowka);
            if (w != null)
                return w;
        }
        return null;
    }
}
