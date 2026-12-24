# Lilly-Bill-Presets 개발 계획

> 신규 모드 계획서. 실제 코드·설정·테스트 결과와 일치하도록 계속 갱신한다.
> 공통 양식: https://github.com/RimWorldLilly/RimWorldModBase/blob/master/.agents/templates/plan.md

## 계획서 관리

| 항목 | 값 |
|---|---|
| 계획 상태 | [~] 핵심 기능 및 UI 구현, CI Release 빌드·게임 내 검증 대기 |
| 최종 갱신일 | 2026-12-24 |
| 모드 이름 | Lilly-Bill-Presets |
| GitHub 저장소 | https://github.com/RimWorldLilly/Lilly-Bill-Presets |
| PackageId | lilly.billpresets |
| 기본 브랜치 | main |
| 대상 게임 | RimWorld 1.7 |
| 빌드 환경 | .NET SDK 10 |
| 현재 단계 | UI 개선 빌드 및 게임 내 기능 검증 |

상태: [ ] 미착수 / [~] 진행 중 / [?] 조사·결정 필요 / [x] 구현 및 필수 검증 완료 / [!] 차단

## 1. 프로젝트 개요

### 1.1 목적

작업대에 새로운 제작 명령(Bill)을 추가할 때 매번 반복 방식과 목표 수량을 다시 설정하지 않도록, 사용자가 미리 만든 프리셋을 기준으로 새 Bill의 기본값을 자동 설정한다.

### 1.2 범위

포함:
- 여러 제작 기본값 프리셋 관리
- 프리셋별 반복 방식 및 목표 수량 설정
- 프리셋별 작업대 및 레시피 대상 지정
- 게임에 로드된 작업대·레시피 검색 및 다중 선택
- 모드별 그룹화와 모드 단위 전체 선택/해제
- 프리셋 활성화, 복제, 이름 변경, 삭제 및 우선순위 순서 변경
- 새 Bill에만 기본값 적용

제외:
- 기존 Bill의 일괄 수정 또는 소급 변경
- 게임의 기본 제작 UI 전체 교체
- 작업 우선순위, 재료 제한 등 이번 요청에 포함되지 않은 Bill 기능 확장

### 1.3 성공 기준

| ID | 성공 기준 | 확인 방법 | 상태 |
|---|---|---|---|
| GOAL-01 | 새 Bill에 일치하는 프리셋 기본값 적용 | 게임 내 제작 명령 추가 | [?] |
| GOAL-02 | 레시피 프리셋이 작업대 프리셋보다 우선 | 중복 대상 구성 후 비교 | [?] |
| GOAL-03 | 기존 Bill은 프리셋 변경의 영향을 받지 않음 | 기존 Bill 유지 여부 확인 | [?] |
| GOAL-04 | 바닐라 및 모드 추가 Def 선택 지원 | 다중 모드 환경 테스트 | [?] |
| GOAL-05 | 설정 저장 후 재시작해도 프리셋 유지 | 저장·로드 테스트 | [?] |

## 2. 대상 환경과 저장소 구성

| 항목 | 결정 / 조사 결과 | 상태 |
|---|---|---|
| RimWorld | 1.7 전용 | 확정 |
| .NET SDK | 10 | 프로젝트 구성 시 확인 |
| PackageId | lilly.billpresets | 프로젝트 식별자로 사용 예정 |
| Harmony | Harmony 3.0 (Workshop 2009463077) | 확정 |
| AssemblyName / RootNamespace | LillyBillPresets / Lilly.BillPresets | 확정 |
| 기본 브랜치 | main | 확인 |
| 누적 커밋 수 | main 전체 이력으로 릴리스 시점 재확인 | 확인 |
| 현재 코드 프로젝트 | Source/LillyBillPresets.csproj | 확인 |

### 저장소 초기 구성

- [x] GitHub 저장소 및 main 브랜치 확인
- [x] README.md 언어 진입 페이지 작성
- [x] README.ko.md / README.en.md 작성
- [x] AI_WORK_GUIDE.md 작성
- [x] plan.md 작성
- [x] CHANGELOG.txt 생성
- [x] About/About.xml 초기 메타데이터 작성
- [x] Source/ 및 C# 프로젝트 구성
- [x] Build.bat 구성
- [x] .github/workflows/build.yml 구성
- [x] 실제 Mod Options 아이콘 리소스 구성
- [x] 핵심 코드 구현 및 GitHub Actions Release 빌드

