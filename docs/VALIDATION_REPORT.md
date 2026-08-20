# Unity 검증 보고서

## 검증 결과

| 항목 | 결과 | 근거 |
|---|---:|---|
| Unity 스크립트 컴파일 | 통과 | Console compile error 0 |
| EditMode | 26/26 통과 | [Test Runner XML](TestResults/editmode-results.xml), 0.140 s |
| PlayMode 통합 | 6/6 통과 | [Test Runner XML](TestResults/playmode-results.xml), 4.327 s |
| GameScene 로드 | 통과 | Wave 17개, Player, missing component 없음 |
| Input System | 통과 | Gameplay/UI/Dialogue map 및 action 로드 |
| 풀 재사용 | 통과 | 프레임을 건넌 동일 인스턴스 재사용과 SpawnVersion 증가 |
| Prewarm | 통과 | warm 측정 구간 Instantiate 0 |
| Profiler 산출물 | 통과 | JSON, PNG 2개, raw 2개 생성 및 육안 검수 |

## PlayMode 통합 테스트 범위

1. 풀 객체를 반환한 다음 프레임에 같은 인스턴스가 재사용되는지 확인
2. 동일 패턴 예열 후 측정 중 신규 생성이 0인지 확인
3. 실제 Profiler JSON/raw/PNG 산출물이 생성되는지 확인
4. `GameScene`이 외부 `GameWaveSequence.asset` 17개 Wave를 로드하고 missing script가 없는지 확인
5. Input System의 Gameplay/UI/Dialogue 액션 맵이 모두 로드되는지 확인
6. `MainMenu`에 실제 사용 가능한 `InputRebindOverlay`가 생성되는지 확인

## 검증 환경과 제한

원본 프로젝트 버전은 Unity 2022.3.18f1입니다. 현재 장비에는 해당 에디터가 없고 Unity 6000.3.7f1만 설치되어 있어, 원본 폴더를 직접 열면 자동 업그레이드가 발생합니다. 이를 막기 위해 임시 복사본에서 Unity 6로 실제 컴파일·PlayMode·Profiler를 수행했고 원본 `ProjectVersion.txt`, Packages, Assets는 2022.3 기준으로 유지했습니다.

따라서 이 보고서가 증명하는 범위는 다음과 같습니다.

- 실제 Unity Editor에서 코드와 직렬화 참조가 컴파일됨
- 실제 PlayMode 씬 로드와 런타임 통합 테스트가 통과함
- 실제 Unity Profiler API와 binary log가 동작함
- 원본을 Unity 2022.3 에디터에서 직접 연 최종 확인은 별도 환경에서 한 번 더 수행하는 것이 가장 엄밀함

## 재현 명령 예시

`-runTests`에 `-quit`를 같이 주면 Unity Test Runner가 시작되기 전에 종료될 수 있으므로 사용하지 않습니다.

```powershell
Unity.exe -batchmode -projectPath <project-copy> -runTests -testPlatform EditMode -testResults editmode-results.xml -logFile editmode.log
Unity.exe -projectPath <project-copy> -runTests -testPlatform PlayMode -testResults playmode-results.xml -logFile playmode.log
```

PNG 캡처는 그래픽 컨텍스트가 필요하므로 두 번째 실행은 headless가 아닌 Editor 모드로 수행합니다.
