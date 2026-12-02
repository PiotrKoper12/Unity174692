using UnityEngine;

// Przechowuje referencje do prefabów Meta XR SDK (np. oficjalny model kontrolera Quest z OVRControllerHelper),
// aby były dostępne także w zbudowanej aplikacji Android (.apk) przez Resources.Load.
public class KonfiguracjaAssetowMetaXR : ScriptableObject
{
    public const string SciezkaResources = "MetaXRAssets";

    [Tooltip("Prefab Packages/com.meta.xr.sdk.core/Prefabs/OVRControllerPrefab.prefab")]
    public GameObject prefabKontroleraOVR;

    public static KonfiguracjaAssetowMetaXR Zaladuj()
    {
        return Resources.Load<KonfiguracjaAssetowMetaXR>(SciezkaResources);
    }
}
