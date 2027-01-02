# AI_WORK_GUIDE.md — Lilly-Bill-Presets

> 작업 시작 전 [메인 README](README.md) 전체와 [RimWorldModBase 공통 개발 지침](https://github.com/RimWorldLilly/RimWorldModBase/blob/master/README.MD)을 읽는다. 이어서 현재 작업에 해당하는 공통 SKILL.md를 실제로 연다.

이 문서는 프로젝트별 실제 구현과 사용자 확정 설계를 기록한다. 공통 개발 절차는 RimWorldModBase와 해당 작업 스킬을 단일 기준으로 사용한다.

## 1. 프로젝트 개요

- 모드 이름: Lilly-Bill-Presets
- PackageId: lilly.billpresets
- AssemblyName: LillyBillPresets
- RootNamespace: Lilly.BillPresets
- Harmony ID: Lilly.BillPresets
- GitHub: https://github.com/RimWorldLilly/Lilly-Bill-Presets
- 기본 브랜치: main
- 대상 게임: RimWorld 1.7
- 빌드 환경: .NET SDK 10
- 의존성: Harmony 3.0 (Steam Workshop 2009463077)
- 현재 상태: 기능 코드 및 DLL 구현. GitHub Actions Release 빌드 성공. 게임 내 검증 필요.

## 2. 실제 프로젝트 구조

| 경로 | 역할 |
|---|---|
| Source/LillyBillPresets.csproj | .NET 10 C# 프로젝트 및 RimWorld/Harmony 참조 |
| Source/BillPreset.cs | 프리셋 데이터와 Scribe 직렬화 |
| Source/BillPresetsSettings.cs | 프리셋 목록 저장, 우선순위 판정 및 Bill 기본값 적용 |
| Source/BillPresetsMod.cs | Mod Options 프리셋 편집 UI |
| Source/DefSelectionWindow.cs | 모드별 작업대·레시피 선택, 검색 및 일괄 선택 |
| Source/Patches.cs | 새 Bill 생성 추적 및 BillStack.AddBill 시 기본값 적용 |
| Source/Startup.cs | Harmony 패치 등록 |
| Source/MyLog.cs | RimWorldModBase 공통 로깅 예제 |
| Source/Properties/AssemblyInfo.cs | 어셈블리 메타데이터 |
| Build.bat | 로컬 Release 빌드 |
| .github/workflows/build.yml | Windows/.NET 10 CI 빌드 및 DLL 반영 |
| About/About.xml | 모드 메타데이터 및 Harmony 의존성 |
| Languages/Korean/Keyed/ | 한국어 UI 문자열 |
| Languages/English/Keyed/ | 영어 UI 문자열 |
| Textures/Lilly_64.png | Mod Options 아이콘 |

## 3. 사용자 확정 설계

- 프리셋별로 제작 반복 방식과 수량을 설정한다.
- 프리셋마다 작업대 및 레시피를 선택할 수 있다.
- 레시피 지정 프리셋이 작업대 지정 프리셋보다 우선한다.
- 같은 유형에서 여러 프리셋이 일치하면 목록 위쪽 항목이 우선한다.
- 새로 추가되는 제작 명령에만 기본값을 적용한다.
- 기존 제작 명령과 복사/붙여넣기한 Bill은 변경하지 않는다.
- 바닐라 및 모드 추가 Def를 선택할 수 있어야 한다.
- 작업대·레시피 목록은 모드별 그룹, 검색, 다중 선택, 그룹별 전체 선택/해제를 지원한다.

## 4. 실제 적용 흐름

RimWorldLib의 RimWorld 1.7 소스에서 다음 호출 경로를 확인했다.

1. `RecipeDef.MakeNewBill(Precept_ThingStyle)` 확장 메서드인 `BillUtility.MakeNewBill`이 새 Bill을 만든다.
2. 표준 작업대 UI는 새 Bill을 `BillStack.AddBill`로 등록한다.
3. 복사/붙여넣기는 `BillUtility.Clipboard.Clone()` 결과를 직접 AddBill에 전달하므로 MakeNewBill 생성 경로를 통과하지 않는다.

따라서:
- `BillUtility.MakeNewBill` Postfix에서 새 Bill 객체를 ConditionalWeakTable로 표시한다.
- `BillStack.AddBill` Prefix에서 표시된 Bill만 한 번 소비해 프리셋을 적용한다.
- 클립보드 복제 Bill과 기존 Bill에는 표시가 없으므로 설정을 덮어쓰지 않는다.
- 실제 게임의 참조 DLL과 CI 컴파일 결과로 API 호환성을 추가 검증해야 한다.

참고 소스:
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/BillUtility.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/BillStack.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/Bill_Production.cs
- https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/ITab_Bills.cs

## 5. 프리셋 판정 규칙

1. 활성 프리셋을 목록 순서대로 순회해 현재 RecipeDef가 포함된 레시피 지정 프리셋을 먼저 확인한다.
2. 레시피 프리셋의 설정이 현재 레시피에서 유효하면 적용하고 종료한다.
3. 레시피 프리셋이 일치하지 않거나 TargetCount를 지원하지 않으면 작업대 프리셋을 확인한다.
4. 작업대 프리셋은 모든 제작대 옵션 또는 현재 ThingDef가 선택된 Def일 때 일치한다.
5. 같은 유형에서는 목록 상단 프리셋이 우선한다.
6. 적용 후보가 없으면 기본 Bill 값을 유지한다.

기본 프리셋은 TargetCount 10, 모든 제작대 적용으로 시작한다. 새 프리셋은 목록 맨 위에 추가되므로 기본 프리셋을 손쉽게 덮어쓸 수 있다.

## 6. 구현 시 주의사항

- `Bill_Production` 파생 타입만 반복 설정을 적용한다.
- TargetCount는 `bill.recipe.WorkerCounter.CanCountProducts(bill)`가 true인 경우에만 적용한다.
- RepeatCount는 1 이상, TargetCount는 1 이상으로 제한한다.
- Def 식별은 DefDatabase에서 유일한 defName을 사용한다. 표시에는 모드 이름과 defName을 함께 제공한다.
- 작업대 목록은 `ThingDef.AllRecipes`가 비어 있지 않은 Def를 대상으로 만든다.
- 대상 선택 창은 전체/선택됨/선택 안 됨 필터를 검색과 결합하며, 필터는 표시만 변경하고 선택 집합은 보존한다. 그룹 일괄 선택/해제는 현재 검색·필터 결과에만 적용한다.
- 그룹 및 하단 상태 표시에서 전체 선택 수와 현재 표시 항목의 선택 수를 구분한다.
- 두 선택창 모두 좌측 모드 목록으로 Def 출처를 필터링한다. 레시피 선택창은 가로 폭을 넓힌 3열 레이아웃을 사용하며, 모드 목록과 생산물 카테고리 목록을 각각 독립적인 전체 높이 세로 패널로 나란히 배치하고 우측에 레시피 목록을 둔다.
- 레시피 카테고리는 RecipeDef.products의 ThingDef.thingCategories 및 모든 상위 ThingCategoryDef를 기준으로 집계한다. 모드와 카테고리 필터는 AND로 결합하며, 카테고리가 지정되지 않은 생산물이나 특수 생산물만 있는 레시피는 '분류 없음'에 표시한다.
- 필터 변경 후에도 선택 집합은 보존한다. 모드별 전체 선택/해제는 현재 검색·모드·카테고리·선택 상태 필터에 표시된 Def에만 적용한다.
- 레시피 목록은 로드된 `RecipeDef` 전체를 대상으로 한다.
- Bill 생성 추적은 ConditionalWeakTable을 사용해 취소/누락 상황에서 강한 참조 누수를 방지한다.
- 게임 내 테스트 전에는 다른 모드의 커스텀 Bill 등록 흐름이 MakeNewBill을 통과하는지 보증하지 않는다.
- 새 Bill 생성 API와 BillStack.AddBill은 RimWorldLib 소스에서 확인했으나 실제 설치 DLL과 CI 빌드로 검증해야 한다.

## 7. 빌드

- 프로젝트: `Source/LillyBillPresets.csproj`
- 출력: `Assemblies/LillyBillPresets.dll`
- 로컬 빌드: 저장소 루트에서 `Build.bat`
- 참조 DLL: RimWorld 1.7 게임 루트의 Assembly-CSharp.dll, UnityStubs.dll 및 Harmony 3.0
- CI: RimWorldModBase의 dll/ 참조 DLL을 체크아웃해 Windows .NET SDK 10으로 Release 빌드한다.
- 참조 DLL, bin, obj, PDB 및 로그는 커밋하지 않는다. 생성된 모드 DLL만 Assemblies에 반영한다.

## 8. 알려진 검증 항목

- [x] GitHub Actions Release 빌드 성공
- [ ] Mod Options에서 아이콘 및 프리셋 편집 UI 확인
- [ ] 모든 제작대 기본 프리셋 확인
- [ ] 선택 작업대 프리셋 확인
- [ ] 레시피 프리셋이 작업대 프리셋보다 우선하는지 확인
- [ ] 같은 유형의 프리셋 목록 순서 확인
- [ ] TargetCount 불가 레시피의 폴백 확인
- [ ] 복사/붙여넣기 Bill이 원래 설정을 유지하는지 확인
- [ ] 기존 Bill이 프리셋 변경의 영향을 받지 않는지 확인
- [ ] 저장/로드 및 다른 모드 Def 선택 확인
- [ ] 작은 창, 긴 목록, 검색 및 그룹 일괄 선택 UI 확인
- [ ] 전체/선택됨/선택 안 됨 필터와 검색 결합, 숨겨진 선택 상태 보존 확인
- [ ] 제작대 선택창의 좌측 모드 목록과 우측 제작대 목록 확인
- [ ] 레시피 선택창의 모드·생산물 카테고리 필터 결합 및 분류 없음 항목 확인



## 9. Def 선택 식별자 및 설정 처리

- 작업대와 레시피 대상은 `packageId::defName` 형식의 안정적인 키로 저장한다.
- 구버전 설정의 `defName` 단독 항목은 선택 창을 열 때 현재 로드된 동일 이름 Def 전체의 안정 키로 확장한다. 구버전에는 모드 출처 정보가 없으므로 동일 이름이 여러 모드에 있으면 기존 동작과의 호환성을 위해 해당 항목들을 모두 선택 상태로 보존한다.
- 선택 창을 열지 않은 구버전 설정도 적용 판정에서 `defName` 단독 항목을 인식하므로 설정을 즉시 잃지 않는다.
- Bill 추가마다 전체 설정을 정규화하지 않는다. 설정 로드 및 편집 시 검증하며, Bill 적용 경로에서는 읽기 전용 매칭만 수행한다.
- 반복 수량은 1~999999 범위로 제한한다. TargetCount 미지원 레시피는 기존과 같이 다음 후보 프리셋으로 폴백한다.

- Mod Options UI의 프레임 갱신에서는 설정 전체를 정규화하지 않는다. 설정 검증은 초기 로드와 저장 시점에만 수행한다.


## 작업대 제작 명령 탭의 하단 툴바 레이아웃

- RimWorld 1.7의 `ITab_Bills.WinSize`는 `private static readonly Vector2`이므로 정적 필드 자체를 수정하지 않는다.
- `ITab_Bills` 생성자 Postfix에서 `InspectTabBase.size` 인스턴스 필드를 읽고, 높이를 바닐라 WinSize보다 툴바 높이와 간격만큼 크게 설정한다. FillTab Prefix에서도 크기를 재확인해 다른 코드가 초기 크기로 되돌린 경우 복구한다.
- `BillStack.DoListing`에 전달되는 바닐라 Rect 높이는 변경하지 않는다.
- `DoListing` Postfix의 툴바 Y좌표는 실제 `InspectTabBase.size.y`의 하단 패딩 위에 고정한다. WinSize 기반 목록 Rect와 분리해 창의 실제 클리핑 영역 안에 툴바를 배치한다.
- 로그는 탭 인스턴스별 최초 생성/표시와 레이아웃 값 변경 때만 기록한다. `vanilla`, `instance size`, `listing Rect`, `toolbar Rect`, `insideWindow`, `listGapOK`, Bill 수를 포함한다. 창 밖 또는 목록 겹침은 Warning, 정상 배치는 Message로 기록한다.
- 게임 내 검증 항목: 로그의 `instance` 높이가 `vanilla`보다 36px 큰지, `toolbar.yMax`가 `instance.y` 이하인지, `listGapOK=true`인지 확인한다.