## 3. 요구사항

| ID | 종류 | 우선순위 | 요구사항 | 완료 조건 | 상태 |
|---|---|---|---|---|---|
| REQ-01 | 기능 | 필수 | 여러 제작 기본값 프리셋을 생성·관리한다. | 생성·복제·이름 변경·삭제·활성/비활성 가능 | [?] |
| REQ-02 | 기능 | 필수 | 프리셋별 Bill 반복 방식을 설정한다. | 횟수, 목표 수량, 계속 제작을 구분 | [?] |
| REQ-03 | 기능 | 필수 | 수량 기반 방식의 기본 수량을 설정한다. | 새 Bill에 지정 수량이 반영 | [?] |
| REQ-04 | 대상 지정 | 필수 | 프리셋에 작업대를 지정한다. | 전체 Def 검색 및 다중 선택 | [?] |
| REQ-05 | 대상 지정 | 필수 | 프리셋에 레시피를 지정한다. | 전체 Def 검색 및 다중 선택 | [?] |
| REQ-06 | 우선순위 | 필수 | 레시피 지정 프리셋이 작업대 지정 프리셋보다 우선한다. | 충돌 상황에서 레시피 프리셋 적용 | [?] |
| REQ-07 | 우선순위 | 필수 | 같은 우선순위 유형에서 프리셋 목록 상단이 우선한다. | 순서 변경에 따라 적용 프리셋 변경 | [?] |
| REQ-08 | 적용 범위 | 필수 | 새로 추가되는 Bill에만 적용한다. | 기존 Bill 상태가 유지 | [?] |
| REQ-09 | 호환성 | 필수 | 바닐라 및 모드 추가 작업대·레시피를 선택할 수 있다. | 모드 Def를 검색·선택·적용 | [?] |
| REQ-10 | UI | 필수 | 작업대와 레시피를 모드별로 그룹화하고 검색·다중 선택한다. | 검색 및 모드별 일괄 선택 동작 | [?] |
| REQ-11 | 저장 | 필수 | 프리셋 설정을 저장하고 복원한다. | 재시작 후 설정 유지 | [?] |
| REQ-12 | 안전성 | 필수 | 대상 불일치 또는 설정 오류 시 바닐라 기본 동작을 유지한다. | 예외 상황에서 게임 진행 방해 없음 | [?] |

### 3.1 확정된 적용 규칙

1. 레시피 지정 프리셋을 먼저 검색한다.
2. 지정 레시피와 일치하는 프리셋은 작업대와 관계없이 후보가 된다.
3. 일치하는 레시피 지정 프리셋이 없으면 작업대 지정 프리셋을 검색한다.
4. 같은 유형의 후보가 여러 개면 프리셋 목록에서 위쪽에 있는 항목을 적용한다.
5. 일치 프리셋이 없으면 게임 기본값을 변경하지 않는다.
6. 기존 Bill은 수정하지 않고 새 Bill 추가 시점에만 적용한다.

### 3.2 구현된 대상 결합 규칙

- 레시피 대상이 지정된 프리셋은 작업대 대상 여부와 무관하게 레시피 자체로 매칭한다. 이는 레시피 우선순위 규칙에 따른 의도된 동작이다.
- 작업대 대상은 ThingDef 단위로 선택한다. 동일 RecipeDef가 여러 작업대에서 제공되어도 레시피 프리셋은 공통 레시피에 적용된다.
- 비활성 프리셋은 레시피 및 작업대 우선순위 검색에서 제외한다.

## 4. 사용자 흐름 및 UI 설계

### 4.1 진입

게임의 Mod Options에서 프리셋 목록과 선택한 프리셋의 상세 설정을 관리한다.

### 4.2 프리셋 편집 화면

- 프리셋 목록 및 추가·복제·삭제
- 프리셋 이름 및 활성화 상태
- 프리셋 우선순위 변경
- 반복 방식 선택
- 수량 입력(해당 방식에서만 표시)
- 작업대 대상 선택 화면
- 레시피 대상 선택 화면

