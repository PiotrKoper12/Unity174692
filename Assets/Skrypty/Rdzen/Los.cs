// Losowość rozgrywki z ziarnem: to samo ziarno = ten sam przebieg (potrzebne do powtórek i multiplayera).
// Osobne strumienie: Sklep (losowanie kart) i Walka (krytyki, cele, efekty przedmiotów) - ziarno walki
// ustawia Walka.ZacznijWalke. Efekty czysto wizualne (deszcz, nuty, liczby obrażeń) zostają na UnityEngine.Random.
public class Los
{
    readonly System.Random r;
    public int Ziarno { get; private set; }

    public Los(int ziarno)
    {
        Ziarno = ziarno;
        r = new System.Random(ziarno);
    }

    // jak UnityEngine.Random.Range: int bez górnej granicy, float z nią
    public int Range(int min, int max) { return max <= min ? min : r.Next(min, max); }
    public float Range(float min, float max) { return min + (float)r.NextDouble() * (max - min); }
    public float Value { get { return (float)r.NextDouble(); } }

    public static Los Sklep = new Los(NoweZiarno());
    public static Los Walka = new Los(NoweZiarno());

    public static int NoweZiarno()
    {
        return System.Environment.TickCount ^ UnityEngine.Random.Range(int.MinValue, int.MaxValue);
    }
}
