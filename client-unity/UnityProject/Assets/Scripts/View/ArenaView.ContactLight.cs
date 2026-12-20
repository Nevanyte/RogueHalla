using UnityEngine;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;

namespace Roguehalla.Client
{
    /// <summary>Attach short glows to confirmed, visible sculpture cues.</summary>
    public sealed partial class ArenaView
    {
        readonly CombatContactLight _contactLight = new CombatContactLight();

        static bool ContactLightsOn =>
            AtmosphereQuality.AnalyticLights && AtmosphereQuality.FxLights && !AtmosphereQuality.ReducedMotion &&
            (ShowcaseSettings.Current == null || !ShowcaseSettings.Current.ReducedMotion);

        void NoteExistingContactLight(uint actor, uint source, Vector3 at, bool passive)
        {
            // Mirrors CombatSparks.Hit's light gate, including its non-sculpture path.
            if (ContactLightsOn && !passive)
                _contactLight.ObserveHit(actor, _actors.VisibleBody(source) ? (uint?)source : null, at, Time.unscaledTime);
        }

        void OfferMeleeLight(uint actor, byte weapon, float aim)
        {
            if (!ContactLightsOn || !_actors.HasSculpture(actor) || !_actors.IsLiving(actor)) return;
            var w = (WeaponId)weapon;
            if (w != WeaponId.Sword && w != WeaponId.Axe && w != WeaponId.Shield && w != WeaponId.Fists) return;
            if (_actors.TrySoundContext(actor, out var held, out _, out var kind, out _) &&
                kind == ActorKind.Player && held != w) return;
            _contactLight.Release(actor, PigmentOf(actor), aim, weapon);
        }

        void OfferSignatureLight(uint actor, byte kind, bool passive)
        {
            if (!ContactLightsOn || passive || !_actors.HasSculpture(actor) || !_actors.IsLiving(actor)) return;
            if (CombatContactLight.Signature(kind)) _contactLight.Offer(actor, kind, -1);
        }

        void FlushContactLights()
        {
            if (!ContactLightsOn || _peekAtComposition) { _contactLight.Clear(); return; }
            // Leave headroom for persistent lamps, real hits and Wish lights.
            int headroom = AtmosphereQuality.EffectiveLocalLights - Mathf.Max(LocalLightField.Count,
                LocalLightField.Staged + LocalLightField.LiveFlashes);
            int budget = Mathf.Min(3, headroom - 1);
            budget = Mathf.Min(budget, LocalLightField.MaxFlashes - LocalLightField.LiveFlashes - 1);
            while (budget > 0 && _contactLight.Peek(out var next))
            {
                // Recheck the visible figure at flush, including an actor that
                // disappeared after the event. Never use an inferred source.
                if (!_actors.HasSculpture(next.Actor) || !_actors.IsLiving(next.Actor) ||
                    !_actors.TryPosition(next.Actor, out var at))
                { _contactLight.Skip(); continue; }
                if (next.Kind == 0 && _actors.TrySoundContext(next.Actor, out var held, out _, out var kind, out _) &&
                    kind == ActorKind.Player && (byte)held != next.Weapon)
                { _contactLight.Skip(); continue; }
                if (!_contactLight.TryTake(Time.unscaledTime, at, out var light)) continue;
                budget--;
                bool swing = light.Kind == 0;
                at += new Vector3(light.Reach.x, light.Reach.y, 0);
                Color col = ContactPigment(light.Kind, light.Pigment);
                if (swing)
                    LocalLightField.FlashWorld(at, .91f, 1.84f, col, .74f, .145f);
                else
                    LocalLightField.FlashWorld(at, .82f, 1.66f, col, .76f, .155f);
            }
            _contactLight.EndFrame();
        }

        static Color ContactPigment(byte kind, int faction)
        {
            if (kind == 0)
                return faction >= 0 && faction < 5
                    ? Color.Lerp((Color)ShowcasePalette.Faction(faction), Color.white, .16f)
                    : new Color(1f, .78f, .47f);
            // Match the status number's published pigment. Ability signatures
            // retain the Wish presenter's existing lights.
            uint rgb = Indicators.SigColour(kind);
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
        }
    }
}
