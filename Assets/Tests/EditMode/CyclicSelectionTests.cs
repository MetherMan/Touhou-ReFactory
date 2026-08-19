using NUnit.Framework;

public class CyclicSelectionTests
{
    [TestCase(0, -1, 2, 1)]
    [TestCase(1, 1, 2, 0)]
    [TestCase(0, 1, 3, 1)]
    [TestCase(2, 1, 3, 0)]
    public void Move_WrapsAround(int current, int delta, int count, int expected)
    {
        Assert.That(CyclicSelection.Move(current, delta, count), Is.EqualTo(expected));
    }
}
