using Roguehalla.Net;
using UnityEngine;
using Shape = Roguehalla.Client.SpellForms.Shape;
using Motion = Roguehalla.Client.SpellForms.Motion;

namespace Roguehalla.Client
{
    /// <summary>Give each delivered spell one body. Aim only the falcon. Every other motion is local to its mark.</summary>
    internal sealed partial class FieldObjects
    {
        SpellForms _spellForms;
        bool _lookedForForms;

        bool HasForms()
        {
            if (!Bootstrap.UseSculpture) return false;
            if (!_lookedForForms)
            {
                _lookedForForms = true;
                _spellForms = SpellForms.Open();
            }
            return _spellForms != null;
        }

        void Model(Shape shape, Vector3 at, Quaternion aim, float scale, int order, float glow,
            Motion motion = Motion.Hold, int layer = Solid, float flash = 0f,
            Vector2 hatch = default, float cover = 1f, float sampledRow = -1f)
        {
            var form = _spellForms[shape];
            float row = _calm ? form.Rest : sampledRow >= 0 ? sampledRow :
                form.Tracks[(int)motion].Row(_clock, true);
            var pose = new Vector4((row + .5f) / _spellForms.Rows, shape == Shape.Tornado ? 1 : 0, flash, 0);
            Place(null, at, aim, scale, order, 1.06f, glow, cover, layer: layer, hatch: hatch,
                surface: form.Surface, material: _spellForms.Paint, pose: pose);
        }

        bool SpellBody(in AreaView cue, Vector3 at, int order, float pulse)
        {
            // These rows carry no public cast origin or radius. Decorate the point without extending its reach.
            switch (cue.Kind)
            {
                case AreaKind.QuestTurret:
                    Shade(at, .94f, order);
                    Model(Shape.Turret, at, Aim(154), .97f, order, .14f,
                        sampledRow: StandingRow(Shape.Turret, in cue));
                    return true;
                case AreaKind.QuestWard:
                    Shade(at, .8f, order);
                    Model(Shape.LanternWard, at, Aim(164), 1.07f, order, .23f + pulse * .055f,
                        sampledRow: StandingRow(Shape.LanternWard, in cue));
                    return true;
                case AreaKind.QuestFalcon:
                    float dx = cue.X2 - cue.X, dz = cue.Y - cue.Y2;
                    float yaw = dx == 0 && dz == 0 ? 180 : Mathf.Atan2(dx, dz) * Mathf.Rad2Deg;
                    Shade(at, .83f, order, .51f);
                    Model(Shape.ScoutFalcon, at, Aim(yaw), .94f, order, .14f, Motion.Flight, Air);
                    return true;
                case AreaKind.QuestHook:
                    Model(Shape.Hook, at, Aim(156 + 9 * pulse), 1.09f, order, .26f, Motion.Flight, Air);
                    return true;
                case AreaKind.QuestBolas:
                    Model(Shape.Bolas, at, Aim(_calm ? 155 : _clock * 273), 1.14f, order, .25f, Motion.Flight, Air);
                    return true;
                case AreaKind.QuestSeed:
                    Shade(at, .64f, order);
                    Model(Shape.ForgetMeNotSeed, at, Aim(162), 1.11f, order, .25f + pulse * .038f,
                        sampledRow: StandingRow(Shape.ForgetMeNotSeed, in cue));
                    return true;
                case AreaKind.QuestTornado:
                    // The public deadline is a landing cue. It cannot establish a hit or name a recipient.
                    if (cue.EndsAt <= 0) return false;
                    double left = cue.EndsAt - _serverMs;
                    float rush = _calm ? 0f : Mathf.Clamp01(1 - Mathf.Abs((float)left) / 160f);
                    Model(Shape.Tornado, at, Pitch, .86f, order, .20f, left > 0 ? Motion.Flight : Motion.Hold,
                        Ground, flash: rush * .38f, cover: left > 0 ? 1 : .69f, sampledRow: TornadoRow(in cue));
                    return true;
                default: return false;
            }
        }
    }
}
