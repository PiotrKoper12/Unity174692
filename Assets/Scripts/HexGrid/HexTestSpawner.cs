using UnityEngine;

namespace KortowoTFT
{
    /// <summary>
    /// Test helper: spawns placeholder capsule heroes on the player's bench and a few enemies
    /// on the enemy half, so drag &amp; drop can be tried in Play mode. Remove once real heroes exist.
    /// </summary>
    public class HexTestSpawner : MonoBehaviour
    {
        [SerializeField] int playerUnits = 4;
        [SerializeField] int enemyUnits = 3;
        [SerializeField] Color playerColor = new Color(0.25f, 0.55f, 1f);
        [SerializeField] Color enemyColor = new Color(0.9f, 0.25f, 0.25f);

        void Start()
        {
            var board = HexBoard.Instance;
            if (board == null) return;

            for (int i = 0; i < playerUnits; i++)
            {
                var slot = board.GetFirstFreeBenchSlot(BoardSide.Player);
                if (slot == null) break;
                Spawn($"Hero_{i}", BoardSide.Player, playerColor).PlaceOn(slot);
            }

            int placed = 0;
            for (int c = 1; c < board.Cols && placed < enemyUnits; c += 2)
            {
                var hex = board.GetHex(board.Rows - 2, c);
                if (hex == null || !hex.IsFree) continue;
                Spawn($"Enemy_{placed}", BoardSide.Enemy, enemyColor).PlaceOn(hex);
                placed++;
            }
        }

        HexUnit Spawn(string name, BoardSide team, Color color)
        {
            var root = new GameObject(name).transform;
            root.SetParent(transform, false);
            // capsule pivot is its center: lift the mesh so the unit stands on the tile
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = "Visual";
            go.transform.SetParent(root, false);
            go.transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
            go.transform.localPosition = new Vector3(0, 0.8f, 0);

            var r = go.GetComponent<Renderer>();
            var mat = new Material(r.sharedMaterial) { color = color };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            r.sharedMaterial = mat;

            var unit = root.gameObject.AddComponent<HexUnit>();
            unit.SetTeam(team);
            if (team == BoardSide.Enemy) root.rotation = Quaternion.Euler(0, 180, 0);
            return unit;
        }
    }
}
