using UnityEngine;

namespace KortowoTFT
{
    /// <summary>A hero/unit that stands on a <see cref="HexTile"/>. Needs a collider so it can be picked with the mouse.</summary>
    public class HexUnit : MonoBehaviour
    {
        [SerializeField] BoardSide team = BoardSide.Player;
        [SerializeField] float moveSpeed = 12f;

        public BoardSide Team => team;
        public HexTile Tile { get; private set; }

        Vector3 targetPos;
        bool moving;

        public void SetTeam(BoardSide side) => team = side;

        /// <summary>Puts the unit on a tile (frees the previous one). Set instant=false to slide there.</summary>
        public void PlaceOn(HexTile tile, bool instant = true)
        {
            if (Tile != null && Tile.Occupant == this) Tile.SetOccupant(null);
            Tile = tile;
            if (tile == null) return;
            tile.SetOccupant(this);
            targetPos = tile.SurfacePosition;
            if (instant) { transform.position = targetPos; moving = false; }
            else moving = true;
        }

        /// <summary>Used while dragging: follow the cursor without touching the grid.</summary>
        public void SetDragPosition(Vector3 pos)
        {
            moving = false;
            transform.position = pos;
        }

        /// <summary>Slides back to the current tile (e.g. after an invalid drop).</summary>
        public void ReturnToTile()
        {
            if (Tile == null) return;
            targetPos = Tile.SurfacePosition;
            moving = true;
        }

        void Update()
        {
            if (!moving) return;
            transform.position = Vector3.MoveTowards(transform.position, targetPos, moveSpeed * Time.deltaTime);
            if ((transform.position - targetPos).sqrMagnitude < 0.0001f) moving = false;
        }
    }
}
