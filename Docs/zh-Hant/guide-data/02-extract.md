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
[Information] 擷取完成 (1061ms)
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

錯誤的開頭會指出是哪個 Excel 檔案的哪個工作表。問題出在儲存格的值時，會一併告知儲存格位址與表頭名稱。擷取工具會回報找到的所有錯誤，所以執行一次就能看到所有需要修改的地方。

```
[Error] Excel 檔案 'GameItems' 的工作表 'Items'（記錄 ItemRecord）：儲存格 D3 ('Price') 的值 '2000000' 必須介於 '0' 與 '1000000' 之間。
[Error] Excel 檔案 'GameItems' 的工作表 'Items'（記錄 ItemRecord）：儲存格 E3 ('Category') 的值 'weapon' 必須是 enum 'ItemCategory' 的成員。
[Error] Excel 檔案 'GameItems' 的工作表 'Items'（記錄 ItemRecord）：無法將儲存格 D4 ('Price') 的值 '四千' 讀取為 int 型別。
[Error] 擷取失敗。發生錯誤的記錄 1 個。沒有寫入任何 CSV 檔案。
```

這些錯誤表示 `GameItems.xlsx` 的 `Items` 工作表中，儲存格 D3、E3、D4 的值有誤。請修改這三個儲存格並儲存，然後再執行一次。

- 錯誤依 Excel 檔案名稱、工作表名稱的順序顯示。同一個工作表中，先依列、欄的順序顯示儲存格值的錯誤，重複的鍵顯示在這些錯誤之後。
- 只要有一個錯誤，就不會產生任何 CSV。
- 表頭有誤的工作表只回報表頭錯誤，儲存格的值要等表頭修正之後才檢查。因此修正錯誤後再次執行時可能出現其他錯誤，請重複到完成訊息出現為止。

錯誤訊息依 PC 的顯示語言而定。會以中文（繁體、簡體）、英文、日文、韓文顯示，其他語言則以英文顯示。本文件的範例為繁體中文。固定語言的方法在[安裝](../reference/installation.md#工具所顯示訊息的語言)中說明。

### 常見的錯誤

|錯誤|原因|修正方法|
|-|-|-|
|`工作表中沒有表頭 'Price'。`|程式使用的欄不在工作表中，或表頭名稱不同|把表頭名稱改成結構描述中定好的名稱。錯誤下方會並列顯示工作表的表頭與記錄的表頭，請加以比較|
|`表頭的大小寫不一致。記錄表頭：'Price'，工作表表頭：'price'`|表頭的大小寫不同|改成和記錄表頭相同|
|`儲存格 E3 ('Category') 的值 'weapon' 必須是 enum 'ItemCategory' 的成員。`|在 enum 欄填了清單中沒有的名稱。多半是大小寫不同。如果填的是數值，表示這一欄既不是鍵欄，也不是指向鍵欄的欄，因此只能填寫名稱|改成結構描述中定好的名稱|
|`儲存格 A3 ('Id') 的值 'Lightning' 必須是 enum 'SkillId' 的成員或其基礎型別 (int) 的整數。`|在鍵欄或指向鍵欄的 enum 欄填了既不是名稱也不是數值的值。括號中的型別無法容納的數值、前後有空白的值也會出現這個錯誤|改成結構描述中定好的名稱或數值|
|`無法將儲存格 D3 ('Price') 的值 '五千' 讀取為 int 型別。`|在數值欄填了不是數值的值|改成數值|
|`儲存格 D3 ('Price') 的值 '2000000' 必須介於 '0' 與 '1000000' 之間。`|值超出結構描述中定的範圍|改成範圍內的值。如果範圍需要變更，請通知程式人員|
|`欄 'Tags[3]' 超過了以 [Length] 為 'Tags' 宣告的最大個數（3）。`|存放多個值的欄，其帶編號的欄比結構描述中定的個數多|刪除超出的欄。需要更多欄時，請通知程式人員|
|`鍵欄 'Id' 的值 '1' 在第 2 列和第 3 列重複。`|每一列都必須不同的欄中，相同的值出現了兩次|修改其中一邊的值|
|`鍵欄 'Id' 的值 '1', '01' 在第 2 列和第 4 列重複。`|填寫的文字不同，但程式會讀成同一個值。數值欄中的 `1` 和 `01` 就是這樣|修改其中一邊的值|
|`Excel 檔案 'GameItems' 中沒有工作表 'Items'。該 Excel 檔案中的工作表：Item`|工作表名稱和結構描述中定的名稱不同|修改工作表名稱|

找不到表頭的錯誤會如下顯示。如果工作表表頭是空白的，請確認表頭的起始儲存格是否正確。

```
[Error] Excel 檔案 'GameItems' 的工作表 'Items'（記錄 ItemRecord）：工作表中沒有表頭 'Price'。
表頭列的起始儲存格：A1
工作表表頭：{ Id, Name, Memo, Cost, Category, Tags }
記錄表頭：{ Id, Name, Price, Category, Tags }
```

### 記錄這一側的錯誤

有時錯誤指的不是工作表，而是記錄宣告。這時工作表中沒有需要修改的地方，請把錯誤訊息轉告程式人員。

## 擷取工具不檢查的項目

**指向其他工作表的值的欄，擷取工具不會檢查**。例如任務的獎勵道具 ID 是否真的存在於道具工作表，就屬於這種檢查。擷取工具一次只讀取一個工作表，因此不知道其他工作表的值。

這項檢查在載入資料時執行。如果擷取成功，提交之後卻出現這種錯誤，請一併確認指向方與被指向方兩個工作表的值。錯誤會以和擷取工具相同的形式，告知是哪個工作表的哪個值。

```
Excel 檔案 'GameItems' 的工作表 'Quests'：'ItemTable.Id' 中沒有 'QuestRecord.RewardItemId' 的值 '9'。
```

## 接下來閱讀

- 擷取工具的所有選項在 [`ExcelColumnExtractor`](../reference/tools/ExcelColumnExtractor.md) 中說明。
- 擷取與載入時所做檢查的完整清單在[驗證](../reference/validation.md)中說明。
- 表頭很長的工作表請閱讀[產生與使用標準表頭](../guide-common/standard-header.md)。

---

[目錄](../README.md)
