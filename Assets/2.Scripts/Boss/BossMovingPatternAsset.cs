using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class MoveAndShootData
{
    public Vector2 targetPosition;
    public float moveSpeed = 3f;
    public float arrivalThreshold = 0.1f;
    public int shotsAtThisPosition = 2;
    public float shotInterval = 0.5f;
    public PatternDataManager patternData;
}

[CreateAssetMenu(fileName = "BossMovingPattern", menuName = "Touhou/Data/Boss Moving Pattern")]
public sealed class BossMovingPatternAsset : ScriptableObject
{
    [Header("이동/발사 시퀀스")]
    public List<MoveAndShootData> moveShootSequence = new List<MoveAndShootData>();
    public bool loopSequence = true;

    [Header("랜덤 이동 모드")]
    public bool useRandomMovement;
    public Vector2 moveAreaMin = new Vector2(-6, 2);
    public Vector2 moveAreaMax = new Vector2(6, 6);
    public int randomShotsPerPosition = 2;
    public float randomShotInterval = 0.5f;
    public PatternDataManager randomPatternData;

    [Header("기본 원형 패턴")]
    public GameObject bulletPrefab;
    public int bulletsPerShot = 12;
    public float bulletSpeed = 5f;
    public float spawnOffset = 1.5f;
    public float freezeTime = 0.2f;
}
