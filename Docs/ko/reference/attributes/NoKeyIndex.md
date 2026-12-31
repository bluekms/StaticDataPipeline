# `[NoKeyIndex]`

레코드에 `[Key]` 가 있지만 조회는 다른 방식으로 하는 테이블에 붙여 키 인덱스를 만들지 않게 하는 Attribute 입니다. 여러 컬럼을 묶은 복합 키로 찾는 테이블이 대표적입니다.

## 선언

```csharp
[NoKeyIndex]
```

인자가 없습니다. `StaticDataTable<레코드>` 를 상속한 테이블에 붙입니다.

## 예제

```csharp
[StaticDataRecord("GameItems", "Heroes")]
public sealed partial record HeroRecord(
    [Key] int Id,
    string Name,
    int Level);

[NoKeyIndex]
public partial class HeroTable : StaticDataTable<HeroRecord>;
```

`HeroTable` 에는 `Get` 과 `TryGet` 이 만들어지지 않습니다. 레코드는 `Records` 로 읽습니다.

## 규칙

- 소스 제너레이터가 그 테이블에 `Get` 과 `TryGet` 을 만들지 않습니다. 인덱스 하나만큼의 메모리와 로드 시간이 줄어듭니다.
- 키 값이 중복인지는 그대로 검사합니다. 같은 값이 두 번 있으면 추출과 로드가 실패합니다.
- 레코드가 아니라 테이블에 붙입니다.
- 다른 테이블이 `[ForeignKey]` 로 이 테이블의 키 컬럼을 가리켜도 됩니다. 외래 키 검사에는 인덱스가 필요 없습니다.

## 함께 읽을 것

- [레코드와 테이블 추가의 키 인덱스를 만들지 않기](../../guide-code/01-record-and-table.md#키-인덱스를-만들지-않기)
- [`[Key]`](./Key.md)
- [`StaticDataTable`](../classes/StaticDataTable.md)

---

[목차](../../README.md)
