using UnityEngine;

namespace KortowoTFT
{
    /// <summary>
    /// Keeps the TFT camera fixed in Play mode: position, rotation and field of view are locked
    /// to the values set in the editor. On windows narrower than the reference aspect (16:9)
    /// the vertical FOV is widened so the whole board width stays visible.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(1000)]
    public class TFTCameraLock : MonoBehaviour
    {
        [SerializeField] float referenceAspect = 16f / 9f;
        [SerializeField] bool keepBoardWidthOnNarrowScreens = true;

        Camera cam;
        Vector3 lockedPosition;
        Quaternion lockedRotation;
        float baseFov;

        void Awake()
        {
            cam = GetComponent<Camera>();
            lockedPosition = transform.position;
            lockedRotation = transform.rotation;
            baseFov = cam.fieldOfView;
        }

        void LateUpdate()
        {
            transform.SetPositionAndRotation(lockedPosition, lockedRotation);
            cam.fieldOfView = FovForAspect(cam.aspect);
        }

        float FovForAspect(float aspect)
        {
            if (!keepBoardWidthOnNarrowScreens || aspect >= referenceAspect) return baseFov;
            // keep the horizontal FOV of the reference aspect
            float hHalf = Mathf.Atan(Mathf.Tan(baseFov * 0.5f * Mathf.Deg2Rad) * referenceAspect);
            return 2f * Mathf.Atan(Mathf.Tan(hHalf) / aspect) * Mathf.Rad2Deg;
        }
    }
}