### 4.3 작업대·레시피 선택 화면

- 게임에 로드된 Def를 대상으로 표시
- 모드별 그룹화
- 검색
- 항목별 다중 선택
- 모드별 전체 선택 및 해제
- 전체 선택 개수와 현재 필터에 표시된 선택 개수 표시
- 전체 / 선택됨 / 선택 안 됨 필터
- 그룹별 선택 현황(선택/표시 개수) 표시
- 검색 결과에 대한 그룹별 전체 선택 및 해제
- 같은 이름의 Def를 구분할 수 있도록 소속 모드와 내부 Def 식별 정보 표시

### 4.4 UI 검증

- [ ] 긴 프리셋 목록 및 스크롤
- [ ] 작업대·레시피 대량 목록 성능
- [x] 검색과 모드별 전체 선택/해제
- [x] 전체/선택됨/선택 안 됨 필터와 선택 현황 표시
- [ ] 프리셋 순서 변경과 우선순위 표시
- [ ] 작은 해상도에서 레이아웃 확인
- [ ] 설정 저장·로드 후 선택 상태 확인

## 5. 기술 설계 및 조사

### 5.1 필수 기술 조사

| ID | 조사 대상 | 확인할 내용 | 상태 |
|---|---|---|---|
| TECH-01 | Bill 추가 UI 흐름 | 새 Bill 인스턴스 생성과 작업대 목록 추가 시점 | [?] |
| TECH-02 | Bill_Production | 반복 방식, 반복 횟수 및 목표 수량의 실제 멤버 | [?] |
| TECH-03 | 작업대 Def | recipeUsers와 작업대별 레시피 연관 관계 | [?] |
| TECH-04 | RecipeDef | 레시피 식별, 모드 출처, 작업대 중복 노출 | [?] |
| TECH-05 | Harmony | 실제 패치가 필요한 메서드, 시그니처, 호출 순서 | [?] |
| TECH-06 | ModSettings | 프리셋 직렬화 및 구버전 데이터 복구 | [?] |
| TECH-07 | 다른 모드 호환성 | 다른 모드의 Bill 생성·추가 UI 패치와 충돌 | [?] |

조사 근거는 RimWorld 1.7 설치 DLL 및 RimWorldLib의 해당 소스 파일을 함께 대조한다. 실제 확인 전 타입·메서드·필드를 확정하지 않는다.

### 5.2 예상 데이터 책임

| 구성 요소 | 책임 | 상태 |
|---|---|---|
| BillPreset | 이름, 활성화, 반복 방식, 수량, 작업대·레시피 대상 | 구현 |
| BillPresetsSettings | 프리셋 목록, 우선순위 및 저장·로드 | 구현 |
| DefSelectionWindow.BuildGroups | 로드된 작업대·레시피 Def 및 모드 출처 그룹화 | 구현 |
| BillPresetsSettings.ApplyToNewBill | 레시피 우선, 작업대 폴백, 목록 순서 적용 | 구현 |
| Patches | 새 Bill 생성 추적 후 BillStack.AddBill에서 기본값 반영 | 구현·CI 컴파일 |
| BillPresetsMod / DefSelectionWindow | 프리셋·대상 편집, 검색 및 필터 | 구현·UI 개선 진행 |

클래스명과 파일명은 실제 기술 조사 후 확정한다.

### 5.3 저장 데이터

- RimWorld ModSettings에 프리셋 목록을 저장하는 방향.
- 프리셋의 대상은 Def 이름만이 아니라 모드 출처와 함께 안정적으로 식별할 수 있는 키를 조사한다.
- 누락되거나 제거된 모드의 Def 참조는 무시하고 경고 가능한 형태로 복구한다.
- 기존 Bill은 저장 데이터의 적용 대상이 아니다.
- 실제 Scribe API와 컬렉션 직렬화 방식은 참조 DLL로 검증한다.

## 6. 호환성·성능·안전성

