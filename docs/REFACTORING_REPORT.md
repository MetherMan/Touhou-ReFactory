# 리팩터링 결과 보고서

## 목표

플레이 가능한 프로토타입을 유지보수·확장·검증 가능한 포트폴리오 코드로 바꾸는 것이 목표였습니다. 단순히 클래스를 나누는 데 그치지 않고, 기존 구조에서 실제 비용과 버그가 생기는 지점을 찾고 Unity 실행 결과로 검증했습니다.

## Before → After

| 영역 | Before | After | 결과 |
|---|---|---|---|
| 탄막 수명 | 반복 Instantiate/Destroy | 공용 풀 + Prewarm | warm 구간 Instantiate 200 → 0 |
| 풀 재사용 | 과거 코루틴·물리 상태가 다음 사용에 잔존 가능 | SpawnVersion + `IPoolable` + 공통 상태 복원 | stale callback·상태 누수 차단 |
| 봄 대상 검색 | 태그 전체 검색 | CombatRegistry | 전역 검색 제거 |
| Wave | GameScene 내부 직렬화 데이터 | `GameWaveSequence.asset` | 17 Wave 에셋화 |
| Boss Pattern | Prefab 내부 배열 | Pattern Sequence 에셋 | 패턴 재사용·교체 가능 |
| 입력 | `Input.GetAxis/GetKey` | Input System 액션 | 장치 추상화·리바인딩 |
| UI 입력 | StandaloneInputModule | InputSystemUIInputModule | 새 입력 파이프라인 통일 |
| 테스트 | 수동 플레이 | EditMode 30 + PlayMode 7 | 규칙과 씬 통합 검증 |
| 성능 주장 | 추정 | Profiler raw/JSON/PNG | 재현 가능한 근거 |

## 1. 전투 오브젝트 풀링

`GameObjectPool`은 프리팹별 `Stack<PooledInstance>`를 관리합니다. 발사기는 예상 동시 사용량을 Prewarm하고, 전투 중에는 `Spawn/Despawn`만 호출합니다. 프리팹당 비활성 인스턴스는 최대 256개로 제한해 메모리 보존이 무한히 늘지 않게 했습니다.

풀 대상이 아닌 GameObject가 `Despawn`으로 들어오면 기존 `Destroy`로 안전하게 폴백합니다. 따라서 호출부를 단계적으로 전환할 수 있습니다.

`PooledInstance`는 최초 생성 시 원래 scale, Rigidbody2D/Rigidbody, TrailRenderer, `IPoolable` 구현을 캐시합니다. 활성화 전 공통 물리·Trail 상태를 초기화하고 `OnSpawnedFromPool`, 반환 전 `OnReturnedToPool`을 호출합니다. 비활성 Stack 중간에 외부 파괴된 항목도 전수 제거해 잘못된 pool count와 부족한 Prewarm을 막습니다.

`SpawnVersion`은 풀링에서 가장 위험한 상태 오염을 막습니다. 지연 반환이나 패턴 코루틴이 시작 시점의 버전을 저장하고, 재개 시 현재 버전과 다르면 즉시 중단합니다. 기존 `FlandreBeam`은 자동 반환을 `Start()`에서 한 번만 예약해 재사용 후 영구 활성화될 수 있었는데, 이를 `IPoolable.OnSpawnedFromPool()`로 옮겨 매 활성화마다 새 수명으로 예약하고 반환 시 취소하게 했습니다.

## 2. Wave/Pattern 데이터 완전 분리

런타임 컴포넌트가 데이터를 소유하지 않고 아래 ScriptableObject를 참조합니다.

- `WaveSequenceAsset` / `WaveData`
- `BossPatternSequenceAsset`
- `BeamPatternSequenceAsset`
- `BossMovingPatternAsset`

실제 에셋은 `Assets/Data/Waves`와 `Assets/Data/BossPatterns`에 있습니다. `GameScene`의 기존 17개 Wave 값과 formation 좌표를 `GameWaveSequence.asset`으로 이전했습니다. Boss/Beam/Moving Shooter Prefab도 각 Sequence/Configuration 에셋을 참조합니다.

이 구조는 기획 데이터 변경이 MonoBehaviour 코드나 Scene YAML 수정으로 번지는 것을 막고, 같은 패턴을 여러 보스가 재사용할 수 있게 합니다.

## 3. Input System과 리바인딩

Gameplay, UI, Dialogue 액션 맵을 `GameControls.inputactions` 하나로 관리합니다. `GameInput`은 액션 에셋 로드, enable/disable, binding override 저장/복원을 담당합니다.

`KeyRebindButton`은 액션 이름과 binding index를 받아 interactive rebinding을 시작합니다. 메인 메뉴에는 별도 프리팹 작업 없이 즉시 사용할 수 있는 `InputRebindOverlay`를 연결했고, F1 또는 화면 버튼으로 열어 이동·발사·봄·메뉴·대화 키를 변경하거나 초기화할 수 있습니다. 완료된 override JSON은 PlayerPrefs에 저장되므로 재실행 후에도 유지됩니다. PlayerController, PlayerShooting, DialogueManager, MenuManager, GameOverUI의 Legacy Input 호출을 모두 제거했습니다.

모든 씬의 EventSystem도 `InputSystemUIInputModule`로 교체해 게임플레이 입력과 UI 입력이 서로 다른 백엔드를 사용하지 않게 했습니다.

## 4. 테스트 전략

EditMode는 Unity Scene 없이 검증할 수 있는 계산과 수명 계약에 집중합니다.

- Power별 플레이어 탄 수와 배치
- Wave formation 좌표
- 순환 메뉴 선택
- CombatRegistry 등록/해제
- Pool 재사용, Prewarm, SpawnVersion
- scale/velocity/Trail 공통 복원과 `IPoolable` callback
- Stack 중간의 destroyed entry 정리와 Prewarm 보충

PlayMode는 프레임과 Scene이 필요한 통합 동작을 검증합니다.

- 프레임을 건넌 풀 반환/재사용
- 같은 Beam을 두 번 재사용해도 수명 종료 후 자동 반환
- 동일 패턴 Prewarm
- Profiler 산출물 생성
- GameScene과 외부 Wave 에셋 연결
- Input System 액션 로드
- MainMenu 키 리바인딩 화면 연결

최종 결과는 EditMode 30/30, PlayMode 7/7입니다.

## 5. 실측 결과

200발 동시 패턴을 30회 실행한 최종 Unity 측정에서 첫 burst 생성은 `6.092 → 0.883ms`, Spawn marker P95는 `1.247 → 1.002ms`, 신규 생성은 `200 → 0`이었습니다. cold/warm phase 사이에는 unload·GC와 Profiler logger 초기화를 측정 창 밖에서 완료했습니다. 전체 수치와 Editor 측정 한계는 [성능 문서](PERFORMANCE_OPTIMIZATION.md)에 기록했습니다.

## 6. 남은 리스크

- 원본 버전 Unity 2022.3.18f1 에디터가 현재 장비에 없어 실제 검증은 임시 복사본의 Unity 6000.3.7f1에서 수행했습니다.
- Editor Profiler 수치는 Player build보다 변동성이 크므로 최종 배포 성능 목표가 생기면 Development Player에서 다시 측정해야 합니다.
- 공개 저장소 전환 전 외부 에셋 라이선스 정리가 필요합니다.
