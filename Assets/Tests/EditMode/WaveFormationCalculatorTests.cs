using NUnit.Framework;
using UnityEngine;

public class WaveFormationCalculatorTests
{
    [Test]
    public void Create_HorizontalFormationIsCentered()
    {
        Vector3 center = new Vector3(3f, 4f, 0f);

        Vector3[] positions = WaveFormationCalculator.Create(
            center,
            FormationType.Horizontal,
            3,
            2f);

        Assert.That(positions[0], Is.EqualTo(new Vector3(1f, 4f, 0f)));
        Assert.That(positions[1], Is.EqualTo(center));
        Assert.That(positions[2], Is.EqualTo(new Vector3(5f, 4f, 0f)));
    }

    [Test]
    public void Create_ZeroCountReturnsEmptyArray()
    {
        Vector3[] positions = WaveFormationCalculator.Create(
            Vector3.zero,
            FormationType.VShape,
            0,
            1f);

        Assert.That(positions, Is.Empty);
    }
}
