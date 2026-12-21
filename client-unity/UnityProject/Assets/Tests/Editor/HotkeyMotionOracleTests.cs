using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    /// <summary>Drive actual device reads, then observe the sent commands and their visible buttons.</summary>
    public sealed class HotkeyMotionOracleTests
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        static T Field<T>(object o, string key) => (T)o.GetType().GetField(key, Flags).GetValue(o);
        static object Call(object o, string key, params object[] a) => o.GetType().GetMethod(key, Flags).Invoke(o, a);

        UiInputRoutingEditModeTests _rig;
        MatchHud _hud;
        MatchClient _client;
        Session _session;
        object _transport;
        bool? _oldMotion;
        double _time;

        [SetUp] public void SetUp()
        {
            _oldMotion = UiMotion.ReducedOverride;
            _rig = new UiInputRoutingEditModeTests();
            _rig.SetUp();
            UiMotion.ReducedOverride = false;
            _client = Field<MatchClient>(_rig, "_client");
            _session = _client.Session;
            _hud = _client.Hud;
            _transport = Field<object>(_rig, "_transport");
            _time = 5000;
            _hud.HudLocalMs = () => _time;
        }

        [TearDown] public void TearDown()
        {
            try { _rig.TearDown(); }
            finally { UiMotion.ReducedOverride = _oldMotion; }
        }

        void Ready()
        {
            Call(_transport, "Deliver", new ServerMsg.Snapshot
            {
                Tick = 2, Phase = 1, ServerTimeOverrideMs = 51000,
                Me = new WireSelf
                {
                    Id = 3, X = 320, Y = 320, Hp = 100, MaxHp = 100, Status = 1,
                    Wish = new WireWishOwner { Ability = 3, MaxCharges = 1, Charges = 1, ReadyAt = 40000, RechargeMs = 10000 }
                }
            });
            var handle = new PickupHandle(5);
            Call(_transport, "Deliver", new ServerMsg.State
            {
                Tick = 2, Items = new StateItem[]
                {
                    new PropsState
                    {
                        Rows = new[] { new WireProp { Handle = handle, X = 310, Y = 310, Kind = PropKind.Ground, GroundWeapon = (byte)WeaponId.Axe } },
                        Focus = new WireFocus { Handle = handle }
                    },
                    new QuestsState { Available = true, View = new WireQuestView { Spells = new[]
                    {
                        new WireQuestSpell { Slot = 0, Reward = 3, Charges = 1 },
                        new WireQuestSpell { Slot = 1, Reward = 3, Charges = 1 }
                    } } }
                }
            });
            _session.Poll();
            Call(_hud, "LateUpdate");
            Call(_hud, "TickPlayerFlows");
            Call(_hud, "ClearPulses");
        }

        void Press(params Key[] keys)
        {
            var keyboard = Field<Keyboard>(_rig, "_keyboard");
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            InputSystem.Update();
            Assert.AreSame(Keyboard.current, keyboard);
            foreach (var key in keys) Assert.True(keyboard[key].wasPressedThisFrame);
            _hud.ReadUiInput();
            Call(_client, "ReadInput");
        }

        List<WireCommand> Flush()
        {
            _session.FlushInput();
            return (List<WireCommand>)Call(_transport, "TakeCommands");
        }

        Transform Potion => Field<Button>(_hud, "_potionButton").transform;
        Transform Slot(int index) => Field<Button[]>(_hud, "_slots")[index].transform;
        static bool Edge(Transform tile)
        {
            var edge = tile.Find("Sent command");
            return edge && edge.gameObject.activeInHierarchy && edge.GetComponent<Image>().enabled;
        }

        void Sample(int ms)
        {
            _time += ms;
            Call(_hud, "TickPulses");
        }

        void Check(params Transform[] tiles)
        {
            foreach (var tile in tiles) Assert.True(Edge(tile), tile.name + " must light at send");
            for (int i = 1; i <= 16; i++)
            {
                Sample(10);
                foreach (var tile in tiles)
                    Assert.AreEqual(Vector3.one, tile.localScale, tile.name + " moved at " + (i * 10) + " ms");
            }
            foreach (var tile in tiles) Assert.False(Edge(tile), tile.name + " must return to rest");
        }

        [TestCase(Key.E, CommandKind.UseConsumable)]
        [TestCase(Key.F, CommandKind.Pickup)]
        [TestCase(Key.Space, CommandKind.Swap)]
        public void DirectHotkeysLightTheEdgeAndKeepLabelsStill(Key key, CommandKind kind)
        {
            Ready();
            var tiles = key == Key.Space ? new[] { Slot(0), Slot(1) } :
                new[] { key == Key.E ? Potion : Field<Button>(_hud, "_pickup").transform };
            Press(key);
            foreach (var tile in tiles) Assert.False(Edge(tile), "no early feedback");
            var sent = Flush();
            Assert.AreEqual(kind, sent.Single().Kind);
            if (kind == CommandKind.Pickup) Assert.AreEqual(new PickupHandle(5), sent[0].PickupRef);
            Check(tiles);
        }

        [TestCase(Key.R, 0)]
        [TestCase(Key.LeftShift, 1)]
        [TestCase(Key.Q, 2)]
        public void ReadyCastsKeepChargesStill(Key key, int slot)
        {
            Ready();
            Call(_rig, "SetupCastCursor");
            var tile = slot == 0 ? Field<RectTransform>(_hud, "_wishTile") : Field<RectTransform[]>(_hud, "_questSlotTiles")[slot - 1];
            Press(key);
            Assert.False(Edge(tile));
            var cast = Flush().Single(c => c.Kind == CommandKind.Cast);
            Assert.AreEqual(slot, (int)cast.Slot.Value);
            Check(tile);
        }

        [Test]
        public void AClickBeforeTheKeysKeepsItsResponseAcrossSplitFrames()
        {
            for (int i = 0; i < 15; i++) _session.Input.Stop();
            Field<Button>(_hud, "_potionButton").onClick.Invoke();
            Press(Key.Space);
            var sent = Flush();
            Assert.AreEqual(17, sent.Count);
            Assert.True(sent.Take(15).All(c => c.Kind == CommandKind.Stop));
            Assert.AreEqual(CommandKind.UseConsumable, sent[15].Kind);
            Assert.AreEqual(CommandKind.Swap, sent[16].Kind);
            Sample(80);
            Assert.True(Edge(Potion) && Edge(Slot(0)) && Edge(Slot(1)));
            Assert.Greater(Potion.localScale.x, 1, "pointer feedback");
            Assert.AreEqual(Vector3.one, Slot(0).localScale);
            Assert.AreEqual(Vector3.one, Slot(1).localScale);
        }

        [Test]
        public void SourceIsPerCommandEvenWhenTwoCommandsHaveTheSameKind()
        {
            Press(Key.E);
            _session.Input.UseConsumable();
            var during = new List<int>();
            _session.CueSent += c => during.Add(Field<HudPulses>(_hud, "_pulses").Count);
            var sent = Flush();
            Assert.True(sent.Count == 2 && sent.All(c => c.Kind == CommandKind.UseConsumable));
            Assert.Zero(during[0], "first key stays still");
            Assert.True(Edge(Potion));
            Sample(1100);
            _session.Input.UseConsumable();
            Flush();
            Sample(80);
            Assert.Greater(Potion.localScale.x, 1, "a later unclassified command still responds");
        }

        [Test]
        public void AKeyDoesNotSuppressAnUnrelatedCommandInTheSameFrame()
        {
            Press(Key.E);
            _session.Input.Swap(1);
            var sent = Flush();
            Assert.AreEqual(CommandKind.UseConsumable, sent[0].Kind);
            Assert.AreEqual((byte)1, sent[1].Slot);
            Sample(80);
            Assert.Greater(Slot(1).localScale.x, 1);
            Assert.AreEqual(Vector3.one, Potion.localScale);
        }

        [Test]
        public void SixKeysCanShareOneFlush()
        {
            Ready();
            Call(_rig, "SetupCastCursor");
            Press(Key.E, Key.F, Key.LeftShift, Key.Q, Key.R, Key.Space);
            var commands = Flush().Where(c => c.Kind != CommandKind.Aim).ToArray();
            CollectionAssert.AreEqual(new[] { CommandKind.Cast, CommandKind.Swap, CommandKind.Cast,
                CommandKind.Cast, CommandKind.UseConsumable, CommandKind.Pickup }, commands.Select(c => c.Kind));
            Check(Potion, Slot(0), Slot(1), Field<Button>(_hud, "_pickup").transform,
                Field<RectTransform>(_hud, "_wishTile"), Field<RectTransform[]>(_hud, "_questSlotTiles")[0],
                Field<RectTransform[]>(_hud, "_questSlotTiles")[1]);
        }

        [Test]
        public void ClearingAPendingKeyLeavesAnUnrelatedCommandAlone()
        {
            Press(Key.E);
            Call(_session.Input, "ClearPending");
            Assert.AreEqual(0, Flush().Count);
            Assert.False(Edge(Potion));
            _session.Input.UseConsumable();
            Assert.AreEqual(CommandKind.UseConsumable, Flush().Single().Kind);
            Sample(80);
            Assert.True(Edge(Potion));
            Assert.Greater(Potion.localScale.x, 1);
        }

        [Test]
        public void AnEmptyCastDoesNotSuggestThatAnAbilityWasUsed()
        {
            Call(_rig, "SetupCastCursor");
            Press(Key.Q);
            Assert.AreEqual(1, Flush().Count(c => c.Kind == CommandKind.Cast));
            Sample(80);
            var tile = Field<RectTransform[]>(_hud, "_questSlotTiles")[1];
            Assert.IsFalse(Edge(tile));
            Assert.AreEqual(Vector3.one, tile.localScale);
        }

        [Test]
        public void ReducedMotionPreservesTheEdge()
        {
            UiMotion.ReducedOverride = true;
            Press(Key.E);
            Assert.AreEqual(CommandKind.UseConsumable, Flush().Single().Kind);
            Check(Potion);
        }
    }
}
