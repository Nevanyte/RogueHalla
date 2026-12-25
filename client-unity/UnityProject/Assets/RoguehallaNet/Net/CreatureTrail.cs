namespace Roguehalla.Net
{
    /// <summary>
    /// The last places of one creature with the server times they belong to, and where it was at any time between them. The server renews a creature's id in almost
    /// every observation, so <see cref="SnapshotBuffer"/> cannot match it with itself and hands on its newest place only: standing for two pictures, then a leap.
    /// Whoever carries the drawn body from id to id keeps its trail and draws it at <see cref="RenderClock.RenderMs"/>, the time stamped on attacks: the server
    /// judges a blow by the same rule (<c>FighterCore::position_at</c>), so what is seen is what is judged. Never ahead of the newest place. No garbage.
    /// </summary>
    public sealed class CreatureTrail
    {
        // The clock runs at most 150 ms behind: six steps of 25 ms, and one to each side.
        const int Kept = 8;
        readonly double[] _ms = new double[Kept];
        readonly float[] _x = new float[Kept], _y = new float[Kept];
        int _first, _count;

        public bool Known { get { return _count > 0; } }
        /// <summary>The server's newest place: threatened ground, and finding the creature again under its next id.</summary>
        public float NewestX { get { return _count > 0 ? _x[Slot(_count - 1)] : 0; } }
        public float NewestY { get { return _count > 0 ? _y[Slot(_count - 1)] : 0; } }

        int Slot(int i) { return (_first + i) % Kept; }

        /// <summary>The server time of the newest place; NaN with none.</summary>
        public double NewestMs { get { return _count > 0 ? _ms[Slot(_count - 1)] : double.NaN; } }

        /// <summary>Where the next place will be if it goes on as it went: tells two of a kind apart that run or cross close together.</summary>
        public void Expected(out float x, out float y)
        {
            x = NewestX; y = NewestY;
            if (_count < 2) return;
            x += x - _x[Slot(_count - 2)]; y += y - _y[Slot(_count - 2)];
        }

        /// <summary>A jump, a new body, a cut: nothing is drawn between the places before and after.</summary>
        public void Reset() { _first = _count = 0; }

        /// <summary>The newest place. The same time again corrects it; an earlier time starts anew.</summary>
        public void Note(double serverMs, float x, float y)
        {
            if (_count > 0)
            {
                double last = _ms[Slot(_count - 1)];
                if (serverMs < last) Reset();
                else if (serverMs == last) { _x[Slot(_count - 1)] = x; _y[Slot(_count - 1)] = y; return; }
            }
            if (_count == Kept) { _first = (_first + 1) % Kept; _count--; }
            int at = Slot(_count++);
            _ms[at] = serverMs; _x[at] = x; _y[at] = y;
        }

        /// <summary>Where it was at <paramref name="serverMs"/>: between two places on the line, before the first and after the last there.</summary>
        public void At(double serverMs, out float x, out float y)
        {
            if (_count == 0) { x = y = 0; return; }
            int i = _count - 1;
            if (!(serverMs < _ms[Slot(i)])) { x = _x[Slot(i)]; y = _y[Slot(i)]; return; }
            while (i > 0 && _ms[Slot(i)] > serverMs) i--;
            int a = Slot(i), b = Slot(i + 1);
            if (_ms[a] >= serverMs) { x = _x[a]; y = _y[a]; return; }
            float k = (float)((serverMs - _ms[a]) / (_ms[b] - _ms[a]));
            x = _x[a] + (_x[b] - _x[a]) * k; y = _y[a] + (_y[b] - _y[a]) * k;
        }
    }
}
