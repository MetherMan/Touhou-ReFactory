using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "BossPatternSequence", menuName = "Touhou/Data/Boss Bullet Pattern Sequence")]
public sealed class BossPatternSequenceAsset : ScriptableObject
{
    [SerializeField] private List<PatternSlot> patterns = new List<PatternSlot>();
    [SerializeField] private bool loopPatterns = true;
    [SerializeField, Min(1)] private int repeatCount = 10;

    public IReadOnlyList<PatternSlot> Patterns => patterns;
    public bool LoopPatterns => loopPatterns;
    public int RepeatCount => Mathf.Max(1, repeatCount);
}
