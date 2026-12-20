// The owner's native readout strip: one text line per row of the viewer's own Collections.Readouts (counters, meters, marks as pips).
// Formatting lives in NativeReadoutText; this part only places and refreshes the text (presentation only).
using System.Text;
using TMPro;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>HUD part that shows the owner native readout strip (counters, meters and mark pips) from the delivered readout rows.</summary>
    public sealed partial class MatchHud
    {
        TMP_Text _readoutStrip;
        object _readoutSource;
        ReadoutPipInk _readoutPipInk;

        void RefreshReadouts()
        {
            if (_session == null || _hud == null) return;
            var rows = _session.Collections.Readouts;
            if (ReferenceEquals(rows, _readoutSource) && _readoutStrip != null) return;
            _readoutSource = rows;
            if (_readoutStrip == null)
            {
                if (rows.Count == 0) return;
                _readoutStrip = Text(_hud, "NativeReadouts", "", .012f, .36f, .26f, .56f, 14);
                _readoutStrip.alignment = TextAlignmentOptions.TopLeft; _readoutStrip.textWrappingMode = TextWrappingModes.NoWrap;
                bool painted = Bootstrap.UseSculpture;
                _readoutStrip.color = painted ? new Color32(255, 240, 209, 255) : ShowcasePalette.MutedText;
                SetBaseSize(_readoutStrip, painted ? 13f : 8.5f);
                if (painted) _readoutStrip.margin = new Vector4(1, 3, 2, 1);
                _readoutStrip.raycastTarget = false;
                _readoutPipInk = ReadoutPipInk.Attach(_readoutStrip);
            }
            var sb = new StringBuilder();
            _readoutPipInk?.Begin();
            foreach (var line in NativeReadoutText.Lines(rows))
            {
                if (sb.Length > 0) sb.Append('\n');
                sb.Append(line.Text);
                if (line.Pips > 0)
                {
                    sb.Append("  ");
                    for (int p = 0; p < line.Pips; p++)
                    {
                        bool lit = p < line.PipsOn;
                        _readoutPipInk?.Mark(sb.Length, lit);
                        sb.Append(lit ? '#' : '.');
                    }
                }
            }
            Set(_readoutStrip, sb.ToString());
            _readoutPipInk?.Commit();
        }
    }
}