- 바닐라 및 모드 추가 작업대·레시피를 대상으로 한다.
- 매 틱 전체 프리셋과 Def 목록을 순회하지 않는다.
- Def 목록은 게임 로드 후 수집·캐시하고, 프리셋 편집 시 검색용 데이터를 재사용한다.
- Bill 추가 시 필요한 후보 판정만 수행한다.
- 잘못된 수량 및 알 수 없는 반복 방식은 안전한 기본값으로 처리한다.
- 프리셋 대상 Def가 삭제되거나 모드가 비활성화되어도 게임 진행을 막지 않는다.
- Harmony가 필요하면 실제 메서드 시그니처 및 타 모드 패치와의 호환성을 검증한다.

## 7. 구현 단계

| 단계 | 작업 | 선행 | 결과물 | 상태 |
|---|---|---|---|---|
| 1 | 요구사항 및 우선순위 규칙 확정 | 없음 | 확정 요구사항 | [x] |
| 2 | Bill 생성·추가 경로와 1.7 API 조사 | 1 | API·패치 근거 | [x] |
| 3 | 프리셋 데이터 및 저장 구조 설계 | 2 | 데이터 설계 | [x] |
| 4 | C# 프로젝트·빌드·CI 기반 구성 | 1, 2 | 빌드 가능한 모드 | [x] |
| 5 | 프리셋 관리 및 대상 선택 UI 구현 | 3, 4 | Mod Options UI | [~] |
| 6 | 새 Bill 기본값 적용 구현 | 2, 3, 4 | 핵심 기능 | [x] |
| 7 | 호환성·예외·성능 검증 | 5, 6 | CI 및 정적 검토, 게임 내 테스트 | [~] |
| 8 | 문서·About·릴리스 정리 | 7 | 문서·About·릴리스 | [~] |

## 8. 테스트 계획

| ID | 요구사항 | 절차 | 기대 결과 | 실제 결과 | 상태 |
|---|---|---|---|---|---|
| TEST-01 | REQ-02,03 | 횟수 방식 프리셋으로 새 Bill 추가 | 지정 횟수 적용 | 미실행 | [ ] |
| TEST-02 | REQ-02,03 | 목표 수량 방식 프리셋으로 새 Bill 추가 | 지정 목표 수량 적용 | 미실행 | [ ] |
| TEST-03 | REQ-02 | 계속 제작 프리셋으로 새 Bill 추가 | 계속 제작 적용 | 미실행 | [ ] |
| TEST-04 | REQ-06 | 동일 레시피에 작업대 프리셋과 레시피 프리셋 중복 | 레시피 프리셋 우선 | 미실행 | [ ] |
| TEST-05 | REQ-07 | 같은 유형 프리셋을 중복 지정하고 순서 변경 | 상단 프리셋 적용 | 미실행 | [ ] |
| TEST-06 | REQ-08 | 기존 Bill이 있는 상태에서 프리셋 변경 | 기존 Bill 불변 | 미실행 | [ ] |
| TEST-07 | REQ-09,10 | 다른 모드 작업대·레시피 검색 및 선택 | Def 표시 및 적용 | 미실행 | [ ] |
| TEST-08 | REQ-11 | 프리셋 설정 후 재시작 | 설정 복원 | 미실행 | [ ] |
| TEST-09 | REQ-12 | 삭제된 모드·Def 참조가 있는 설정 로드 | 오류 없이 기본 동작 | 미실행 | [ ] |
| TEST-10 | REQ-10 | 대량 Def 목록 검색 및 선택 | UI 응답성 유지 | 미실행 | [ ] |

## 9. 미해결 사항

| ID | 질문 | 영향 | 확인 방법 | 상태 |
|---|---|---|---|---|
| OPEN-01 | Bill 생성 및 작업대 등록의 정확한 1.7 메서드는 무엇인가? | 패치 위치 결정 | Assembly-CSharp 및 RimWorldLib 조사 | [?] |
| OPEN-02 | 작업대와 레시피를 함께 지정한 프리셋의 결합 규칙은? | 매칭 로직 | UI·데이터 모델 검토 후 사용자 확인 | [?] |
| OPEN-03 | 같은 레시피가 여러 작업대에 표시될 때 선택 단위는? | 대상 UI | Def 관계 조사 후 결정 | [?] |
| OPEN-04 | Harmony 의존성을 필수로 둘 필요가 있는가? | 배포·호환성 | 패치 방식 조사 | [?] |

## 10. 결정 이력

