# Checking data by extracting it

This document explains how to run the extractor on your own PC to check the data after you edit a sheet and before you submit it. The extractor checks the headers and the cell values while it makes the CSV, so a run shows you right away where something was written wrong.

![The order of editing and checking a sheet. After you edit the sheet, run the extractor. If it succeeds, submit the data. If an error occurs, edit the sheet again.](./images/extract-check-flow.svg)

## Prerequisites

|What you need|Description|
|-|-|
|The extractor `ExcelColumnExtractor.exe`|A single executable. It runs without .NET installed. [Installation](../reference/installation.md) explains how to get it|
|Record folder|The folder with the `.cs` files in which the code author declared the records. Bring the code repository up to date|
|Workbook folder|The folder with the `.xlsx` files to check|

## Run

Give the extractor three folders and run it.

```bash
./ExcelColumnExtractor.exe --record-path ./Records --excel-path ./Excels --output-path ./csv
```

|Argument|Meaning|
|-|-|
|`--record-path`|Folder that contains the record `.cs` files|
|`--excel-path`|Folder that contains the workbooks|
|`--output-path`|Folder to write the CSV to|

For a project whose headers start at a cell other than `A1`, specify the cell decided in the schema with `--start-cell`.

```bash
./ExcelColumnExtractor.exe --record-path ./Records --excel-path ./Excels --output-path ./csv --start-cell B3
```

- **You can run it while the workbook is open.** But it reads only what is saved. After you edit, save and then run.
- You use the same command every time, so if you make it a `.bat` file, you can run it with a double-click.

```bat
@echo off
ExcelColumnExtractor.exe --record-path .\Records --excel-path .\Excels --output-path .\csv
pause
```

## On success

The last line shows the completion message.

```
[Information] Extraction completed (1061ms)
```

In the real output, each line starts with a timestamp. The examples in this document omit the timestamp.

In the output folder, a `{file}.{sheet}.csv` is made for each sheet. Open one, and it contains only the columns the program uses.

```
Id,Name,Price,Category
1,Potion,100,Consumable
2,Sword,5000,Weapon
3,Shield,4000,Armor
```

## How to read errors

An error starts with which sheet of which workbook it is about. If a cell value is the problem, the error also gives the cell address and the header name. The extractor reports every error it finds, so one run shows everything that needs correcting.

```
[Error] Sheet 'Items' of workbook 'GameItems' (record ItemRecord): Value '2000000' in cell D3 ('Price') must be between '0' and '1000000'.
[Error] Sheet 'Items' of workbook 'GameItems' (record ItemRecord): Value 'weapon' in cell E3 ('Category') must be a member of enum 'ItemCategory'.
[Error] Sheet 'Items' of workbook 'GameItems' (record ItemRecord): Value 'four thousand' in cell D4 ('Price') cannot be read as int.
[Error] Extraction failed for 1 record(s). No CSV files were written.
```

These errors mean that the values of cells D3, E3, and D4 in the `Items` sheet of `GameItems.xlsx` are wrong. Correct the three cells, save, and run again.

- Errors appear in order of workbook name, then sheet name. Within one sheet, cell value errors come first in order of row, then column, and duplicate keys come after them.
- If there is even one error, no CSV is made at all.
- For a sheet with a wrong header, only the header errors are reported, and the cell values are checked after the header is corrected. So another error can appear when you correct the errors and run again. Repeat until the completion message appears.

Error messages follow the display language of the PC. They appear in English, Chinese (Simplified, Traditional), Japanese, and Korean, and in English for any other language. The examples in this document are in English. [Installation](../reference/installation.md#language-of-the-messages-from-the-tools) explains how to lock the language.

### Common errors

|Error|Cause|Fix|
|-|-|-|
|`Header 'Price' not found in the sheet.`|A column the program uses is not in the sheet, or the header name is different|Correct the header name to the name decided in the schema. Below the error, the headers of the sheet and the headers of the record appear side by side, so compare them|
|`Header case does not match. Record header: 'Price', sheet header: 'price'`|The case of the header is different|Make it the same as the record header|
|`Value 'weapon' in cell E3 ('Category') must be a member of enum 'ItemCategory'.`|A name that is not in the list was written in an enum column. Often only the case is different. If you wrote a number, this column is neither a key column nor a column that points to a key column, so you can write only a name|Correct it to the name decided in the schema|
|`Value 'Lightning' in cell A3 ('Id') must be a member of enum 'SkillId' or an integer of its underlying type (int).`|A value that is neither a name nor a number was written in a key column or in an enum column that points to a key column. A number that the type in the parentheses cannot hold and a value with leading or trailing whitespace also cause this error|Correct it to a name or a number decided in the schema|
|`Value 'five thousand' in cell D3 ('Price') cannot be read as int.`|A value that is not a number was written in a numeric column|Correct it to a number|
|`Value '2000000' in cell D3 ('Price') must be between '0' and '1000000'.`|The value is outside the range decided in the schema|Correct it to a value within the range. If the range has to change, tell the code author|
|`Column 'Tags[3]' exceeds the maximum count (3) declared with [Length] for 'Tags'.`|A column that holds several values has more numbered columns than the count decided in the schema|Delete the extra numbered columns. If you need more numbered columns, tell the code author|
|`Duplicate key 'Id' = '1' (rows 2, 3).`|A column that must be different in every row has the same value twice|Correct one of the two values|
|`Duplicate key 'Id' = '1', '01' (rows 2, 4).`|The text written is different, but the program reads it as the same value. `1` and `01` in a numeric column are one such case|Correct one of the two values|
|`Sheet 'Items' not found in workbook 'GameItems'. Sheets in the workbook: Item`|The sheet name differs from the name decided in the schema|Correct the sheet name|

The error about a missing header appears as follows. If the sheet headers are empty, make sure that the start cell of the header is correct.

```
[Error] Sheet 'Items' of workbook 'GameItems' (record ItemRecord): Header 'Price' not found in the sheet.
Start cell of the header row: A1
Sheet headers: { Id, Name, Memo, Cost, Category, Tags }
Record headers: { Id, Name, Price, Category, Tags }
```

### Errors on the record side

Sometimes an error points to the record declaration, not to the sheet. In that case, there is nothing to correct in the sheet, so pass the error message to the code author.

## What the extractor does not check

**The extractor does not check columns that point to values in another sheet.** An example is the check that the reward item ID of a quest really exists in the item sheet. The extractor reads sheets one at a time, so it does not know the values of other sheets.

This check is done when the data is loaded. If extraction succeeded but an error like this appeared after you submitted the data, check the values in both the sheet that points and the sheet that is pointed to. The error tells you which value of which sheet, in the same shape as the extractor errors.

```
Sheet 'Quests' of workbook 'GameItems': Value '9' of 'QuestRecord.RewardItemId' not found in 'ItemTable.Id'.
```

## What to read next

- [`ExcelColumnExtractor`](../reference/tools/ExcelColumnExtractor.md) explains all options of the extractor.
- [Validation](../reference/validation.md) explains the full list of checks done at extraction and at load.
- For sheets with long headers, read [Generating and using standard headers](../guide-common/standard-header.md).

---

[Contents](../README.md)
