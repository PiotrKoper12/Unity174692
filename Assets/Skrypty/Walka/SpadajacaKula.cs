using UnityEngine;

// Jedna kula z deszczu pocisków Dimy: leci prosto w punkt na planszy, tam iskry i znika.
public class SpadajacaKula : MonoBehaviour
{
    public Vector3 cel;
    public float predkosc = 26f;
    public EfektDeszczu efekt;

    void Update()
    {
        Vector3 d = cel - transform.position;
        float krok = predkosc * Time.deltaTime;
        if (d.magnitude <= krok)
        {
            if (efekt != null)
                efekt.Uderzenie(cel);
            Destroy(gameObject);
            return;
        }
        transform.up = d.normalized;
        transform.position += d.normalized * krok;
    }
}
