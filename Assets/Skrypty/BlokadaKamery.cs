using UnityEngine;

// Kamera stoi w miejscu w trakcie gry (pozycja, obrót i FOV jak w edytorze).
// Na węższych ekranach niż 16:9 poszerzamy FOV, żeby cała plansza się mieściła.
[RequireComponent(typeof(Camera))]
[DefaultExecutionOrder(1000)]
public class BlokadaKamery : MonoBehaviour
{
    public float proporcjeBazowe = 16f / 9f;
    public bool dopasujDoWaskiegoEkranu = true;

    Camera kamera;
    Vector3 startPozycja;
    Quaternion startObrot;
    float startFov;

    void Awake()
    {
        kamera = GetComponent<Camera>();
        startPozycja = transform.position;
        startObrot = transform.rotation;
        startFov = kamera.fieldOfView;
    }

    void LateUpdate()
    {
        transform.position = startPozycja;
        transform.rotation = startObrot;

        kamera.fieldOfView = PoliczFov(kamera.aspect);
    }

    float PoliczFov(float proporcje)
    {
        if (!dopasujDoWaskiegoEkranu || proporcje >= proporcjeBazowe)
            return startFov;

        // trzymamy taki sam poziomy FOV jak przy 16:9
        float polowaPoziomego = Mathf.Atan(Mathf.Tan(startFov * 0.5f * Mathf.Deg2Rad) * proporcjeBazowe);
        return 2f * Mathf.Atan(Mathf.Tan(polowaPoziomego) / proporcje) * Mathf.Rad2Deg;
    }
}
