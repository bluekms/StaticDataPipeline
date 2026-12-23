# Sdp 한국어 문서

Excel 데이터를 C# 레코드 선언으로 검증하고 불변 자료구조에 로드해 메모리에서 고속으로 조회하는 라이브러리 **StaticDataPipeline (Sdp)** 의 한국어 문서입니다.

- **[데이터 작업자와 코드 작업자가 서로를 기다리지 않습니다.](./02-introduction.md#데이터-작업자와-코드-작업자가-서로를-기다리지-않습니다)** 파일, 시트, 컬럼 이름을 합의하면 데이터 작업자는 Excel 만 고치고 코드 작업자는 C# 선언만 고칩니다.
- **[오류가 있다면 가장 이른 시점에 알립니다.](./02-introduction.md#오류가-있다면-가장-이른-시점에-알립니다)** 프로젝트를 빌드할 때, CSV 를 추출할 때, 데이터를 로드할 때 검사합니다.
- **[데이터 명세를 레코드 선언으로 관리합니다.](./02-introduction.md#데이터-명세를-레코드-선언으로-관리합니다)** 타입, 컬럼, 외래 키 관계를 C# 레코드와 Attribute 로 표현하면 로드와 유효성 검사를 하는 코드는 소스 제너레이터가 생성합니다.
- **[로드한 데이터는 바뀌지 않습니다.](./02-introduction.md#로드한-데이터는-바뀌지-않습니다)** 레코드와 컬렉션이 모두 불변입니다.
- **[유니티에서도 동작합니다.](./02-introduction.md#20-에서-달라진-것)** 리플렉션 없이 로드하므로 IL2CPP 빌드에서도 그대로 쓸 수 있습니다.

게임 서버와 클라이언트, 시뮬레이션 도구처럼 한 번 로드한 뒤 읽기만 하는 데이터에 적합합니다.

```csharp
[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    [Key] int Id,
    string Name,
    [Range(0, 1_000_000)] int Price);

public partial class ItemTable : StaticDataTable<ItemRecord>;
```

```csharp
await staticData.LoadAsync("./csv");

var sword = staticData.Current.ItemTable.Get(2);
Console.WriteLine($"{sword.Name}: {sword.Price}");
```

CSV 를 읽는 코드와 선언에 없는 `Get` 은 프로젝트를 빌드할 때 만들어집니다. `staticData` 를 선언하는 방법까지 포함한 전체 예제는 [시작하기](./01-getting-started.md) 에 있습니다.

처음이라면 **[시작하기](./01-getting-started.md)** 부터 따라 해 보세요. 설치부터 조회까지 한 페이지에서 다룹니다. Sdp 가 어떻게 생산성을 높이고 어떤 단계에서 동작하는지는 [소개](./02-introduction.md) 에서 설명합니다.

사람이 직접 하는 일은 Excel 작성과 C# 선언 둘뿐이고 나머지는 빌드 파이프라인에서 자동으로 실행할 수 있습니다. 이 흐름을 한 장으로 그린 그림이 [소개](./02-introduction.md#sdp-동작-흐름) 에 있습니다.

## 목차

### 1. [시작하기](./01-getting-started.md)

설치, 선언, 추출, 로드, 조회를 간단한 예제와 함께 따라 해 볼 수 있습니다.

### 2. [소개](./02-introduction.md)

주요 장점, 2.0 에서 달라진 것, Sdp 동작 흐름.

### 3. 데이터 작업자 안내

- [시트 작성](./guide-data/01-sheet.md)
- [추출해서 데이터 확인](./guide-data/02-extract.md)
- [표준 헤더 생성과 사용](./guide-common/standard-header.md)

### 4. 코드 작업자 안내

데이터 구조를 합의한 뒤에는 데이터 작업자와 코드 작업자가 서로를 기다리지 않고 동시에 진행할 수 있습니다.

- [레코드와 테이블 추가](./guide-code/01-record-and-table.md)
- [테이블 사이의 참조 검증](./guide-code/02-foreign-keys.md)
- [로드 및 조회](./guide-code/03-load.md)
- [뷰 정의](./guide-code/04-views.md)
- [빌드 파이프라인 구성 방법](./guide-code/05-build-pipeline.md)
- [유니티에서 사용](./guide-code/06-unity.md)
- [DI 컨테이너 등록](./guide-code/07-dependency-injection.md)

함께 읽는 문서: [표준 헤더 생성과 사용](./guide-common/standard-header.md)

### 5. 찾아보기

사용법을 짧은 예제와 함께 확인할 수 있습니다.

- **Attribute**: [`[ColumnName]`](./reference/attributes/ColumnName.md), [`[DateTimeFormat]`](./reference/attributes/DateTimeFormat.md), [`[ForeignKey]`](./reference/attributes/ForeignKey.md), [`[Ignore]`](./reference/attributes/Ignore.md), [`[Interval]`](./reference/attributes/Interval.md), [`[Key]`](./reference/attributes/Key.md), [`[Length]`](./reference/attributes/Length.md), [`[NoKeyIndex]`](./reference/attributes/NoKeyIndex.md), [`[NullString]`](./reference/attributes/NullString.md), [`[Range]`](./reference/attributes/Range.md), [`[RegularExpression]`](./reference/attributes/RegularExpression.md), [`[SingleColumnCollection]`](./reference/attributes/SingleColumnCollection.md), [`[StaticDataRecord]`](./reference/attributes/StaticDataRecord.md), [`[SwitchForeignKey]`](./reference/attributes/SwitchForeignKey.md), [`[TimeSpanFormat]`](./reference/attributes/TimeSpanFormat.md), [두 컬럼을 비교하는 Attribute](./reference/attributes/comparison.md)
- **클래스**: [`StaticDataTable`](./reference/classes/StaticDataTable.md), [`UniqueIndex`](./reference/classes/UniqueIndex.md), [`MultiIndex`](./reference/classes/MultiIndex.md), [`StaticDataManager`](./reference/classes/StaticDataManager.md), [`StaticDataView`](./reference/classes/StaticDataView.md)
- **지원 타입**: [단일 값](./reference/types/single-values.md), [강타입 래퍼와 enum 키](./reference/types/strongly-typed-wrappers.md), [컬렉션](./reference/types/collections.md), [중첩 레코드](./reference/types/nested-records.md)
- **도구**: [`ExcelColumnExtractor`](./reference/tools/ExcelColumnExtractor.md), [`StaticDataHeaderGenerator`](./reference/tools/StaticDataHeaderGenerator.md)
- [설치](./reference/installation.md)
- [유효성 검사](./reference/validation.md)
- [소스 제너레이터](./reference/source-generator.md)
- [진단 코드](./reference/diagnostics.md)

### 6. 역할별로 읽는 순서

[시작하기](./01-getting-started.md) 를 한 번 끝까지 따라 한 뒤, 필요할 때 해당 문서를 찾아 읽기를 권합니다. 처음부터 차례로 읽는다면 역할에 따라 다음 순서가 좋습니다.

- **데이터 작업자**
  1. [소개](./02-introduction.md)
  2. [시트 작성](./guide-data/01-sheet.md)
  3. [추출해서 데이터 확인](./guide-data/02-extract.md)
  4. [표준 헤더 생성과 사용](./guide-common/standard-header.md)
- **코드 작업자**
  1. [소개](./02-introduction.md)
  2. [시작하기](./01-getting-started.md)
  3. [레코드와 테이블 추가](./guide-code/01-record-and-table.md) 부터 [뷰 정의](./guide-code/04-views.md) 까지
  4. 스키마가 복잡한 레코드라면 [표준 헤더 생성과 사용](./guide-common/standard-header.md)
  5. 프로젝트 빌드가 `SDPxxxx` 오류로 멈추면 [진단 코드](./reference/diagnostics.md)
- **빌드 파이프라인 담당**
  1. [빌드 파이프라인 구성 방법](./guide-code/05-build-pipeline.md)
  2. [`ExcelColumnExtractor`](./reference/tools/ExcelColumnExtractor.md), [`StaticDataHeaderGenerator`](./reference/tools/StaticDataHeaderGenerator.md)
  3. [유효성 검사](./reference/validation.md)
  4. 유니티 프로젝트라면 [유니티에서 사용](./guide-code/06-unity.md)
- **런타임 통합 담당**
  1. [로드 및 조회](./guide-code/03-load.md)
  2. [뷰 정의](./guide-code/04-views.md)
  3. DI 컨테이너를 쓴다면 [DI 컨테이너 등록](./guide-code/07-dependency-injection.md)
  4. [`StaticDataManager`](./reference/classes/StaticDataManager.md)

### 7. [라이선스](./reference/license.md)
