using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace KortowoTFT
{
    /// <summary>
    /// Builds the hex grid from the objects named Hex_r{row}_c{col} and Bench_{Player|Enemy}_Slot_{i}
    /// inside the imported board model, and answers grid queries (neighbors, distance, path, lookup).
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class HexBoard : MonoBehaviour
    {
        public static HexBoard Instance { get; private set; }

        [Tooltip("Root of the imported board model (plansza_tft). Defaults to this object.")]
        [SerializeField] Transform boardRoot;
        [Tooltip("Rows below this index belong to the player (classic TFT: 4 of 8).")]
        [SerializeField] int playerRows = 4;
        [Tooltip("Height of the hex top surface above the hex origin.")]
        [SerializeField] float hexSurfaceOffset = 0.10f;

        [Header("Highlight colors")]
        [SerializeField] Color hoverColor = Color.white;
        [SerializeField] Color validColor = new Color(0.05f, 0.9f, 0.15f);
        [SerializeField] Color invalidColor = new Color(1f, 0.08f, 0.05f);
        [SerializeField] Color selectedColor = new Color(1f, 0.75f, 0f);
        [SerializeField] float highlightEmission = 0.8f;

        static readonly Regex HexName = new Regex(@"^Hex_r(\d+)_c(\d+)$");
        static readonly Regex BenchName = new Regex(@"^Bench_(Player|Enemy)_Slot_(\d+)$");
        static readonly Regex BenchEdgeName = new Regex(@"^Bench_(Player|Enemy)_Slot_(\d+)_Edge\d+$");

        readonly Dictionary<(int, int), HexTile> hexes = new Dictionary<(int, int), HexTile>();
        readonly List<HexTile> playerBench = new List<HexTile>();
        readonly List<HexTile> enemyBench = new List<HexTile>();
        readonly List<HexTile> allTiles = new List<HexTile>();

        public int Rows { get; private set; }
        public int Cols { get; private set; }
        public float HexSpacing { get; private set; }
        public float HighlightEmission => highlightEmission;
        public IReadOnlyList<HexTile> AllTiles => allTiles;
        public IReadOnlyList<HexTile> PlayerBench => playerBench;
        public IReadOnlyList<HexTile> EnemyBench => enemyBench;
        public IEnumerable<HexTile> Hexes => hexes.Values;

        void Awake()
        {
            Instance = this;
            if (boardRoot == null) boardRoot = transform;
            Build();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Build()
        {
            var benchEdges = new List<Transform>();
            foreach (var t in boardRoot.GetComponentsInChildren<Transform>(true))
            {
                Match m;
                if ((m = HexName.Match(t.name)).Success)
                {
                    int r = int.Parse(m.Groups[1].Value), c = int.Parse(m.Groups[2].Value);
                    var tile = AddTile(t, r, c, false, r < playerRows ? BoardSide.Player : BoardSide.Enemy,
                        t.position.y + hexSurfaceOffset);
                    var mr = t.GetComponent<MeshRenderer>();
                    if (mr != null)
                    {
                        var mats = mr.sharedMaterials;
                        for (int i = 0; i < mats.Length; i++)
                            if (mats[i] != null && mats[i].name.StartsWith("Hex_Edge")) tile.AddOutline(mr, i);
                    }
                    hexes[(r, c)] = tile;
                    Rows = Mathf.Max(Rows, r + 1);
                    Cols = Mathf.Max(Cols, c + 1);
                }
                else if ((m = BenchName.Match(t.name)).Success)
                {
                    var side = m.Groups[1].Value == "Player" ? BoardSide.Player : BoardSide.Enemy;
                    int i = int.Parse(m.Groups[2].Value);
                    var mr = t.GetComponent<MeshRenderer>();
                    float top = mr != null ? mr.bounds.max.y : t.position.y;
                    var tile = AddTile(t, -1, i, true, side, top);
                    (side == BoardSide.Player ? playerBench : enemyBench).Add(tile);
                }
                else if (BenchEdgeName.IsMatch(t.name))
                {
                    benchEdges.Add(t);
                }
            }

            // bench outlines are separate objects: attach them to their slot
            foreach (var e in benchEdges)
            {
                var m = BenchEdgeName.Match(e.name);
                var list = m.Groups[1].Value == "Player" ? playerBench : enemyBench;
                int i = int.Parse(m.Groups[2].Value);
                var slot = list.Find(s => s.Col == i);
                var r = e.GetComponent<Renderer>();
                if (slot != null && r != null) slot.AddOutline(r, 0);
            }
            playerBench.Sort((a, b) => a.Col.CompareTo(b.Col));
            enemyBench.Sort((a, b) => a.Col.CompareTo(b.Col));

            // neighbors: all adjacent hexes sit exactly one hex width apart
            var h00 = GetHex(0, 0);
            var h01 = GetHex(0, 1);
            HexSpacing = (h00 != null && h01 != null) ? Vector3.Distance(h00.SurfacePosition, h01.SurfacePosition) : 2.165f;
            float maxDist = HexSpacing * 1.15f;
            foreach (var a in hexes.Values)
            foreach (var b in hexes.Values)
                if (a != b && Vector3.Distance(a.SurfacePosition, b.SurfacePosition) < maxDist)
                    a.Neighbors.Add(b);

            Debug.Log($"[HexBoard] {hexes.Count} hexes ({Rows}x{Cols}), bench {playerBench.Count}+{enemyBench.Count}, spacing {HexSpacing:F2} m");
        }

        HexTile AddTile(Transform t, int row, int col, bool bench, BoardSide side, float surfaceY)
        {
            var tile = t.GetComponent<HexTile>();
            if (tile == null) tile = t.gameObject.AddComponent<HexTile>();
            tile.Init(this, row, col, bench, side, surfaceY);
            if (t.GetComponent<Collider>() == null)
            {
                if (bench) t.gameObject.AddComponent<BoxCollider>();
                else t.gameObject.AddComponent<MeshCollider>();
            }
            allTiles.Add(tile);
            return tile;
        }

        public Color ColorFor(HexHighlight h) => h switch
        {
            HexHighlight.Hover => hoverColor,
            HexHighlight.ValidTarget => validColor,
            HexHighlight.InvalidTarget => invalidColor,
            HexHighlight.Selected => selectedColor,
            _ => Color.clear,
        };

        // ---------- queries ----------

        public HexTile GetHex(int row, int col) => hexes.TryGetValue((row, col), out var t) ? t : null;

        /// <summary>Closest board hex or bench slot to a world point (XZ plane), or null if farther than maxDistance.</summary>
        public HexTile GetNearestTile(Vector3 worldPos, float maxDistance = -1f, bool includeBench = true)
        {
            if (maxDistance < 0) maxDistance = HexSpacing * 0.6f;
            HexTile best = null;
            float bestSq = maxDistance * maxDistance;
            foreach (var t in allTiles)
            {
                if (t.IsBench && !includeBench) continue;
                var d = t.SurfacePosition - worldPos;
                d.y = 0;
                float sq = d.sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = t; }
            }
            return best;
        }

        public HexTile GetFirstFreeBenchSlot(BoardSide side)
        {
            foreach (var s in side == BoardSide.Player ? playerBench : enemyBench)
                if (s.IsFree) return s;
            return null;
        }

        /// <summary>Hex-steps between two board hexes (ignores units). -1 if unreachable or a bench slot.</summary>
        public int Distance(HexTile from, HexTile to)
        {
            var path = FindPath(from, to, ignoreOccupants: true);
            return path == null ? -1 : path.Count - 1;
        }

        /// <summary>
        /// Shortest path on the board (BFS). Includes start and goal. Occupied hexes block the way
        /// unless ignoreOccupants is true; the goal itself may be occupied (useful for "walk up to target").
        /// </summary>
        public List<HexTile> FindPath(HexTile from, HexTile to, bool ignoreOccupants = false)
        {
            if (from == null || to == null || from.IsBench || to.IsBench) return null;
            var prev = new Dictionary<HexTile, HexTile> { [from] = null };
            var queue = new Queue<HexTile>();
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                var cur = queue.Dequeue();
                if (cur == to) break;
                foreach (var n in cur.Neighbors)
                {
                    if (prev.ContainsKey(n)) continue;
                    if (!ignoreOccupants && !n.IsFree && n != to) continue;
                    prev[n] = cur;
                    queue.Enqueue(n);
                }
            }
            if (!prev.ContainsKey(to)) return null;
            var path = new List<HexTile>();
            for (var t = to; t != null; t = prev[t]) path.Add(t);
            path.Reverse();
            return path;
        }

        /// <summary>All board hexes within range steps (ignores units).</summary>
        public List<HexTile> GetInRange(HexTile center, int range)
        {
            var result = new List<HexTile>();
            if (center == null || center.IsBench) return result;
            var dist = new Dictionary<HexTile, int> { [center] = 0 };
            var queue = new Queue<HexTile>();
            queue.Enqueue(center);
            while (queue.Count > 0)
            {
                var cur = queue.Dequeue();
                result.Add(cur);
                if (dist[cur] == range) continue;
                foreach (var n in cur.Neighbors)
                    if (!dist.ContainsKey(n)) { dist[n] = dist[cur] + 1; queue.Enqueue(n); }
            }
            return result;
        }

        public void ClearHighlights()
        {
            foreach (var t in allTiles) t.SetHighlight(HexHighlight.None);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            foreach (var t in allTiles)
                foreach (var n in t.Neighbors)
                    Gizmos.DrawLine(t.SurfacePosition + Vector3.up * 0.2f, n.SurfacePosition + Vector3.up * 0.2f);
        }
    }
}
