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
        public bool dystansowy;
        public bool ultWPetli; // ult kręci się w kółko aż gra go wyłączy (UltTrwa)
        public System.Action<GameObject, Transform> dodatki; // rekwizyty itp. (prefab, model)
        public RodzajPocisku pocisk = RodzajPocisku.Kartka, pociskSpecjalny = RodzajPocisku.ZloteX;
        public System.Action<Statystyki> statystyki;
    }

    static Klip K(string plik, int od = -1, int doKlatki = -1) { return new Klip(plik) { od = od, doKlatki = doKlatki }; }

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
                statystyki = s => { s.koszt = 3; s.zdrowie = 600; s.pancerz = 20; s.obrazenia = 50; s.szybkoscAtaku = 0.7f; s.zasieg = 4;
                    s.umiejetnosc = RodzajUmiejetnosci.MocnyAtak; s.mnoznikSpecjalnego = 2.5f; }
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
                statystyki = s => { s.koszt = 2; s.zdrowie = 700; s.pancerz = 30; s.obrazenia = 55; s.szybkoscAtaku = 0.75f; s.zasieg = 1;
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
                statystyki = s => { s.nazwa = "Profesor Dioda"; s.koszt = 2; s.zdrowie = 700; s.pancerz = 35; s.obrazenia = 50; s.szybkoscAtaku = 0.75f; s.zasieg = 1;
                    s.umiejetnosc = RodzajUmiejetnosci.Zbicie; s.mnoznikSpecjalnego = 1.8f; s.czasOgluszenia = 1.5f; }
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
                atak = K("Punching"), momentAtaku = 0.45f,
                ult = K("Goalie Throw", 15, 80), momentUlta = 0.55f,   // zamach i wyrzut kija
                smierc = K("Two Handed Sword Death"), zwyciestwo = K("Slide Hip Hop Dance"),
                // wręcz; kij w prawej dłoni, ult: rzuca nim jak bumerangiem w najdalszego wroga
                statystyki = s => { s.koszt = 2; s.zdrowie = 700; s.pancerz = 35; s.obrazenia = 50; s.szybkoscAtaku = 0.75f; s.zasieg = 1;
                    s.umiejetnosc = RodzajUmiejetnosci.Bumerang; s.mnoznikSpecjalnego = 2f; },
                dodatki = DodajKij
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
                nazwa = "ProfesorP", folder = "Profesor P", prefiks = "profesor_p_mixamo@", model = "Walking",
                bezczynnosc = K("Idle"), chod = K("Walking"),
                atak = K("Frisbee Throw", 5, 49), momentAtaku = 0.77f,
                ult = K("Head Spinning"), momentUlta = 0.5f, ultWPetli = true,
                smierc = K("Death From The Back"), zwyciestwo = K("Wave Hip Hop Dance"),
                dystansowy = true, pocisk = RodzajPocisku.Frisbee, pociskSpecjalny = RodzajPocisku.Frisbee,
                statystyki = s => { s.nazwa = "Profesor P"; s.koszt = 5; s.zdrowie = 600; s.pancerz = 20; s.obrazenia = 50; s.szybkoscAtaku = 0.75f; s.zasieg = 4;
                    s.umiejetnosc = RodzajUmiejetnosci.Wirowanie; s.mnoznikSpecjalnego = 1f;
                    s.czasWirowania = 4f; s.przyspieszenieWirowania = 2.5f; s.leczenieZObrazen = 0.25f; }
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

        GameObject korzen = new GameObject("Czeczek");
        try
        {
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(sciezkaModelu));
            model.name = "Model";
            model.transform.SetParent(korzen.transform, false);
            // ta sama skala co reszta postaci KayKit (Dziekan, Dominik, Profesor P)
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
