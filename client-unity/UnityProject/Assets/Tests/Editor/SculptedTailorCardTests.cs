using NUnit.Framework;
using Roguehalla.Client;

public sealed class SculptedTailorCardTests
{
    [TestCase(false, false, false, 0)]
    [TestCase(true, false, false, 1)]
    [TestCase(true, true, false, 2)]
    [TestCase(true, true, true, 3)]
    [TestCase(true, false, true, 1)]
    public void MarkUsesOnlyKnownOwnership(bool known, bool owned, bool equipped, int expected)
    {
        Assert.That(WardrobeCardInk.Mark(known, owned, equipped), Is.EqualTo(expected));
    }
}
