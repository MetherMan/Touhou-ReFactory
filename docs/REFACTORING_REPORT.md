# 리팩터링 결과 보고서

## 목표

기존 Unity 2D 탄막 슈팅의 플레이 경험과 프리팹 연결을 유지하면서 성능, 결합도, 런타임 안전성, 테스트 가능성을 개선했습니다. 지원 대상인 111퍼센트 슈퍼드리머 게임 클라이언트 인턴 공고가 Unity 경험과 피드백 수용, 게임 제작 열정을 강조한다는 점을 고려해 게임플레이 코드의 실제 문제 해결 과정을 중심으로 정리했습니다.

공고: https://linkareer.com/activity/342645

## 결과 요약

| 영역 | 변경 전 | 변경 후 | 구체적 이득 |
|---|---|---|---|
| 폭탄 대상 탐색 | 태그로 씬 전체 검색 | 활성 전투 대상 레지스트리 | 폭탄 1회당 최대 31회의 씬 전체 검색 제거 |
| 피해 처리 | 탄환이 EnemyHealth와 Boss를 직접 구분 | IEnemyDamageable 계약 | 새 적 타입 추가 시 탄환 수정 불필요, 중복 피해 위험 감소 |
| 보스 페이즈 | 매 프레임 Player 태그 검색과 GetComponent | 초기화 때 PlayerHealth 캐시 | 프레임 반복 검색 제거 |
| 카메라 참조 | 투사체/적 이동 중 Camera.main 반복 조회 | Awake/Start에서 캐시 | 핫 패스의 태그 기반 카메라 조회 제거 |
| 플레이어 사격 | 파워 구간별 SpawnBullet 호출 나열 | PlayerShotPattern 계산기 | 경계값 테스트 가능, 규칙 수정 지점 단일화 |
| 편대 생성 | WaveManager 내부 switch 계산 | WaveFormationCalculator | 좌표 계산 독립 테스트, WaveManager 책임 축소 |
| UI 목숨 표시 | Update에서 매 프레임 폴링 | LivesChanged 이벤트 | 실제 변경 시에만 UI 갱신 |
| 오디오 | SoundManager/BGMManager 모두 BGM 처리 | SFX/BGM 책임 분리 | AudioSource 중복과 페이드 코루틴 경쟁 방지 |
| 대화 입력 | 타이핑 중 완료 분기가 실행 불가능 | 입력 조건 순서 수정 | 타이핑 중 Space로 즉시 문장 완성 가능 |
| 보스 피해 | 리스폰 판정보다 HP 감소가 먼저 실행 | 무적 판정 후 피해 계산 | HP 0 뒤 사망 처리가 누락될 수 있던 버그 방지 |
| 드롭/싱글턴 | 중복 사망과 null 프리팹 위험 | 사망 가드, null-safe Spawn | 중복 점수·드롭 및 Instantiate(null) 방지 |
| 검증 | 자동 테스트 없음 | EditMode 19개 케이스 | 파워 경계, 편대, 메뉴 순환, 레지스트리 회귀 검증 |

## 상세 변경

### 1. CombatRegistry 도입

대상 파일:

- Assets/2.Scripts/Core/CombatRegistry.cs
- Assets/2.Scripts/Fairy,Bullet/FairyBullet.cs
- Assets/2.Scripts/Boss/Beam/BeamBullet.cs
- Assets/2.Scripts/Fairy,Bullet/EnemyHealth.cs
- Assets/2.Scripts/Boss/BossHP/Boss.cs
- Assets/2.Scripts/Player/PlayerShooting.cs

폭탄의 적 공격과 탄환 제거가 등록된 활성 대상만 처리하도록 바꿨습니다. 제거 애니메이션이 있는 탄환은 먼저 레지스트리에서 제외해 0.1초마다 같은 탄환에 트리거가 반복 적용되던 문제도 막았습니다.

### 2. 게임플레이 규칙 분리와 테스트

파워별 탄환 배치, 웨이브 편대 좌표, 메뉴 선택 순환을 별도 계산기로 옮겼습니다. 이 로직은 Unity 씬을 띄우지 않고 EditMode에서 검증할 수 있습니다.

- 프로덕션 C# 파일: 51개
- 테스트 C# 파일: 4개
- NUnit 실행 케이스: 19개
- 코드에 남은 FindGameObjectsWithTag / FindGameObjectWithTag / GameObject.Find: 0개

### 3. 이벤트 기반 UI

PlayerHealth가 목숨 변경 이벤트를 발행하고 UIManager가 구독합니다. UIManager.OnDestroy에서 구독을 해제해 파괴된 UI를 이벤트가 계속 참조하지 않도록 했습니다.

