using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "WaveSequence", menuName = "Touhou/Data/Wave Sequence")]
public sealed class WaveSequenceAsset : ScriptableObject
{
    [SerializeField] private List<WaveData> waves = new List<WaveData>();

    public IReadOnlyList<WaveData> Waves => waves;
}
