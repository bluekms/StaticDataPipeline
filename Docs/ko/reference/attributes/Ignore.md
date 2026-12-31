# `[Ignore]`

시트에 아직 없는 컬럼을 레코드에 먼저 선언할 때 사용하는 Attribute 입니다. 코드가 데이터보다 먼저 바뀌어도 추출과 로드가 되게 합니다. 파라미터에 붙이면 그 파라미터를 시트의 컬럼으로 다루지 않습니다.

## 선언

```csharp
[Ignore]
```

인자가 없습니다. 레코드의 파라미터에 붙입니다.

## 예제

```csharp
[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    [Key] int Id,
    string Name,
    [Ignore] int SellPrice);
```

|       | **A** | **B**  |
|-------|-------|--------|
| **1** | Id    | Name   |
| **2** | 1     | Potion |

시트에 `SellPrice` 컬럼이 아직 없어도 추출과 로드가 됩니다. 로드한 레코드의 `SellPrice` 는 `0` 입니다. 시트에 `SellPrice` 컬럼이 들어오면 `[Ignore]` 를 뗍니다.

## 규칙

- 추출기는 시트에 그 컬럼이 없어도 통과합니다. 컬럼이 있어도 값을 검사하지 않고 CSV 에 넣지 않습니다.
- 로드할 때 그 컬럼을 읽지 않고 파라미터에 타입의 기본값(`0`, `null` 등)을 넣습니다. CSV 에 그 컬럼이 있어도 읽지 않습니다.
- 표준 헤더 생성기는 그 파라미터의 헤더를 만들지 않습니다. 중첩 레코드의 파라미터도 같습니다.
- `[ForeignKey]`, `[SwitchForeignKey]` 를 함께 붙일 수 없습니다.
- `[Key]` 를 붙인 파라미터에는 붙이지 않습니다. 모든 행의 키가 기본값이 되어 로드할 때 키 중복 오류가 납니다. 함께 붙이면 프로젝트를 빌드할 때 경고가 납니다. 추출기와 표준 헤더 생성기도 같은 내용을 `Warning` 으로 알립니다.
- `[Interval]` 과 두 컬럼을 비교하는 Attribute 는 `[Ignore]` 를 붙인 파라미터를 가리킬 수 없습니다.
- 파라미터가 모두 `[Ignore]` 인 레코드는 다른 레코드의 파라미터 타입이나 컬렉션의 원소로 쓸 수 없습니다.

## 함께 읽을 것

- [레코드와 테이블 추가](../../guide-code/01-record-and-table.md#레코드-선언)
- [빌드 파이프라인 구성 방법의 한쪽의 변경이 먼저 머지된 경우](../../guide-code/05-build-pipeline.md#한쪽의-변경이-먼저-머지된-경우): 코드 작업자가 컬럼을 먼저 추가했을 때 일어나는 일
- [`[StaticDataRecord]`](./StaticDataRecord.md)
- [진단 코드](../diagnostics.md)

---

[목차](../../README.md)
