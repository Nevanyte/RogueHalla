using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Supply the same observed quest, arena timer and immunity information that the HUD has.</summary>
    public sealed partial class ArenaView
    {
        bool GatherCarrierFlags()
        {
            var vs = _visionSession;
            var quests = vs?.Collections.Quests;
            bool board = QuestPresentation.HasBoardRows(quests);
            if (board)
            {
                _carrierRows.Clear();
                var rows = quests.Rows;
                for (int i = 0; i < rows.Count; i++)
                {
                    var row = rows[i];
                    if (row.State == QuestRowState.Open && row.CarrierActor.HasValue)
                        _carrierRows.Add(new CarrierFlagRow { Actor = row.CarrierActor.Value });
                }
            }
            else QuestCarrierFlag.Rows(quests, vs != null ? vs.ServerTimeMs : 0, _carrierRows);
            return board;
        }

        // A crown, bounty or meditation mark also uses the carrier field. A parcel is justified
        // only by the Smuggler row, or the original Fetch carrier with a visible giver.
        internal static bool CarriesParcel(QuestView quests, uint actor, bool board,
            System.Collections.Generic.List<CarrierFlagRow> flags, System.Func<float, float, bool> visible)
        {
            if (quests == null || !quests.Available || flags.Count == 0) return false;
            if (board)
            {
                var rows = quests.Rows;
                for (int i = 0; i < rows.Count; i++)
                {
                    var row = rows[i];
                    if (row.State == QuestRowState.Open && row.CarrierActor == actor && row.Def == "smugglers_run")
                        return true;
                }
                return false;
            }
            foreach (var row in flags)
                if (row.Actor == actor && visible((float)row.GiverX, (float)row.GiverY)) return true;
            return false;
        }

        void HandState(uint actor, bool immune, bool board)
        {
            if (!_useRelief) return;
            var vs = _visionSession;
            var arena = vs?.Collections.Arena;
            var due = arena?.PatienceEndsAt;
            _markVisible ??= MarkVisible;
            _actors.HandState(actor, new ObservedHands
            {
                Known = arena.HasValue,
                Coliseum = arena?.InColiseum ?? false,
                Departure = due.HasValue ? (float)((due.Value - vs.ServerTimeMs) * .001) : -1,
                Immune = immune,
                Carrier = CarriesParcel(vs?.Collections.Quests, actor, board, _carrierRows, _markVisible)
            });
        }
    }
}
