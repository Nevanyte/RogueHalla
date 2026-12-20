using Roguehalla.Net.Ui;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>A brief wash on the actual equipment. No projected reach or free-standing replica weapon.</summary>
    internal sealed partial class SculptedActor
    {
        Renderer[] _fittings;
        float _bladeLight;
        static readonly Color[] EdgeColors =
        {
            new Color(1.54f, .114f, .019f), new Color(.62f, .092f, 1.68f),
            new Color(.32f, 1.32f, .036f), new Color(.021f, .72f, 1.6f),
            new Color(1.46f, .72f, .035f)
        };

        // Muted tool pigments supplement the regional wash on the actual held mesh.
        // Fists have no separate fitting and never receive a weapon wash.
        static readonly Color[] ToolPigments =
        {
            new Color(.78f, .55f, .39f), new Color(.42f, .65f, .81f),
            new Color(.57f, .39f, .78f), new Color(.36f, .58f, .62f),
            new Color(.74f, .39f, .24f)
        };

        static Color FittingPigment(int role, string arm)
        {
            int tool = arm switch
            {
                "Sword" => 0, "Bow" => 1, "Wand" => 2, "Shield" => 3, "Axe" => 4, _ => -1
            };
            if ((uint)role >= EdgeColors.Length || tool < 0) return Color.clear;
            return Color.Lerp(EdgeColors[role], ToolPigments[tool], .23f);
        }

        // A second, lighter pigment for the outside of the body. A negative floor
        // sample means the model has no known ground, as in the wardrobe preview.
        static readonly Vector4[] SilhouetteInks =
        {
            new Vector4(1f, .46f, .17f, 0f), new Vector4(.56f, .72f, 1f, 0f),
            new Vector4(.63f, .93f, .28f, 0f), new Vector4(.38f, .85f, 1f, 0f),
            new Vector4(1f, .83f, .37f, 0f)
        };

        const float DeepGround = .08f, PaleGround = .26f;

        internal static Vector4 ContourWash(int role, float floor)
        {
            if ((uint)role >= SilhouetteInks.Length || !(floor >= 0f && floor <= 1f)) return Vector4.zero;
            var colour = SilhouetteInks[role];
            colour.w = 1f + Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(DeepGround, PaleGround, floor));
            return colour;
        }

        void FindFittings()
        {
            _fittings = new Renderer[_hero.equipment.Length];
            for (int i = 0; i < _fittings.Length; i++)
                if (_hero.equipment[i]) _fittings[i] = _hero.equipment[i].GetComponent<Renderer>();
        }

        void Illuminate(float now, bool reduced, bool dead)
        {
            _bladeLight = 0;
            if (reduced || dead || _arm == null || Pose != _action.name) return;
            float age = now - _began;
            if (_released && _arm == "Sword" && age > 0 && age < .28f)
                Wrist(age);
            if (now - _struck < .16f) return;
            _bladeLight = _released
                ? (1 - Mathf.SmoothStep(0, 1, age / .21f)) * (Ordinal == 2 ? .74f : .57f)
                : .22f * Mathf.SmoothStep(0, 1, age / Mathf.Max(.01f, _prep));
        }

        // During the follow-through the edge can appear outside a narrow projected sector.
        // Roll the sword hand slightly toward that edge. Keep the release pose, length, shoulder,
        // other hand, footing and aim intact. Only the delivered weapon row supplies the aperture.
        void Wrist(float age)
        {
            if (!WeaponShapes.TryGet((byte)Roguehalla.Net.WeaponId.Sword, out var shape)) return;
            var hand = _hero.right;
            var origin = hand.position;
            var ray = _stride.Tip - origin;
            var foot = Root.position;
            var offset = origin + ray - foot;
            float c = Mathf.Cos(Heading), s = Mathf.Sin(Heading);
            float y = -offset.y / ArenaView.GroundSquash + BrushChest;
            float u = c * offset.x + s * y;
            float v = c * y - s * offset.x;
            float sign = v < 0 ? -1 : 1;
            float sn = Mathf.Sin(shape.HalfArc), cs = Mathf.Cos(shape.HalfArc);
            float over = Mathf.Abs(v) * cs - u * sn;
            if (over <= 0) return;
            float weight = Mathf.SmoothStep(0, 1, age / .029f) * (1 - Mathf.SmoothStep(0, 1, (age - .15f) / .13f));
            var along = new Vector3(c * sn + s * sign * cs, (c * sign * cs - s * sn) * ArenaView.GroundSquash);
            float strength = Mathf.Min(over * 1.08f, .43f);
            var roll = Quaternion.FromToRotation(ray, ray + along * strength);
            hand.rotation = Quaternion.RotateTowards(Quaternion.identity, roll, 19 * weight) * hand.rotation;
        }

        void Glaze()
        {
            Vector4 original = _paint.GetVector(Response);
            if (original.x > 0 || original.z > .1f) return;
            var tint = _paint.GetColor(Tint);
            var pigment = FittingPigment(_hero.identity, _arm);
            if (pigment.a <= 0) return;
            _paint.SetColor(Tint, pigment);
            _paint.SetVector(Response, new Vector4(0, .39f * _bladeLight, _bladeLight, 0));
            foreach (var r in _fittings)
                if (r && r.gameObject.activeSelf) r.SetPropertyBlock(_paint);
            _paint.SetColor(Tint, tint);
            _paint.SetVector(Response, original);
        }
    }
}