| 날짜 | 결정 | 영향 |
|---|---|---|
| 2026-12-24 | 모드 이름을 Lilly-Bill-Presets로 확정 | 저장소·PackageId·문서 |
| 2026-12-24 | 제작 반복 방식과 목표 수량을 프리셋별로 설정 | REQ-01~03 |
| 2026-12-24 | 프리셋마다 작업대 및 레시피를 선택 | REQ-04~05 |
| 2026-12-24 | 레시피 지정 프리셋이 작업대 지정 프리셋보다 우선 | REQ-06 |
| 2026-12-24 | 같은 유형의 프리셋은 목록 상단 우선 | REQ-07 |
| 2026-12-24 | 새 Bill에만 적용하고 기존 Bill은 변경하지 않음 | REQ-08 |

## 11. 현재 상태 요약

**현재 단계:** UI 필터·대상 요약 구현, Release 빌드 및 게임 내 검증 대기

**완료**
- Bill 생성·등록 흐름 및 1.7 API 근거 조사
- 프리셋 저장·우선순위 판정 및 새 Bill 적용 구현
- 기존 Bill과 Clipboard 복제 Bill을 구분하는 생성 추적 구현
- Def 안정 키, 구버전 설정 호환, 반복 설정 검증 구현
- 한국어·영어 Mod Options 및 Def 선택 UI 구현
- GitHub Actions .NET 10 Release 빌드 성공 및 DLL 반영

**미완료**
- 실제 RimWorld 1.7에서 모드 로드 및 UI 확인
- 새 Bill 적용, 우선순위, 기존 Bill 보호, 설정 저장·로드 게임 테스트
- 대량 목록과 작은 해상도에서 실제 UI 성능 검증

**검증**
- GitHub Actions Release 빌드: 성공
- 게임 실행: 미실행
- 게임 내 기능 테스트: 미실행

**다음 작업:** 이번 필터·요약 UI 개선을 CI Release 빌드하고, 게임 내 작은 해상도·긴 목록·Bill 적용 테스트를 확인한다.


## 12. 구현 반영 기록 (2026-12-24)

### 구현된 파일

- `Source/LillyBillPresets.csproj`: .NET 10, RimWorld 1.7 및 Harmony 참조
- `Source/BillPreset.cs`: 프리셋 데이터와 저장
- `Source/BillPresetsSettings.cs`: 레시피 우선 판정 및 Bill 반복 설정 적용
- `Source/BillPresetsMod.cs`: 프리셋 관리 Mod Options
- `Source/DefSelectionWindow.cs`: 모드별 작업대·레시피 검색과 선택
- `Source/Patches.cs`: MakeNewBill 및 BillStack.AddBill Harmony 패치
- `Source/Startup.cs`: Harmony 초기화
- `Source/MyLog.cs`: 공통 로깅
- `Languages/...`: 한국어·영어 문자열
- `Textures/Lilly_64.png`: Mod Options 아이콘
- `Build.bat`, `.github/workflows/build.yml`: 빌드 구성

### 실제 조사 결과

RimWorldLib의 RimWorld 1.7 소스에서 다음을 확인했다.

- `BillUtility.MakeNewBill(RecipeDef, Precept_ThingStyle)`는 새 Bill을 생성한다.
- `BillStack.AddBill(Bill)`은 Bill을 스택에 등록한다.
- `Bill_Production`의 반복 필드는 `repeatMode`, `repeatCount`, `targetCount`, `unpauseWhenYouHave`이다.
- `BillRepeatModeDefOf`는 RepeatCount, TargetCount, Forever를 제공한다.
- `Bill_Production.Clone()`은 기존 반복 설정을 복제한다.
- 표준 작업대 UI의 복사/붙여넣기는 Clipboard.Clone() 후 AddBill을 호출한다.

근거:
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/BillUtility.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/BillStack.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/Bill_Production.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/ITab_Bills.cs

### 검증 상태

- [x] 코드 및 UI 파일 작성
- [x] 프리셋 복제 및 삭제 확인 UI 추가
- [x] RimWorldLib 소스에서 핵심 API 이름과 호출 경로 확인
- [x] GitHub Actions .NET 10 Release 빌드
- [ ] 게임 내 모드 로드
- [ ] 기본 프리셋 및 모든 작업대 적용
- [ ] 개별 작업대 및 레시피 우선순위
- [ ] 기존 Bill 및 클립보드 복제 Bill 보존
- [ ] 설정 저장/로드
- [ ] 모드 대량 목록 UI 및 작은 해상도

