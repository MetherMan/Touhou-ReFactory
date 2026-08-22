# 아키텍처

## 런타임 흐름

```mermaid
flowchart LR
    Input[Input System Actions] --> Player[Player / UI / Dialogue]
    WaveAsset[WaveSequenceAsset] --> WaveManager
    PatternAsset[Boss Pattern Assets] --> BossControllers
    WaveManager --> Shooters
    BossControllers --> Shooters
    Player --> Shooters
    Shooters -->|Prewarm / Spawn| Pool[GameObjectPool]
    Pool --> Active[Projectile / Effect]
    Active -->|Despawn| Pool
    Active --> Registry[CombatRegistry]
    Registry --> Bomb[Bomb / Global combat actions]
```

## 책임 경계

| 계층 | 책임 |
|---|---|
| Input | 액션 맵, 현재 입력 값, override 저장, rebinding |
| Data | Wave/Pattern 값과 실행 순서 |
| Controller | 데이터 순회, 타이밍, 상태 전이 |
| Calculator | 탄 배치, formation, 메뉴 index 같은 순수 계산 |
| Pool | 생성, 재사용, 상태 복원, 반환, 통계, 버전 검증 |
| Registry | 현재 활성 전투 객체의 등록과 snapshot 순회 |
| View/UI | 이벤트 구독과 표시 |

## ScriptableObject 데이터

```text
Assets/Data/
├─ Waves/
│  └─ GameWaveSequence.asset
└─ BossPatterns/
   ├─ ScarletSpiralSequence.asset
   ├─ AlternatingSpiralSequence.asset
   ├─ LeftBeamSequence.asset
   ├─ RightBeamSequence.asset
   └─ RandomMovingBulletPattern.asset
```

Controller는 인스펙터에 인라인 배열을 가지지 않습니다. WaveManager는 `WaveSequenceAsset`, 각 Boss controller는 대응하는 Pattern asset만 참조합니다.

## Input 액션 맵

| Map | Actions |
|---|---|
| Gameplay | Move, Fire, Bomb |
| UI | Navigate, Submit, Cancel, Retry |
| Dialogue | Advance, Skip |

`GameInput`이 Resources의 액션 에셋을 복제해 런타임 인스턴스로 사용합니다. 이 방식은 원본 에셋을 변경하지 않으면서 binding override를 적용할 수 있습니다.

`MenuManager`는 `InputRebindOverlay`를 보장해 메인 메뉴의 F1 또는 `Key Settings` 버튼에서 실제 리바인딩 UI에 접근하게 합니다. 화면이 열린 동안 메뉴 선택 입력은 잠가 키 입력이 메뉴 실행으로 중복 처리되지 않게 했습니다.

## 풀 생명주기

```mermaid
stateDiagram-v2
    [*] --> Prepared: Prewarm
    Prepared --> Active: Spawn / reset state / version++ / OnSpawnedFromPool
    Active --> Prepared: OnReturnedToPool / reset state / Despawn
    Active --> Active: stale callback ignored
    Prepared --> Destroyed: capacity exceeded / cleanup
```

`PooledInstance`는 최초 생성 시 원래 local scale과 Rigidbody/Trail 참조, `IPoolable` 구현 컴포넌트를 캐시합니다. Spawn/Despawn마다 Transform scale, 2D·3D velocity와 angular velocity, Trail을 공통 복원하고 `IPoolable` callback을 호출합니다. 각 탄의 `OnEnable/OnDisable`은 Registry와 고유 이동 상태를 담당합니다.

비활성 Stack은 top뿐 아니라 중간에 파괴된 Unity fake-null 항목도 전수 정리합니다. 따라서 외부 파괴가 섞여도 `GetInactiveCount`와 Prewarm 목표 수량이 실제 살아 있는 인스턴스 수와 일치합니다. 지연 작업은 `PooledObjectHandle`이 보관한 SpawnVersion이 현재와 일치할 때만 반환할 수 있습니다.

## 테스트 어셈블리

- `TouhouRefactor.Runtime`: 게임 런타임 코드
- EditMode test assembly: 순수 계산과 계약
- `TouhouRefactor.Tests.PlayMode`: Scene, 프레임, Input, Profiler 통합

런타임과 테스트 어셈블리를 분리해 테스트 코드가 Player build에 포함되지 않도록 했습니다.
