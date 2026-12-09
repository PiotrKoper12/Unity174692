#if UNITY_EDITOR
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

// Automatyczna konfiguracja projektu pod Meta Quest (Meta XR Core SDK + Meta XR Interaction SDK + OpenXR)
// oraz menu na górnym pasku Unity: "VR Meta Quest".
[InitializeOnLoad]
public static class KonfiguracjaVRQuest
{
    const string KluczAutoKonfiguracji = "Unity174692_MetaQuest_Skonfigurowano_v4";
    const string SciezkaSymulatora = @"C:\Program Files\MetaXRSimulator\v207.0\meta_openxr_simulator.json";
    const string SciezkaSkryptuAktywacji = @"C:\Program Files\MetaXRSimulator\v207.0\activate_simulator.ps1";
    const string SciezkaSkryptuDeaktywacji = @"C:\Program Files\MetaXRSimulator\v207.0\deactivate_simulator.ps1";
    const string SciezkaAssetuMetaXR = "Assets/Resources/" + KonfiguracjaAssetowMetaXR.SciezkaResources + ".asset";
    const string SciezkaPrefabuKontroleraOVR = "Packages/com.meta.xr.sdk.core/Prefabs/OVRControllerPrefab.prefab";

    static KonfiguracjaVRQuest()
    {
        EditorApplication.delayCall += () =>
        {
            // Jeśli użytkownik włączył w menu Meta XR Simulator, ustawiamy zmienną środowiskową XR_RUNTIME_JSON dla procesu Unity
            if (EditorPrefs.GetBool("Unity174692_UzywajMetaXRSimulator", true) && File.Exists(SciezkaSymulatora))
            {
                System.Environment.SetEnvironmentVariable("XR_RUNTIME_JSON", SciezkaSymulatora);
            }

            if (!SessionState.GetBool(KluczAutoKonfiguracji, false))
            {
                SessionState.SetBool(KluczAutoKonfiguracji, true);
                UstawParametryAndroidQuest(false);
                ZapewnijAssetMetaXR();
                WlaczFunkcjeOpenXRMeta(false);
            }
        };
    }

