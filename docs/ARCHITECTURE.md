# 아키텍처 설명

## 전체 흐름

~~~mermaid
flowchart LR
    Input[키보드 입력] --> PC[PlayerController]
    Input --> PS[PlayerShooting]
    PS --> Pattern[PlayerShotPattern]
    Pattern --> PB[PlayerBullet]
    PB --> Contract[IEnemyDamageable]
    Contract --> Enemy[EnemyHealth]
    Contract --> Boss[Boss]

    PS -->|폭탄| Registry[CombatRegistry]
    Registry --> Contract
    Registry --> EnemyProjectile[FairyBullet / BeamBullet]

    Wave[WaveManager] --> Formation[WaveFormationCalculator]
    Formation --> Enemy

    PlayerHealth -->|LivesChanged 이벤트| UI[UIManager]
    Enemy -->|처치 점수| UI

    Scene[씬 전환] --> BGM[BGMManager]
    Actions[공격/피격 이벤트] --> SFX[SoundManager]
~~~

## 1. 전투 레지스트리

### 문제

기존 폭탄 로직은 적을 찾기 위해 한 번, 적 탄환을 지우기 위해 0.1초마다 GameObject.FindGameObjectsWithTag를 실행했습니다. 기본 폭탄 지속 시간이 3초이므로 한 번 사용할 때 최대 31회의 씬 전체 검색이 발생할 수 있었습니다.

탄막 게임은 활성 오브젝트 수가 많기 때문에 이 방식은 오브젝트 수가 늘수록 비용이 커집니다. 검색 결과 배열이 반복 생성되면 GC 부담도 생길 수 있습니다.

### 해결

EnemyHealth, Boss, FairyBullet, BeamBullet이 OnEnable에서 자신을 CombatRegistry에 등록하고 OnDisable에서 해제합니다. 폭탄은 이미 등록된 대상만 순회합니다.

레지스트리의 스냅샷 리스트도 재사용합니다. 처리 중 적이 죽거나 탄환이 파괴되어 원본 컬렉션이 변경되는 문제를 피하면서 반복적인 리스트 할당도 줄입니다.

### 복잡도 해석

레지스트리도 모든 활성 탄환을 처리해야 하므로 폭탄 한 번의 제거 자체는 O(N)입니다. 개선점은 씬의 모든 GameObject를 탐색하는 대신 **현재 필요한 전투 대상 N개만 순회**하고 태그 검색과 결과 배열 생성을 반복하지 않는다는 점입니다.

## 2. 피해 인터페이스

PlayerBullet이 EnemyHealth와 Boss를 각각 검사하던 코드를 IEnemyDamageable 계약 하나로 바꿨습니다.

- 플레이어 탄환은 대상이 일반 적인지 보스인지 알 필요가 없습니다.
- 새로운 적 타입은 인터페이스만 구현하면 기존 탄환 코드 수정 없이 피해를 받을 수 있습니다.
- 한 오브젝트에 두 체력 컴포넌트가 붙었을 때 피해가 중복 적용될 위험을 줄입니다.
- 테스트용 가짜 피해 대상을 만들 수 있습니다.

이는 의존성 역전의 작은 예입니다. 거대한 DI 프레임워크를 도입한 것이 아니라, 변하기 쉬운 구체 클래스 의존을 안정적인 계약으로 바꾼 것입니다.

## 3. 순수 로직과 MonoBehaviour 분리

다음 계산을 MonoBehaviour에서 분리했습니다.

- PlayerShotPattern: 파워별 탄환 위치와 각도
- WaveFormationCalculator: 가로/세로/V자/역V자/대각선 편대 좌표
- CyclicSelection: 메뉴 선택 인덱스 순환

순수 로직은 씬, 프리팹, 입력, 시간에 의존하지 않으므로 빠른 EditMode 테스트가 가능합니다. MonoBehaviour는 입력 수신과 오브젝트 생성에 집중하고 계산 규칙은 별도 클래스가 담당합니다.

## 4. 상태 변경 이벤트

기존 UI는 매 프레임 플레이어 목숨을 읽어 텍스트를 갱신했습니다. 이제 PlayerHealth.LivesChanged 이벤트가 실제 목숨 변경 시점에만 UI를 갱신합니다.

점수는 시간에 따라 계속 증가하고 화면상 보간도 필요하므로 여전히 매 프레임 갱신합니다. 이벤트가 항상 정답인 것이 아니라 **상태 변경 빈도와 표현 방식에 따라 선택**한 것입니다.

## 5. 오디오 책임 분리

- SoundManager: 짧은 SFX의 PlayOneShot 전담
- BGMManager: 씬 BGM, 보스 BGM, 볼륨과 페이드 전담

기존에는 두 매니저가 각각 BGM AudioSource와 페이드 코루틴을 가지고 있었습니다. 현재는 BGM 전환을 하나의 매니저로 모으고 새 전환이 시작되면 이전 페이드 코루틴을 중단하여 동시에 볼륨을 쓰는 경쟁을 방지합니다. 페이드 시간 0도 나눗셈 없이 즉시 전환됩니다.

## 6. Unity 생명주기와 직렬화

- 정적 레지스트리는 SubsystemRegistration에서 초기화하여 Domain Reload 설정과 관계없이 이전 플레이 세션의 참조가 남지 않게 했습니다.
- 싱글턴은 자신이 실제 Instance일 때만 정리합니다.
- 기존 프리팹의 ShootSound 필드는 private 필드로 바꾸면서 FormerlySerializedAs를 사용해 직렬화 값을 보존했습니다.
- 기존 MonoBehaviour 클래스명과 .meta GUID를 유지해 씬과 프리팹의 스크립트 연결을 보존했습니다.
- 필수 플레이어 컴포넌트는 RequireComponent로 명시했습니다.

## 7. 어셈블리 경계

TouhouRefactor.Runtime.asmdef와 EditMode 테스트 어셈블리를 추가했습니다. 테스트 코드는 플레이어 빌드에 포함되지 않고 런타임 코드와 테스트 코드의 컴파일 경계가 분명해집니다.