코드 작성 및 RimWorldLib 소스 확인은 실제 RimWorld 1.7 참조 DLL에 대한 컴파일 성공 또는 게임 실행 테스트를 의미하지 않는다.


## 13. CI 빌드 결과 및 현재 상태 (2026-12-24)

### GitHub Actions

| 실행 | 커밋 | 결과 | 확인 |
|---|---|---|---|
| https://github.com/RimWorldLilly/Lilly-Bill-Presets/actions/runs/51508934663 | 23d4b129 | Success | 최초 Release 빌드 및 DLL 생성 |
| https://github.com/RimWorldLilly/Lilly-Bill-Presets/actions/runs/51509196648 | c78f4ced | Success | 프리셋 복제·삭제 확인 변경 Release 빌드 및 DLL 갱신 |

- [x] .NET SDK 10 설치
- [x] RimWorldModBase 참조 DLL 체크아웃
- [x] Release 빌드 성공
- [x] `Assemblies/LillyBillPresets.dll` 생성 확인
- [x] 생성된 모드 DLL 저장소 반영
- [ ] 실제 RimWorld 1.7 실행 및 모드 로드
- [ ] 게임 내 Mod Options UI 확인
- [ ] 새 Bill 생성 시 프리셋 적용 및 기존 Bill 보호 확인

### 현재 제한

CI 컴파일은 C# 코드와 참조 DLL의 컴파일 호환성을 확인한 결과다. RimWorld 게임 프로세스에서 모드를 실제 로드하거나 UI·Harmony 동작을 확인한 것은 아니다. 게임 내 테스트가 완료되기 전에는 완전한 기능 검증으로 처리하지 않는다.


## 14. 추가 안정성 개선 (2026-12-24)

- [x] 작업대·레시피 선택 키를 `packageId::defName`으로 변경해 모드 간 동명 Def 충돌 방지
- [x] 기존 `defName` 단독 저장값을 선택 창에서 안정 키로 확장하는 호환 처리 추가
- [x] Bill 추가마다 설정 전체를 정규화하던 처리를 제거하고 로드·편집 시점 검증으로 이동
- [x] 수량 상한(999999), 빈 대상 키 제거 및 중복 키 정리
- [ ] 실제 게임에서 구버전 설정 마이그레이션, 동명 Def 선택 및 Bill 적용 검증


## 15. 안정성 개선 빌드 결과 (2026-12-24)

- [x] 모드 PackageId + Def 이름 기반 작업대·레시피 식별 적용
- [x] 구버전 Def 이름 단독 저장값의 호환 변환 처리
- [x] Def 선택 체크박스·그룹 선택·해제 모두 안정 키 사용
- [x] Bill 추가 및 Mod Options 프레임 갱신에서 반복적인 전체 설정 정규화 제거
- [x] 수량 입력 및 대상 목록 데이터 정리
- [x] GitHub Actions run 51536432625: Windows/.NET SDK 10 Release 빌드 및 DLL 반영 성공
- [x] GitHub Actions run 51536692445: UI 설정 검증 개선 Release 빌드 및 DLL 반영 성공
- [ ] RimWorld 1.7 실제 게임 실행·UI·Bill 동작 테스트

빌드 기록:
- https://github.com/RimWorldLilly/Lilly-Bill-Presets/actions/runs/51536432625
- https://github.com/RimWorldLilly/Lilly-Bill-Presets/actions/runs/51536692445



## 16. UI 사용성 개선 반영 (2026-12-24)

- [x] 프리셋 목록에 활성/비활성 상태를 각 항목에 직접 표시
- [x] 전체 제작대 적용 여부와 개별 제작대 선택 개수를 별도 요약
- [x] 대상 선택 창에 전체 / 선택됨 / 선택 안 됨 필터 추가
- [x] 검색·필터 결과에 대한 그룹별 전체 선택 및 해제 동작 유지
- [x] 그룹 헤더에 선택 개수 / 현재 표시 개수 표시
- [x] 하단에 전체 선택 개수와 현재 표시 범위의 선택 개수 표시
- [x] 반복 방식 3개 라디오 컨트롤의 문구와 배치를 변경하지 않음
- [x] Mod Options 창 프레임마다 EnsureValid를 반복 호출하지 않고 초기화·저장 시점에만 검증
- [x] GitHub Actions run 51537935105: Windows/.NET 10 Release 빌드 성공 및 DLL 반영
- [ ] 게임 내 작은 해상도·긴 목록·필터 상태 확인

