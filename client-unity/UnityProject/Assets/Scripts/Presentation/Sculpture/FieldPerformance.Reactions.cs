namespace Roguehalla.Client
{
    /// <summary>The delivered jolt leads the guard or fabric. Archon feathers fan only after the release key.</summary>
    internal readonly partial struct FieldPerformance
    {
        void Flinch(float frame)
        {
            float shock = Pulse(frame, 0, 3.7f, 8.5f) - .22f * Pulse(frame, 6.5f, 9.2f, 12);
            float lag = Pulse(frame, .9f, 5.6f, 10) - .17f * Pulse(frame, 7.9f, 10.2f, 12);
            float drift = Pulse(frame, 1.6f, 6.7f, 12);
            switch (rig.id)
            {
                case "FlameCaller":
                    Turn("Robe arm", 17*shock, 0, -10*lag);
                    Turn("Robe arm.001", -10*shock, 7*lag);
                    Turn("Firebrand grip", -7*lag);
                    Turn("Brand flame", 22*drift, 0, -12*lag);
                    break;
                case "FrostWisp":
                    Turn("Broken ice ring", -16*lag, 13*shock, 6*drift);
                    Turn("Dark blue flame", 13*shock, 0, 9*lag);
                    break;
                case "Acolyte":
                    Turn("Acolyte arm.001", -20*shock, 6*lag, -9*lag);
                    Turn("Scarf fall", 19*drift, 9*lag, 15*lag);
                    break;
                case "SeraphShard":
                    Turn("Marble wing hinge", 7*shock, 16*shock, 12*lag);
                    Turn("Marble wing hinge.001", 8*lag, -19*lag, -14*drift);
                    break;
                case "Penitent":
                    Turn("Burden halo", -13*lag, 8*drift, -8*shock);
                    Turn("Hanging arm.001", -23*shock, 0, -9*lag);
                    break;
                case "Zealot":
                    Turn("Heavy arm", 14*shock, 0, 6*lag);
                    Turn("Heavy arm.001", -10*lag, 7*shock);
                    Turn("Crescent grip", 8*drift, 0, -4*shock);
                    break;
            }
        }

        static readonly string[] RightFan = { "Wing hinge 1 0", "Wing hinge 1 1", "Wing hinge 1 2" };
        static readonly string[] LeftFan = { "Wing hinge -1 0", "Wing hinge -1 1", "Wing hinge -1 2" };

        void Spread(int layer, float pitch, float yaw, float roll)
        {
            Turn(RightFan[layer], pitch, yaw, roll);
            Turn(LeftFan[layer], pitch, -yaw, -roll);
        }

        // The existing confirmed sweep supplies the broad yaw. Separate the feathers
        // in elevation with the upper pair leading and the lower pair catching up.
        void Unfold(float frame)
        {
            for (int layer = 0; layer < 3; layer++)
            {
                float sweep = Pulse(frame, .14f*layer, 2 + .8f*layer, 8.3f + .83f*layer);
                float settle = Pulse(frame, 3.6f + .68f*layer, 6.3f + .63f*layer, 10);
                if (layer == 0) Spread(layer, 8*sweep, 12*sweep + 5*settle, 21*sweep - 4*settle);
                if (layer == 1) Spread(layer, 0, 7*sweep + settle, -2*settle);
                if (layer == 2) Spread(layer, -12*sweep, sweep - 5*settle, -12*sweep + 2*settle);
            }
        }
    }
}
