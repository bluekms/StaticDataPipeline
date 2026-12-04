# 3.7 StaticDataView 사전 생성 뷰

[3.5](./05-static-data-manager.md) 까지의 StaticDataManager 는 테이블을 그대로 노출합니다. 실무에서는 "여러 테이블을 조인한 결과", "특정 키로 그룹핑한 합계" 처럼 **테이블 위에서 한 번 만들어 두면 좋은 결과** 가 자주 필요합니다. 이런 결과를 매 조회마다 다시 만드는 대신 **로드 시점에 한 번 생성해 두는** 합성 레이어가 `StaticDataView` 입니다.

## 언제 쓰나

- 두 개 이상의 테이블을 조인한 결과를 자주 조회한다.
- 외래 키로 묶인 자식 행들을 부모 키로 미리 그룹핑해 두고 싶다.
- 합계, 필터링 같은 가공이 매번 같은 입력에 대해 반복된다.

뷰는 read-only 입니다. `LoadAsync` 한 번에 TableSet 과 ViewSet 이 함께 만들어지고, 한 번 생성된 뷰는 다음 `LoadAsync` 가 새 스냅샷으로 교체될 때까지 그대로 유지됩니다.

</br></br></br>

## 예제의 레코드와 테이블

이 장의 예제는 이벤트와, 이벤트마다 주는 무기와 방어구를 씁니다.

```csharp
using Sdp.Attributes;
using Sdp.Table;

[StaticDataRecord("Catalog", "Events")]
public sealed partial record EventRecord([Key] int Id, string Name);

[StaticDataRecord("Catalog", "Weapons")]
public sealed partial record WeaponRecord(
    [Key] int Id,
    [ForeignKey("EventTable", "Id")] int EventId,
    string Name,
    int AttackPower);

[StaticDataRecord("Catalog", "Armors")]
public sealed partial record ArmorRecord(
    [Key] int Id,
    [ForeignKey("EventTable", "Id")] int EventId,
    string Name,
    int DefensePower);

public sealed partial class EventTable : StaticDataTable<EventRecord>;

public sealed partial class WeaponTable : StaticDataTable<WeaponRecord>;

public sealed partial class ArmorTable : StaticDataTable<ArmorRecord>;

// 뷰가 무기와 방어구를 한 모양으로 내놓으려고 쓰는 타입. 시트에서 읽는 레코드가 아니다.
public enum EquipmentType
{
    Weapon,
    Armor,
}

public sealed record Equipment(
    int Id,
    EquipmentType Type,
    string Name,
    int AttackPower,
    int DefensePower);
```

</br></br></br>

## ViewSet 정의

ViewSet 은 TableSet 과 같은 모양 — **각 뷰를 파라미터로 받는 record** — 입니다.

```csharp
using Microsoft.Extensions.Logging;
using Sdp.Manager;

public sealed partial class GameStaticData(ILogger<GameStaticData> logger)
    : StaticDataManager<GameStaticData.TableSet, GameStaticData.ViewSet>(logger)
{
    public sealed partial record TableSet(
        EventTable EventTable,
        WeaponTable WeaponTable,
        ArmorTable ArmorTable);

    public sealed partial record ViewSet(
        EventBundleView EventBundleView,
        EventAttackTotalView EventAttackTotalView);
}
```

다섯 가지 규칙입니다.

