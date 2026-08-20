# Profiler 증거 파일

동일한 방사형 200발 패턴을 30회 반복한 실제 Unity 측정 결과입니다.

- `without-prewarm.raw`, `with-prewarm.raw`: Unity Profiler binary log
- `without-prewarm.png`, `with-prewarm.png`: Game View 캡처
- `pool-prewarm-results.json`: 환경, Main Thread, GC, Spawn 마커, 풀 카운터

측정 환경은 Unity 6000.3.7f1 WindowsEditor입니다. 예열에 필요한 생성 비용은 warm 측정 구간 전에 지불하고 3프레임 정착 후 통계를 초기화했습니다. 캡처용 오브젝트와 PNG 인코딩은 측정 종료 후 실행됩니다.
