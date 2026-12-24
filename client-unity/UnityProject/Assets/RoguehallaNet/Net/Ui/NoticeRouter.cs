using System.Globalization;
using System.Text.RegularExpressions;
using Roguehalla.Net.Protocol;

namespace Roguehalla.Net.Ui
{
    /// <summary>The toast lane a notice goes to; None shows no toast.</summary>
    public enum NoticeLane : byte { None = 0, Event = 1, Feedback = 2 }

    public enum NoticeTone : byte { Info = 0, Good = 1, Warn = 2, Bad = 3 }

    /// <summary>Where one notice goes. Text is null when the Unity side supplies the words (potion notices).
    /// Key is null, or the family whose line this notice replaces in place.</summary>
    public readonly struct NoticeRoute
    {
        public readonly NoticeLane Lane;
        public readonly NoticeTone Tone;
        public readonly string Text;
        public readonly string Key;

        public NoticeRoute(NoticeLane lane, NoticeTone tone, string text, string key) { Lane = lane; Tone = tone; Text = text; Key = key; }
    }

    /// <summary>Decides, for one delivered server event, which toast lane shows it, in which tone and with which words.</summary>
    public static class NoticeRouter
    {
        public const int MaxChars = 80;
        public const string KillStackKey = "kill-stack";

        static NoticeRoute None => default(NoticeRoute);

        /// <summary>Lane None for kinds that show no toast. <paramref name="build"/> is the owner's latest build summary, or null.</summary>
        public static NoticeRoute Route(WireEvent item, WireBuildSummary build = null)
        {
            if (item == null) return None;
            switch (item.Kind)
            {
                case EventKind.Toast: return RouteToast(item.ToastText, build);
                case EventKind.PotionNotice:
                    switch ((PotionNotice)item.PotionNotice)
                    {
                        case PotionNotice.Stored: case PotionNotice.LargeStored:
                            return new NoticeRoute(NoticeLane.Event, NoticeTone.Good, null, null);
                        case PotionNotice.Used: case PotionNotice.LargeUsed:
                            return new NoticeRoute(NoticeLane.Feedback, NoticeTone.Good, null, null);
                        case PotionNotice.BagFull: case PotionNotice.CampBagFull: case PotionNotice.Blocked:
                        case PotionNotice.Busy: case PotionNotice.Full: case PotionNotice.Empty:
                            return new NoticeRoute(NoticeLane.Feedback, NoticeTone.Warn, null, null);
                        default: return None;
                    }
                case EventKind.PickupRefused: return new NoticeRoute(NoticeLane.Feedback, NoticeTone.Warn, "Can't pick that up", null);
                case EventKind.ChestRefused: return new NoticeRoute(NoticeLane.Feedback, NoticeTone.Warn, "That choice was refused", null);
                case EventKind.WindEmblem: return new NoticeRoute(NoticeLane.Event, NoticeTone.Info, "Wind emblem", null);
                case EventKind.CannonNotice:
                    switch (item.CannonCode)
                    {
                        case 1: return new NoticeRoute(NoticeLane.Feedback, NoticeTone.Warn, "Cannon sealed", null);
                        case 2: return new NoticeRoute(NoticeLane.Feedback, NoticeTone.Warn, "Cannot enter cannon", null);
                        case 3: return new NoticeRoute(NoticeLane.Event, NoticeTone.Info, "Cannon blast", null);
                        default:
                            return new NoticeRoute(NoticeLane.Feedback, NoticeTone.Info,
                                item.CannonSeconds.HasValue ? "Cannon reloading · " + item.CannonSeconds.Value + "s" : "Cannon reloading", null);
                    }
                default: return None;
            }
        }

        static NoticeRoute RouteToast(string text, WireBuildSummary build)
        {
            if (string.IsNullOrEmpty(text)) return None;
            text = PlayerWords.ServerText(text); // before KillLine, which matches the names against BuildHudText.MobName
            string shown = Short(text);
            if (text.StartsWith("Quest complete", System.StringComparison.Ordinal)) return new NoticeRoute(NoticeLane.Event, NoticeTone.Good, shown, null);
            if (text.StartsWith("Quest accepted", System.StringComparison.Ordinal) || text.StartsWith("Accepted:", System.StringComparison.Ordinal))
                return new NoticeRoute(NoticeLane.Event, NoticeTone.Info, shown, null);
            if (text.StartsWith("Stat trade", System.StringComparison.Ordinal)) return new NoticeRoute(NoticeLane.Event, NoticeTone.Good, shown, null);
            if (text.IndexOf("kill stack", System.StringComparison.Ordinal) >= 0) return new NoticeRoute(NoticeLane.Event, NoticeTone.Good, Short(KillLine(text, build)), KillStackKey);
            return new NoticeRoute(NoticeLane.Event, NoticeTone.Info, shown, null);
        }

        // The server's kill notice (rh-sim farm_text.rs): its "total" is the whole bonus from one mob type, not this kill's gain.
        static readonly Regex KillToast = new Regex(
            @"^(?<mob>[^:]+): \+(?<n>\d{1,9}) kill stacks?(?: of (?<paid>.+?))? · \+(?<total>[\d,.]+%?) (?<label>.+?) total(?<focus> \(Focus route \+\d+\))?$",
            RegexOptions.CultureInvariant);

        static string KillLine(string text, WireBuildSummary build)
        {
            var m = KillToast.Match(text);
            if (!m.Success) return text;
            string mob = m.Groups["mob"].Value, total = m.Groups["total"].Value, label = m.Groups["label"].Value;
            bool other = m.Groups["paid"].Success;
            string paid = other ? m.Groups["paid"].Value : mob;
            string gain = Gain(build, paid, long.Parse(m.Groups["n"].Value, CultureInfo.InvariantCulture), total.EndsWith("%", System.StringComparison.Ordinal));
            string line = gain != null
                ? mob + ": +" + gain + " " + label + " (" + total + (other ? " from " + paid : " total") + ")"
                : mob + ": " + total + " " + label + (other ? " from " + paid : " total");
            return m.Groups["focus"].Success ? line + " · Focus route" : line;
        }

        /// <summary>The stacks of this kill times what one stack is worth (the paid mob's row, total over stacks), or null
        /// without that row. Row totals are hundredths of a percent for percent stats and 1e-4 for flat ones.</summary>
        static string Gain(WireBuildSummary build, string paid, long stacks, bool percent)
        {
            if (build == null || build.MobRows == null) return null;
            foreach (var row in build.MobRows)
            {
                if (row.Stacks == 0 || BuildHudText.MobName(row.MobType) != paid) continue;
                long divisor = (long)row.Stacks * (percent ? 1 : 100);
                long hundredths = (stacks * row.Total + divisor / 2) / divisor;
                return BuildHudText.Scaled(hundredths, 100, 2, true) + (percent ? "%" : "");
            }
            return null;
        }

        /// <summary>clamp(2.2 + 0.045 * max(0, characters - 20), 2.2, 4.5) seconds.</summary>
        public static float HoldSeconds(string text)
        {
            int n = text == null ? 0 : text.Length;
            float hold = 2.2f + .045f * (n > 20 ? n - 20 : 0);
            return hold < 2.2f ? 2.2f : hold > 4.5f ? 4.5f : hold;
        }

        /// <summary>At most MaxChars characters, the last one "…" when cut.</summary>
        public static string Short(string text)
        {
            if (text == null || text.Length <= MaxChars) return text;
            return text.Substring(0, MaxChars - 1) + "…";
        }
    }
}
