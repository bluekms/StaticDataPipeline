<!-- source: Docs/ko/guide-common/standard-header.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# 產生與使用標準表頭

本文件說明如何以標準表頭產生工具，為結構描述複雜的記錄產生表頭並放入工作表。這是資料人員與程式人員共同閱讀的文件。

## 標準表頭

Sdp 以名稱對應工作表的欄與記錄的參數。名稱相同時，該欄的資料就會放入該參數。

資料在工作表中分欄填寫，程式則把這些欄組合成記錄中的記錄或陣列這類資料結構來使用。以欄名表達多個欄各自放在資料結構的哪個位置，就是**標準表頭**。

資料結構單純時，只要把欄名寫得和參數名稱相同就夠了。

```csharp
[StaticDataRecord("GameItems", "Items")]
public sealed partial record ItemRecord(
    [Key] int Id,
    string Name,
    int Price);
```

|       | **A** | **B**  | **C** |
|-------|-------|--------|-------|
| **1** | Id    | Name   | Price |
| **2** | 1     | Potion | 100   |

這種表頭用手寫即可。

像科目與分數這樣，多欄構成一個群組，而且群組重複出現時，表頭就會變長。以下範例中，一名學生有兩個或三個科目與分數的群組。

```csharp
[StaticDataRecord("StudentReport", "Grades")]
public sealed partial record StudentRecord(
    [Key] int Id,
    string Name,
    [Length(2, 3)] ImmutableArray<SubjectScore> Subjects);

public sealed partial record SubjectScore(string Subject, int Score);
```

|       | **A** | **B** | **C**               | **D**             | **E**               | **F**             | **G**               | **H**             |
|-------|-------|-------|---------------------|-------------------|---------------------|-------------------|---------------------|-------------------|
| **1** | Id    | Name  | Subjects[0].Subject | Subjects[0].Score | Subjects[1].Subject | Subjects[1].Score | Subjects[2].Subject | Subjects[2].Score |
| **2** | 1     | Alice | Math                | 90                | English             | 85                | Science             | 88                |

產生標準表頭的規則如下。

|記錄的宣告|標準表頭|
|-|-|
|單一值參數|參數名稱|
|巢狀記錄|像 `Parent.Child` 這樣以 `.` 連接|
|分開寫在多個儲存格的集合|像 `Name[0]`、`Name[1]` 這樣加上編號。元素是記錄時，會接續為 `Subjects[0].Subject`、`Subjects[0].Score`|
|連續寫在一個儲存格的集合（`[SingleColumnCollection]`）|一個參數名稱|
|欄名與參數名稱不同時（`[ColumnName]`）|寫在 `[ColumnName("工作表的欄名")]` 中的名稱|

群組的參數增加，或群組數量改變時，表頭就必須從頭重新對齊。這項工作由**標準表頭產生工具** `StaticDataHeaderGenerator` 代勞。

## 產生表頭

標準表頭產生工具會讀取記錄 `.cs` 檔案，把標準表頭產生為 Markdown 文件。請在記錄宣告完成之後執行。可執行檔和擷取工具放在同一個工具 zip 中。

產生單一記錄的表頭時，使用 `header` 命令。

```bash
./StaticDataHeaderGenerator.exe header --record-path ./Records --record-name StudentRecord --output-file ./Headers/Student.md
```

|引數|意義|
|-|-|
|`header`|產生單一記錄表頭的命令|
|`--record-path`|記錄 `.cs` 檔案所在的資料夾|
|`--record-name`|要產生表頭的記錄名稱|
|`--output-file`|寫入表頭的 Markdown 檔案。省略時只輸出到主控台|

會產生 `./Headers/Student.md`。

````markdown
# StaticDataHeaderGenerator Results

## StudentRecord
- Excel File: `StudentReport.xlsx`
- Sheet Name: `Grades`

### Headers (List)
- Id
- Name
- Subjects[0].Subject
- Subjects[0].Score
- Subjects[1].Subject
- Subjects[1].Score
- Subjects[2].Subject
- Subjects[2].Score

### Headers (TSV)
```
Id	Name	Subjects[0].Subject	Subjects[0].Score	Subjects[1].Subject	Subjects[1].Score	Subjects[2].Subject	Subjects[2].Score
```
````

- `Headers (List)` 是每行一個表頭的清單，用於目視確認。
- `Headers (TSV)` 是以 Tab 字元連接表頭的一行，用於貼到工作表。

要一次產生所有套用了 `[StaticDataRecord]` 的記錄的表頭時，使用 `all-header` 命令。一個檔案中會為每個記錄各產生一節。

```bash
./StaticDataHeaderGenerator.exe all-header --record-path ./Records --output-file ./Headers/AllHeaders.md
```

|引數|意義|
|-|-|
|`all-header`|產生所有套用了 `[StaticDataRecord]` 的記錄表頭的命令|
|`--record-path`|記錄 `.cs` 檔案所在的資料夾|
|`--output-file`|寫入表頭的 Markdown 檔案|

結構描述變更而修改了記錄時，請重新產生表頭。產生的檔案固定放在同一個位置，任何人都能從那個檔案找到最新的表頭。

## 貼到工作表

