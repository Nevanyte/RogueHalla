using System;
using System.Linq;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;
using FieldView = Roguehalla.Client.ArenaView;

namespace Roguehalla.Client.Tests
{
    /// <summary>Inspect the active 3D pickup meshes after presenting actual quest rows.</summary>
    public sealed class SculptedDropStackOracleTests : ObservedField
    {
        const double X = 144, Y = 5028.499811992897;

        static WireQuestDrop Row(byte index, byte kind, double x = X, double y = Y) =>
            new WireQuestDrop { Index = index, Reward = kind, X = x, Y = y, Charges = 1, ReadyAt = 155550 };

        static QuestView Drops(params WireQuestDrop[] rows) => Read<QuestView>(new QuestsState
        {
            Available = true, View = new WireQuestView { Drops = rows }
        });

        void Present(params WireQuestDrop[] rows)
        {
            Feed("Quests", Drops(rows));
            Arena.PresentCollections(View);
        }

        void OnePoint(string model)
        {
            CollectionAssert.AreEquivalent(new[] { "Shadow", "Focus", model }, Names());
            var feet = FieldView.WorldPoint((float)X, (float)Y);
            var shadow = Find("Shadow");
            var focus = Find("Focus");
            var pickup = Find(model);
            Near(shadow.transform.position, feet);
            Near(focus.transform.position, feet);
            Near(pickup.transform.position, feet + .12f * Vector3.up);
            Near(shadow.transform.localScale, .79f * Vector3.one);
            Near(focus.transform.localScale, .77f * Vector3.one);
            Near(pickup.transform.localScale, Vector3.one);
            int order = 2000 + Mathf.RoundToInt((float)Y * .5f);
            Assert.AreEqual(order - 7, shadow.GetComponent<MeshRenderer>().sortingOrder);
            Assert.AreEqual(order - 2, focus.GetComponent<MeshRenderer>().sortingOrder);
            Assert.AreEqual(order, pickup.GetComponent<MeshRenderer>().sortingOrder);
            var pitch = Quaternion.Euler(-Mathf.Asin(FieldView.GroundSquash) * Mathf.Rad2Deg, 0, 0);
            Assert.Less(Quaternion.Angle(pitch * Quaternion.Euler(0, 180, 0), pickup.transform.rotation), .1f);
            Assert.AreEqual(new Vector4(1.13f, .31f, 1, 0), Ink(pickup));
            Assert.AreEqual(.75f, Ink(shadow).z);
        }

        [TestCase(21)]
        [TestCase(7)]
        [TestCase(12)]
        public void LostBrotherOffersOneParcelAndRestoresEitherRemainingSeal(int first)
        {
            Draw();
            var a = Row(0, (byte)first);
            var b = Row(1, 22);
            Present(a, b);
            OnePoint("QuestParcel");
            Present(b, a);
            OnePoint("QuestParcel");
            Assert.AreEqual(2, View.Quests.Drops.Count);
            Assert.AreEqual(1, View.Quests.Drops[0].Index);
            Assert.AreEqual(22, View.Quests.Drops[0].Reward);
            Assert.AreEqual(first, View.Quests.Drops[1].Reward);
            Assert.AreEqual(1, View.Quests.Drops[1].Charges);
            Assert.AreEqual(155550d, View.Quests.Drops[0].ReadyAt);
            Assert.AreEqual(X, View.Quests.Drops[0].X);
            Assert.AreEqual(Y, View.Quests.Drops[1].Y);
            Present(b);
            OnePoint("Seal22");
            Present(a, b);
            Present(a);
            OnePoint("Seal" + first);
            Present();
            Assert.IsEmpty(Figures());
        }

        [Test]
        public void OnlyExactPositionsGroupAndRepeatedKindsKeepTheirOwnSeal()
        {
            Draw();
            var a = Row(0, 7);
            var b = Row(1, 12, X + .0000001, Y);
            var c = Row(2, 22, X, Y + .0000001);
            Assert.AreEqual((float)a.X, (float)b.X);
            Assert.AreEqual((float)a.Y, (float)c.Y);
            var rows = new[] { a, b, Row(3, 7), c, Row(4, 7) };
            Present(rows);
            var separate = new[] { "Seal7", "Seal12", "Seal22", "Shadow", "Shadow", "Shadow", "Focus", "Focus", "Focus" };
            CollectionAssert.AreEquivalent(separate, Names());
            rows[2] = Row(3, 21);
            separate[0] = "QuestParcel";
            Present(rows);
            CollectionAssert.AreEquivalent(separate, Names());
            Array.Reverse(rows);
            Present(rows);
            CollectionAssert.AreEquivalent(separate, Names());
            Present(Row(0, 48), Row(1, 48));
            OnePoint("QuestParcel");
        }

