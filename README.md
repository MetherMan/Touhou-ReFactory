# Touhou-style 2D Bullet Hell — Refactoring Portfolio

Unity 2022.3.18f1과 C#으로 만든 2D 탄막 슈팅 프로젝트입니다. 플레이어 사격·폭탄, 적 웨이브와 편대, 보스 페이즈와 패턴, 대화, UI, BGM/SFX 시스템으로 구성되어 있습니다.

이번 리팩터링의 목표는 기존 플레이 경험을 유지하면서 다음 문제를 개선하는 것이었습니다.

- 탄막이 많을 때 반복되는 씬 전체 검색 제거
- 플레이어 공격 코드와 적 구현 클래스 사이의 결합도 완화
- 보스·적·투사체 생명주기 안정화
- UI를 매 프레임 폴링하던 구조 일부를 이벤트 방식으로 변경
- 사격 배치·편대 좌표·메뉴 순환 로직을 순수 계산으로 분리하고 테스트 추가
- BGM과 SFX 책임 분리 및 중첩 페이드 방지
- Unity 직렬화와 프리팹 연결을 보존하는 안전한 리팩터링

## 실행 환경

- Unity: 2022.3.18f1
- 주요 패키지: TextMesh Pro 3.0.6, Unity Test Framework 1.1.33, uGUI
- 시작 씬: Assets/1.Scenes/MainMenu.unity

Unity Hub에서 이 폴더를 프로젝트로 연 뒤 MainMenu 씬을 실행하면 됩니다.

## 조작

- 이동: 방향키 또는 Input Manager의 Horizontal/Vertical 축
- 사격: Z
- 폭탄: X
- 대화 진행: Space
- 대화 건너뛰기: X
- 메뉴 이동/선택: 방향키 / Z

## 테스트

Unity 메뉴에서 **Window → General → Test Runner → EditMode**를 열고 테스트를 실행합니다.

- 파워 0/10/30/50/60/70 경계의 플레이어 탄 개수와 대칭성
- 가로 편대 좌표의 중심 정렬과 빈 편대 처리
- 메뉴 선택의 처음/끝 순환
- 전투 레지스트리가 등록된 적을 정확히 한 번씩 공격하는지

## 문서

- [리팩터링 결과 보고서](docs/REFACTORING_REPORT.md)
- [아키텍처 설명](docs/ARCHITECTURE.md)
- [포트폴리오·학습 가이드](docs/TECHNICAL_PORTFOLIO_GUIDE.md)

## 공개 전 주의

이 프로젝트에는 동방 프로젝트 팬 콘텐츠와 외부 이미지·음원이 포함되어 있습니다. 코드 포트폴리오를 공개할 때는 각 에셋의 라이선스와 2차 창작 가이드라인을 확인하고, 출처가 불명확한 리소스는 직접 제작하거나 배포 가능한 리소스로 교체해야 합니다.