1. 開啟產生的 Markdown 檔案，複製該記錄的 `Headers (TSV)` 下方那一行。上下的 ` ``` ` 行不要複製。
2. 在 Excel 檔案的對應工作表中，選取表頭起始的那一個儲存格。
3. 貼上。每遇到一個 Tab 字元就移到下一個儲存格，填滿一列表頭。

貼上之後，請確認表頭與下方的資料是否對應。標準表頭產生工具依記錄的宣告順序產生表頭，並不知道工作表的資料。以下情況如果整行貼上，表頭與資料會錯開。

- 工作表的欄順序與記錄的參數順序不同
- 中間夾著備註這類記錄中沒有的欄

這時請看著 `Headers (List)`，為每一欄填寫對應的表頭，或在貼上之後把資料欄的順序調整成和表頭一致。擷取工具以表頭名稱尋找欄，所以欄的順序採用哪一種都可以。

標準表頭中的欄必須全部在工作表中。只要缺一個，擷取就會失敗，擷取工具會指出缺少哪個表頭。如果有資料尚未準備好的欄，請先和資料人員協調。

## 在表頭確定之前先填資料

即使記錄宣告尚未完成，也可以先填資料。方法是在表頭列的上方放一列，寫上容易辨識的暫時名稱。

如果把標準表頭的起始儲存格定為 B3，工作表就這樣安排。

|       | **A** | **B**  | **C** | **D**    | **E**    | **F**    | **G**    |
|-------|-------|--------|-------|----------|----------|----------|----------|
| **1** |       | 成績單 |       |          |          |          |          |
| **2** |       | 編號   | 姓名  | 數學科目 | 數學分數 | 英文科目 | 英文分數 |
| **3** |       |        |       |          |          |          |          |
| **4** |       | 1      | Alice | Math     | 90       | English  | 85       |
| **5** |       | 2      | Bob   | Math     | 70       | English  | 95       |

- 第 2 列是給人看的暫時名稱。擷取工具不會讀取表頭列上方的列。
- 第 3 列是放標準表頭的位置。記錄完成後，把產生的表頭貼到儲存格 B3。
- 標準表頭產生工具會產生最大個數，也就是三個群組的表頭。像這個工作表一樣只有兩個科目時，貼上後請刪除 `Subjects[2].Subject`、`Subjects[2].Score` 表頭。
- 從第 4 列開始填資料。
- 要把標準表頭的起始儲存格告訴擷取工具。這個工作表是 `--start-cell B3`。寫了暫時名稱的第 2 列不是表頭。

貼上標準表頭之後，第 2 列也可以保留。可以不看冗長的標準表頭，改看第 2 列來辨識欄。

## 集合的個數與表頭

分開寫在多個儲存格的集合，會依 `[Length]` 的寫法，讓標準表頭產生工具產生的表頭群組數量有所不同。

|宣告|標準表頭產生工具產生的表頭|工作表中可放置的群組|
|-|-|-|
|`[Length(3)]`|從 `[0]` 到 `[2]` 共三個|剛好三個|
|`[Length(1, 3)]`|最大個數的三個|一到三個。不使用的群組請刪除表頭|
|沒有 `[Length]`|只有第一個群組 `[0]`|一個以上。視需要接著寫 `[1]`、`[2]`|

- 編號必須從 0 開始連續不中斷。
- `[0]` 一定要有。可以沒有欄的集合，請像 `[Length(0, 3)]` 這樣把最小值宣告為 0。
- 工作表中有超出宣告個數的群組時，擷取失敗。
- 像 `[Length(3, 3)]` 這樣最小值與最大值相同的宣告是錯誤。請寫成 `[Length(3)]`。
- `[Length]` 也可以套用在連續寫在一個儲存格的集合上。這時表頭不變，擷取工具會檢查儲存格中所填值的個數。

## 結構描述變更時

結構描述變更時，記錄與工作表的表頭要一起修改。如果是群組的組成或個數這類資料結構上的改變，請重新產生標準表頭，並反映到工作表的表頭列。

工作表的表頭與記錄不一致時，擷取工具會告知。除了指出缺少哪個表頭，還會並列顯示工作表的表頭與記錄的表頭。以下範例中的粗體字，是本文件為了標出兩者不同之處而加上的。

<pre>
[Error] Sheet 'Grades' of workbook 'StudentReport' (record StudentRecord): Header 'Subjects[0].Subject' not found in the sheet.
Start cell of the header row: A1
Sheet headers: { Id, Name, <b>數學科目</b>, Subjects[0].Score, Subjects[1].Subject, Subjects[1].Score, Subjects[2].Subject, Subjects[2].Score }
Record headers: { Id, Name, <b>Subjects[0].Subject</b>, Subjects[0].Score, Subjects[1].Subject, Subjects[1].Score, Subjects[2].Subject, Subjects[2].Score }
</pre>

## 接下來閱讀

- 標準表頭產生工具的所有選項在 [`StaticDataHeaderGenerator`](../reference/tools/StaticDataHeaderGenerator.md) 中說明。
- 宣告集合與巢狀記錄的方法在[集合](../reference/types/collections.md)與[巢狀記錄](../reference/types/nested-records.md)中說明。
- 修改工作表後的確認方法在[擷取並確認資料](../guide-data/02-extract.md)中說明。

---

[目錄](../README.md)