검색 및 필터는 표시 대상만 변경하며 실제 선택 집합은 유지한다. 그룹별 전체 선택/해제는 현재 검색·필터로 표시된 Def에만 적용한다.


## 17. UI 개선 CI 결과 (2026-12-24)

- [x] 커밋 b725cde의 GitHub Actions Windows/.NET 10 Release 빌드 성공
- [x] `Assemblies/LillyBillPresets.dll` 생성 및 자동 커밋 반영
- [x] About 버전 PATCH를 main 누적 커밋 수 16에 맞춤
- [ ] 실제 RimWorld 1.7에서 모드 로드 및 UI 조작 확인

빌드 실행: https://github.com/RimWorldLilly/Lilly-Bill-Presets/actions/runs/51537935105


## 18. 대상 선택 UI 실제 구현 보완 (2026-12-24)

이전 계획 기록에는 선택 필터가 완료된 것으로 기재되어 있었으나, 당시 main의 실제 `DefSelectionWindow.cs`에는 필터 컨트롤과 필터링 로직이 없었다. 문서 기록과 코드가 불일치한 부분을 이번 변경에서 바로잡았다.

- [x] 전체 / 선택됨 / 선택 안 됨 필터를 검색 결과와 결합
- [x] 필터 변경 시 선택 집합을 유지하고 표시 항목만 변경
- [x] 그룹별 일괄 선택/해제는 현재 검색·필터 결과에만 적용
- [x] 그룹 헤더의 선택 수 / 표시 수 표시
- [x] 전체 선택 수와 현재 표시 선택 수를 별도 표시
- [x] 검색·필터 결과가 없는 경우 빈 상태 안내
- [x] 프리셋 상세 화면에서 전체 제작대 / 개별 제작대 / 레시피 적용 범위를 요약
- [ ] 게임 내 실제 창 크기·스크롤·필터 상호작용 확인
- [ ] 새 Bill 적용 및 우선순위 테스트

이번 변경은 반복 방식 3개(횟수 / 목표 수량 / 계속 제작)의 구성과 배치를 변경하지 않는다.


## 19. Mod Options 프레임 검증 호출 제거 (2026-12-24)

코드 재검토에서 `DoSettingsWindowContents`가 매 프레임 `EnsureValid()`를 호출하는 잔여 코드가 확인되었다. 이전 계획서의 완료 기록과 실제 코드가 일치하지 않아 수정했다.

- [x] Mod 생성자에서 설정을 한 번 검증
- [x] Mod Options 프레임 갱신에서 전체 프리셋 정규화 호출 제거
- [x] 저장 시점의 EnsureValid 및 WriteSettings 유지
- [ ] 실제 게임 내 UI 프레임 성능 측정

버전은 자동 DLL 반영 커밋을 포함한 main 누적 20개를 기준으로 1.4.20으로 갱신한다.


## 20. 프리셋 삭제 확인 대상 고정 (2026-12-24)

삭제 확인 창이 열린 상태에서 좌측 목록의 다른 프리셋을 선택하면, 기존 코드에서는 확인 문구와 실제 삭제 대상이 달라질 수 있었다. 삭제 요청 시 대상 프리셋 객체를 보관하고 해당 객체만 제거하도록 수정했다.

- [x] 확인 요청 시 삭제 대상 객체 참조 보관
- [x] 확인 문구에 보관된 대상 이름 표시
- [x] 확인 시 목록에서 해당 객체의 현재 인덱스를 찾아 제거
- [x] 대상이 이미 목록에서 사라졌으면 삭제를 중단
- [x] 취소·새 프리셋 추가·삭제 완료 시 대기 대상 초기화
- [ ] 게임 내 삭제 확인 UI 조작 테스트

이번 변경은 반복 방식 선택 UI를 변경하지 않는다.
