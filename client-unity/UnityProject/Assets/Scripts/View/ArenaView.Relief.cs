using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using UnityEngine;
using UnityEngine.Rendering;

namespace Roguehalla.Client
{
    /// <summary>Connects observed actor visibility and public map state to the painted 3D world.</summary>
    public sealed partial class ArenaView
    {
        bool _useRelief;
        RegionRelief _relief;
        /// <summary>Test seam: called with "ground" and "structures" immediately before each half of the relief load. Null in play.</summary>
        internal System.Action<string> ReliefFault = null;
        bool _reliefWarned;

        void BindWorldSession(Session session)
        {
            BindVisionSession(session);
            RefreshCourt();
        }

        void RefreshCourt()
        {
            _relief?.SetCourt(_regionGround, _terrainMap,
                _visionSession != null && _visionSession.State == SessionState.InMatch && _visionSession.Training);
        }

        bool BuildRelief(MapBlob map)
        {
            // An installed test fault attempts the load without a graphics device too: the gate's EditMode run has none.
            if (!_useRelief || (ReliefFault == null && (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null ||
                !SystemInfo.supports2DArrayTextures || !SystemInfo.SupportsTextureFormat(TextureFormat.R8)))) return false;
            var regional = map.Regions != null && map.Regions.Length == map.W * map.H;
            var temple = regional ? TempleLayout.For(map) : null;
            var fen = regional ? PlagueGround.Build(map) : null;
            RegionGround ground = null;
            RegionRelief scene;
            try
            {
                ReliefFault?.Invoke("ground");
                ground = RegionGround.CreateRelief(_mapRoot, map, RegionExposure, temple, fen);
                ReliefFault?.Invoke("structures");
                scene = RegionRelief.Create(_mapRoot, map, ground, temple);
            }
            catch (System.Exception error)
            {
                ground?.Dispose();
                if (!_reliefWarned) Debug.LogWarning("[relief] the 3D ground could not be loaded; keeping the flat one. " + error.Message);
                _reliefWarned = true;
                return _relief != null;   // false on a first build: the classic ground follows
            }

            bool locked = _relief != null && _relief.IsLocked;
            if (_relief != null)
            {
                _relief.Root.SetActive(false);
                _relief.Dispose();
            }
            if (_regionGround != null)
            {
                _regionGround.Root.SetActive(false);
                _regionGround.Dispose();
            }
            Surfaces.ClearLayers();
            if (regional)
            {
                Surfaces.AddLayer(temple);
                Surfaces.AddLayer(fen);
            }
            _regionGround = ground;
            _relief = scene;
            _atmos?.Lights.UseRelief(scene);
            _atmos?.UseScenery(scene);
            _relief.SetLocked(locked);
            RefreshCourt();
            HasMap = true;
            ApplyQuality();
            return true;
        }

        void NoteReliefActor(float x, float y, ActorStatus state, ushort effects, bool local)
        {
            if (_relief == null || state == ActorStatus.Mia || state == ActorStatus.Dead ||
                Indicators.HiddenAlpha(effects, local) <= 0f) return;
            _relief.NoteActor(WorldPoint(x, y));
        }
    }
}
