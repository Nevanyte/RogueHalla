using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Hand-registered shoulder, elbow and wrist accents at the sword's contact key.</summary>
    internal sealed partial class SculptedActor
    {
        readonly struct Stroke
        {
            public readonly Vector3 Arm, Forearm, Hand;
            public readonly bool AfterContact;
            public Stroke(Vector3 arm, Vector3 forearm, Vector3 hand, bool afterContact = false)
            {
                Arm = arm;
                Forearm = forearm;
                Hand = hand;
                AfterContact = afterContact;
            }
        }

        // Rotation vectors in the facing frame, in degrees. One row per stroke.
        // Fitted to the CH01 pommel, guard and blade at release and the next key
        // across the moving variants. Minimise tip drift and relative joint twist
        // while leaving the full fitting inside the overhead and tilted views.
        static readonly Stroke[] SwordStrokes =
        {
            // Eldra
            new Stroke(new Vector3(-1.99f, 3.81f, -0.07f), new Vector3(-1.19f, 3.41f, -0.59f), new Vector3(-0.07f, 1.84f, -0.83f), afterContact: true),
            new Stroke(new Vector3(-7.87f, 9.49f, -3.08f), new Vector3(-5.72f, 8.32f, -3.78f), new Vector3(-0.73f, 4.36f, -4.08f)),
            new Stroke(new Vector3(0, 0, 0), new Vector3(0, 0, 0), new Vector3(0, 0, 0)),
            // Varr
            new Stroke(new Vector3(7.45f, -7.57f, -1.42f), new Vector3(5.73f, -5.9f, -1.31f), new Vector3(-2.04f, 1.56f, -0.83f)),
            new Stroke(new Vector3(3.97f, -4.14f, -0.85f), new Vector3(3.05f, -3.21f, -0.76f), new Vector3(-1.03f, 0.86f, -0.33f)),
            new Stroke(new Vector3(4.17f, -4.17f, -0.71f), new Vector3(3.19f, -3.24f, -0.67f), new Vector3(-1.11f, 0.82f, -0.51f)),
            // Moss
            new Stroke(new Vector3(-12.91f, -7.56f, -3.77f), new Vector3(-6.72f, -4.58f, -1.11f), new Vector3(0.87f, 0.88f, 0.99f)),
            new Stroke(new Vector3(-20.4f, -12.14f, -4.52f), new Vector3(-11.62f, -8.02f, -0.65f), new Vector3(2.26f, -0.61f, 6.51f)),
            new Stroke(new Vector3(-5.19f, -2.79f, -0.14f), new Vector3(-2.36f, -1.04f, 0.86f), new Vector3(2.57f, 3.58f, 3.5f)),
            // Torven
            new Stroke(new Vector3(1.99f, 3.69f, 2.19f), new Vector3(1.81f, 2.99f, 1.58f), new Vector3(-0.05f, 1.26f, 1.41f), afterContact: true),
            new Stroke(new Vector3(0.53f, 1.03f, 0.6f), new Vector3(0.51f, 1.15f, 0.77f), new Vector3(0.75f, 1.95f, 1.44f), afterContact: true),
            new Stroke(new Vector3(0.99f, 2.94f, 2.23f), new Vector3(1.43f, 3.23f, 2.13f), new Vector3(1.82f, 5.5f, 4.36f)),
            // Solvi
            new Stroke(new Vector3(9.54f, 14.9f, 8.54f), new Vector3(11.07f, 13.16f, 5.96f), new Vector3(3.35f, 7.46f, 5.32f)),
            new Stroke(new Vector3(10.53f, 13.56f, 7.69f), new Vector3(11.49f, 12.05f, 5.43f), new Vector3(3.5f, 7.77f, 5.03f)),
            new Stroke(new Vector3(11.15f, 19.52f, 10.68f), new Vector3(13.23f, 16.22f, 6.52f), new Vector3(4.5f, 9.88f, 6.99f)),
        };

        void PlaceSword(BrushFighter.Exposure clip, float time)
        {
            if (clip.arm != "Sword" || (uint)_hero.identity > 4 || (uint)Ordinal > 2) return;
            float key = time * 30 - clip.mark;
            if (key <= -5 || key >= 8) return;
            float weight = key < 0 ? Mathf.SmoothStep(0, 1, (key + 5) / 5) :
                                     Mathf.SmoothStep(1, 0, (key - 1) / 7);
            var stroke = SwordStrokes[3 * _hero.identity + Ordinal];
            // Where the existing contact already fits in every direction,
            // preserve that key exactly. Steer only the departing arc.
            if (stroke.AfterContact) weight *= Mathf.SmoothStep(0, 1, key);
            if (weight <= 0 || stroke.Arm == Vector3.zero) return;
            var hand = _hero.right.parent;
            var forearm = hand.parent;
            var arm = forearm.parent;
            Quaternion Turn(Vector3 delta) =>
                Quaternion.AngleAxis(weight * delta.magnitude, _face.TransformDirection(delta));

            // These are independent world rotations. Capture the freshly sampled
            // chain first. Keep bone lengths and the rigid grip exactly as authored.
            var wristTurn = Turn(stroke.Hand) * hand.rotation;
            var elbowTurn = Turn(stroke.Forearm) * forearm.rotation;
            arm.rotation = Turn(stroke.Arm) * arm.rotation;
            forearm.rotation = elbowTurn;
            hand.rotation = wristTurn;
        }
    }
}
