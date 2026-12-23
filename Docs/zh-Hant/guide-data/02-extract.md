<!-- source: Docs/ko/guide-data/02-extract.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# 擷取並確認資料

本文件說明修改工作表後，在提交之前於自己的 PC 上執行擷取工具確認資料的方法。擷取工具在產生 CSV 的同時會檢查表頭與儲存格的值，執行一次就能立刻知道哪裡寫錯。

![修改並確認工作表的順序。修改工作表後執行擷取工具。成功就提交資料，發生錯誤就再次修改工作表。](./images/extract-check-flow.svg)

## 準備工作

|所需項目|說明|
|-|-|
|擷取工具 `ExcelColumnExtractor.exe`|只有一個可執行檔。不必安裝 .NET 就能執行。下載方法在[安裝](../reference/installation.md)中說明|
|記錄資料夾|程式人員宣告記錄的 `.cs` 檔案所在的資料夾。請先把程式碼存放庫更新到最新|
|Excel 資料夾|要確認的 `.xlsx` 檔案所在的資料夾|

## 執行

把三個資料夾告訴擷取工具後執行。

```bash
./ExcelColumnExtractor.exe --record-path ./Records --excel-path ./Excels --output-path ./csv
```

|引數|意義|
|-|-|
|`--record-path`|記錄 `.cs` 檔案所在的資料夾|
|`--excel-path`|Excel 檔案所在的資料夾|
|`--output-path`|寫入 CSV 的資料夾|

如果專案的表頭不是從 `A1` 開始，請以 `--start-cell` 指定結構描述中定好的儲存格。

```bash
./ExcelColumnExtractor.exe --record-path ./Records --excel-path ./Excels --output-path ./csv --start-cell B3
```

- **Excel 檔案開著時也可以執行**。不過只會讀取已儲存的內容。修改後請先儲存再執行。
- 每次都用相同的命令，所以做成 `.bat` 檔案後，按兩下就能執行。

```bat
@echo off
ExcelColumnExtractor.exe --record-path .\Records --excel-path .\Excels --output-path .\csv
pause
```

## 成功時

最後一行會顯示完成訊息。

```
[Information] Extraction completed (1061ms)
```

實際輸出的每一行前面都有時間。本文件的範例省略了時間。

輸出資料夾中會為每個工作表產生 `{檔案}.{工作表}.csv`。打開來看，裡面只有程式使用的欄。

```
Id,Name,Price,Category
1,Potion,100,Consumable
2,Sword,5000,Weapon
3,Shield,4000,Armor
```

## 錯誤的讀法

錯誤的開頭會指出是哪個 Excel 檔案的哪個工作表。問題出在儲存格的值時，會一併告知儲存格位址與表頭名稱。

```
[Error] Sheet 'Items' of workbook 'GameItems' (record ItemRecord): Value '2000000' in cell D3 ('Price') must be between '0' and '1000000'.
[Error] Extraction failed for 1 record(s). No CSV files were written.
```

這個錯誤表示 `GameItems.xlsx` 的 `Items` 工作表中，儲存格 D3 的值超出範圍。請修改儲存格 D3 並儲存，然後再執行一次。

只要有一個錯誤，就不會產生任何 CSV。修正錯誤後再次執行時可能出現其他錯誤，請重複到完成訊息出現為止。

錯誤訊息依 PC 的顯示語言而定。會以中文（繁體、簡體）、英文、日文、韓文顯示，其他語言則以英文顯示。本文件的範例為英文。固定語言的方法在[安裝](../reference/installation.md#工具所顯示訊息的語言)中說明。

### 常見的錯誤

|錯誤|原因|修正方法|
|-|-|-|
|`Header 'Price' not found in the sheet.`|程式使用的欄不在工作表中，或表頭名稱不同|把表頭名稱改成結構描述中定好的名稱。錯誤下方會並列顯示工作表的表頭與記錄的表頭，請加以比較|
|`Header case does not match. Record header: 'Price', sheet header: 'price'`|表頭的大小寫不同|改成和記錄表頭相同|
|`Value 'weapon' in cell E3 ('Category') must be a member of enum 'ItemCategory'.`|在 enum 欄填了清單中沒有的名稱。多半是大小寫不同|改成結構描述中定好的名稱|
|`Value '五千' in cell D3 ('Price') cannot be read as int.`|在數值欄填了不是數值的值|改成數值|
|`Value '2000000' in cell D3 ('Price') must be between '0' and '1000000'.`|值超出結構描述中定的範圍|改成範圍內的值。如果範圍需要變更，請通知程式人員|
|`Column 'Tags[3]' exceeds the maximum count (3) declared with [Length] for 'Tags'.`|存放多個值的欄，其帶編號的欄比結構描述中定的個數多|刪除超出的欄。需要更多欄時，請通知程式人員|
|`Duplicate key 'Id' = '1' (rows 2, 3).`|每一列都必須不同的欄中，相同的值出現了兩次|修改其中一邊的值|
|`Sheet 'Items' not found in workbook 'GameItems'. Sheets in the workbook: Item`|工作表名稱和結構描述中定的名稱不同|修改工作表名稱|

找不到表頭的錯誤會如下顯示。如果工作表表頭是空白的，請確認表頭的起始儲存格是否正確。

```
[Error] Sheet 'Items' of workbook 'GameItems' (record ItemRecord): Header 'Price' not found in the sheet.
Start cell of the header row: A1
Sheet headers: { Id, Name, Memo, Cost, Category, Tags }
Record headers: { Id, Name, Price, Category, Tags }
```

### 記錄這一側的錯誤

有時錯誤指的不是工作表，而是記錄宣告。這時工作表中沒有需要修改的地方，請把錯誤訊息轉告程式人員。

## 擷取工具不檢查的項目

**指向其他工作表的值的欄，擷取工具不會檢查**。例如任務的獎勵道具 ID 是否真的存在於道具工作表，就屬於這種檢查。擷取工具一次只讀取一個工作表，因此不知道其他工作表的值。

這項檢查在載入資料時執行。如果擷取成功，提交之後卻出現這種錯誤，請一併確認指向方與被指向方兩個工作表的值。錯誤會以和擷取工具相同的形式，告知是哪個工作表的哪個值。

```
Sheet 'Quests' of workbook 'GameItems': Value '9' of 'QuestRecord.RewardItemId' not found in 'ItemTable.Id'.
```

## 接下來閱讀

- 擷取工具的所有選項在 [`ExcelColumnExtractor`](../reference/tools/ExcelColumnExtractor.md) 中說明。
- 擷取與載入時所做檢查的完整清單在[驗證](../reference/validation.md)中說明。
- 表頭很長的工作表請閱讀[產生與使用標準表頭](../guide-common/standard-header.md)。

---

[目錄](../README.md)
