using UnityEngine;

// TYMCZASOWE - wrzuca kapsułki zamiast bohaterów, żeby dało się testować przeciąganie.
// Do wywalenia jak będą prawdziwe postacie.
public class TestoweJednostki : MonoBehaviour
{
    public int ileGracza = 4;
    public int ilePrzeciwnika = 3;
    public Color kolorGracza = new Color(0.25f, 0.55f, 1f);
    public Color kolorPrzeciwnika = new Color(0.9f, 0.25f, 0.25f);

    void Start()
    {
        Plansza plansza = Plansza.Instancja;
        if (plansza == null)
            return;

        // nasi na ławkę
        for (int i = 0; i < ileGracza; i++)
        {
            Pole miejsce = plansza.WolneMiejsceNaLawce(Strona.Gracz);
            if (miejsce == null)
                break;
            Jednostka j = Stworz("Bohater_" + i, Strona.Gracz, kolorGracza);
            j.PostawNa(miejsce);
        }

        // przeciwnicy w przedostatnim wierszu, co drugie pole
        int postawieni = 0;
        for (int k = 1; k < plansza.Kolumny && postawieni < ilePrzeciwnika; k += 2)
        {
            Pole pole = plansza.DajPole(plansza.Wiersze - 2, k);
            if (pole == null || !pole.Wolne)
                continue;
            Jednostka j = Stworz("Przeciwnik_" + postawieni, Strona.Przeciwnik, kolorPrzeciwnika);
            j.PostawNa(pole);
            postawieni++;
        }
    }

    Jednostka Stworz(string nazwa, Strona druzyna, Color kolor)
    {
        GameObject obiekt = new GameObject(nazwa);
        obiekt.transform.SetParent(transform, false);

        // kapsuła ma środek w połowie wysokości, więc podnosimy ją żeby stała na polu
        GameObject model = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        model.name = "Model";
        model.transform.SetParent(obiekt.transform, false);
        model.transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
        model.transform.localPosition = new Vector3(0, 0.8f, 0);

        Renderer r = model.GetComponent<Renderer>();
        Material mat = new Material(r.sharedMaterial);
        mat.color = kolor;
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", kolor);
        r.sharedMaterial = mat;

        Jednostka j = obiekt.AddComponent<Jednostka>();
        j.druzyna = druzyna;
        if (druzyna == Strona.Przeciwnik)
            obiekt.transform.rotation = Quaternion.Euler(0, 180, 0);
        return j;
    }
}
