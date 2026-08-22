# Profiler 증거 파일

동일한 방사형 200발 패턴을 30회 반복한 실제 Unity 측정 결과입니다.

- `without-prewarm.raw`, `with-prewarm.raw`: 2026-08-22 최종 Unity Profiler binary log
- `pool-prewarm-results.json`: 2026-08-22 환경, Main Thread, GC, Spawn 마커, 풀 카운터
- `prewarm-comparison.svg`, `prewarm-comparison.png`: 최종 JSON 대표 수치만 사용한 16:9 포트폴리오 차트와 배치용 PNG
- `without-prewarm.png`, `with-prewarm.png`: 같은 200발 시나리오의 이전 그래픽 Editor 실행 Game View 캡처

측정 환경은 Unity 6000.3.7f1 WindowsEditor입니다. 각 phase 시작 전에 이전 오브젝트 unload와 GC를 끝내고, 예열 비용과 Profiler binary logger 초기화를 측정 구간 밖에서 지불했습니다. 이후 3프레임 정착 후 통계를 초기화했습니다. 캡처용 오브젝트와 PNG 인코딩은 측정 종료 후 실행됩니다.

`without-prewarm.png`와 `with-prewarm.png`는 최종 raw/JSON과 별도로 실행한 같은 시나리오의 화면 자료이므로 오버레이 수치는 실행 편차가 있습니다. 수치 비교에는 `pool-prewarm-results.json`, `prewarm-comparison.svg`/`.png`, 두 Profiler raw를 사용하고 Game View PNG는 200발 패턴이 동일함을 보여주는 용도로만 사용합니다.
