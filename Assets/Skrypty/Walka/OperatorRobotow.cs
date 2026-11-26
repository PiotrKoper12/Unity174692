using UnityEngine;

// Malina: prefab robota (Spot), którego wystawia na start walki i kolejnego na ult.
// Logika walki (mana z trafień robotów, ult, wyłączanie po śmierci) jest w JednostkaBojowa.
[RequireComponent(typeof(JednostkaBojowa))]
public class OperatorRobotow : MonoBehaviour
{
    public GameObject robot;
}
