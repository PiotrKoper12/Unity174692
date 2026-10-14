using System.Collections.Generic;
using UnityEngine;

namespace KortowoTFT
{
    public enum BoardSide { Player, Enemy }

    public enum HexHighlight { None, Hover, ValidTarget, InvalidTarget, Selected }

    /// <summary>
    /// Single board cell: a hex on the board or a bench slot.
    /// Added automatically by <see cref="HexBoard"/> to the objects imported from plansza_tft.fbx.
    /// </summary>
    public class HexTile : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [field: SerializeField] public int Row { get; private set; }
        [field: SerializeField] public int Col { get; private set; }
        [field: SerializeField] public bool IsBench { get; private set; }
        [field: SerializeField] public BoardSide Side { get; private set; }

        public HexUnit Occupant { get; private set; }
        public bool IsFree => Occupant == null;
        public readonly List<HexTile> Neighbors = new List<HexTile>();

        /// <summary>World position where a unit should stand.</summary>
        public Vector3 SurfacePosition { get; private set; }

        HexBoard board;
        readonly List<(Renderer renderer, int index)> outline = new List<(Renderer, int)>();
        MaterialPropertyBlock block;
        HexHighlight highlight = HexHighlight.None;

        public void Init(HexBoard owner, int row, int col, bool isBench, BoardSide side, float surfaceHeight)
        {
            board = owner;
            Row = row;
            Col = col;
            IsBench = isBench;
            Side = side;
            SurfacePosition = new Vector3(transform.position.x, surfaceHeight, transform.position.z);
            block = new MaterialPropertyBlock();
        }

        /// <summary>Registers a renderer slot whose material is tinted when highlighting.</summary>
        public void AddOutline(Renderer r, int materialIndex) => outline.Add((r, materialIndex));

        public void SetOccupant(HexUnit unit) => Occupant = unit;

        public void SetHighlight(HexHighlight state)
        {
            if (state == highlight) return;
            highlight = state;
            Color c = board.ColorFor(state);
            foreach (var (r, index) in outline)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block, index);
                if (state == HexHighlight.None)
                {
                    block.Clear();
                }
                else
                {
                    block.SetColor(BaseColorId, c);
                    block.SetColor(EmissionColorId, c * board.HighlightEmission);
                }
                r.SetPropertyBlock(block, index);
            }
        }

        public override string ToString() => IsBench ? $"Bench[{Side}] {Col}" : $"Hex r{Row} c{Col} ({Side})";
    }
}
