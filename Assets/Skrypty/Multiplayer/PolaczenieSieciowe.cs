using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Multiplayer;

// Multiplayer - etap 4 planu: logowanie (anonimowe), pokój z kodem (do 4 graczy) połączony przez serwery
// pośredniczące Unity (bez otwierania portów), start meczu - host ładuje scenę gry u wszystkich.
// Żyje między scenami. Gra w sieci (wspólna pula, akcje, walki) to etap 5.
public class PolaczenieSieciowe : MonoBehaviour
{
    public const int MaksGraczy = 4;
    const string ScenaGry = "Rozgrywka";

    public static PolaczenieSieciowe Instancja { get; private set; }
    public ISession Sesja { get; private set; }
    public bool Zalogowany { get { return UnityServices.State == ServicesInitializationState.Initialized && AuthenticationService.Instance.IsSignedIn; } }
    public string Status { get; private set; }

    // lista graczy albo stan pokoju się zmienił (UI lobby się odświeża)
    public event Action Zmiana;

    public static PolaczenieSieciowe Zapewnij()
    {
        if (Instancja == null)
        {
            GameObject g = new GameObject("Polaczenie_Sieciowe");
            DontDestroyOnLoad(g);
            Instancja = g.AddComponent<PolaczenieSieciowe>();
        }
        return Instancja;
    }

    void Ustaw(string status)
    {
        Status = status;
        if (Zmiana != null)
            Zmiana();
    }

    // ---------- logowanie ----------

    public async Task Zaloguj(string nick)
    {
        Ustaw("Łączenie z usługami...");
        if (UnityServices.State != ServicesInitializationState.Initialized)
            await UnityServices.InitializeAsync();
        if (!AuthenticationService.Instance.IsSignedIn)
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        // nick gracza (usługa dopisuje #1234); bez spacji
        string czysty = string.IsNullOrWhiteSpace(nick) ? "Student" : nick.Trim().Replace(' ', '_');
        if (czysty.Length > 30)
            czysty = czysty.Substring(0, 30);
        try { await AuthenticationService.Instance.UpdatePlayerNameAsync(czysty); }
        catch (Exception e) { Debug.LogWarning("Nick: " + e.Message); }
        Ustaw("Zalogowano jako " + Nick(AuthenticationService.Instance.PlayerName));
    }

    public static string Nick(string pelny)
    {
        if (string.IsNullOrEmpty(pelny))
            return "?";
        int h = pelny.LastIndexOf('#');
        return h > 0 ? pelny.Substring(0, h) : pelny;
    }

    // ---------- pokój ----------

    // NetworkManager (Netcode) z transportem - sesja sama uruchamia go jako host albo klient
    static void ZapewnijNetworkManager()
    {
        if (NetworkManager.Singleton != null)
            return;
        GameObject g = new GameObject("NetworkManager");
        DontDestroyOnLoad(g);
        UnityTransport t = g.AddComponent<UnityTransport>();
        NetworkManager nm = g.AddComponent<NetworkManager>();
        nm.NetworkConfig = new NetworkConfig { NetworkTransport = t, EnableSceneManagement = true, ConnectionApproval = true };
        nm.ConnectionApprovalCallback = Zatwierdz;
    }

    // ---------- powrót do meczu ----------

    // gospodarz: kto grał w meczu (PlayerId kont Unity) - tylko oni wchodzą do trwającego meczu (powrót po rozłączeniu)
    public static bool MeczTrwa { get; private set; }
    static readonly System.Collections.Generic.HashSet<string> graczeMeczu = new System.Collections.Generic.HashSet<string>();
    const string KluczPowrotu = "Siec_OstatniMecz";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ZerujPowrot()
    {
        MeczTrwa = false;
        graczeMeczu.Clear();
    }

    static void Zatwierdz(NetworkManager.ConnectionApprovalRequest req, NetworkManager.ConnectionApprovalResponse resp)
    {
        string pid = req.Payload != null ? System.Text.Encoding.UTF8.GetString(req.Payload) : "";
        resp.CreatePlayerObject = false;
        resp.Pending = false;
        resp.Approved = !MeczTrwa || graczeMeczu.Contains(pid) || req.ClientNetworkId == NetworkManager.ServerClientId;
        if (!resp.Approved)
            resp.Reason = "W tym pokoju trwa już mecz.";
    }

    // mój identyfikator dla gospodarza (zatwierdzenie połączenia i rozpoznanie przy powrocie)
    public static string MojeId { get { return AuthenticationService.Instance.IsSignedIn ? AuthenticationService.Instance.PlayerId : ""; } }

    static void UstawDanePolaczenia()
    {
        if (NetworkManager.Singleton != null)
            NetworkManager.Singleton.NetworkConfig.ConnectionData = System.Text.Encoding.UTF8.GetBytes(MojeId);
    }

    // kod pokoju trwającego meczu (do przycisku "Wróć do meczu"); pusty - nie ma do czego wracać
    public static string KodPowrotu { get { return PlayerPrefs.GetString(KluczPowrotu, ""); } }
    public static void ZapamietajPowrot(string kod) { PlayerPrefs.SetString(KluczPowrotu, kod ?? ""); PlayerPrefs.Save(); }
    public static void ZapomnijPowrot() { PlayerPrefs.DeleteKey(KluczPowrotu); PlayerPrefs.Save(); }

