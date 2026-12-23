<!-- source: Docs/ko/guide-code/05-build-pipeline.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# 建置管線的設定方法

本文件說明如何設定建置管線，讓 Sdp 的檢查在每次提交資料或程式碼時自動執行。Sdp 不要求使用建置管線。本文件的步驟都和手動執行的命令相同，無論使用哪一種 CI 產品，都能改寫成執行 Shell 命令的步驟。

## 可以自動執行的項目

Sdp 的檢查分成三個時間點。依序執行這三個步驟，就能在部署前確認資料與程式碼的所有錯誤。

|步驟|執行|錯誤|
|-|-|-|
|1. 專案建置|`dotnet build`|<ul><li>記錄、資料表、TableSet 宣告的缺陷</li><li>檢視、ViewSet 宣告的缺陷</li></ul>|
|2. CSV 擷取|`ExcelColumnExtractor`|<ul><li>工作表中沒有的表頭</li><li>與型別不符的儲存格值</li><li>超出 `[Range]` 這類條件的值</li><li>重複的鍵</li></ul>|
|3. 載入檢查|呼叫一次 `LoadAsync` 的測試|<ul><li>所指向的值不在其他工作表中的外鍵</li><li>違反 `Validate` 中所寫規則的資料</li><li>建置檢視時發生的錯誤</li></ul>|

三個步驟在失敗時都會傳回非 0 的結束代碼，因此管線會停在失敗的步驟。

## 準備工作

|需要的項目|說明|
|-|-|
|.NET SDK|用來建置專案並執行測試|
|擷取工具 `ExcelColumnExtractor`|只有一個可執行檔。不安裝 .NET 也能執行。Windows 版與 Linux 版是分開的，下載方法在[安裝](../reference/installation.md)中說明|
|記錄資料夾與 Excel 資料夾|兩個資料夾如果在不同的存放庫，請兩邊都先取得|

本文件的命令以[開始使用](../01-getting-started.md)的 `MyGame` 資料夾為準。可執行檔的名稱以 Windows 為準，在 Linux 上請去掉 `.exe`。

## 1. 專案建置

```bash
dotnet build
```

宣告有缺陷時，建置會因 `SDP` 開頭的錯誤而停止。這個步驟沒有 Excel 或 CSV 也能執行，所以放在最前面。各個錯誤的意義在[診斷代碼](../reference/diagnostics.md)中說明。

## 2. CSV 擷取

```bash
./ExcelColumnExtractor.exe --record-path ./Records --excel-path ./Excels --output-path ./csv
```

|引數|意義|
|-|-|
|`--record-path`|記錄的 `.cs` 檔案所在的資料夾|
|`--excel-path`|Excel 檔案所在的資料夾|
|`--output-path`|寫入 CSV 的資料夾。不存在時會建立|

這個命令和資料人員在自己的 PC 上執行的命令相同。錯誤的讀法在[擷取並確認資料](../guide-data/02-extract.md)中說明。

### 結束代碼

|結束代碼|意義|
|-|-|
|`0`|擷取成功，並已寫入 CSV|
|`1`|失敗。工作表或記錄有錯誤、引數不正確，或指定的路徑不存在|

- **只要有一個錯誤，就不會寫入任何 CSV**。不會發生只有部分工作表重新擷取的資料夾進入下一個步驟的情況。
- 輸出資料夾中原有的舊 CSV 在擷取失敗後仍會保留。如果不確認結束代碼就進入下一個步驟，會使用到舊的 CSV，因此請設定成結束代碼不是 0 時就停止管線。

### 依資料夾分開存放擷取結果

指定 `--version` 時，會在輸出資料夾下建立該名稱的資料夾，並把 CSV 寫入其中。想依建置編號或日期分開存放結果時使用。

```bash
./ExcelColumnExtractor.exe --record-path ./Records --excel-path ./Excels --output-path ./csv --version 1.2.0
```

|引數|意義|
|-|-|
|`--version`|要在輸出資料夾下建立的資料夾名稱。這個範例會把 CSV 寫入 `./csv/1.2.0`|
|`--force`|即使 `--version` 指定的資料夾中已有檔案，也會覆蓋|

`--version` 指定的資料夾中已有檔案時，擷取工具不會覆蓋，而是失敗。需要以相同名稱重新擷取時，請一併指定 `--force`。

### 日誌

擷取工具會把日誌輸出到主控台。以 `--log-path` 指定資料夾時，也會寫入檔案。

