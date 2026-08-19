using System.Collections.Generic;

public readonly struct ShotSpawn
{
    public ShotSpawn(float xOffset, float angleOffset)
    {
        XOffset = xOffset;
        AngleOffset = angleOffset;
    }

    public float XOffset { get; }
    public float AngleOffset { get; }
}

/// <summary>
/// 파워 수치에 따른 플레이어 탄환 배치를 계산하는 순수 로직입니다.
/// Unity 오브젝트 생성과 분리되어 경계값을 EditMode 테스트로 검증할 수 있습니다.
/// </summary>
public static class PlayerShotPattern
{
    public static void Build(int power, float spacing, float diagonalAngle, List<ShotSpawn> output)
    {
        output.Clear();

        if (power < 10)
        {
            Add(output, 0f, 0f);
        }
        else if (power < 30)
        {
            Add(output, -spacing / 2f, 0f);
            Add(output, spacing / 2f, 0f);
        }
        else if (power < 50)
        {
            Add(output, -spacing, 0f);
            Add(output, 0f, 0f);
            Add(output, spacing, 0f);
        }
        else if (power < 60)
        {
            AddStraightLine(output, spacing, 1);
            Add(output, -spacing * 2f, diagonalAngle);
            Add(output, spacing * 2f, -diagonalAngle);
        }
        else if (power < 70)
        {
            Add(output, -spacing * 1.5f, 0f);
            Add(output, -spacing / 2f, 0f);
            Add(output, spacing / 2f, 0f);
            Add(output, spacing * 1.5f, 0f);
            Add(output, -spacing * 2.5f, diagonalAngle);
            Add(output, spacing * 2.5f, -diagonalAngle);
        }
        else
        {
            AddStraightLine(output, spacing, 2);
            Add(output, -spacing * 3f, diagonalAngle);
            Add(output, spacing * 3f, -diagonalAngle);
        }
    }

    private static void AddStraightLine(List<ShotSpawn> output, float spacing, int radius)
    {
        for (int index = -radius; index <= radius; index++)
        {
            Add(output, spacing * index, 0f);
        }
    }

    private static void Add(List<ShotSpawn> output, float xOffset, float angleOffset)
    {
        output.Add(new ShotSpawn(xOffset, angleOffset));
    }
}
