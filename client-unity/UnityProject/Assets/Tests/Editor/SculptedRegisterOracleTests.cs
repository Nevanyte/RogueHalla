// Distinct surfaces for the account totals, with no change to menu actions.
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedRegisterOracleTests
    {
        static Rect GlyphBounds(TMP_Text text, RectTransform space)
        {
            text.ForceMeshUpdate(true, true);
            bool any = false;
            float x = float.PositiveInfinity, y = x, X = float.NegativeInfinity, Y = X;
            for (int i = 0; i < text.textInfo.characterCount; i++)
            {
                var c = text.textInfo.characterInfo[i];
                if (!c.isVisible) continue;
                var a = space.InverseTransformPoint(text.transform.TransformPoint(c.bottomLeft));
                var b = space.InverseTransformPoint(text.transform.TransformPoint(c.topRight));
                x = Mathf.Min(x, a.x); y = Mathf.Min(y, a.y);
                X = Mathf.Max(X, b.x); Y = Mathf.Max(Y, b.y); any = true;
            }
            Assert.That(any, Is.True, text.name + " must render");
            return Rect.MinMaxRect(x, y, X, Y);
        }

        [TestCase(960, 600, 1.5f)]
        public void RecordReflowsWithoutChangingDataOrActions(int w, int h, float scale)
        {
            var flag = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.Static | BindingFlags.NonPublic);
            var previous = flag.GetValue(null);
            GameObject canvas = null, owner = null;
            try
            {
                flag.SetValue(null, true);
                canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                var menu = (RectTransform)new GameObject("Menu", typeof(RectTransform)).transform;
                menu.SetParent(canvas.transform, false);
                menu.anchorMin = Vector2.zero; menu.anchorMax = Vector2.one;
                menu.offsetMin = menu.offsetMax = Vector2.zero;
                owner = new GameObject("Launch");
                var view = owner.AddComponent<LaunchScreenView>();
                view.Build(menu);
                view.StageScaler.Apply(w, h, HudLayout.CanvasScalerFactor(w, h));
                const string detail = "Wins 421   ·   2,888 runs";
                view.SetRecord("58,719 GV", detail);
                MythicUi.ApplyTextScale(view.Stage, scale);
                typeof(LaunchScreenView).GetMethod("RefreshRecordFit")?.Invoke(view, new object[] { scale });
                Canvas.ForceUpdateCanvases();
                var card = view.Panel.Find("RecordCard");
                var caption = card.Find("RecordCaptionBox/RecordCaption").GetComponent<TMP_Text>();
                var balance = card.Find("RecordBalanceBox/RecordBalance").GetComponent<TMP_Text>();
                var body = card.Find("RecordDetailBox/RecordDetail").GetComponent<TMP_Text>();
                Assert.That(body.text, Is.EqualTo(detail));
                Assert.That(body.richText, Is.False);
                var bounds = caption.transform.parent.GetComponent<RectTransform>();
                var ledger = body.transform.parent.GetComponent<RectTransform>();
                var balanceBox = balance.transform.parent.GetComponent<RectTransform>();
                var words = new Vector3[4]; var figures = new Vector3[4]; var total = new Vector3[4];
                bounds.GetWorldCorners(words); ledger.GetWorldCorners(figures); balanceBox.GetWorldCorners(total);
                Assert.IsTrue(figures[2].y <= Mathf.Min(words[0].y, total[0].y) ||
                    figures[0].x >= Mathf.Max(words[2].x, total[2].x), "The record detail needs its own line or column");
                var a = GlyphBounds(caption, view.Panel);
                var b = GlyphBounds(balance, view.Panel);
                var c = GlyphBounds(body, view.Panel);
                Assert.That(a.Overlaps(b), Is.False, "caption / balance");
                Assert.That(a.Overlaps(c), Is.False, "caption / detail");
                Assert.That(b.Overlaps(c), Is.False, "balance / detail");
                const string accountDetail = "Lifetime 58,719\nRuns 2888 · Wins 421 · Kills 17309";
                view.SetRecord("58,719", accountDetail);
                body.GetComponent<MythicTextScale>().Refit();
                Assert.That(body.text, Is.EqualTo(accountDetail));
                Assert.That(GlyphBounds(caption, view.Panel).Overlaps(GlyphBounds(body, view.Panel)), Is.False);
                Assert.That(GlyphBounds(balance, view.Panel).Overlaps(GlyphBounds(body, view.Panel)), Is.False);
                Assert.That(view.Profile.interactable, Is.True);
                Assert.That(view.Play, Is.Not.Null);
                view.SetRecordEmpty("Choose a callsign, then start your run.");
                Assert.That(view.RecordText.text, Does.StartWith("Choose a callsign"));
            }
            finally
            {
                if (owner != null) Object.DestroyImmediate(owner);
                if (canvas != null) Object.DestroyImmediate(canvas);
                flag.SetValue(null, previous);
            }
        }
    }
}
