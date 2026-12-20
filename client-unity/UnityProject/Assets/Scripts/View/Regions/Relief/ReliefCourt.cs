using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>The two local practice materials use the same sheet and the existing
    /// contact and opening maps. No second surface, renderer or gameplay component.</summary>
    public sealed partial class RegionRelief
    {
        MapBlob _courtRoom;
        bool _courtRequested, _courtActive;
        static readonly int PracticeFinish = Shader.PropertyToID("_PracticeCourt");

        // This sheet was painted for one collision-only room. An altered layout,
        // an ordinary match or an authored terrain plane uses its normal painting.
        internal static bool AcceptsCourt(MapBlob room, bool training)
        {
            if (!training || room == null || room.W != 48 || room.H != 32 ||
                room.Regions != null || room.Terrain != null || room.TerrainMode != MapBlob.GroundTerrainOff ||
                room.Tiles == null || room.Tiles.Length != 48 * 32) return false;
            // Public LayerHash of the practice sheet, including its eight low cells.
            return room.LayerHash == 2384865409u;
        }

        internal void SetCourt(RegionGround floor, MapBlob room, bool training)
        {
            if (ReferenceEquals(room, _courtRoom) && training == _courtRequested) return;
            _courtRoom = room;
            _courtRequested = training;
            bool active = AcceptsCourt(room, training);
            if (_courtActive == active) return;
            _courtActive = active;
            float value = active ? 1f : 0f;
            floor.Material.SetFloat(PracticeFinish, value);
            _stone.SetTexture("_CourtCells", active ? floor.Material.GetTexture("_Cell") : Texture2D.blackTexture);
            _stone.SetFloat(PracticeFinish, value);
        }
    }
}