    [MenuItem("VR Meta Quest/1. Włącz Meta XR Simulator (do testów Play w Unity bez gogli)")]
    public static void WlaczMetaXRSimulator()
    {
        EditorPrefs.SetBool("Unity174692_UzywajMetaXRSimulator", true);

        if (File.Exists(SciezkaSymulatora))
        {
            // 1. Zmienna środowiskowa OpenXR bezpośrednio dla procesu Unity (działa natychmiast bez uprawnień admina!)
            System.Environment.SetEnvironmentVariable("XR_RUNTIME_JSON", SciezkaSymulatora);
            UnityEngine.Debug.Log("[VR Meta Quest] Ustawiono XR_RUNTIME_JSON na: " + SciezkaSymulatora);
        }

        // 2. Opcjonalnie uruchamiamy też oficjalny skrypt aktywacji Meta XR Simulator w rejestrze Windows
        if (File.Exists(SciezkaSkryptuAktywacji))
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-ExecutionPolicy Bypass -File \"" + SciezkaSkryptuAktywacji + "\" -MessageTime 1",
                    UseShellExecute = true
                };
                Process.Start(psi);
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogWarning("[VR Meta Quest] Nie udało się uruchomić skryptu rejestru (XR_RUNTIME_JSON i tak działa): " + e.Message);
            }
        }

        WlaczFunkcjeOpenXRMeta(false);
        SettingsService.OpenProjectSettings("Project/XR Plug-in Management");
        EditorUtility.DisplayDialog(
            "Meta XR Simulator włączony!",
            "Aktywowano Meta XR Simulator (v207.0) dla edytora Unity!\n\n" +
            "Aby odpalić grę w symulatorze po kliknięciu Play:\n" +
            "1. W otwartym oknie 'XR Plug-in Management' w zakładce Windows (Standalone) sprawdź czy zaznaczony jest 'OpenXR'.\n" +
            "2. W podzakładce 'OpenXR' włączone zostały automatycznie: 'Meta XR Feature', 'Oculus Touch Controller Profile' oraz 'Meta Quest Touch Plus Controller Profile'.\n" +
            "3. Kliknij Play (▶) u góry Unity — automatycznie otworzy się okno Meta XR Simulator z goglami i kontrolerami!\n\n" +
            "(Dodatkowo w samej grze możesz w każdej chwili wcisnąć klawisz F2, aby wycentrować HUD przed wzrokiem).",
            "Super, rozumiem!");
    }

    [MenuItem("VR Meta Quest/2. Wyłącz Meta XR Simulator (przywróć fizyczne gogle / Quest Link)")]
    public static void WylaczMetaXRSimulator()
    {
        EditorPrefs.SetBool("Unity174692_UzywajMetaXRSimulator", false);
        System.Environment.SetEnvironmentVariable("XR_RUNTIME_JSON", null);

        if (File.Exists(SciezkaSkryptuDeaktywacji))
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-ExecutionPolicy Bypass -File \"" + SciezkaSkryptuDeaktywacji + "\" -MessageTime 1",
                    UseShellExecute = true
                };
                Process.Start(psi);
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogWarning(e.Message);
            }
        }
        UnityEngine.Debug.Log("[VR Meta Quest] Wyłączono Meta XR Simulator.");
    }

    [MenuItem("VR Meta Quest/3. Skonfiguruj projekt pod Meta Quest (SDK + OpenXR + Android APK)")]
    public static void SkonfigurujMenu()
    {
        UstawParametryAndroidQuest(false);
        ZapewnijAssetMetaXR();
        WlaczFunkcjeOpenXRMeta(true);
        SettingsService.OpenProjectSettings("Project/XR Plug-in Management");
        EditorUtility.DisplayDialog(
            "Konfiguracja Meta Quest VR",
            "Ustawienia Meta XR SDK i Androida (IL2CPP, ARM64, API 29+, Linear Color Space, OpenXR + Meta XR Feature + Touch/Touch Plus) zostały automatycznie zapisane!\n\n" +
            "Asset z oficjalnym prefabem kontrolera Meta Quest (OVRControllerPrefab) został podpięty w:\n" +
            SciezkaAssetuMetaXR + "\n\n" +
            "Zalecane: otwórz też Meta -> Tools -> Project Setup Tool i zweryfikuj listę kontrolną przed buildem APK.",
            "OK");
    }

    [MenuItem("VR Meta Quest/4. Otwórz ustawienia XR Plug-in Management")]
    public static void OtworzUstawieniaXR()
    {
        SettingsService.OpenProjectSettings("Project/XR Plug-in Management");
    }

    static void UstawParametryAndroidQuest(bool loguj)
    {
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.colorSpace = ColorSpace.Linear;

        string obecneId = PlayerSettings.GetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android);
        if (string.IsNullOrEmpty(obecneId) || obecneId.Contains("template.urpblank"))
        {
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.Unity174692.WMiIFightTactics");
        }

        if (loguj)
            UnityEngine.Debug.Log("[VR Meta Quest] Skonfigurowano ustawienia Android (IL2CPP, ARM64, Min API 32, Linear Color Space) pod gogle Meta Quest.");
    }

    static void ZapewnijAssetMetaXR()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");

        KonfiguracjaAssetowMetaXR asset = AssetDatabase.LoadAssetAtPath<KonfiguracjaAssetowMetaXR>(SciezkaAssetuMetaXR);
        bool utworzono = false;
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<KonfiguracjaAssetowMetaXR>();
            AssetDatabase.CreateAsset(asset, SciezkaAssetuMetaXR);
            utworzono = true;
        }

        GameObject prefabKontrolera = AssetDatabase.LoadAssetAtPath<GameObject>(SciezkaPrefabuKontroleraOVR);
        if (prefabKontrolera != null && asset.prefabKontroleraOVR != prefabKontrolera)
        {
            asset.prefabKontroleraOVR = prefabKontrolera;
            EditorUtility.SetDirty(asset);
            utworzono = true;
        }

        if (utworzono)
            AssetDatabase.SaveAssets();
    }

    static void WlaczFunkcjeOpenXRMeta(bool loguj)
    {
        bool zmieniono = false;
        zmieniono |= KonfigurujOpenXRDlaPlatformy(BuildTargetGroup.Android, true);
        zmieniono |= KonfigurujOpenXRDlaPlatformy(BuildTargetGroup.Standalone, false);

        if (zmieniono)
            AssetDatabase.SaveAssets();

        if (loguj)
            UnityEngine.Debug.Log("[VR Meta Quest] Włączono Meta XR Feature oraz profile kontrolerów Oculus Touch / Meta Quest Touch Plus w OpenXR.");
    }

    static bool KonfigurujOpenXRDlaPlatformy(BuildTargetGroup grupa, bool android)
    {
        FeatureHelpers.RefreshFeatures(grupa);
        OpenXRSettings ustawienia = OpenXRSettings.GetSettingsForBuildTargetGroup(grupa);
        if (ustawienia == null)
            return false;

        bool zmieniono = false;

        // Profile kontrolerów Quest 1/2/Pro/3/3S
        zmieniono |= WlaczFeature<OculusTouchControllerProfile>(ustawienia);
        zmieniono |= WlaczFeature<MetaQuestTouchPlusControllerProfile>(ustawienia);

        if (android)
        {
            zmieniono |= WlaczFeature<MetaQuestFeature>(ustawienia);
            MetaQuestFeature questFeature = ustawienia.GetFeature<MetaQuestFeature>();
            if (questFeature != null && !questFeature.enableSystemKeyboard)
            {
                questFeature.enableSystemKeyboard = true;
                EditorUtility.SetDirty(questFeature);
                zmieniono = true;
            }
            if (ustawienia.latencyOptimization != OpenXRSettings.LatencyOptimization.PrioritizeInputPolling)
            {
                ustawienia.latencyOptimization = OpenXRSettings.LatencyOptimization.PrioritizeInputPolling;
                zmieniono = true;
            }
        }

        // Oficjalny feature Meta XR Core SDK dla OpenXR (wymagany przez OVRManager, OVRCameraRig, OVRInput i haptykę)
        OpenXRFeature metaFeature = FeatureHelpers.GetFeatureWithIdForBuildTarget(grupa, Meta.XR.MetaXRFeature.featureId);
        if (metaFeature != null && !metaFeature.enabled)
        {
            metaFeature.enabled = true;
            EditorUtility.SetDirty(metaFeature);
            zmieniono = true;
        }

        // Meta XR Hand Tracking Data Source wymaga włączonego Unity Hand Tracking Subsystem (com.unity.xr.hands);
        // bez niego walidacja OpenXR blokuje build APK — wyłączamy go, gdy nie używamy Hand Tracking Subsystem.
        OpenXRFeature handDataSource = FeatureHelpers.GetFeatureWithIdForBuildTarget(grupa, "com.meta.openxr.feature.handtrackingdatasource");
        OpenXRFeature handSubsystem = FeatureHelpers.GetFeatureWithIdForBuildTarget(grupa, "com.unity.openxr.feature.handtracking");
        if (handDataSource != null && handDataSource.enabled && (handSubsystem == null || !handSubsystem.enabled))
        {
            handDataSource.enabled = false;
            EditorUtility.SetDirty(handDataSource);
            zmieniono = true;
        }

        if (zmieniono)
            EditorUtility.SetDirty(ustawienia);

        return zmieniono;
    }

    static bool WlaczFeature<T>(OpenXRSettings ustawienia) where T : OpenXRFeature
    {
        T f = ustawienia.GetFeature<T>();
        if (f != null && !f.enabled)
        {
            f.enabled = true;
            EditorUtility.SetDirty(f);
            return true;
        }
        return false;
    }
}
#endif