    public async Task Utworz(string nick)
    {
        await Zaloguj(nick);
        ZapewnijNetworkManager();
        UstawDanePolaczenia();
        MeczTrwa = false;
        Ustaw("Tworzenie pokoju...");
        SessionOptions o = new SessionOptions { MaxPlayers = MaksGraczy, IsPrivate = true, Name = "WMiI " + Nick(AuthenticationService.Instance.PlayerName) }
            .WithRelayNetwork()
            .WithPlayerName();
        Podlacz(await MultiplayerService.Instance.CreateSessionAsync(o));
        Ustaw("Pokój utworzony. Podaj znajomym kod.");
    }

    public async Task Dolacz(string nick, string kod)
    {
        await Zaloguj(nick);
        ZapewnijNetworkManager();
        UstawDanePolaczenia();
        Ustaw("Dołączanie do pokoju " + kod + "...");
        Podlacz(await MultiplayerService.Instance.JoinSessionByCodeAsync(kod.Trim().ToUpperInvariant(), new JoinSessionOptions().WithPlayerName()));
        Ustaw("Jesteś w pokoju. Czekaj, aż gospodarz zacznie.");
    }

    void Podlacz(ISession s)
    {
        Sesja = s;
        s.PlayerJoined += _ => Ustaw(Status);
        s.PlayerHasLeft += _ => Ustaw(Status);
        s.Changed += () => Ustaw(Status);
        s.RemovedFromSession += () => { Sesja = null; Ustaw("Zostałeś usunięty z pokoju."); };
        s.Deleted += () => { Sesja = null; Ustaw("Gospodarz zamknął pokój."); };
        UstawieniaMeczu.Wybrane = UstawieniaMeczu.Multiplayer(MaksGraczy);
    }

    public async Task Opusc()
    {
        if (Sesja != null)
        {
            ISession s = Sesja;
            Sesja = null;
            try { await s.LeaveAsync(); }
            catch (Exception e) { Debug.LogWarning("Opuszczanie: " + e.Message); }
        }
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            NetworkManager.Singleton.Shutdown();
        Ustaw("Opuszczono pokój.");
    }

    // wyjście z meczu do menu (ESC, ekran końca): opuszczenie pokoju, zamknięcie sieci, scena Menu.
    // Poza meczem sieciowym - samo przejście do menu.
    public static bool Wychodze { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ZerujStatyczne() { Wychodze = false; }

    public static async void WyjdzDoMenu()
    {
        PodgladPlanszy.Wyczysc();
        // gospodarz wychodząc kończy mecz - nie ma do czego wracać; gracz może wrócić ("Wróć do meczu" w menu)
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer)
            ZapomnijPowrot();
        MeczTrwa = false;
        Wychodze = true;
        try
        {
            if (Instancja != null)
                await Instancja.Opusc();
        }
        finally
        {
            Wychodze = false;
        }
        UnityEngine.SceneManagement.SceneManager.LoadScene("Menu");
    }

    // ---------- start meczu ----------

    // start: gospodarz, co najmniej 2 graczy i wszyscy (poza gospodarzem) gotowi
    public bool MoznaZaczac
    {
        get
        {
            if (Sesja == null || !Sesja.IsHost || Sesja.PlayerCount < 2)
                return false;
            foreach (IReadOnlyPlayer gr in Sesja.Players)
                if (gr.Id != Sesja.Host && !Gotowy(gr))
                    return false;
            return true;
        }
    }

    // ---------- lobby: gotowość i wyrzucanie ----------

    const string KluczGotowosci = "gotowy";

    public static bool Gotowy(IReadOnlyPlayer gr)
    {
        PlayerProperty p;
        return gr != null && gr.Properties != null && gr.Properties.TryGetValue(KluczGotowosci, out p) && p != null && p.Value == "1";
    }

    public bool JestemGotowy
    {
        get
        {
            if (Sesja == null)
                return false;
            foreach (IReadOnlyPlayer gr in Sesja.Players)
                if (gr.Id == MojeId)
                    return Gotowy(gr);
            return false;
        }
    }

    public async Task UstawGotowosc(bool gotowy)
    {
        if (Sesja == null)
            return;
        Sesja.CurrentPlayer.SetProperty(KluczGotowosci, new PlayerProperty(gotowy ? "1" : "0", VisibilityPropertyOptions.Member));
        await Sesja.SaveCurrentPlayerDataAsync();
        Ustaw(Status);
    }

    // gospodarz wyrzuca gracza z pokoju (przed startem meczu)
    public async Task Wyrzuc(string idGracza)
    {
        if (Sesja == null || !Sesja.IsHost || idGracza == Sesja.Host)
            return;
        await Sesja.AsHost().RemovePlayerAsync(idGracza);
        Ustaw(Status);
    }

    // gospodarz: zamyka pokój dla nowych i ładuje scenę gry u wszystkich (Netcode)
    public async Task Start_Meczu()
    {
        if (!MoznaZaczac)
            return;
        // pokój zostaje otwarty (żeby dało się wrócić po rozłączeniu), ale do trwającego meczu połączenie dostają
        // tylko gracze, którzy go zaczęli (Zatwierdz)
        graczeMeczu.Clear();
        foreach (IReadOnlyPlayer gr in Sesja.Players)
            graczeMeczu.Add(gr.Id);
        MeczTrwa = true;
        await Task.Yield();
        UstawieniaMeczu.Wybrane = UstawieniaMeczu.Multiplayer(Sesja.PlayerCount);
        NetworkManager.Singleton.SceneManager.LoadScene(ScenaGry, LoadSceneMode.Single);
    }

    void OnApplicationQuit()
    {
        if (Sesja != null)
            _ = Sesja.LeaveAsync();
    }
}
