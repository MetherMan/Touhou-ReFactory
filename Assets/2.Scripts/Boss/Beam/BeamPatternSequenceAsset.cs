using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "BeamPatternSequence", menuName = "Touhou/Data/Beam Pattern Sequence")]
public sealed class BeamPatternSequenceAsset : ScriptableObject
{
    [SerializeField] private List<BeamPatternSlot> patterns = new List<BeamPatternSlot>();
    [SerializeField] private bool loopPatterns;

    public IReadOnlyList<BeamPatternSlot> Patterns => patterns;
    public bool LoopPatterns => loopPatterns;
}
