using UnityEngine;

// Statystyki bohatera wzorowane na TFT. Jeden plik na bohatera:
// Assets > Create > WMiI Fight Tactics > Statystyki bohatera
[CreateAssetMenu(menuName = "WMiI Fight Tactics/Statystyki bohatera", fileName = "Statystyki")]
public class Statystyki : ScriptableObject
{
    [Header("Opis")]
    public string nazwa = "Bohater";
    [Tooltip("Koszt w sklepie (1-5 złota), jak w TFT")]
    [Range(1, 5)] public int koszt = 1;

    [Header("Przetrwanie")]
    [Tooltip("Punkty zdrowia (HP)")]
    public float zdrowie = 600f;
    [Tooltip("Pancerz - zmniejsza obrażenia fizyczne: obrażenia × 100 / (100 + pancerz)")]
    public float pancerz = 25f;
    [Tooltip("Odporność na magię - działa tak samo jak pancerz, ale na obrażenia magiczne")]
    public float odpornoscNaMagie = 25f;

    [Header("Atak")]
    [Tooltip("Obrażenia od ataku (AD)")]
    public float obrazenia = 50f;
    [Tooltip("Szybkość ataku - ile ataków na sekundę")]
    public float szybkoscAtaku = 0.7f;
    [Tooltip("Zasięg w polach (1 = walka wręcz)")]
    [Min(1)] public int zasieg = 1;
    [Tooltip("Szansa na trafienie krytyczne (0-1), w TFT bazowo 25%")]
    [Range(0f, 1f)] public float szansaNaKrytyka = 0.25f;
    [Tooltip("Mnożnik obrażeń krytycznych, w TFT bazowo 1.4 (140%)")]
    public float mnoznikKrytyka = 1.4f;

    [Header("Umiejętność i mana")]
    [Tooltip("Moc umiejętności (AP), 100 = 100%")]
    public float mocUmiejetnosci = 100f;
    public float maksMana = 60f;
    public float manaNaStart = 0f;
    [Tooltip("Mana za każdy atak (w TFT 10)")]
    public float manaZaAtak = 10f;

    [Header("Ruch")]
    [Tooltip("Prędkość chodzenia w metrach na sekundę (pole ma ok. 2,2 m)")]
    public float predkoscRuchu = 2.5f;

    [Header("Atak specjalny")]
    [Tooltip("Jak mana dojdzie do maksimum, następny atak jest specjalny i zeruje manę")]
    public bool maAtakSpecjalny = false;
    [Tooltip("Mnożnik obrażeń ataku specjalnego")]
    public float mnoznikSpecjalnego = 3f;

    // obrażenia po pancerzu / odporności (wzór z TFT)
    public static float PoRedukcji(float obrazenia, float odpornosc)
    {
        return obrazenia * 100f / (100f + Mathf.Max(0f, odpornosc));
    }
}
