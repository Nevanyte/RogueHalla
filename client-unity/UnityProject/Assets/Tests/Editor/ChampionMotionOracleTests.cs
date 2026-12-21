using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>Measure the equipped meshes and final displayed joints at the original cue times.</summary>
    public sealed class ChampionMotionOracleTests
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        static object Get(object o, string name) => o.GetType().GetField(name, Flags).GetValue(o);
        static object Call(object o, string name, params object[] args) => o.GetType().GetMethod(name, Flags).Invoke(o, args);
        void Set(string name, object value) => _actor.GetType().GetField(name, Flags).SetValue(_actor, value);
        T Property<T>(string name) => (T)_actor.GetType().GetProperty(name, Flags).GetValue(_actor);
        GameObject _scene;
        Transform _host;
        object _cache, _actor;
        WeaponId _weapon;
        List<WeaponShape> _original;
        BrushFighter Hero => (BrushFighter)Get(_actor, "_hero");
        const float Chest = 30f / 32;

        [SetUp] public void Begin()
        {
            _scene = new GameObject("A free joint during a committed stroke");
            _host = new GameObject("Observed position").transform;
            _host.SetParent(_scene.transform, false);
            var type = typeof(FieldRig).Assembly.GetType("Roguehalla.Client.SculptureCache");
            _cache = Activator.CreateInstance(type, new object[] { _scene.transform });
            _original = ((Dictionary<byte, WeaponShape>)typeof(WeaponShapes).GetField("Rows",
                BindingFlags.NonPublic | BindingFlags.Static).GetValue(null)).Values.ToList();
            WeaponShapes.Set(new[] { new WeaponShape { Weapon = (byte)WeaponId.Sword, Kind = 1,
                Reach = 112, HalfArc = Mathf.PI / 4 } });
        }

        [TearDown] public void End()
        {
            WeaponShapes.Set(_original);
            ((IDisposable)_cache).Dispose();
            Object.DestroyImmediate(_scene);
        }

        void Take(string name, WeaponId weapon, bool human = true)
        {
            if (_actor != null) Call(_cache, "Rest", _actor);
            _host.localPosition = Vector3.zero;
            _actor = Call(_cache, "Take", _host, name, human);
            _weapon = weapon;
            Call(_actor, "Reset");
            Set("BrushChest", Chest);
            Call(_actor, "Equip", (WeaponId?)weapon);
        }

        void Draw(float time, float heading, bool reduced = false)
        {
            Call(_actor, "Present", time, heading, (WeaponId?)_weapon, false, false, reduced, 2020,
                1f, 1f, Color.white, 1f, -1f, null);
        }

        void Cue(InkMove move, float now, float aim, float windup = 0)
            => Call(_actor, "Cue", move, aim, windup, now, false);

        // ChampionRig discards the CPU mesh on upload. Read the same indexed geometry,
        // including the pommel, then transform it by the actual visible fitting.
        [Serializable] sealed class Header { public int sections = 0; public string[] names = null; }
        static Vector3 Triple(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        static Vector3[] Sword(string name)
        {
            using var r = new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Sculpture/" + name).bytes));
            Assert.AreEqual(0x31304843, r.ReadUInt32());
            var header = JsonUtility.FromJson<Header>(Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32())));
            for (int i = 0; i < header.sections; i++)
            {
                string key = r.ReadString();
                int socket = r.ReadInt32();
                Triple(r);
                int n = r.ReadInt32(), triangles = r.ReadInt32();
                if (key == "Sword")
                {
                    var v = new Vector3[n];
                    for (int j = 0; j < n; j++) v[j] = Triple(r);
                    r.BaseStream.Position += n * 10;
                    var indices = new HashSet<ushort>();
                    for (int j = 0; j < triangles; j++) indices.Add(r.ReadUInt16());
                    return indices.Select(j => v[j]).ToArray();
                }
                r.BaseStream.Position += n * 22 + triangles * 2 + (socket < 0 ? n * 12 + header.names.Length * 64 : 0);
            }
            throw new InvalidDataException("Missing sword on " + name);
        }

        [TestCase("Eldra"), TestCase("Varr"), TestCase("Moss"), TestCase("Torven"), TestCase("Solvi")]
        public void TheEquippedSwordFitsAboveAndOnScreenAtRelease(string name)
        {
            var vertices = Sword(name);
            Assert.Greater(vertices.Length, 8);
            float outside = -1;
            for (int stroke = 0; stroke < 3; stroke++)
            for (int direction = 0; direction < 8; direction++)
            for (int sample = 0; sample < 3; sample++)
            {
                Take(name, WeaponId.Sword);
                Set("_next", stroke);
                float aim = direction * Mathf.PI / 4;
                float c = Mathf.Cos(aim), s = Mathf.Sin(aim);
                for (int i = -14; i <= 0; i++)
                {
                    float t = 1 + i / 30f;
                    if (sample == 1) _host.localPosition += new Vector3(s, c * ArenaView.GroundSquash) * .09f;
                    if (i == -6) Cue(InkMove.Sword, t, aim, .2f);
                    if (i == 0) Cue(InkMove.Sword, t, aim);
                    Draw(t, aim, sample == 2);
                }
                Assert.AreEqual(stroke, Property<int>("Ordinal"));
                Assert.AreEqual(aim, Property<float>("Heading"), .0001f);
                var face = (Transform)Get(_actor, "_face");
                var sword = Hero.equipment.Single(t => t && t.name == "Sword");
                Assert.True(sword.gameObject.activeSelf);
                foreach (var vertex in vertices)
                {
                    Vector3 world = sword.TransformPoint(vertex);
                    var p = face.InverseTransformPoint(world);
                    var d = world - _host.position;
                    float y = -d.y / ArenaView.GroundSquash + Chest;
                    float u = c * d.x + s * y, v = c * y - s * d.x;
                    outside = Mathf.Max(outside, (Mathf.Abs(p.x) - p.z) * .707107f);
                    outside = Mathf.Max(outside, (Mathf.Abs(v) - u) * .707107f);
                    outside = Mathf.Max(outside, Mathf.Sqrt(u * u + v * v) - 112f / 32);
                }
            }
            Assert.LessOrEqual(outside, .001f, "Maximum excess in scene units across the equipped sword");
        }

        [TestCase("Eldra"), TestCase("Varr"), TestCase("Moss"), TestCase("Torven"), TestCase("Solvi")]
        public void AQuietGuardLooksAroundWithoutSlidingOrShaking(string name)
        {
            Take(name, WeaponId.Fists);
            Draw(0, 0);
            var head = Hero.joints.Single(t => t.name == "Head");
            var foot = Hero.joints.Single(t => t.name == "Foot.L");
            Quaternion start = head.localRotation, prev = start;
            Vector3 anchor = foot.position;
            float range = 0, speed = 0, slide = 0;
            for (int i = 1; i <= 168; i++)
            {
                Draw(i / 30f, 0);
                range = Mathf.Max(range, Quaternion.Angle(start, head.localRotation));
                speed = Mathf.Max(speed, Quaternion.Angle(prev, head.localRotation));
                slide = Mathf.Max(slide, Vector3.Distance(anchor, foot.position));
                prev = head.localRotation;
            }
            Assert.Greater(range, 6f);
            Assert.Less(range, 24f);
            Assert.Less(speed, 4f);
            Assert.Less(slide, .035f);
            Draw(5.7f, 0, true);
            start = head.localRotation;
            for (int i = 1; i <= 112; i++) Draw(5.7f + i / 30f, 0, true);
            Assert.Less(Quaternion.Angle(start, head.localRotation), .1f);
            Draw(10f, 0);
            Assert.Less(Quaternion.Angle(start, head.localRotation), .3f);
        }

        [TestCase("Eldra", WeaponId.Fists, 4), TestCase("Varr", WeaponId.Fists, 4)]
        [TestCase("Moss", WeaponId.Fists, 4), TestCase("Torven", WeaponId.Fists, 4)]
        [TestCase("Solvi", WeaponId.Fists, 4), TestCase("Bailiff", WeaponId.Sword, 11)]
        [TestCase("Inquisitor", WeaponId.Sword, 13), TestCase("MiasmaWitch", WeaponId.Wand, 13)]
        [TestCase("PlagueRat", WeaponId.Bow, 17), TestCase("Bloatfly", WeaponId.Bow, 11)]
        public void AConfirmedHitCanReadDuringTheAttack(string name, WeaponId slot, int free)
        {
            const float aim = -.69f;
            bool human = slot == WeaponId.Fists;
            var stroke = (InkMove)((int)InkMove.Sword + (int)slot);
            (Quaternion joint, float frame, string pose, Vector3 grip) Read(bool hit, bool reduced)
            {
                Take(name, slot, human);
                for (int i = -16; i <= 4; i++)
                {
                    float t = 1 + i / 30f;
                    if (i == -11) Cue(stroke, t, aim, .55f);
                    if (i == 0) Cue(stroke, t, aim);
                    if (i == 1 && hit) Cue(InkMove.Hit, t, aim);
                    Draw(t, aim, reduced);
                }
                var joints = human ? Hero.joints : (Transform[])Get(_actor, "_joints");
                Assert.AreEqual(aim, Property<float>("Heading"), .0001f);
                return (joints[free].localRotation, (float)Get(_actor, "_paintFrame"), Property<string>("Pose"),
                    human ? Hero.right.position : joints[0].position);
            }
            var clean = Read(false, false);
            var struck = Read(true, false);
            Assert.AreEqual(clean.pose, struck.pose);
            Assert.AreEqual(clean.frame, struck.frame, .0001f);
            Assert.Less(Vector3.Distance(clean.grip, struck.grip), .0001f);
            Assert.Less(Quaternion.Angle(Read(false, true).joint, Read(true, true).joint), .1f);
            float turn = Quaternion.Angle(clean.joint, struck.joint);
            Assert.Greater(turn, 4f, "A whole hit would otherwise pass with only a flash");
            Assert.Less(turn, 21f);
        }
    }
}
