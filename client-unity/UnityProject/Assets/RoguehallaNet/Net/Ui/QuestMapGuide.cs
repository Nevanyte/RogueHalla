using System.Text;
using Roguehalla.Net.Protocol;

namespace Roguehalla.Net.Ui
{
    /// <summary>Map rail ordered by focus, other accepted quests and offers. No undisclosed rows or objectives.</summary>
    public static class QuestMapGuide
    {
        public static string Copy(QuestView view, QuestHandle? tracked = null)
        {
            if (view == null || !view.Available) return "Quest directions arrive with the next server update.";
            var text = new StringBuilder();
            var focus = QuestDirection.Focus(view, tracked);
            if (focus != null) Write(text, view, focus);
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < view.Rows.Count; i++)
                {
                    var q = view.Rows[i];
                    if (q == focus || q.State != QuestRowState.Open || q.OwnerCompleted || q.OwnerAccepted != (pass == 0)) continue;
                    Write(text, view, q);
                }
            return text.Length == 0 ? "No open quests delivered." : text.ToString();
        }

        static void Write(StringBuilder text, QuestView view, QuestRowView q)
        {
            if (text.Length > 0) text.Append("\n\n");
            text.Append(q.Name ?? "Quest").Append('\n');
            var step = QuestDirection.Read(view, q);
            if (!q.OwnerAccepted)
            {
                text.Append("ACCEPT · Visit ").Append(string.IsNullOrWhiteSpace(q.GiverLabel) ? "quest giver" : q.GiverLabel);
                return;
            }
            text.Append(step.Choosing ? "REWARD · " : q.OwnerReady ? "TURN IN · " : "NEXT · ").Append(step.Step);
            string progress = QuestDirection.Progress(q);
            if (!q.OwnerReady && !string.IsNullOrEmpty(progress)) text.Append("\nPROGRESS · ").Append(progress);
            if (step.SearchingBrush)
                text.Append(q.OwnerProgress == 0
                    ? "\nGrass marks · start in Rime (Frost)"
                    : "\nGrass marks · move close to search");
            if (step.Interaction) text.Append("\nJ · Quest actions");
            int marks = 0;
            for (int i = 0; i < view.Objectives.Count; i++)
                if (view.Objectives[i].Quest.Equals(q.Handle)) marks++;
            if (marks > 0) text.Append("\nMAP · ").Append(marks).Append(marks == 1 ? " quest mark" : " quest marks");
        }
    }
}
