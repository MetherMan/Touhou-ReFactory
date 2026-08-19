using System.Collections.Generic;
using NUnit.Framework;

public class PlayerShotPatternTests
{
    private readonly List<ShotSpawn> shots = new List<ShotSpawn>();

    [TestCase(0, 1)]
    [TestCase(9, 1)]
    [TestCase(10, 2)]
    [TestCase(29, 2)]
    [TestCase(30, 3)]
    [TestCase(49, 3)]
    [TestCase(50, 5)]
    [TestCase(59, 5)]
    [TestCase(60, 6)]
    [TestCase(69, 6)]
    [TestCase(70, 7)]
    public void Build_ReturnsExpectedShotCountAtPowerBoundaries(int power, int expectedCount)
    {
        PlayerShotPattern.Build(power, 0.5f, 15f, shots);

        Assert.That(shots, Has.Count.EqualTo(expectedCount));
    }

    [Test]
    public void Build_HighPowerPatternIsSymmetrical()
    {
        PlayerShotPattern.Build(70, 0.5f, 15f, shots);

        Assert.That(shots[0].XOffset, Is.EqualTo(-shots[4].XOffset));
        Assert.That(shots[5].XOffset, Is.EqualTo(-shots[6].XOffset));
        Assert.That(shots[5].AngleOffset, Is.EqualTo(-shots[6].AngleOffset));
    }
}