기존 UIManager.OnDestroy는 어떤 이유로 씬이 바뀌어도 최종 점수를 덮어썼습니다. 이를 제거하고 게임오버 흐름에서만 SaveFinalScore를 명시적으로 호출하도록 바꿨습니다.

### 4. 런타임 버그 수정

- 대화 타이핑 중 canAdvance가 false라 문장 즉시 완성 코드가 도달 불가능하던 조건 수정
- 대사 속도가 0일 때 나눗셈 문제가 생기지 않도록 최소 속도 보정
- 보스 리스폰 무적 판정을 실제 HP 차감 전에 수행
- 적과 보스에 중복 사망 가드 추가
- BGM 페이드 시간이 0일 때 즉시 전환
- 새로운 BGM 전환 시 이전 전환 코루틴 취소
- 메뉴 참조가 잘못됐을 때 Update가 계속 실행되지 않도록 초기화 상태 가드
- 드롭 프리팹이 비어 있을 때 생성 시도 방지
- 카메라가 없는 테스트/전환 프레임에서 탄환 경계 검사 null 예외 방지

### 5. Unity 직렬화 호환성

씬과 프리팹은 MonoScript의 .meta GUID를 사용해 연결됩니다. 기존 컴포넌트 클래스명과 원본 .meta를 유지했습니다. 공개 필드 ShootSound를 캡슐화할 때는 FormerlySerializedAs("ShootSound")를 사용해 기존 프리팹 값을 유지했습니다.

## 검증 결과

완료된 자동/정적 검증:

- 전체 C# 파일 Roslyn 구문 검사: 구문 오류 없음
- Unity 비의존 순수 로직 16개 경계 케이스 별도 실행: 통과
- 모든 .asmdef JSON 파싱: 정상
- 전체 Assets의 .meta 쌍 검사: 누락 없음
- 전체 .meta GUID 중복 검사: 중복 없음
- 씬 전체 검색 API 정적 검사: 0건
- Build Settings의 MainMenu, GameScene, GameOver, GameClear 등록 확인

현재 작업 환경에는 Unity Editor 실행 파일이 없어 다음 검증은 로컬 Unity에서 수행해야 합니다.

1. Unity 2022.3.18f1로 프로젝트 열기
2. Console 컴파일 오류 0건 확인
3. Test Runner의 EditMode 테스트 19개 실행
4. MainMenu → GameScene → GameOver/Retry/MainMenu 흐름 확인
5. 보스 등장, 페이즈 전환, 사망 후 GameClear 확인
6. 폭탄 사용 중 일반탄·빔탄 제거와 적/보스 피해 확인
7. Profiler에서 폭탄 전후 CPU와 GC Alloc 비교

정적 검사는 통과했지만 Unity 컴파일·플레이모드 실행을 했다고 과장해서 말하면 안 됩니다. 포트폴리오에는 위 수동 검증을 실제로 수행한 뒤 결과 스크린샷을 추가하는 것이 좋습니다.

## 의도적으로 하지 않은 변경

### 오브젝트 풀링

탄막 게임에서 가장 큰 다음 단계는 투사체 풀링입니다. 그러나 현재 모든 탄환이 Destroy, OnDisable, 애니메이션 지연 파괴를 서로 다르게 사용합니다. 검증 없이 전면 풀링을 적용하면 초기화 누락과 유령 탄환 버그가 생길 가능성이 높아 이번 범위에서는 레지스트리와 생명주기 정리까지만 진행했습니다.

다음 단계에서는 공통 IPoolableProjectile 계약, OnSpawn/OnDespawn 초기화, 프리팹별 풀 용량, Profiler 전후 수치를 함께 설계해야 합니다.

### 대규모 폴더/클래스명 변경

6.Asseet, MachineGUn 같은 오탈자가 있지만 Unity 외부에서 대규모 이동·이름 변경을 하면 메타 파일 누락과 프리팹 연결 손상 위험이 있습니다. Unity Editor 안에서 별도 커밋으로 이동하고 씬 회귀 테스트를 하는 것이 안전합니다.

## 남은 우선순위

1. **★★★★★ Unity에서 컴파일·플레이모드·Profiler 검증**
2. **★★★★★ 투사체 오브젝트 풀링 + 전후 성능 수치**
3. **★★★★☆ Wave/Pattern 데이터를 ScriptableObject 에셋으로 완전 분리**
4. **★★★★☆ Input System 도입과 키 리바인딩**
5. **★★★★☆ PlayMode 통합 테스트**
6. **★★★☆☆ AudioMixer 기반 BGM/SFX 볼륨 저장**
7. **★★★☆☆ CI에서 Unity Test Runner 자동화**
8. **★★★☆☆ 에셋 라이선스 정리와 공개용 리소스 교체**