日誌的訊息會依執行管線的 OS 顯示語言而定。把日誌固定為一種語言的方法在[安裝](../reference/installation.md#工具所顯示訊息的語言)中說明。

## 3. 載入檢查

外鍵或檢視這類需要與其他工作表的值比對的檢查，擷取工具不會執行，而是在載入資料時執行。以程式碼撰寫的 `Validate` 也只在載入時執行。只在載入時執行的檢查如下。

- 套用了 `[ForeignKey]` 與 `[SwitchForeignKey]` 的欄，其值是否存在於所指向的資料表
- 在資料表上覆寫的 `Validate`
- 在繼承 `StaticDataManager` 的型別上覆寫的 `Validate`
- 檢視的建構函式，以及在檢視上覆寫的 `Validate`

只要加入一個把擷取出的 CSV 載入一次的測試，這些檢查也能在部署前執行。

```csharp
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public class StaticDataLoadTests
{
    [Fact]
    public async Task ExtractedCsv_Loads()
    {
        var staticData = new GameStaticData(NullLogger<GameStaticData>.Instance);

        await staticData.LoadAsync("./csv");
    }
}
```

```bash
dotnet test
```

- `LoadAsync` 會載入並驗證 TableSet 的所有資料表。如果有 ViewSet，也會建置並驗證所有檢視。有錯誤時會擲回例外狀況，測試因此失敗。
- 請依執行測試的位置修改 `"./csv"`，讓它指向步驟 2 的輸出資料夾。
- 沒有另外的測試專案時，在程式的啟動程式碼中呼叫 `LoadAsync` 也能執行相同的檢查。不過這種做法要到部署之後才會知道錯誤。

外鍵錯誤和擷取工具的錯誤採用相同的形式，會指出是哪個工作表的哪個值。

```
Sheet 'Quests' of workbook 'GameItems': Value '9' of 'QuestRecord.RewardItemId' not found in 'ItemTable.Id'.
```

宣告外鍵的方法在[資料表之間的參考驗證](./02-foreign-keys.md)中說明，載入時執行的檢查與例外狀況在[載入與查詢](./03-load.md)中說明。

## 擷取出的 CSV 的存放位置

擷取出的 CSV 要放在哪裡，Sdp 不做規定。只要程式能從傳給 `LoadAsync` 的資料夾讀到 CSV 即可。通常會從以下做法中選擇一種。

- 與建置出的組件一起部署。
- 提交到存放庫，與程式碼一起做版本管理。
- 依版本上傳到存放庫以外的儲存位置，由程式在啟動時下載。

Unity 專案中 CSV 的存放位置在[在 Unity 中使用](./06-unity.md)中說明。

## 選用：更新標準表頭檔案

團隊中如果有結構描述複雜的記錄，也可以在管線中重新產生標準表頭檔案。每次記錄變更時執行下列命令，並把結果固定放在同一個位置，修改工作表的人不必自己執行標準表頭產生工具，也能找到最新的表頭。

```bash
./StaticDataHeaderGenerator.exe all-header --record-path ./Records --output-file ./Headers/AllHeaders.md
```

|引數|意義|
|-|-|
|`all-header`|為所有套用了 `[StaticDataRecord]` 的記錄產生表頭的命令|
|`--record-path`|記錄的 `.cs` 檔案所在的資料夾|
|`--output-file`|寫入表頭的 Markdown 檔案。資料夾不存在時會建立|

標準表頭產生工具同樣在成功時傳回 `0`，失敗時傳回 `1`。這個步驟只有需要的團隊才加入。手動填寫表頭的團隊，或由每個人各自執行標準表頭產生工具的團隊不需要。標準表頭的規則與用法在[產生與使用標準表頭](../guide-common/standard-header.md)中說明。

## 設定範例

本節的設定只是一個範例，不是 Sdp 強制要求的設定。存放庫、分支與部署方式請依團隊的情況決定。

這個範例的設定讓資料人員與程式人員不必互相等待就能提交變更，並假設團隊把 Excel 與程式碼放在不同的存放庫。

兩個存放庫各有兩個分支。

|分支|意義|
|-|-|
|`latest`|作業人員合併的分支。與另一個存放庫尚未一致的變更也可以先合併|
|`stable`|指向最後一次部署成功的提交。不由人修改，而由 CI 移動|

![建置管線的設定範例。Excel 或程式碼的 latest 變更時，經過專案建置、標準表頭產生、CSV 擷取、載入檢查、部署，再升階到 stable。](./images/build-pipeline-flow.svg)

黃色方塊是作業人員做的事，藍色方塊是 CI 執行的步驟，紫色方塊是存放產物的儲存位置。

1. 以程式碼的 `latest` 建置專案。只有 Excel 變更的執行也要建置，因為載入檢查是用建置出的程式碼載入 CSV。
2. 記錄有變更時產生標準表頭。擷取失敗時，隨失敗通知一併送出。這是只有需要的團隊才加入的步驟。
3. 以 Excel 的 `latest` 與記錄的 `latest` 擷取 CSV，並上傳到儲存位置。
4. 下載上傳的 CSV，執行載入檢查。
5. 部署通過檢查的程式碼與 CSV。
6. 部署成功後，把程式碼與 Excel 的 `stable` 移到這次執行所用的提交。這稱為升階。

任何一個步驟失敗時，都會停止管線並通知作業人員。由於不升階，`stable` 不會改變。

合併到 `latest` 之前，不要求通過這些檢查。即使只靠其中一方的變更會讓擷取失敗，也要能先合併，才不必等待另一方。

升階不會新建或上傳任何東西，只是讓 `stable` 指向已經存在的提交。CSV 是由程式碼與 Excel 產出的產物，所以不升階。

升階的提交是管線開始時取得的提交。執行期間即使有新的變更合併到 `latest`，那些變更也會留到下一次執行再檢查。

變更最好拆小並經常合併。變更小，失敗時容易找到原因，可以立刻修正。`latest` 一通過就會部署，其他作業人員的變更也不必久等。

### 需要一併設定的項目

建立管線時，請一併設定以下三項。

- 讓管線一次只執行一個。兩次執行同時進行時，先開始的執行可能較晚升階，使 `stable` 退回到較舊的提交。
- 擷取時把管線的執行編號傳給 `--version`，讓每次執行的 CSV 資料夾分開。把該資料夾上傳到儲存位置，載入檢查與部署只使用這次執行的資料夾。`--version` 在[依資料夾分開存放擷取結果](#依資料夾分開存放擷取結果)中說明。
- 標準表頭只讀取記錄的 `.cs` 檔案來產生。因此記錄是否變更，要看這次執行納入的變更有沒有修改記錄資料夾中的檔案。記錄資料夾沒有變動，標準表頭也不會變，所以跳過這個步驟。

### 其中一方的變更先合併的情況

這是程式人員先在記錄中新增欄的情況。工作表中沒有表頭，因此擷取失敗。資料人員參照標準表頭在工作表中加入欄之後就會通過。

![程式人員先新增欄的情況。1. 程式人員在記錄中新增欄，並合併到程式碼的 latest。CI 產生標準表頭，但工作表中沒有表頭，因此 CSV 擷取失敗。2. CI 把新的表頭通知資料人員。不升階，stable 維持不變。3. 資料人員在 Excel 中新增欄，並合併到 Excel 的 latest。CI 的建置、擷取、載入檢查、部署全部成功。4. CI 把程式碼與 Excel 升階到 stable。](./images/merge-order-code-first.svg)

這是資料人員先在工作表中新增欄的情況。擷取工具不會擷取記錄中沒有的欄，因此不會失敗，可以直接部署。這時的 CSV 中沒有新的欄。在記錄中新增欄之後，從下一次部署的 CSV 起才會包含新的欄。

![資料人員先新增欄的情況。1. 資料人員在 Excel 中新增欄，並合併到 Excel 的 latest。記錄中沒有的欄會被忽略，CI 的建置、擷取、載入檢查、部署全部成功。2. CI 把程式碼與 Excel 升階到 stable。3. 程式人員在記錄中新增欄，並合併到程式碼的 latest。CI 的建置、標準表頭產生、擷取、載入檢查、部署全部成功。4. CI 把程式碼與 Excel 升階到 stable。](./images/merge-order-data-first.svg)

這是資料人員先變更工作表欄名的情況。記錄尋找的是舊名稱，因此擷取失敗。程式人員修改記錄之後，兩項變更會一起部署。程式碼先變更的情況只是順序相反，結果相同。

![資料人員先變更欄名的情況。1. 資料人員變更 Excel 的欄名，並合併到 Excel 的 latest。記錄仍是舊名稱，因此 CI 的 CSV 擷取失敗。2. CI 通知程式人員需要變更記錄。不升階，stable 維持不變。3. 程式人員變更記錄的欄名，並合併到程式碼的 latest。CI 的建置、標準表頭產生、擷取、載入檢查、部署全部成功。4. CI 把程式碼與 Excel 升階到 stable。](./images/merge-order-rename.svg)

## 接下來閱讀

- 擷取工具與標準表頭產生工具的所有選項在 [`ExcelColumnExtractor`](../reference/tools/ExcelColumnExtractor.md) 與 [`StaticDataHeaderGenerator`](../reference/tools/StaticDataHeaderGenerator.md) 中說明。
- 建置、擷取、載入時所做檢查的完整清單在[驗證](../reference/validation.md)中說明。
- Unity 專案的設定在[在 Unity 中使用](./06-unity.md)中說明。

---

[目錄](../README.md)
