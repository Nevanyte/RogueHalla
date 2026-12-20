using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Selects a bounded set of currently visible poses for projected shadows.</summary>
    public sealed partial class SpriteActorPresenter
    {
        const int ShadowBudget = 12;
        readonly uint[] shadowIds = new uint[ShadowBudget], previousShadowIds = new uint[ShadowBudget];
        readonly float[] shadowScores = new float[ShadowBudget];
        int shadowCount, previousShadowCount;

        internal void CastIntoLights(LightShadowAtlas atlas, bool mapPeek)
        {
            if (atlas == null) return;
            LampInk ink = null;
            if (_sculpture != null && !mapPeek && shadowCount > 0 && AtmosphereQuality.LocalShadows &&
                AtmosphereQuality.AnalyticLights && AtmosphereQuality.ProjectedFigures >= ShadowBudget &&
                AtmosphereQuality.Shadows && AtmosphereQuality.SunLighting && !AtmosphereQuality.ReducedMotion &&
                (ShowcaseSettings.Current == null || !ShowcaseSettings.Current.ReducedMotion))
                ink = atlas.BeginFigures();
            if (ink != null)
                for (int i = 0; i < shadowCount && !ink.Full; i++)
                {
                    // Only reuse poses admitted by this very presentation stamp.
                    if (!_active.TryGetValue(shadowIds[i], out var a) || a.Stamp != _stamp ||
                        a.Figure == null || !a.Root || !a.Root.activeInHierarchy ||
                        !a.VisibleForCombatCue || !a.Body.forceRenderingOff) continue;
                    a.Figure.CastAtLamps(ink);
                }
            atlas.PublishFigures(ink);
        }

        static bool ShadowElite(Art a)
        {
            if (!a.MobType.HasValue) return false;
            int k=(int)a.MobType.Value;
            return k>=0 && k<30 && k%6>=4;
        }

        bool PreviouslySelected(uint id)
        {
            for (int i=0;i<previousShadowCount;i++) if (previousShadowIds[i]==id) return true;
            return false;
        }

        // End() sees every surviving pose for this presentation stamp, including new arrivals.
        // Keep previous choices only as a small tie-break. No stale pose can own a shadow.
        void ApplyProjectedShadows()
        {
            int budget = AtmosphereQuality.Shadows && AtmosphereQuality.SunLighting &&
                AtmosphereShadows.Field != null && AtmosphereShadows.Field.Ready
                ? Mathf.Min(ShadowBudget, AtmosphereQuality.ProjectedFigures) : 0;
            var page = _sculpture.ShadowPage;
            page.Begin();
            previousShadowCount=shadowCount;
            System.Array.Copy(shadowIds,previousShadowIds,shadowCount);
            shadowCount=0;
            if (budget == 0) { page.Commit(); return; }
            Vector2 focus=_viewCentre;
            foreach (var pair in _active)
                if (pair.Value.Fade.Local && pair.Value.Root && pair.Value.Root.activeSelf)
                { focus=pair.Value.Root.transform.position; break; }
            foreach (var pair in _active)
            {
                var a=pair.Value;
                if (a.Kind!=Roguehalla.Net.ActorKind.Player && a.Kind!=Roguehalla.Net.ActorKind.RegionalMob) continue;
                if (a.Stamp != _stamp || a.Figure == null || !a.Figure.HasCaster || !a.Body.forceRenderingOff ||
                    !a.Root || !a.Root.activeInHierarchy || (!a.VisibleForCombatCue && !(a.Dead && a.Fade.Opacity > 0f))) continue;
                Vector2 p=a.Root.transform.position;
                if (_cullFigures)
                {
                    Vector2 view=p-_viewCentre;
                    if (Mathf.Abs(view.x)>_viewHalf.x || Mathf.Abs(view.y)>_viewHalf.y) continue;
                }
                float distance=(p-focus).sqrMagnitude;
                if (!a.Fade.Local && distance>14f*14f) continue;
                float rank=a.Fade.Local ? 0f : ShadowElite(a) ? 10000f : a.Kind==Roguehalla.Net.ActorKind.Player ? 20000f : 30000f;
                float score=rank+distance-(PreviouslySelected(pair.Key) ? 2.25f : 0f);
                int at=0;
                while (at<shadowCount && (shadowScores[at]<score ||
                    (shadowScores[at]==score && shadowIds[at]<pair.Key))) at++;
                if (at>=budget) continue;
                int end=Mathf.Min(shadowCount,budget-1);
                for (int i=end;i>at;i--) { shadowScores[i]=shadowScores[i-1]; shadowIds[i]=shadowIds[i-1]; }
                shadowScores[at]=score; shadowIds[at]=pair.Key;
                if (shadowCount<budget) shadowCount++;
            }
            for (int i = 0; i < shadowCount; i++)
            {
                var a = _active[shadowIds[i]];
                a.Figure.CastFromPose(page, a.Cast);
            }
            page.Commit();
        }
    }
}
