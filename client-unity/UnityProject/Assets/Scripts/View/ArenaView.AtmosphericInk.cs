using UnityEngine;
using Roguehalla.Net;

namespace Roguehalla.Client
{
    /// <summary>Keep soft border colour behind the action on the active 3D camera.</summary>
    public sealed partial class ArenaView
    {
        PaintedAir _paintedAir;
        bool _airMapPeek;

        void FollowAtmosphericInk(Camera cam, Vector3 p, bool ambient, bool motion)
        {
            // Relief must actually exist. Unsupported relief retains the original fallback.
            bool relief = _useRelief && _relief != null && Bootstrap.UseSculpture;
            bool legacy = !_useRelief || !Bootstrap.UseSculpture || (HasMap && _relief == null);
            if (relief)
            {
                foreach (var m in _motes) m.enabled = false;
                foreach (var f in _fog) f.enabled = false;
                // Training, lobby/preview, map peek and offscreen cameras do not receive a wash.
                var s = _visionSession;
                bool play = s != null && s.State == SessionState.InMatch && s.Phase == MatchPhase.Active &&
                    !s.Training && !_airMapPeek && PaintedAir.AllowsCamera(cam);
                if (play && ambient && AtmosphereQuality.Haze && _fogColor.a > 0f)
                {
                    if (_paintedAir == null) _paintedAir = new PaintedAir(transform);
                    _paintedAir.Follow(cam, _fogColor, true, !motion || AtmosphereQuality.ReducedMotion, Time.unscaledDeltaTime);
                }
                else _paintedAir?.Follow(cam, _fogColor, false, true, 0f);
                return;
            }
            _paintedAir?.Follow(cam, _fogColor, false, true, 0f);
            if (!legacy) return;
            EnsureLegacyAir();
            int moteLimit = ambient ? Mathf.Min(_motes.Count, Mathf.CeilToInt(_motes.Count * Mathf.Min(1f, Quality.Particles))) : 0;
            for (int i = 0; i < _motes.Count; i++)
            {
                var m = _motes[i]; m.enabled = i < moteLimit && !(_atmos != null && _atmos.OwnsMotes);
                float t = motion ? Time.unscaledTime * .03f : 0;
                m.transform.position = p + new Vector3(Mathf.Repeat(i*7.31f+t,32)-16, Mathf.Repeat(i*3.71f+t*.7f,18)-9,0);
            }
            for (int i = 0; i < _fog.Count; i++)
            {
                _fog[i].enabled = ambient;
                float t = motion ? Time.unscaledTime*.04f : 0;
                _fog[i].transform.position = p+new Vector3(Mathf.Sin(t+i*2)*6,(i-1)*5,0);
            }
        }

        void EnsureLegacyAir()
        {
            if (_motes.Count != 0) return;
            for (int i = 0; i < 32; i++) _motes.Add(ShowcaseSprites.Create(transform, "Ambient dust", "glow", 1500,
                new Color(1.6f,1.2f,.6f,.35f), new Vector2(.07f,.07f), Vector3.zero, false));
            for (int i = 0; i < 3; i++)
            {
                var f = ShowcaseSprites.Create(transform,"Layered ambient haze","glow",29990,
                    _fogColor,new Vector2(20,5),Vector3.zero,false);
                _fog.Add(f);
            }
        }

        void DisposeAtmosphericInk()
        {
            _paintedAir?.Dispose(); _paintedAir = null;
        }
    }
}
