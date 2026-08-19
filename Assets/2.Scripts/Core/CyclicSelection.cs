using System;

public static class CyclicSelection
{
    public static int Move(int currentIndex, int delta, int itemCount)
    {
        if (itemCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(itemCount), "선택 항목은 하나 이상이어야 합니다.");
        }

        int normalized = currentIndex % itemCount;
        if (normalized < 0)
        {
            normalized += itemCount;
        }

        int next = (normalized + delta) % itemCount;
        return next < 0 ? next + itemCount : next;
    }
}
