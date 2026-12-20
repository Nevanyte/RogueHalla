using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    /// <summary>A late packet for a stowed weapon must not take over the visible return pose.</summary>
    public sealed class SculptedHandoffOracleTests
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        const uint Id = 933;
        const float Aim = 1.17f;
        static object Field(object o, string name) => o.GetType().GetField(name, Flags).GetValue(o);
        static string Pose(object o) => (string)o.GetType().GetProperty("Pose", Flags).GetValue(o);
        static void Cue(SpriteActorPresenter actors, InkMove move, float prep) =>
            typeof(SpriteActorPresenter).GetMethod("SculptureCue", Flags)
                .Invoke(actors, new object[] { Id, move, Aim, prep, false });

        [TestCase(InkMove.Bow)]
        [TestCase(InkMove.Wand)]
        public void UnequippedCueDoesNotEraseVisibleCancelledReturn(InkMove stale)
        {
            float now=100;
            var previous=SpriteActorPresenter.FadeClock;
            var root=new GameObject("Handoff oracle");
            var actors=new SpriteActorPresenter(root.transform,null);
            try
            {
                actors.EnableSculpture();
                SpriteActorPresenter.FadeClock=()=>now;
                object Frame()
                {
                    actors.Begin();
                    actors.Present(Id,521,333,Aim,70,(FactionId)0,ActorStatus.Alive,
                        WeaponId.Sword,ActorKind.Player,null,0,0,true);
                    actors.End();
                    actors.StepFades();
                    return Field(((IDictionary)Field(actors,"_active"))[Id],"Figure");
                }
                object figure=Frame();
                Assert.That(figure,Is.Not.Null);
                Cue(actors,InkMove.Sword,.55f);
                now+=.17f; Frame();
                now+=.13f; Assert.That(Pose(Frame()),Does.StartWith("Sword"));
                actors.ConfirmedCue(Id,FxKind.Cancel);
                Assert.That(Pose(Frame()),Is.EqualTo("Cancel"));
                now+=.02f; Assert.That(Pose(Frame()),Is.EqualTo("Cancel"));
                float start=(float)Field(figure,"_heroReturnAt");
                Assert.That(start,Is.GreaterThanOrEqualTo(0));
                Cue(actors,stale,0);
                Assert.That((float)Field(figure,"_heroReturnAt"),Is.EqualTo(start),
                    "A rejected unequipped cue must leave the current return alone.");
                Assert.That(Field(figure,"_arm"),Is.Null);
                Assert.That((bool)Field(figure,"_released"),Is.False);
                Assert.That(Pose(Frame()),Is.EqualTo("Cancel"));
                now+=.35f;
                Assert.That(Pose(Frame()),Is.EqualTo("Idle"));
            }
            finally
            {
                SpriteActorPresenter.FadeClock=previous;
                actors.DisposeSculpture();
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void AcceptedEquippedCueStillSupersedesReturn()
        {
            float now=100;
            var previous=SpriteActorPresenter.FadeClock;
            var root=new GameObject("Accepted handoff oracle");
            var actors=new SpriteActorPresenter(root.transform,null);
            try
            {
                actors.EnableSculpture();
                SpriteActorPresenter.FadeClock=()=>now;
                object Frame()
                {
                    actors.Begin();
                    actors.Present(Id,521,333,Aim,70,(FactionId)0,ActorStatus.Alive,
                        WeaponId.Sword,ActorKind.Player,null,0,0,true);
                    actors.End(); actors.StepFades();
                    return Field(((IDictionary)Field(actors,"_active"))[Id],"Figure");
                }
                object figure=Frame();
                Cue(actors,InkMove.Sword,.55f);
                now+=.3f; Frame();
                actors.ConfirmedCue(Id,FxKind.Cancel);
                Assert.That(Pose(Frame()),Is.EqualTo("Cancel"));
                Cue(actors,InkMove.Sword,.55f);
                now+=.02f; Frame();
                Assert.That((float)Field(figure,"_heroReturnAt"),Is.LessThan(0));
                Assert.That(Pose(figure),Does.StartWith("Sword"));
                Assert.That((bool)Field(figure,"_released"),Is.False);
            }
            finally
            {
                SpriteActorPresenter.FadeClock=previous;
                actors.DisposeSculpture();
                Object.DestroyImmediate(root);
            }
        }
    }
}
