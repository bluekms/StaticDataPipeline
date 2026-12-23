<!-- source: Docs/ko/README.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# Sdp 繁體中文文件

這是程式庫 **StaticDataPipeline (Sdp)** 的繁體中文文件。Sdp 以 C# 記錄宣告驗證 Excel 資料，將資料載入不可變資料結構，並在記憶體中高速查詢。

本文件由 AI 自[韓文文件](../ko/README.md)翻譯而成。內容與韓文文件不一致時，以韓文文件為準，敬請見諒。

- [**資料人員與程式人員不必互相等待**](./02-introduction.md#資料人員與程式人員不必互相等待)。只要約定好檔案、工作表與欄的名稱，資料人員只需修改 Excel，程式人員只需修改 C# 宣告。
- [**有錯誤時，在最早的時間點告知**](./02-introduction.md#有錯誤時在最早的時間點告知)。建置專案時、擷取 CSV 時、載入資料時都會檢查。
- [**以記錄宣告管理資料規格**](./02-introduction.md#以記錄宣告管理資料規格)。以 C# 記錄與 Attribute 表達型別、欄與外鍵關係，負責載入與驗證的程式碼由原始碼產生器產生。
- [**載入後的資料不會改變**](./02-introduction.md#載入後的資料不會改變)。記錄與集合全都不可變。
- [**在 Unity 也能運作**](./02-introduction.md#20-的變更)。載入時不使用反映，因此在 IL2CPP 建置中也能直接使用。

適合遊戲伺服器與用戶端、模擬工具這類載入一次後只供讀取的資料。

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

讀取 CSV 的程式碼，以及宣告中沒有的 `Get`，都是在建置專案時產生的。包含 `staticData` 宣告方式在內的完整範例請見[開始使用](./01-getting-started.md)。

第一次使用的話，請先照著[**開始使用**](./01-getting-started.md)做一遍，從安裝到查詢都在同一頁說明。Sdp 如何提高生產力、在哪些階段運作，則在[簡介](./02-introduction.md)中說明。

需要人親手做的只有編寫 Excel 與 C# 宣告兩件事，其餘都可以在建置管線中自動執行。[簡介](./02-introduction.md#sdp-的運作流程)裡有一張圖畫出了整個流程。

## 目錄

### 1. [開始使用](./01-getting-started.md)

可以搭配簡單的範例，照著完成安裝、宣告、擷取、載入與查詢。

### 2. [簡介](./02-introduction.md)

主要優點、2.0 的變更、Sdp 的運作流程。

### 3. 資料人員指南

- [編寫工作表](./guide-data/01-sheet.md)
- [擷取並確認資料](./guide-data/02-extract.md)
- [產生與使用標準表頭](./guide-common/standard-header.md)

### 4. 程式人員指南

約定好資料結構之後，資料人員與程式人員不必互相等待，可以同時進行。

- [新增記錄與資料表](./guide-code/01-record-and-table.md)
- [資料表之間的參考驗證](./guide-code/02-foreign-keys.md)
- [載入與查詢](./guide-code/03-load.md)
- [定義檢視](./guide-code/04-views.md)
- [建置管線的設定方法](./guide-code/05-build-pipeline.md)
- [在 Unity 中使用](./guide-code/06-unity.md)
- [DI 容器註冊](./guide-code/07-dependency-injection.md)

一併閱讀的文件：[產生與使用標準表頭](./guide-common/standard-header.md)

### 5. 參考

可以搭配簡短的範例確認用法。

- **Attribute**：[`[ColumnName]`](./reference/attributes/ColumnName.md)、[`[DateTimeFormat]`](./reference/attributes/DateTimeFormat.md)、[`[ForeignKey]`](./reference/attributes/ForeignKey.md)、[`[Ignore]`](./reference/attributes/Ignore.md)、[`[Interval]`](./reference/attributes/Interval.md)、[`[Key]`](./reference/attributes/Key.md)、[`[Length]`](./reference/attributes/Length.md)、[`[NoKeyIndex]`](./reference/attributes/NoKeyIndex.md)、[`[NullString]`](./reference/attributes/NullString.md)、[`[Range]`](./reference/attributes/Range.md)、[`[RegularExpression]`](./reference/attributes/RegularExpression.md)、[`[SingleColumnCollection]`](./reference/attributes/SingleColumnCollection.md)、[`[StaticDataRecord]`](./reference/attributes/StaticDataRecord.md)、[`[SwitchForeignKey]`](./reference/attributes/SwitchForeignKey.md)、[`[TimeSpanFormat]`](./reference/attributes/TimeSpanFormat.md)、[比較兩欄的 Attribute](./reference/attributes/comparison.md)
- **類別**：[`StaticDataTable`](./reference/classes/StaticDataTable.md)、[`UniqueIndex`](./reference/classes/UniqueIndex.md)、[`MultiIndex`](./reference/classes/MultiIndex.md)、[`StaticDataManager`](./reference/classes/StaticDataManager.md)、[`StaticDataView`](./reference/classes/StaticDataView.md)
- **支援的型別**：[單一值](./reference/types/single-values.md)、[強型別包裝與 enum 鍵](./reference/types/strongly-typed-wrappers.md)、[集合](./reference/types/collections.md)、[巢狀記錄](./reference/types/nested-records.md)
- **工具**：[`ExcelColumnExtractor`](./reference/tools/ExcelColumnExtractor.md)、[`StaticDataHeaderGenerator`](./reference/tools/StaticDataHeaderGenerator.md)
- [安裝](./reference/installation.md)
- [驗證](./reference/validation.md)
- [原始碼產生器](./reference/source-generator.md)
- [診斷代碼](./reference/diagnostics.md)

### 6. 依角色的閱讀順序

建議先把[開始使用](./01-getting-started.md)從頭到尾照著做一遍，之後有需要時再找對應的文件來讀。如果要從頭依序閱讀，建議依角色採用以下順序。

- **資料人員**
  1. [簡介](./02-introduction.md)
  2. [編寫工作表](./guide-data/01-sheet.md)
  3. [擷取並確認資料](./guide-data/02-extract.md)
  4. [產生與使用標準表頭](./guide-common/standard-header.md)
- **程式人員**
  1. [簡介](./02-introduction.md)
  2. [開始使用](./01-getting-started.md)
  3. 從[新增記錄與資料表](./guide-code/01-record-and-table.md)到[定義檢視](./guide-code/04-views.md)
  4. 記錄的結構描述複雜時，閱讀[產生與使用標準表頭](./guide-common/standard-header.md)
  5. 專案建置因 `SDPxxxx` 錯誤而停止時，閱讀[診斷代碼](./reference/diagnostics.md)
- **建置管線負責人**
  1. [建置管線的設定方法](./guide-code/05-build-pipeline.md)
  2. [`ExcelColumnExtractor`](./reference/tools/ExcelColumnExtractor.md)、[`StaticDataHeaderGenerator`](./reference/tools/StaticDataHeaderGenerator.md)
  3. [驗證](./reference/validation.md)
  4. Unity 專案的話，閱讀[在 Unity 中使用](./guide-code/06-unity.md)
- **執行階段整合負責人**
  1. [載入與查詢](./guide-code/03-load.md)
  2. [定義檢視](./guide-code/04-views.md)
  3. 使用 DI 容器的話，閱讀[DI 容器註冊](./guide-code/07-dependency-injection.md)
  4. [`StaticDataManager`](./reference/classes/StaticDataManager.md)

### 7. [授權條款](./reference/license.md)
