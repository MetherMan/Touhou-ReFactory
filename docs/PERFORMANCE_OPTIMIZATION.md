# 성능 최적화와 Profiler 실측

## 결론

동일한 방사형 200발 패턴을 30회 반복해 예열 전·후를 비교했습니다. 예열 비용은 측정 구간 밖에서 지불하고, 측정 직전 통계를 초기화했습니다.

| 지표 | 예열 전 | 예열 후 | 변화 |
|---|---:|---:|---:|
| 측정 중 Instantiate | 200 | 0 | -100% |
| 재사용 횟수 | 5,800 | 6,000 | +200 |
| 첫 burst 생성 CPU | 6.092 ms | 0.883 ms | -85.5% |
| Spawn marker 평균 | 0.906 ms | 0.775 ms | -14.5% |
| Spawn marker P95 | 1.247 ms | 1.002 ms | -19.6% |
| Main Thread P95 | 2.277 ms | 2.219 ms | -2.5% |

최신 동일 조건 실행에서는 신규 생성 제거와 첫 burst, Spawn marker 평균·P95가 함께 개선됐습니다. 다만 Editor 전체 Main Thread에는 에디터 작업과 Profiler binary logging이 포함됩니다. 최종 cold 실행에도 첫 logger frame의 10.6MB allocation 이상치가 있어 평균값은 대표 수치에서 제외했고, 전체 값은 가공하지 않은 JSON과 `.raw`에 남겼습니다. 풀 내부 확정 카운터(`Instantiate 200 → 0`), 전용 `PoolBenchmark.SpawnBurst` 마커와 P95를 중심으로 판단했습니다.

![최종 JSON 대표 수치 비교](ProfilerCaptures/prewarm-comparison.png)

![예열 전 동일 패턴](ProfilerCaptures/without-prewarm.png)

![예열 후 동일 패턴](ProfilerCaptures/with-prewarm.png)

위 PNG 두 장은 최종 raw/JSON과 별도로 실행한 같은 200발 시나리오의 Game View 자료입니다. 실행별 편차가 있는 오버레이 숫자는 대표 비교에 사용하지 않으며, 본문의 표와 SVG는 2026-08-22 12:14:44 UTC에 생성된 최종 `pool-prewarm-results.json` 값을 사용합니다.

## 측정 조건

- Unity `6000.3.7f1`, `WindowsEditor`
- 같은 프리팹 구조와 같은 위치 계산
- 200발 동시 생성/반환을 30회 반복, 총 Spawn 요청 6,000회
- cold: 풀을 비운 뒤 측정 시작
- warm: 200개를 먼저 Prewarm하고 준비 작업이 끝난 뒤 측정 시작
- phase 격리: 이전 객체 unload·GC와 Profiler binary logger 초기화를 측정 전에 완료
- 측정 구간: Main Thread, GC Allocated In Frame, 전용 `PoolBenchmark.SpawnBurst` 마커
- 캡처용 시각 오브젝트 생성과 PNG 인코딩은 측정 구간 밖

산출물은 `docs/ProfilerCaptures`에 있습니다.

- `pool-prewarm-results.json`: 구조화된 결과
- `without-prewarm.raw`, `with-prewarm.raw`: Unity Profiler에서 열 수 있는 원본
- `without-prewarm.png`, `with-prewarm.png`: 동일 패턴 Game View 증거

## 왜 풀링했는가

탄막 게임은 수명이 짧은 투사체가 한 프레임에 수십~수백 개 생겼다가 사라집니다. 반복 `Instantiate/Destroy`는 첫 패턴 생성 spike, 컴포넌트 활성화 비용, 네이티브/관리 메모리 압박을 같은 전투 프레임에 집중시킵니다. Prewarm은 이 비용을 로딩 단계로 옮기고 전투 중에는 비활성 인스턴스를 재사용합니다.

## 설계 범위

풀링 대상은 생성 빈도가 높고 상태 복원 규칙이 명확한 객체로 제한했습니다.

- Player/Fairy/Beam 투사체
- 시각 Bullet, Beam, Laser, Energy Ball
- 피격/봄/공격 이펙트
- Drop item

Boss와 Wave 단위 적은 체력, 이동, 페이즈 코루틴, UI 연결을 모두 복원해야 하므로 일반 생명주기를 유지했습니다. 모든 객체를 무조건 풀링하는 것보다 상태 오염 위험과 실제 생성 빈도를 기준으로 범위를 정했습니다.

## 재사용 안전성

풀에서 같은 GameObject가 다른 투사체로 재사용되면 과거 지연 코루틴이나 물리 상태가 새 상태를 건드릴 수 있습니다. `PooledInstance`는 활성화마다 `SpawnVersion`을 증가시키고, 지연 작업은 캡처한 버전과 현재 버전이 같을 때만 동작합니다. 공통 계층은 scale, Rigidbody velocity/angular velocity, Trail을 복원하고 `IPoolable` callback을 호출합니다. 각 컴포넌트의 `OnEnable/OnDisable`은 이동, 회전, 가속, Animator, SpriteRenderer, Registry 같은 고유 상태를 복원합니다.

## 재현

Unity Test Runner의 PlayMode에서 `ProfilerBenchmark` 카테고리를 실행하거나 `Assets/1.Scenes/PoolBenchmark.unity`의 `PoolPrewarmBenchmark`를 실행합니다. 그래픽이 없는 batch mode에서는 JSON과 `.raw`만 만들고 PNG 검증은 건너뜁니다.
