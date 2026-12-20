using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>The extra fittings share the room lens, light clock and layer.
    /// Keep both pieces private to the hall that owns their GPU resources.</summary>
    internal sealed class HallLanterns
    {
        Mesh _main, _practice;
        MeshRenderer _arcade, _lintel;
        Material _paint;
        static readonly int Hour = Shader.PropertyToID("_Hour");
        static readonly int House = Shader.PropertyToID("_House");

        public static HallLanterns Open(Transform origin)
        {
            var data = Resources.Load<TextAsset>("GuildHall/Lanterns");
            var plan = Resources.Load<TextAsset>("GuildHall/Arcade");
            var shader = Resources.Load<Shader>("GuildHall/Lacquer");
            try { return Hang(origin, data, plan, shader); }
            finally
            {
                if (data) Resources.UnloadAsset(data);
                if (plan) Resources.UnloadAsset(plan);
            }
        }

        static HallLanterns Hang(Transform origin, TextAsset data, TextAsset plan, Shader shader)
        {
            if (!data || !plan || !shader || !shader.isSupported) return null;
            var pieces = new HallLanterns();
            try
            {
                HallStone.Open(data.bytes, plan.text, out var main, out var practice);
                pieces._main = main;
                pieces._practice = practice;
                main.name = "Lantern arcade";
                practice.name = "Practice lintel";
                pieces._paint = new Material(shader) { name = "Carved lacquer", hideFlags = HideFlags.DontSave };
                pieces._arcade = HallStone.Install(origin, main, pieces._paint);
                pieces._lintel = HallStone.Install(origin, practice, pieces._paint);
                return pieces;
            }
            catch (System.Exception e)
            {
                pieces.Dispose();
                Debug.LogWarning("Opening the stone room without its enamel. " + e.Message);
                return null;
            }
        }

        public void Light(float now, bool reduced, bool training, int house)
        {
            _lintel.enabled = training;
            _paint.SetFloat(Hour, reduced ? 0f : now);
            _paint.SetFloat(House, house);
        }

        internal void Dispose()
        {
            if (_arcade) SculptureCache.Free(_arcade.gameObject);
            if (_lintel) SculptureCache.Free(_lintel.gameObject);
            SculptureCache.Free(_paint);
            SculptureCache.Free(_main);
            SculptureCache.Free(_practice);
        }
    }
}
