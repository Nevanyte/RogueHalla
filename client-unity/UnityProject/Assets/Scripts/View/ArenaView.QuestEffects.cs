using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Draws the delivered quest barriers and temporary world cues with pooled fences and a bounded brush batch.</summary>
    public sealed partial class ArenaView
    {
        Sprite _questCageFence;

        void PresentQuestCage(AreaView cage)
        {
            if (_fieldwork != null) { _fieldwork.Cage(in cage); return; }
            if (cage.Tiles == null || cage.Tiles.Length == 0) return;
            if (_questCageFence == null)
            {
                var texture = RegionWallAtlas.Atlas;
                var cell = RegionWallAtlas.LowFor(RegionWallAtlas.SetFor(WallStyle.Timber), 2)[0];
                var pixels = new Vector2(texture.width, texture.height);
                var min = Vector2.Scale(cell.Min, pixels);
                var size = Vector2.Scale(cell.Max - cell.Min, pixels);
                _questCageFence = Sprite.Create(texture, new Rect(min, size), new Vector2(.5f, .42f), RegionWallAtlas.TileW);
            }
            foreach (var tile in cage.Tiles)
            {
                float x = tile.X * 32 + 16, y = tile.Y * 32 + 16;
                int order = 2000 + Mathf.RoundToInt(y * .5f);
                var position = WorldPoint(x, y);
                Prop("shadow", position, new Vector2(.88f, .35f), Color.white, order);
                bool vertical = Mathf.Abs(x - cage.X) > Mathf.Abs(y - cage.Y);
                var scale = vertical ? new Vector2(GroundSquash, .78f) : new Vector2(1f, .78f);
                var fence = Prop("stone", position + new Vector3(0, .12f), scale, Color.white, order + 3, overrideSprite: _questCageFence);
                if (vertical) fence.transform.rotation = Quaternion.Euler(0, 0, 90);
            }
        }

        void PresentQuestCue(AreaView cue)
        {
            if ((byte)cue.Kind < FieldsState.KindQuestTurret) return;
            InkMove move = cue.Kind switch
            {
                AreaKind.QuestTurret => InkMove.Turret,
                AreaKind.QuestWard => InkMove.LanternWard,
                AreaKind.QuestFalcon => InkMove.ScoutFalcon,
                AreaKind.QuestHook => InkMove.Hook,
                AreaKind.QuestBolas => InkMove.Bolas,
                AreaKind.QuestTornado => InkMove.Tornado,
                AreaKind.QuestSeed => InkMove.ForgetMeNotSeed,
                AreaKind.QuestCrown => InkMove.CrownPower,
                AreaKind.QuestSmuggler => InkMove.Smuggler,
                AreaKind.QuestFort => InkMove.Fort,
                AreaKind.QuestMeditation => InkMove.StillMind,
                AreaKind.QuestBounty => InkMove.Bounty,
                _ => InkMove.None
            };
            if (move == InkMove.None) return;
            if (_fieldwork != null && _fieldwork.Cue(in cue)) return;
            var where = WorldPoint(cue.X, cue.Y);
            float turn = move == InkMove.ScoutFalcon ? Mathf.Atan2(cue.Y - cue.Y2, cue.X2 - cue.X) : 0;
            float size = move switch
            {
                InkMove.Hook or InkMove.Turret => .65f,
                InkMove.ScoutFalcon or InkMove.Bolas => .58f,
                InkMove.Tornado => .86f,
                InkMove.LanternWard or InkMove.ForgetMeNotSeed => .81f,
                _ => .54f
            };
            bool seed = move == InkMove.ForgetMeNotSeed;
            bool active = move != InkMove.Tornado || _sourceTimeMs < cue.EndsAt;
            (seed ? _seeds : _objects).Marker(move, where, turn, Time.unscaledTime, size, (uint)cue.Kind, active);
        }
    }
}
