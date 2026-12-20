using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Client;
using Roguehalla.Net;
using Roguehalla.Net.Ui;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedSightlinesOracleTests
    {
        GameObject _root;
        bool _oldHidden;

        [SetUp]
        public void Setup()
        {
            _oldHidden = WorldLabelVisibility.Hidden;
            WorldLabelVisibility.Hidden = false;
            _root = new GameObject("Camp clearance oracle");
        }

        [TearDown]
        public void Cleanup()
        {
            WorldLabelVisibility.Hidden = _oldHidden;
            if (_root) Object.DestroyImmediate(_root);
        }

        static List<CampBadgeRow> Badge(double x, double y) =>
            new List<CampBadgeRow> { new CampBadgeRow { Index = 0, WorldX = x, WorldY = y,
                IconKey = "health", IconRgb = 0x8cf588, EliteIconKey = "ap", EliteIconRgb = 0xb39ddb } };

        static SpriteRenderer Plaque(GameObject root)
        {
            foreach (var r in root.GetComponentsInChildren<SpriteRenderer>(true))
                if (r.name == "Camp reward plaque" && r.gameObject.activeInHierarchy) return r;
            Assert.Fail("Expected an active camp reward plaque");
            return null;
        }

        [Test]
        public void RewardPlaqueClearsTheVisibleFigureEvenBelowItsHeadBand()
        {
            var actors = new SpriteActorPresenter(_root.transform, Resources.Load<ShowcaseCatalog>("Showcase/Catalog"));
            try
            {
                actors.EnableSculpture();
                actors.Begin();
                actors.Present(1, 640, 640, 0, 100, FactionId.Frost, ActorStatus.Alive,
                    WeaponId.Fists, ActorKind.Player, null, 0, 0, true);
                actors.PresentIndicators(1, 0, false, WeaponId.Fists, false);
                actors.End(0);
                var camp = new CampRespawnLabels(_root.transform);
                // The fallback lets this compile and fail behaviorally before the candidate.
                var method = typeof(SpriteActorPresenter).GetMethod("FighterCampRects", BindingFlags.Public | BindingFlags.Instance);
                camp.HeaderRectSource = method == null ? (Action<List<Rect>>)actors.FighterHeaderRects :
                    (Action<List<Rect>>)Delegate.CreateDelegate(typeof(Action<List<Rect>>), actors, method);
                camp.Draw(new List<CampWorldLabel>(), new List<CampWardRow>(), Badge(640, 696));
                float footY = ArenaView.WorldPoint(640, 640).y;
                Assert.That(Plaque(_root).bounds.min.y, Is.GreaterThanOrEqualTo(footY + .4f),
                    "A camp badge behind the head band must still clear the body.");
            }
            finally { actors.DisposeSculpture(); }
        }

        [Test]
        public void ANewObstacleClearsTheBadgeOnTheFirstFrame()
        {
            var at = ArenaView.WorldPoint(640, 640);
            var camp = new CampRespawnLabels(_root.transform);
            bool occupied = false;
            camp.HeaderRectSource = list =>
            {
                if (occupied) list.Add(new Rect(at.x - 1, at.y - .5f, 2, 2));
            };
            var rows = Badge(640, 684);
            var labels = new List<CampWorldLabel>();
            var wards = new List<CampWardRow>();
            camp.Draw(labels, wards, rows);
            occupied = true;
            camp.Draw(labels, wards, rows, 1f / 60f);
            Assert.That(Plaque(_root).bounds.min.y, Is.GreaterThanOrEqualTo(at.y + 1.5f),
                "A slow rise must not paint through a newly arrived fighter.");
        }
    }
}