        [Test]
        public void AStackCannotLeakThroughFogOrSurviveTheCameraLeaving()
        {
            Draw();
            var centre = FieldView.WorldPoint((float)X, (float)Y);
            Field("_hasFollow", true);
            Field("_camCenter", centre);
            Field("_camHalf", Vector2.one);
            var a = Row(0, 21);
            var b = Row(1, 22);
            var far = Row(2, 7, X + 640);
            Sight = false;
            Present(a, far, b);
            Assert.IsEmpty(Figures());
            Sight = true;
            Field("_camCenter", centre + Vector3.right * 20);
            Arena.PresentCollections(View);
            CollectionAssert.AreEquivalent(new[] { "Shadow", "Focus", "Seal7" }, Names());
            Field("_camCenter", centre);
            Arena.PresentCollections(View);
            OnePoint("QuestParcel");
            Sight = false;
            Arena.PresentCollections(View);
            Assert.IsEmpty(Figures());
            Sight = true;
            Present(b);
            OnePoint("Seal22");
            Arena.PresentCollections(null);
            Assert.IsEmpty(Figures());
        }

        // Leave the separate text pass out of the geometry budget and the 256-point stress case.
        static void ModelsOnly(Action measure)
        {
            bool previous = WorldLabelVisibility.Hidden;
            try
            {
                WorldLabelVisibility.Hidden = true;
                measure();
            }
            finally { WorldLabelVisibility.Hidden = previous; }
        }

        [Test]
        public void AllDeliveredIndicesFitAndTheLastCanChangeTheKind() => ModelsOnly(CheckCapacity);

        void CheckCapacity()
        {
            Draw();
            var rows = new WireQuestDrop[256];
            for (int i = 0; i < rows.Length; i++)
                rows[i] = Row((byte)i, (byte)(i % 26), X + 32 * (i % 16), Y + 32 * (i / 16));
            Present(rows);
            var visible = Figures();
            Assert.AreEqual(3 * rows.Length, visible.Length);
            var seals = visible.Where(f => f.sharedMesh.name.StartsWith("Seal", StringComparison.Ordinal))
                .ToDictionary(f => f.transform.position, f => f.sharedMesh.name);
            foreach (var d in rows)
                Assert.AreEqual("Seal" + d.Reward, seals[FieldView.WorldPoint((float)d.X, (float)d.Y) + Vector3.up * .12f]);
            for (int i = 0; i < rows.Length; i++) rows[i] = Row((byte)i, 12);
            rows[255] = Row(255, 22);
            Present(rows);
            OnePoint("QuestParcel");
            rows[255] = Row(255, 12);
            Present(rows);
            OnePoint("Seal12");
            Assert.AreEqual(256, View.Quests.Drops.Count);
        }

        long WarmCost(CollectionsView scene)
        {
            for (int i = 0; i < 12; i++) Arena.PresentCollections(scene);
            long best = long.MaxValue;
            for (int batch = 0; batch < 4; batch++)
            {
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 16; i++) Arena.PresentCollections(scene);
                best = Math.Min(best, GC.GetAllocatedBytesForCurrentThread() - before);
            }
            return best;
        }

        [Test]
        public void WarmRepeatedStacksAddNoAllocationToTheCollectionPass() => ModelsOnly(CheckAllocations);

        void CheckAllocations()
        {
            Draw();
            var empty = new CollectionsView();
            Assign(empty, "Quests", Drops());
            Feed("Quests", Drops(Row(0, 7), Row(1, 12, X + 64), Row(2, 22), Row(3, 12, X + 64)));
            long blank = WarmCost(empty);
            long occupied = WarmCost(View);
            TestContext.WriteLine($"Managed bytes for 16 warmed frames, empty {blank}, occupied {occupied}");
            Assert.LessOrEqual(occupied, blank);
            CollectionAssert.AreEquivalent(new[] { "Focus", "Shadow", "QuestParcel", "Focus", "Shadow", "Seal12" }, Names());
        }
    }
}
