using UnityEngine;

/// <summary>
/// 웨이브 편대 좌표 계산을 MonoBehaviour에서 분리한 순수 계산기입니다.
/// </summary>
public static class WaveFormationCalculator
{
    public static Vector3[] Create(
        Vector3 center,
        FormationType type,
        int count,
        float spacing)
    {
        count = Mathf.Max(0, count);
        spacing = Mathf.Max(0f, spacing);

        var positions = new Vector3[count];
        for (int index = 0; index < count; index++)
        {
            float centeredIndex = index - (count - 1) / 2f;
            float offset = centeredIndex * spacing;

            switch (type)
            {
                case FormationType.Horizontal:
                    positions[index] = center + new Vector3(offset, 0f, 0f);
                    break;
                case FormationType.Vertical:
                    positions[index] = center + new Vector3(0f, offset, 0f);
                    break;
                case FormationType.VShape:
                    positions[index] = center + new Vector3(offset, -Mathf.Abs(offset) * 0.5f, 0f);
                    break;
                case FormationType.InvertedV:
                    positions[index] = center + new Vector3(offset, Mathf.Abs(offset) * 0.5f, 0f);
                    break;
                case FormationType.Diagonal:
                    positions[index] = center + new Vector3(offset, -offset * 0.5f, 0f);
                    break;
                default:
                    positions[index] = center;
                    break;
            }
        }

        return positions;
    }
}
