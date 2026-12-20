using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Supplies the same room, depth, visibility test and presentation clock to the physical props.</summary>
    public sealed partial class ArenaView
    {
        FieldObjects _fieldwork;

        void GreetVisitors()
        {
            if (!_useRelief) return;
            bool calm = ShowcaseSettings.Current != null && ShowcaseSettings.Current.ReducedMotion;
            _markVisible ??= MarkVisible;
            _actors.SeeGivers(_visionSession?.Collections?.Quests, _visionSession?.Welcome,
                _visionSession?.Me?.Id ?? 0, _markVisible, calm);
        }

        void BeginFieldwork(bool calm)
        {
            if (!_useRelief) return;
            _markVisible ??= MarkVisible;
            _fieldwork ??= new FieldObjects(_propsRoot);
            _frostWall.Sculptures = _fieldwork;
            _worldMarks.Sculptures = _fieldwork;
            _fieldwork.Welcome = _visionSession?.Welcome;
            _fieldwork.Viewer = _visionSession?.Me?.Id ?? 0;
            _fieldwork.Map(_terrainMap);
            _fieldwork.ConnectAmbience(_relief, _hasFollow, _camCenter, _camHalf);
            _fieldwork.Begin(calm, Time.unscaledTime, _sourceTimeMs, _hasFollow, _camCenter, _camHalf, _markVisible);
        }
    }
}
