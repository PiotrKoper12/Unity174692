using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace KortowoTFT
{
    /// <summary>
    /// TFT-style mouse control: hover highlight, drag a player unit, drop it on a hex on the
    /// player's half or on the player's bench. Dropping on an occupied tile swaps the two units.
    /// </summary>
    public class HexDragController : MonoBehaviour
    {
        [SerializeField] Camera cam;
        [SerializeField] float dragLift = 0.8f;
        [Tooltip("Lock board placement during combat (bench stays usable).")]
        public bool boardLocked;

        HexBoard board;
        HexUnit dragged;
        HexTile hovered;
        HexTile dropTarget;

        void Start()
        {
            board = HexBoard.Instance;
            if (cam == null) cam = Camera.main;
            if (board == null) Debug.LogError("[HexDragController] No HexBoard in scene.");
        }

        void Update()
        {
            if (board == null || cam == null) return;
            if (!ReadPointer(out var screenPos, out bool down, out bool up)) return;
            var ray = cam.ScreenPointToRay(screenPos);

            if (dragged == null)
            {
                UpdateHover(ray);
                if (down) TryBeginDrag(ray);
            }
            else
            {
                UpdateDrag(ray);
                if (up) EndDrag();
            }
        }

        void UpdateHover(Ray ray)
        {
            HexTile tile = null;
            if (Physics.Raycast(ray, out var hit, 500f))
            {
                tile = hit.collider.GetComponentInParent<HexTile>();
                if (tile == null)
                {
                    var unit = hit.collider.GetComponentInParent<HexUnit>();
                    if (unit != null) tile = unit.Tile;
                }
            }
            if (tile == hovered) return;
            if (hovered != null) hovered.SetHighlight(HexHighlight.None);
            hovered = tile;
            if (hovered != null) hovered.SetHighlight(HexHighlight.Hover);
        }

        void TryBeginDrag(Ray ray)
        {
            if (!Physics.Raycast(ray, out var hit, 500f)) return;
            var unit = hit.collider.GetComponentInParent<HexUnit>();
            if (unit == null)
            {
                var tile = hit.collider.GetComponentInParent<HexTile>();
                if (tile != null) unit = tile.Occupant;
            }
            if (unit == null || unit.Team != BoardSide.Player) return;
            if (boardLocked && unit.Tile != null && !unit.Tile.IsBench) return;

            dragged = unit;
            SetUnitColliders(dragged, false);
            if (hovered != null) { hovered.SetHighlight(HexHighlight.None); hovered = null; }
            if (dragged.Tile != null) dragged.Tile.SetHighlight(HexHighlight.Selected);
        }

        void UpdateDrag(Ray ray)
        {
            // project cursor onto the board plane
            float planeY = dragged.Tile != null ? dragged.Tile.SurfacePosition.y : 0f;
            var plane = new Plane(Vector3.up, new Vector3(0, planeY, 0));
            if (!plane.Raycast(ray, out float enter)) return;
            var p = ray.GetPoint(enter);
            dragged.SetDragPosition(p + Vector3.up * dragLift);

            var target = board.GetNearestTile(p);
            if (target == dropTarget) return;
            if (dropTarget != null && dropTarget != dragged.Tile) dropTarget.SetHighlight(HexHighlight.None);
            dropTarget = target;
            if (dropTarget != null && dropTarget != dragged.Tile)
                dropTarget.SetHighlight(CanDropOn(dropTarget) ? HexHighlight.ValidTarget : HexHighlight.InvalidTarget);
        }

        void EndDrag()
        {
            var unit = dragged;
            var from = unit.Tile;
            if (from != null) from.SetHighlight(HexHighlight.None);
            if (dropTarget != null) dropTarget.SetHighlight(HexHighlight.None);

            if (dropTarget != null && dropTarget != from && CanDropOn(dropTarget))
            {
                var other = dropTarget.Occupant;
                unit.PlaceOn(dropTarget);
                if (other != null) other.PlaceOn(from, instant: false); // swap
            }
            else
            {
                unit.ReturnToTile();
            }

            SetUnitColliders(unit, true);
            dragged = null;
            dropTarget = null;
        }

        bool CanDropOn(HexTile tile)
        {
            if (tile.Side != BoardSide.Player) return false;
            if (!tile.IsBench && boardLocked) return false;
            var other = tile.Occupant;
            if (other == null) return true;
            if (other.Team != BoardSide.Player) return false;
            // swapping into a locked board is not allowed either
            return !(boardLocked && dragged.Tile != null && !dragged.Tile.IsBench);
        }

        static void SetUnitColliders(HexUnit unit, bool enabled)
        {
            foreach (var c in unit.GetComponentsInChildren<Collider>()) c.enabled = enabled;
        }

        static bool ReadPointer(out Vector2 pos, out bool down, out bool up)
        {
#if ENABLE_INPUT_SYSTEM
            var mouse = Mouse.current;
            if (mouse == null) { pos = default; down = up = false; return false; }
            pos = mouse.position.ReadValue();
            down = mouse.leftButton.wasPressedThisFrame;
            up = mouse.leftButton.wasReleasedThisFrame;
            return true;
#else
            pos = Input.mousePosition;
            down = Input.GetMouseButtonDown(0);
            up = Input.GetMouseButtonUp(0);
            return true;
#endif
        }
    }
}
