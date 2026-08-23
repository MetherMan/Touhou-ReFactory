# Profiler 증거 파일

동일한 방사형 200발 패턴을 30회 반복한 실제 Unity 측정 결과입니다. JSON, Profiler raw, Game View PNG는 모두 같은 실행에서 생성됐습니다.

- `without-prewarm.raw`, `with-prewarm.raw`: 2026-08-23 Unity Profiler binary log
- `pool-prewarm-results.json`: Main Thread, GC, Spawn 마커, 풀 카운터 원본 값
- `without-prewarm.png`, `with-prewarm.png`: 같은 맵·캐릭터·200발 배치를 유지한 Game View 캡처

측정 환경은 Unity 6000.3.7f1 WindowsEditor입니다. 각 phase 시작 전에 이전 오브젝트 unload와 GC를 끝내고, 예열 비용과 Profiler binary logger 초기화를 측정 구간 밖에서 지불했습니다. 이후 3프레임 정착 후 통계를 초기화했습니다. 캡처용 오브젝트와 PNG 인코딩은 측정 종료 후 실행됩니다.

PNG에는 `[PoolBenchmark] BEFORE/AFTER`, Instantiate, First Burst만 표시했습니다. 대표 결과는 Instantiate `200 → 0`, 첫 burst `10.095 → 1.023ms`입니다. 세부 원본이 필요하면 JSON과 두 Profiler raw를 함께 엽니다.
