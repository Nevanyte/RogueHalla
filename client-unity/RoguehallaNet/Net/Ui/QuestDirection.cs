using Roguehalla.Net.Protocol;

namespace Roguehalla.Net.Ui
{
    /// <summary>A single read of the viewer's current step for the tracker and both maps.
    /// A navigation point promises neither sight nor an interaction.</summary>
    public readonly struct QuestDirection
    {
        public readonly QuestRowView Row;
        public readonly bool HasPoint, Interaction, Choosing, ActionAtPin;
        public readonly double X, Y;
        public bool SearchingBrush => !HasPoint && Row != null && Row.OwnerAccepted &&
            !Row.OwnerReady && Row.Def == "whispers_in_the_brush" && Row.Objective != "Wait for gates to reopen";

        QuestDirection(QuestRowView row, bool point, double x, double y, bool interact, bool choosing,
            bool actionAtPin = false)
        {
            Row = row; HasPoint = point; X = x; Y = y; Interaction = interact; Choosing = choosing;
            ActionAtPin = actionAtPin;
        }

        public static QuestRowView Focus(QuestView view, QuestHandle? tracked)
        {
            if (view?.Available != true) return null;
            QuestRowView first = null;
            for (int i = 0; i < view.Rows.Count; i++)
            {
                var q = view.Rows[i];
                if (q.State != QuestRowState.Open || q.OwnerCompleted) continue;
                if (tracked.HasValue && q.Handle.Equals(tracked.Value)) return q;
                if (q.OwnerAccepted && (first == null || QuestTracker.Earlier(q, first))) first = q;
            }
            return first;
        }

        public static QuestDirection Read(QuestView view, QuestRowView row)
        {
            if (view?.Available != true || row == null || row.OwnerCompleted || row.State != QuestRowState.Open)
                return default;
            if (!row.OwnerAccepted)
                return new QuestDirection(row, true, row.GiverX, row.GiverY, row.CanAccept, false, row.CanAccept);

            bool interact = false, choosing = false;
            for (int i = 0; i < view.Actions.Count; i++)
            {
                var a = view.Actions[i];
                if (!a.Quest.Equals(row.Handle)) continue;
                if (a.Action == 8) choosing = true;
                if (a.Action < 2 || a.Action > 7) continue;
                interact = true;
                // Some quests publish points in pickup slot order. When the
                // server offers a different contact, follow the prompt. Only
                // highlight a location also present in this owner's current list.
                // An optional cash-out at the previous trader is not the next pin.
                if (a.Action == 4 || a.Points.Count != 2) continue;
                for (int j = 0; j < view.Objectives.Count; j++)
                {
                    var point = view.Objectives[j];
                    if (!point.Quest.Equals(row.Handle)) continue;
                    if (point.X == a.Points[0] && point.Y == a.Points[1])
                        return new QuestDirection(row, true, point.X, point.Y, true, false, actionAtPin: true);
                    // For Feed or Hunt, Rust puts the next step first. A spare
                    // pickup stays usable while the forager is the destination.
                    if (row.Def == "feed_or_hunt") break;
                }
            }
            for (int i = 0; i < view.Objectives.Count; i++)
            {
                var site = view.Objectives[i];
                if (site.Quest.Equals(row.Handle))
                    return new QuestDirection(row, true, site.X, site.Y, interact, choosing);
            }
            // The first banner choice happens at the giver. Searches, waits and
            // arena trials can have no pin at all. Never reuse a previous one.
            bool atGiver = row.Def == "two_banners" && !row.OwnerReady;
            return new QuestDirection(row, atGiver, atGiver ? row.GiverX : 0, atGiver ? row.GiverY : 0,
                interact, choosing, actionAtPin: atGiver && interact);
        }

        public string Step
        {
            get
            {
                if (Row == null) return "";
                if (!Row.OwnerAccepted) return Row.CanAccept ? "Talk to the giver" : "Visit " + Giver;
                if (Choosing) return "Choose your reward";
                // Rime is the first search area. A map may use bushes in
                // other regions. Never imply that a particular one has a token.
                if (SearchingBrush && Row.Objective == "Search bushes up close")
                    return Row.OwnerProgress == 0 ? "Check Rime bushes up close" : "Check bushes in any region";
                if (Row.OwnerReady && (!HasPoint || string.IsNullOrWhiteSpace(Row.Objective) || Row.Objective == Row.Brief))
                    return HasPoint && (X != Row.GiverX || Y != Row.GiverY) ? "Return to marked contact" : "Return to " + Giver;
                return string.IsNullOrWhiteSpace(Row.Objective) ? "Continue the quest" : Row.Objective;
            }
        }

        string Giver => string.IsNullOrWhiteSpace(Row.GiverLabel) ? "quest giver" : Row.GiverLabel;

        public static string Progress(QuestRowView row)
        {
            if (row == null || !row.OwnerAccepted || row.OwnerReady) return QuestTracker.Progress(row);
            int total = row.Def switch
            {
                "watchtowers" or "gatecrasher" => 2,
                "ember_walk" or "let_him_cook" or "barrow_run" or "a_cruel_joke" or "feed_or_hunt"
                    or "whispers_in_the_brush" or "trade_up" => 3,
                "pilgrims_path" => 4,
                _ => 0
            };
            return total > 0 ? row.OwnerProgress + " / " + total : QuestTracker.Progress(row);
        }
    }
}
