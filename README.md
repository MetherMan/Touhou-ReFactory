# Touhou-style 2D Bullet Hell — Refactoring Portfolio

기능 구현 중심으로 만들어졌던 Unity 2D 탄막 슈팅을, 실제 유지보수와 검증이 가능한 구조로 다시 설계한 포트폴리오 프로젝트입니다. 핵심 작업은 전투 오브젝트 풀링, 데이터 에셋 분리, Input System 전환, 테스트 자동화, Unity Profiler 실측입니다.

## 핵심 결과

- 투사체·이펙트 공용 `GameObjectPool`과 프리팹별 Prewarm 적용
- `IPoolable` 생명주기 계약과 Transform/Physics/Trail 자동 상태 복원
- 재사용 객체의 지연 코루틴 오염을 막는 `SpawnVersion` 수명 검증
- Wave 17개와 Boss/Beam/Moving Pattern을 ScriptableObject 에셋으로 완전 분리
- Legacy Input API 제거, Input System 액션 맵 및 메인 메뉴 키 리바인딩 화면 도입
- EditMode 30개, PlayMode 통합 테스트 7개 구성
- 동일한 200발 패턴 30회 실측과 PNG/JSON/Unity Profiler raw 증거 저장

## 실행 환경

- 프로젝트 기준 버전: Unity `2022.3.18f1`
- 사용 패키지: Input System `1.7.0`, TextMesh Pro `3.0.6`, Unity Test Framework `1.1.33`
- 시작 씬: `Assets/1.Scenes/MainMenu.unity`

현재 장비에는 Unity 2022.3 에디터가 없어 원본은 업그레이드하지 않았습니다. 별도 임시 복사본을 Unity `6000.3.7f1`로 열어 실제 컴파일, PlayMode, Test Runner, Profiler를 검증했습니다. 상세 환경과 제한은 [검증 보고서](docs/VALIDATION_REPORT.md)에 기록했습니다.

## 입력

- 이동: 방향키
- 발사: Z
- 봄: X
- 대화 진행: Space
- 대화 스킵: X
- 메뉴 이동/선택: 방향키 / Z

입력은 `Assets/Resources/Input/GameControls.inputactions`에서 관리합니다. 메인 메뉴 좌하단의 `Key Settings (F1)` 버튼이나 F1 키로 설정 화면을 열 수 있으며, 변경한 키는 PlayerPrefs에 저장됩니다. 개별 UI에는 `KeyRebindButton`도 재사용할 수 있습니다.

## 문서

- [리팩터링 결과 보고서](docs/REFACTORING_REPORT.md)
- [아키텍처](docs/ARCHITECTURE.md)
- [성능 최적화 및 Profiler 실측](docs/PERFORMANCE_OPTIMIZATION.md)
- [Unity 검증 보고서](docs/VALIDATION_REPORT.md)
- [포트폴리오 설명 가이드](docs/TECHNICAL_PORTFOLIO_GUIDE.md)

## 공개 전 주의

프로젝트에는 기존 학습용 리소스가 포함되어 있습니다. 공개 저장소로 전환할 때는 각 에셋의 라이선스와 2차 배포 가능 여부를 확인하고, 출처가 불명확한 리소스는 직접 제작하거나 배포 가능한 대체 에셋으로 교체해야 합니다.
