# 기술 포트폴리오 설명 가이드

## 한 문단 요약

기능 구현 중심의 Unity 2D 탄막 슈팅을 다시 분석해 반복 생성, 전역 검색, 인라인 전투 데이터, Legacy Input 의존성을 제거했습니다. 프리팹별 오브젝트 풀과 Prewarm, `IPoolable` 상태 복원 계약, SpawnVersion 기반 재사용 안전장치, ScriptableObject Wave/Pattern 에셋, Input System 및 메인 메뉴 런타임 리바인딩을 적용했습니다. 결과는 EditMode 30개와 PlayMode 통합 테스트 7개로 검증했고, 동일 200발 패턴의 예열 전·후 Profiler raw/JSON/PNG를 남겼습니다.

## 면접에서 강조할 의사결정

### 왜 모든 객체를 풀링하지 않았나

풀링은 생성 비용을 줄이지만 상태 초기화 계약을 늘립니다. 투사체와 이펙트처럼 생성 빈도가 높고 상태가 단순한 객체만 풀링했습니다. Boss와 Wave 적은 체력, 페이즈, 이동 코루틴, UI 연결까지 복원해야 하므로 일반 생명주기가 더 안전했습니다.

### 왜 SpawnVersion이 필요한가

Unity의 비활성 GameObject는 null이 아닙니다. 과거 지연 코루틴이 살아 있는 동안 같은 인스턴스가 새 투사체로 재사용될 수 있습니다. 따라서 null 검사 대신 “이 작업이 시작된 활성화 세대와 현재 세대가 같은가”를 검증했습니다.

### `IPoolable`을 왜 별도로 만들었나

`OnEnable/OnDisable`만으로도 재사용은 가능하지만, 일반 활성화와 pool의 spawn/return 의도가 섞입니다. Pool이 Transform·Physics·Trail 같은 공통 상태를 먼저 복원하고, 각 컴포넌트가 `IPoolable`로 고유 코루틴과 상태를 정리하도록 계약을 분리했습니다. 이 과정에서 `Start()`에서 한 번만 수명을 예약하던 Beam의 재사용 버그도 발견해 수정했습니다.

### 파괴된 pool 항목은 왜 Stack 전체를 검사하나

Unity 객체는 외부에서 파괴되면 C# 참조가 남아도 fake-null이 됩니다. Stack top만 정리하면 중간의 파괴된 항목이 count에 포함되어 Prewarm이 필요한 수량을 덜 만들 수 있습니다. 수량 조회와 Prewarm/반환 시 전체 Stack을 정리하고 살아 있는 순서를 보존했습니다.

### 왜 ScriptableObject로 분리했나

Wave와 Boss Pattern은 실행 로직보다 변경 빈도가 높은 기획 데이터입니다. Scene/Prefab 인라인 배열은 재사용과 diff 검토가 어렵습니다. Controller는 순회와 상태 전이만 맡고, 실제 값은 독립 에셋으로 이동해 코드 수정 없이 패턴을 교체할 수 있게 했습니다.

### 왜 Input System인가

Legacy Input은 키가 코드에 흩어지고 런타임 리바인딩이 어렵습니다. Gameplay/UI/Dialogue 액션 맵을 하나의 에셋으로 통합하고, UI EventSystem도 같은 입력 백엔드로 바꿨습니다. override는 PlayerPrefs에 저장됩니다.

### Profiler 수치를 어떻게 해석했나

Editor 전체 Main Thread 수치는 Profiler binary logger 같은 외부 노이즈가 있으므로 평균 하나만으로 성공을 선언하지 않았습니다. 풀 내부 Instantiate/Reused 카운터, 전용 SpawnBurst marker의 평균·P95, Main Thread P95, GC와 원본 raw를 함께 봤습니다. 결과를 Player build의 보장으로 과장하지 않았습니다.

## 대표 수치

- 측정 중 Instantiate: 200 → 0
- 첫 200발 burst: 6.092 → 0.883 ms (-85.5%)
- Spawn marker 평균: 0.906 → 0.775 ms (-14.5%)
- Spawn marker P95: 1.247 → 1.002 ms (-19.6%)
- Main Thread P95: 2.277 → 2.219 ms (-2.5%)
- EditMode: 30/30
- PlayMode: 7/7

## 보여줄 파일 순서

1. `docs/PERFORMANCE_OPTIMIZATION.md` — 최종 JSON 수치와 16:9 비교 차트, 동일 패턴 캡처
2. `Assets/2.Scripts/Core/GameObjectPool.cs` — 풀 정책
3. `Assets/2.Scripts/Core/PooledInstance.cs` / `IPoolable.cs` — 상태 복원과 SpawnVersion
4. `Assets/2.Scripts/Boss/Beam/FlandreBeam.cs` — `Start` 기반 수명 버그의 생명주기 수정
5. `Assets/Data` — 완전히 분리된 Wave/Pattern 에셋
6. `Assets/Resources/Input/GameControls.inputactions` — 액션 맵
7. `Assets/Tests/PlayMode/RuntimeIntegrationTests.cs` — 통합 검증
8. `docs/VALIDATION_REPORT.md` — 실행 환경과 제한

## 과장하지 말아야 할 부분

- 원본 Unity 2022.3 에디터에서 직접 실행한 결과라고 말하지 않습니다. 실제 검증 환경은 Unity 6000.3.7f1 임시 복사본입니다.
- Editor Profiler 한 번의 결과를 모든 PC와 Player build의 성능 보장으로 일반화하지 않습니다.
- 기존 학습용 에셋의 제작자로 표현하지 않고, 공개 전 라이선스 정리가 필요함을 밝힙니다.

## 다음 확장 후보

- Unity 2022.3.18f1에서 최종 Test Runner 재실행
- Development Player와 실제 보스 패턴에서 Profiler 재측정
- 리바인딩 UI의 게임패드별 composite binding UX 확장
- ScriptableObject `OnValidate` 범위 검증 강화
- CI에서 EditMode/PlayMode batch test 실행
