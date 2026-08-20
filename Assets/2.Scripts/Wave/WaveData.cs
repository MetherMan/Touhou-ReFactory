using System;
using UnityEngine;

[Serializable]
public sealed class WaveData
{
    [Header("웨이브 시작 설정")]
    [Tooltip("이 웨이브를 시작할 시간 (초)")]
    public float startAfter;

    [Header("기본 설정")]
    public string waveName = "Wave 1";
    public float delayBeforeStart = 1f;

    [Header("스폰 설정")]
    public GameObject enemyPrefab;
    public bool useFormation;

    [Header("단일 스폰")]
    public int singleSpawnCount = 5;
    public float singleSpawnInterval = 0.5f;
    public Vector2 spawnAreaMin = new Vector2(-8, 6);
    public Vector2 spawnAreaMax = new Vector2(8, 8);

    [Header("편대 스폰")]
    public FormationType formationType;
    public int formationCount = 3;
    public float formationSpacing = 1.5f;
    public int formationRepeat = 1;
    public float formationRepeatDelay = 2f;
    [Tooltip("씬 Transform 참조 대신 월드 좌표를 저장해 에셋을 씬과 완전히 분리합니다.")]
    public Vector2[] formationSpawnPositions;

    [Header("웨이브 지속 시간")]
    public float waveDuration;

    [Header("보스 설정")]
    public bool isBossWave;
    public GameObject bossPrefab;

    [Header("기즈모 설정")]
    public Color gizmoColor = Color.yellow;
    public bool showGizmo = true;
}
