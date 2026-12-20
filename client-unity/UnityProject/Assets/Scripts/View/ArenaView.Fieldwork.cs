using Roguehalla.Net;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Supplies the same room, depth, visibility test and presentation clock to the physical props.</summary>
    public sealed partial class ArenaView
    {
        FieldObjects _fieldwork;

        void PresentNpcFigure(InterpActor a)
        {
            _actors.Present(a.Id, a.X, a.Y, a.Facing, a.HpPct, a.Faction, a.Status, a.Weapon, a.Kind, a.MobType,
                a.Effects, a.SourceSig, false, a.BarrierPct, a.BarrierRingStep, ArchetypeKey(a.Archetype),
                FootHx(a.Archetype), FootHy(a.Archetype));
            if (_useRelief && a.Kind == ActorKind.RegionalMob)
            {
                bool visible = MarkVisible(a.X, a.Y);
                _actors.NameQuestTarget(a, _latestNpcs, visible ? _visionSession?.Collections?.Quests : null, _fieldwork);
            }
            RemoteIndicators(a, _lockForNpc.HasValue && _lockForNpc.Value == a.Id);
        }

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
            _fieldwork.QuestContacts = _latestNpcs;
            _fieldwork.FitQuestViewport(Screen.height);
            _fieldwork.QuestOwner(_visionSession?.TimelineEpoch ?? 0,
                _haveLocal && _visionSession?.Me?.Status == Roguehalla.Net.ActorStatus.Alive
                    ? WorldPoint(_localX, _localY) : (Vector3?)null);
            _fieldwork.Map(_terrainMap);
            _fieldwork.ConnectAmbience(_relief, _hasFollow, _camCenter, _camHalf);
            _fieldwork.Begin(calm, Time.unscaledTime, _sourceTimeMs, _hasFollow, _camCenter, _camHalf, _markVisible);
        }
    }
}