1. **2-제네릭 베이스 사용** — TableSet 만 다루는 경우의 베이스는 `StaticDataManager<TTableSet>` 이지만, 뷰까지 합성하려면 `StaticDataManager<TTableSet, TViewSet>` 베이스를 상속한다. `ILogger` 를 그대로 base 로 전달하는 부분은 동일.
2. **각 뷰 파라미터는 non-nullable** — TableSet 과 마찬가지로 ViewSet 도 생성된 빌드 코드가 모든 슬롯을 항상 채운다. nullable 로 선언하면 빌드 시 `SDP0302` 오류가 난다.
3. **`Current` 한 곳만 외부에 노출한다.** `Current` 는 `TableAndViewSet(Tables, Views)` 묶음을 가리키며, 한 묶음으로 atomic 하게 교체된다. [3.5](./05-static-data-manager.md) 에서 봤듯이 `StaticDataManager` 를 상속한 타입에서 뷰별 편의 프로퍼티를 풀어 두지 않는다 — 호출부에서 `var tables = staticData.Current;` 로 한 번 받아 그 안의 `Tables` / `Views` 로 꺼낸다.
4. **매니저, TableSet, ViewSet, 각 뷰를 모두 `partial` 로 선언한다.** 소스 제너레이터가 ViewSet 에는 각 뷰를 만들어 조립하는 코드를, 뷰에는 팩토리를 생성한다. 빠뜨리면 빌드 시 오류가 난다 — ViewSet 은 `SDP0301`, 뷰는 `SDP0303`, TableSet 은 `SDP0202`, 매니저는 `SDP0219`, 이들을 감싸는 바깥 타입은 `SDP0002`.
5. **뷰가 읽는 테이블을 TableSet 에서 빼면 그 뷰도 함께 뺀다.** 뷰는 TableSet 의 테이블을 직접 읽으므로 테이블이 없으면 컴파일되지 않는다. 자세한 내용은 아래 [테이블을 뺄 때](#테이블을-뺄-때) 에서 다룬다.

</br></br></br>

## StaticDataView 구현

뷰는 **TableSet 하나만 받는 생성자** 를 가집니다. 생성자 안에서 필요한 인덱스, 집계를 미리 만들어 두는 것이 표준 패턴입니다.

```csharp
using Sdp.Table;
using Sdp.View;

public sealed record EventBundle(
    EventRecord Event,
    IReadOnlyList<Equipment> Equipment);

public sealed partial class EventBundleView(GameStaticData.TableSet tables)
    : StaticDataView<GameStaticData.TableSet>(tables)
{
    private readonly UniqueIndex<EventBundle, int> byEventId = Build(tables);

    public EventBundle Get(int eventId)
        => byEventId.Get(eventId);

    private static UniqueIndex<EventBundle, int> Build(GameStaticData.TableSet t)
    {
        var weaponsByEvent = new MultiIndex<WeaponRecord, int>(t.WeaponTable.Records, x => x.EventId);
        var armorsByEvent = new MultiIndex<ArmorRecord, int>(t.ArmorTable.Records, x => x.EventId);

        var bundles = new List<EventBundle>();
        foreach (var ev in t.EventTable.Records)
        {
            var equipment = new List<Equipment>();
            foreach (var weapon in weaponsByEvent.Get(ev.Id))
            {
                equipment.Add(new Equipment(weapon.Id, EquipmentType.Weapon, weapon.Name, weapon.AttackPower, 0));
            }

            foreach (var armor in armorsByEvent.Get(ev.Id))
            {
                equipment.Add(new Equipment(armor.Id, EquipmentType.Armor, armor.Name, 0, armor.DefensePower));
            }

            bundles.Add(new EventBundle(ev, equipment));
        }

        return new UniqueIndex<EventBundle, int>(bundles, b => b.Event.Id);
    }
}
```

ViewSet 의 다른 뷰인 `EventAttackTotalView` 도 같은 모양입니다. 이벤트마다 무기의 공격력을 더해 둡니다.

```csharp
public sealed record EventAttackTotal(int EventId, int TotalAttackPower);

public sealed partial class EventAttackTotalView(GameStaticData.TableSet tables)
    : StaticDataView<GameStaticData.TableSet>(tables)
{
    private readonly UniqueIndex<EventAttackTotal, int> byEventId = Build(tables);

    public EventAttackTotal Get(int eventId)
        => byEventId.Get(eventId);

    private static UniqueIndex<EventAttackTotal, int> Build(GameStaticData.TableSet t)
    {
        var weaponsByEvent = new MultiIndex<WeaponRecord, int>(t.WeaponTable.Records, x => x.EventId);

        var totals = new List<EventAttackTotal>();
        foreach (var ev in t.EventTable.Records)
        {
            var total = 0;
            foreach (var weapon in weaponsByEvent.Get(ev.Id))
            {
                total += weapon.AttackPower;
            }

            totals.Add(new EventAttackTotal(ev.Id, total));
        }

        return new UniqueIndex<EventAttackTotal, int>(totals, x => x.EventId);
    }
}
```

핵심은 다음 네 가지입니다.

1. `StaticDataView<GameStaticData.TableSet>` 처럼 입력 TableSet 을 타입 인자로 선언한다. 이 TableSet 은 매니저의 TableSet 과 같아야 한다 (`SDP0308`).
2. **`partial` 로 선언한다** — 소스 제너레이터가 이 클래스에 TableSet 으로 뷰를 만드는 팩토리를 생성한다.
3. **TableSet 만 받는 단일 생성자** — 생성된 팩토리가 이 생성자를 호출한다. 다른 시그니처면 빌드 시 `SDP0304` 오류가 난다.
4. **생성자 안에서 빌드를 끝낸다** — 외부에 가변 상태를 두지 않고, 조회용 인덱스 (`UniqueIndex`, `MultiIndex`) 와 사전 생성된 컬렉션만 readonly 로 보관한다.

베이스 클래스 `StaticDataView<TTableSet>` 는 생성자로 받은 TableSet 을 `protected TTableSet Tables` 프로퍼티로 보관합니다. 생성자 이후에 TableSet 이 필요한 코드 — 예를 들어 아래 절의 `Validate` — 에서는 이 프로퍼티로 접근합니다.

```csharp
protected override void Validate()
{
    if (Tables.EventTable.Records.Length == 0)
    {
        throw new InvalidOperationException("EventTable is empty.");
    }
}
```

</br></br></br>

## 뷰의 자기 검증

테이블에 `Validate` 가 있는 것과 같은 방식으로, 뷰에도 `Validate` 를 override 해서 사용자 검증 로직을 둘 수 있습니다. 생성된 빌드 코드가 뷰 인스턴스를 만든 직후 호출하며, 예외를 던지면 다른 뷰 빌드 결과와 함께 `ViewsFailedToBuild` 로 모입니다.

```csharp
public sealed partial class EventBundleView(GameStaticData.TableSet tables)
    : StaticDataView<GameStaticData.TableSet>(tables)
{
    protected override void Validate()
    {
        // 여기에 검증 로직을 작성
    }
}
```

생성자에서 끝낼 수 있는 검증은 생성자에 두는 편이 단순합니다. `Validate` 는 빌드와 검증을 분리해서 읽고 싶을 때, 또는 빌드 결과 전체에 걸친 사후 점검이 필요할 때 사용합니다.

</br></br></br>

## 테이블을 뺄 때

깨진 테이블을 잠시 빼 두려고 TableSet 에서 그 테이블을 주석으로 뺐다면 ([3.5](./05-static-data-manager.md#깨진-테이블을-잠시-빼-두기)), 그 테이블을 읽는 뷰도 함께 뺍니다. 뷰는 ViewSet 의 줄뿐 아니라 **뷰 클래스 자체** 도 빼야 합니다. 뷰 클래스가 `tables.WeaponTable` 을 읽고 있으면 그 파일이 컴파일되지 않기 때문입니다. 테이블 클래스는 TableSet 을 읽지 않으므로 그대로 두어도 됩니다.

`WeaponTable` 을 뺄 때의 예입니다. `EventAttackTotalView` 와 `EventBundleView` 가 `WeaponTable` 을 읽으므로 다음 네 곳을 고칩니다. `EventAttackTotalView` 는 통째로 빼고, `EventBundleView` 는 무기를 읽는 부분만 뺍니다.

```csharp
public sealed partial record TableSet(
    EventTable EventTable,
    // WeaponTable WeaponTable,
    ArmorTable ArmorTable);

public sealed partial record ViewSet(
    EventBundleView EventBundleView);
    // EventAttackTotalView EventAttackTotalView
```

```csharp
/*
public sealed partial class EventAttackTotalView(GameStaticData.TableSet tables)
    : StaticDataView<GameStaticData.TableSet>(tables)
{
    ...
}
*/
```

```csharp
// EventBundleView.Build 안
// var weaponsByEvent = new MultiIndex<WeaponRecord, int>(t.WeaponTable.Records, x => x.EventId);
var armorsByEvent = new MultiIndex<ArmorRecord, int>(t.ArmorTable.Records, x => x.EventId);

var bundles = new List<EventBundle>();
foreach (var ev in t.EventTable.Records)
{
    var equipment = new List<Equipment>();

    // foreach (var weapon in weaponsByEvent.Get(ev.Id))
    // {
    //     equipment.Add(new Equipment(weapon.Id, EquipmentType.Weapon, weapon.Name, weapon.AttackPower, 0));
    // }

    foreach (var armor in armorsByEvent.Get(ev.Id))
    {
        equipment.Add(new Equipment(armor.Id, EquipmentType.Armor, armor.Name, 0, armor.DefensePower));
    }

    bundles.Add(new EventBundle(ev, equipment));
}
```

`Current.Views.EventAttackTotalView` 를 읽는 코드와 그 뷰를 주입받는 코드는 컴파일 오류가 나므로 빌드 오류 목록을 따라 함께 뺍니다. 빼는 범위는 테이블, 그 테이블을 읽는 뷰, 그 둘을 쓰는 코드 순서로 넓어집니다.

뷰가 여러 테이블을 엮고 널리 쓰인다면 통째로 빼기 어렵습니다. `EventBundleView` 처럼 `WeaponTable` 을 읽는 부분이 작으면 그 부분만 주석으로 빼고, 그것도 어려우면 코드를 건드리지 않고 CSV 를 바꾸는 방법을 씁니다. 빈 파일을 두면 뷰는 만들어지고 그 테이블 몫만 비며, 예전 파일을 두면 전부 동작합니다.

</br></br></br>

## 로드 흐름과 빌드 단계

`LoadAsync` 흐름은 [3.5](./05-static-data-manager.md) 의 단일 제네릭 StaticDataManager 와 거의 같고, **검증을 모두 통과한 뒤 ViewSet 빌드 단계가 추가** 됩니다.

1. **TableSet 병렬 로드** — 테이블별 `Trace` 로그 `LoadedTable`.
2. **외래 키 값 검증** — 실제 외래 키 값 검증.
3. **StaticDataManager 검증** — (override 했다면) `Validate(TTableSet)` 호출.
4. **ViewSet 빌드** — 생성된 `ViewSet.Build` 가 각 뷰를 차례로 빌드. 인스턴스화 직후 그 뷰의 `Validate` 도 함께 호출. 뷰별 빌드 시간은 `Trace` 레벨로 기록 (메시지 키 `BuiltView`).
5. **스냅샷 교체** — 새로 빌드된 `(TableSet, ViewSet)` 을 `volatile` 필드에 한 번에 교체하고, 전체 완료 시간을 `Information` 레벨로 기록.

뷰 빌드 도중 어느 하나라도 예외를 던지면 모든 뷰의 시도를 끝까지 모은 뒤 `AggregateException(ViewSetBuildHelper.ViewsFailedToBuildMessage, ...)` 을 던집니다. 이 경우 `Current` 는 갱신되지 않으므로 직전 스냅샷 (또는 첫 로드라면 아직 비어 있는 상태) 이 유지됩니다.

뷰의 생성자와 `Validate` 는 런타임에서만 실행됩니다. 뷰를 추가하거나 고쳤다면 [3.6 — 외래 키 오류를 머지 전에 잡으려면](./06-foreign-keys.md#외래-키-오류를-머지-전에-잡으려면) 의 로드 테스트가 뷰 빌드까지 함께 거치므로, 그 테스트가 CI 에 있는지 확인해 둡니다.

ViewSet 자체에 잘못된 파라미터가 있으면 소스 제너레이터가 빌드 시점에 진단으로 보고합니다.

- 파라미터 타입이 `StaticDataView<>` 를 상속한 타입이 아니면 `SDP0305`.
- 파라미터가 nullable 이면 `SDP0302`.
- TableSet 한 개만 받는 생성자가 없으면 `SDP0304`.
- 뷰가 매니저와 다른 TableSet 을 대상으로 하면 `SDP0308`.
- 뷰가 매니저와 다른 프로젝트 (다른 어셈블리) 에 선언되어 있으면 `SDP0309`.
- ViewSet record 에 주 생성자가 없으면 `SDP0006`.
- ViewSet 이 record 가 아니거나 매니저와 다른 프로젝트에 선언되어 있으면 `SDP0306`.
- 서로 다른 TableSet 을 쓰는 매니저들이 같은 ViewSet 을 공유하면 `SDP0307`.

모두 오류 진단이라 그 자리에서 빌드가 멈춥니다. 진단을 억제해 빌드를 통과시키더라도 생성된 `Build` 는 런타임에 `AggregateException(ViewSetBuildHelper.ViewsFailedToBuildMessage, ...)` 또는 `NotSupportedException` 을 던집니다.

</br></br></br>

## 동시성

동시성 보장은 [3.5](./05-static-data-manager.md#loadasync-의-동시성) 의 TableSet 과 같습니다. `LoadAsync` 동시 진입 가드와 `Current` 의 atomic 교체가 그대로 적용되고, 여기에 TableSet 과 ViewSet 이 한 묶음으로 함께 교체된다는 점이 더해집니다.

`Current` 가 가리키는 `TableAndViewSet(Tables, Views)` 는 한 묶음으로 atomic 하게 교체됩니다. 조회 중인 스레드가 있을 때 다른 스레드가 `LoadAsync` 를 다시 호출해도, 조회 측은 항상 **TableSet 과 ViewSet 이 정합한 한 묶음** 을 봅니다. 한쪽만 새 값으로 바뀌어 있는 중간 상태는 노출되지 않습니다. 이 보장의 전제는 ViewSet 이 단일 주 생성자를 가진 record 라는 점이며, `SDP0006` 이 빌드 시점에 그 전제를 강제합니다.

호출부 패턴은 [3.5](./05-static-data-manager.md#일관된-스냅샷으로-조회하기) 와 동일합니다. 같은 작업 안에서 여러 테이블이나 뷰를 함께 다룰 때는 **`Current` 를 변수에 한 번만 받아** 그 안에서 꺼내 씁니다.

```csharp
var snapshot = staticData.Current;
var bundle = snapshot.Views.EventBundleView.Get(1);
var events = snapshot.Tables.EventTable.Records;
```

</br></br></br>

## ASP.NET Core 에서 DI 로 사용

[3.5 의 등록 패턴](./05-static-data-manager.md#aspnet-core-에서-di-로-사용) 과 동일한 방식으로, Snapshot 을 Scoped 로 묶고 그 안에서 각 테이블과 뷰를 풀어 줍니다. 매니저는 Singleton.

```csharp
// Program.cs
services.AddSingleton<GameStaticData>();

// 한 요청 안에서 같은 (Tables, Views) 묶음을 공유한다
services.AddScoped(sp =>
    sp.GetRequiredService<GameStaticData>().Current);

// 각 테이블
services.AddScoped<EventTable>(sp =>
    sp.GetRequiredService<GameStaticData.TableAndViewSet>().Tables.EventTable);

services.AddScoped<WeaponTable>(sp =>
    sp.GetRequiredService<GameStaticData.TableAndViewSet>().Tables.WeaponTable);

services.AddScoped<ArmorTable>(sp =>
    sp.GetRequiredService<GameStaticData.TableAndViewSet>().Tables.ArmorTable);

// 각 뷰 (ViewSet 파라미터는 항상 non-nullable 이다)
services.AddScoped<EventBundleView>(sp =>
    sp.GetRequiredService<GameStaticData.TableAndViewSet>().Views.EventBundleView);

services.AddScoped<EventAttackTotalView>(sp =>
    sp.GetRequiredService<GameStaticData.TableAndViewSet>().Views.EventAttackTotalView);
```

```csharp
public sealed class EventController(
    EventBundleView bundles,
    EventAttackTotalView totals) : ControllerBase
{
    [HttpGet("{id:int}")]
    public IActionResult Get(int id)
    {
        // bundles 와 totals 는 이 요청에 묶인 동일한 (TableSet, ViewSet) 묶음에서 꺼낸 값
        ...
    }
}
```

응용 측에서는 보통 `GameStaticData` 전체나 `TableSet` 전체를 받지 않고, 실제로 쓰는 테이블, 뷰만 골라 주입받는 편이 호출부가 깔끔합니다.

</br></br></br>

## TableSet 만 쓰는 경우

뷰 합성이 필요 없으면 [3.5](./05-static-data-manager.md) 의 `StaticDataManager<TTableSet>` 를 그대로 사용하면 됩니다. 두 베이스는 별도로 존재하며, 뷰가 필요해진 시점에 2-제네릭 베이스로 옮기는 식으로 점진적으로 확장할 수 있습니다.

</br></br></br>

## 요약

- `StaticDataManager<TTableSet, TViewSet>` 가 뷰 합성을 담당한다.
- 뷰는 `StaticDataView<TTableSet>` 를 상속하는 `partial` 클래스로 두고 TableSet 한 개를 받는 생성자에서 빌드를 끝낸다.
- 필요하면 `Validate` 를 override 해서 뷰 자신의 사후 점검을 둔다.
- ViewSet 은 non-nullable 뷰들을 가진 record 로 두고, 호출부는 `Current.Views` 로 접근한다.
- 뷰가 읽는 테이블을 TableSet 에서 빼면 ViewSet 의 줄과 뷰 클래스도 함께 뺀다.
- TableSet 과 ViewSet 은 한 묶음으로 atomic 교체되므로 조회는 항상 정합한 묶음을 본다.

---

[← 이전: 3.6 외래 키](./06-foreign-keys.md) | [목차](../README.md) | [다음: 4.1 StaticDataHeaderGenerator →](../04-cli-tools/01-header-generator.md)
