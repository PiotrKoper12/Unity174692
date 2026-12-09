using UnityEngine;
using UnityEngine.InputSystem;

// Swobodna kamera do podglądu (na czas testów):
// W/S/A/D - ruch, Q/E - dół/góra, prawy przycisk myszy + ruch myszką - rozglądanie,
// Shift - szybciej, kółko myszy - zmiana prędkości, C - powrót do widoku startowego.
// Lewy przycisk myszy zostaje do przeciągania bohaterów.
[RequireComponent(typeof(Camera))]
public class WolnaKamera : MonoBehaviour
{
    public float predkosc = 8f;
    public float mnoznikShift = 3f;
    public float czuloscMyszy = 0.12f;

    Vector3 startPozycja;
    Quaternion startObrot;
    float obrotX, obrotY;

    // w meczu (Singleplayer, Multiplayer) kamera stoi - wolna tylko w Debug (piaskownica)
    void Awake()
    {
        if (UstawieniaMeczu.Aktualne.tryb == TrybGry.Debug)
            return;
        BlokadaKamery b = GetComponent<BlokadaKamery>();
        if (b == null)
            b = gameObject.AddComponent<BlokadaKamery>();
        b.enabled = true;
        enabled = false;
    }

    void Start()
    {
        startPozycja = transform.position;
        startObrot = transform.rotation;
        ZapamietajKaty();
    }

    void ZapamietajKaty()
    {
        Vector3 katy = transform.eulerAngles;
        obrotX = katy.x > 180f ? katy.x - 360f : katy.x;
        obrotY = katy.y;
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        Mouse mysz = Mouse.current;
        if (kb == null || mysz == null)
            return;

        // C - wracamy do widoku jak w TFT
        if (kb.cKey.wasPressedThisFrame)
        {
            transform.SetPositionAndRotation(startPozycja, startObrot);
            ZapamietajKaty();
        }

        // rozglądanie z wciśniętym prawym przyciskiem
        if (mysz.rightButton.isPressed)
        {
            Vector2 delta = mysz.delta.ReadValue();
            obrotY += delta.x * czuloscMyszy;
            obrotX = Mathf.Clamp(obrotX - delta.y * czuloscMyszy, -89f, 89f);
            transform.rotation = Quaternion.Euler(obrotX, obrotY, 0f);
        }

        // kółko zmienia prędkość
        float scroll = mysz.scroll.ReadValue().y;
        if (Mathf.Abs(scroll) > 0.01f)
            predkosc = Mathf.Clamp(predkosc * (scroll > 0 ? 1.15f : 1f / 1.15f), 1f, 60f);

        Vector3 ruch = Vector3.zero;
        if (kb.wKey.isPressed) ruch += transform.forward;
        if (kb.sKey.isPressed) ruch -= transform.forward;
        if (kb.dKey.isPressed) ruch += transform.right;
        if (kb.aKey.isPressed) ruch -= transform.right;
        if (kb.eKey.isPressed) ruch += Vector3.up;
        if (kb.qKey.isPressed) ruch -= Vector3.up;

        float v = predkosc * (kb.leftShiftKey.isPressed ? mnoznikShift : 1f);
        // unscaledDeltaTime - kamera działa też przy zatrzymanym czasie gry
        transform.position += ruch.normalized * v * Time.unscaledDeltaTime;
    }
}
