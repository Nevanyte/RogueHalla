using Roguehalla.Net;
using Roguehalla.Net.Protocol;

namespace Roguehalla.Client
{
    /// <summary>Checks the displayed result and arena seat before retiring a session for replay.</summary>
    public sealed partial class MatchClient
    {
        // The same Session can receive a replacement Welcome and retain its old
        // LastResult. Remember the seat at the time the result was delivered.
        internal readonly struct ResultSeat
        {
            readonly WireResult _result;
            readonly uint _player;
            readonly string _match;

            internal ResultSeat(Session session, WireResult result)
            {
                _result = result;
                _player = session.PlayerId;
                AccountSettlementId.TryFormatNetworkBytes(session.Welcome?.MatchId, out _match);
            }

            internal bool Matches(Session session, WireResult shown) =>
                shown != null && ReferenceEquals(shown, _result) && session.PlayerId == _player &&
                _match != null && AccountSettlementId.TryFormatNetworkBytes(session.Welcome?.MatchId, out var id) &&
                id == _match;
        }

        internal void JoinFromResults(Session session, WireResult shown, ResultSeat seat, int faction)
        {
            if (session == null || !ReferenceEquals(shown, session.LastResult) || Spectator.Active) return;

            // A closed session, including a connection failure with no result,
            // continues through the existing launch and ownership checks. A rejoin
            // that failed left it in place under a newer join generation, so only
            // a rejoin still being prepared holds the button back.
            bool closed = session.State == SessionState.Ended || session.State == SessionState.Failed ||
                session.State == SessionState.Rejected;
            if (closed ? _destroying || !ReferenceEquals(Session, session) ||
                    AccountFlow?.Snapshot.State == AccountHubState.PreparingJoin
                : !CurrentLaunchSession(session, _sessionGeneration)) return;
            if (closed)
            {
                Join(Profile, faction);
                return;
            }

            var target = _sessionTarget;
            if (session.State != SessionState.InMatch || session.Phase != MatchPhase.Active ||
                !LaunchVerified || session.Training || target == null || target.Mode != MatchLaunchMode.Arena ||
                !CurrentLaunchTarget(target, _sessionFaction) || !seat.Matches(session, shown) || shown.Outcome != 2)
                return;

            // Final death leaves the transport open for spectating. Only this
            // explicit action retires it. Callbacks may start a different run.
            string profile = Profile;
            int selected = _sessionFaction;
            long generation = CancelOwnedJoin();
            if (this == null || _destroying || _joinGeneration != generation || Session != null ||
                Profile != profile || !CurrentLaunchTarget(target, selected)) return;
            Join(profile, selected);
        }
    }
}
