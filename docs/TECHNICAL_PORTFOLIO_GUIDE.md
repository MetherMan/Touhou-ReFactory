# 기술 포트폴리오 설명 가이드

## 한 문단 요약

기능 구현 중심의 Unity 2D 탄막 슈팅을 다시 분석해 반복 생성, 전역 검색, 인라인 전투 데이터, Legacy Input 의존성을 제거했습니다. 프리팹별 오브젝트 풀과 Prewarm, SpawnVersion 기반 재사용 안전장치, ScriptableObject Wave/Pattern 에셋, Input System 및 메인 메뉴 런타임 리바인딩을 적용했습니다. 결과는 EditMode 26개와 PlayMode 통합 테스트 6개로 검증했고, 동일 200발 패턴의 예열 전·후 Profiler raw/JSON/PNG를 남겼습니다.

## 면접에서 강조할 의사결정

### 왜 모든 객체를 풀링하지 않았나

풀링은 생성 비용을 줄이지만 상태 초기화 계약을 늘립니다. 투사체와 이펙트처럼 생성 빈도가 높고 상태가 단순한 객체만 풀링했습니다. Boss와 Wave 적은 체력, 페이즈, 이동 코루틴, UI 연결까지 복원해야 하므로 일반 생명주기가 더 안전했습니다.

### 왜 SpawnVersion이 필요한가

Unity의 비활성 GameObject는 null이 아닙니다. 과거 지연 코루틴이 살아 있는 동안 같은 인스턴스가 새 투사체로 재사용될 수 있습니다. 따라서 null 검사 대신 “이 작업이 시작된 활성화 세대와 현재 세대가 같은가”를 검증했습니다.

### 왜 ScriptableObject로 분리했나

Wave와 Boss Pattern은 실행 로직보다 변경 빈도가 높은 기획 데이터입니다. Scene/Prefab 인라인 배열은 재사용과 diff 검토가 어렵습니다. Controller는 순회와 상태 전이만 맡고, 실제 값은 독립 에셋으로 이동해 코드 수정 없이 패턴을 교체할 수 있게 했습니다.

### 왜 Input System인가

Legacy Input은 키가 코드에 흩어지고 런타임 리바인딩이 어렵습니다. Gameplay/UI/Dialogue 액션 맵을 하나의 에셋으로 통합하고, UI EventSystem도 같은 입력 백엔드로 바꿨습니다. override는 PlayerPrefs에 저장됩니다.

### Profiler 수치를 어떻게 해석했나

Editor 전체 Main Thread 수치는 외부 노이즈가 있으므로 한 숫자만으로 성공을 선언하지 않았습니다. 풀 내부 Instantiate/Reused 카운터, 전용 SpawnBurst marker, GC 평균/peak, 원본 raw를 함께 봤습니다. 최신 실행에서는 모든 핵심 지표가 개선됐지만 결과를 Player build의 보장으로 과장하지 않았습니다.

## 대표 수치

- 측정 중 Instantiate: 200 → 0
- 첫 200발 burst: 3.813 → 0.877 ms
- Main Thread 평균: 6.212 → 5.417 ms
- Main Thread P95: 7.697 → 6.756 ms
- GC 평균: 41,428 → 30,362 B/frame
- GC peak: 422,647 → 53,955 B/frame
- EditMode: 26/26
- PlayMode: 6/6

## 보여줄 파일 순서

1. `docs/PERFORMANCE_OPTIMIZATION.md` — 전후 수치와 캡처
2. `Assets/2.Scripts/Core/GameObjectPool.cs` — 풀 정책
3. `Assets/2.Scripts/Core/PooledInstance.cs` — SpawnVersion
4. `Assets/Data` — 완전히 분리된 Wave/Pattern 에셋
5. `Assets/Resources/Input/GameControls.inputactions` — 액션 맵
6. `Assets/Tests/PlayMode/RuntimeIntegrationTests.cs` — 통합 검증
7. `docs/VALIDATION_REPORT.md` — 실행 환경과 제한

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
