# Writing sheets

This document explains how a data author fills in an Excel sheet. Only the one header row must follow rules, and you can write the rest of the sheet as you like.

## Designing the data schema

The data author and the code author design the data schema together. After they decide on the items below, the data author can work on the workbook and the code author on the C# declarations without waiting for each other. When you change the schema later, tell each other.

|What to decide|Description|
|-|-|
|Workbook name and sheet names|The record declaration needs them. They must match exactly, including case|
|Column names|The names written in the header of the sheet. They must match exactly, including case|
|Start cell of the header|Examples: `A1`, `B3`. Sheets are easier to manage when all sheets of a project start at the same cell|
|Values allowed in enum columns|The list of names for a column that takes one of a fixed set of names. If a key column is an enum column, also decide whether to write a name or a number|
|How to write columns that hold several values, and how many|Decide whether to write the values in one cell joined by a separator or to spread them over several cells. Also decide how many values can be written. You can decide on an exact count, or on a range such as 1 to 3|
|Columns that can have no value, and their marker|Decide which columns can have no value and what to write in the cell when there is none. Decide on a marker such as `-`, `x`, or `none` so that `0` or `-1` is not used to mean no value in a numeric column|
|Range and format of values|Rules such as a price of 0 or more and a date in `yyyy-MM-dd`. If the schema defines them, extraction checks them|

## Basic shape of a sheet

Write one header row and fill in the data below it.

|       | **A** | **B**  | **C**        | **D** | **E**      |
|-------|-------|--------|--------------|-------|------------|
| **1** | Id    | Name   | Memo         | Price | Category   |
| **2** | 1     | Potion | Healing item | 100   | Consumable |
| **3** | 2     | Sword  | Basic sword  | 5000  | Weapon     |
| **4** | 3     | Shield | Basic shield | 4000  | Armor      |

- Row 1 is the header, and the data starts at row 2.
- In the header, write the column names decided in the schema. `price` and `Price` are different names.
- `Memo` is a column the program does not use. Extraction does not read such columns, so you can use them freely for memos or reference calculations.

## Start cell of the header

The header does not have to start at `A1`. You can leave the top and the left empty and write a sheet title or a description there.

|       | **A** | **B**                         | **C**  | **D**        | **E** | **F**      |
|-------|-------|-------------------------------|--------|--------------|-------|------------|
| **1** |       | Item table                    |        |              |       |            |
| **2** |       | Information on the shop items |        |              |       |            |
| **3** |       | Id                            | Name   | Memo         | Price | Category   |
| **4** |       | 1                             | Potion | Healing item | 100   | Consumable |

In this sheet, the header starts at cell B3. The extractor does not read column `A` or rows 1 and 2. It reads data from the row directly below the header row.

You specify the start cell of the header with `--start-cell` when you run the extractor. If you do not specify it, it is `A1`. If the start cell differs between sheets, decide it for each sheet in the schema. The extractor reads such a sheet from the decided cell regardless of `--start-cell`.

## Rules for columns and rows

- **Column order is free.** The extractor finds columns by header name. The order can differ from the order decided in the schema, and columns the program does not use can sit in between.
- **A column the program uses must be in the sheet.** If it is missing, extraction fails.
- **Do not write the same header twice.** If a header that the program uses appears twice in the sheet, extraction fails.
- **You can leave whole rows empty between data.** Among the data rows below the header, the extractor treats a row as absent and skips it when every cell of the columns the program uses is empty. It also skips a row that has values only in columns the program does not use, such as `Memo`.
- **A row with only some cells empty is not skipped and is read as data.** The section directly below explains how the empty cells are handled.

## Columns that can have no value

Some columns can have no value in some rows, as when each item has a maximum stack size but some items have no limit. When you design the schema, decide which columns these are and the marker to write in the cell when there is no value.

|       | **A** | **B**  | **C**    |
|-------|-------|--------|----------|
| **1** | Id    | Name   | MaxStack |
| **2** | 1     | Potion | 99       |
| **3** | 2     | Sword  | -        |

In this sheet, the marker for `MaxStack` is `-`. The `Sword` in row 3 has no maximum stack size.

- **Do not use `0` or `-1` to mean no value in a numeric column.** You could not tell it apart from a real value of `0`. Decide on a marker that is never used as a real value, a character or a word such as `-`, `x`, or `none`.
- **Write the marker exactly as decided.** If you leave the cell empty or write `x` in a column whose marker is `-`, extraction fails. If the marker is a word, it must match exactly, including spacing and case.
- **You can also decide that an empty cell is the marker.** In such a column, leave the cell empty when there is no value.

If a column was not decided to be one that can have no value, its cells cannot be empty. If you leave a cell empty in a numeric, enum, or date column, extraction fails. String columns are the only exception: an empty cell is extracted as an empty string.

## enum columns

An enum column, such as `Category`, takes one of a fixed set of names. Write the name in the cell as it is.

Names are case-sensitive. If `Weapon` is the correct name, `weapon` and `WEAPON` are wrong values and extraction fails. The same is true for a name that is not in the list.

You can decide that a key column takes a number instead of a name. The same is true for a column that points to a key column in another sheet. You decide whether to write a name or a number for each column when you design the schema, and you write each cell exactly as decided.

![The order of checking whether you can write a number in a cell of an enum column. In a key column, you write a name or a number, whichever the schema decides. If the schema decides on a number, you can also write a number that is not in the list. In a column that is not a key column but points to a key column in another sheet, you write the cell by the same rules as that key column. In any other column, you can write only a name.](./images/enum-number-flow.svg)

A key column, such as `Id`, is a column whose value must be different in every row, and the schema decides which column is the key column.

If you wrote a number and the message says `must be a member of enum 'ItemCategory'`, that column is neither a key column nor a column that points to a key column. Write a name.

## String cells

In a string cell, you can put a comma, a double quote, or a line break (`Alt+Enter`) as it is. The value is extracted exactly as it appears in the sheet. The same is true for emoji.

If a value has leading or trailing whitespace, the extractor gives a warning. The whitespace is extracted as part of the value, so it causes an error in an enum or date column.

## Columns that hold several values

Sometimes you need to write several values of the same kind in one row, as when one item has several tags. There are two ways to write them, and you decide which one to use for each column when you design the schema.

### Writing in one cell with a separator

|       | **A** | **B**  | **C**           |
|-------|-------|--------|-----------------|
| **1** | Id    | Name   | Tags            |
| **2** | 1     | Potion | heal,consumable |
| **3** | 2     | Sword  | melee, iron     |
| **4** | 3     | Shield |                 |

- When values are added, you only need to append them in the cell.
- Leading or trailing whitespace of a value does not go into the value. When the separator is `,`, `melee, iron` and `melee,iron` are both read as `melee` and `iron`.
- An empty cell means 0 values. For a column whose count is decided in the schema, extraction fails if the number of values written is outside that count or range.
- The default separator is a comma, and you can also decide on another one such as `|` or ` / `. If the values of a column can contain a comma, decide on another separator.

### Writing across several cells

|       | **A** | **B**  | **C**   | **D**      | **E**   |
|-------|-------|--------|---------|------------|---------|
| **1** | Id    | Name   | Tags[0] | Tags[1]    | Tags[2] |
| **2** | 1     | Potion | heal    | consumable | small   |
| **3** | 2     | Sword  | melee   | iron       | starter |

- For the header, add `[0]`, `[1]`, `[2]` in order after the column name. The numbers must continue from 0 with no gaps.
- Each value has its own cell, so you can use the sort and filter of Excel on each value.
- For a column with no decided count, you can continue with `[3]`, `[4]` for as many as you need. But the first numbered column, `[0]`, must be there.
- If the schema decides a count, keep that many numbered columns. If it decides a range, stay within that range. If there are numbered columns beyond the decided count, extraction fails.

## Formulas and formatting

The extractor reads the value stored in the cell. That value can differ from what appears on screen, so follow these rules.

|Situation|Result|Fix|
|-|-|-|
|A column the program uses has a formula|Extraction fails|Paste the result of the formula as values. You can also keep the formula in a column the program does not use and move only the result|
|A numeric cell has percentage, currency, or thousands separator formatting|Warning. A cell that shows `2%` is extracted as `0.02`|Change the cell format to General or enter the value as text|
|A sheet the program uses is hidden|Extraction fails|Unhide the sheet|

The extractor does not check formulas and formatting in columns the program does not use.

### Date and time cells

We recommend that you enter date columns as text. With an Excel date format, the same cell shows as `2026-03-01` or as `3/1/2026` depending on the regional settings of the PC. Text shows exactly as written on any PC and is the same as the extracted value.

- **Before you enter values, change the cell format of the column to Text.** If you write `2026-03-01` in a cell whose format is General, Excel changes it to a date.
- **Write values exactly in the format decided in the schema.** Extraction checks that they match the format.

Extraction still works when cells entered as dates are mixed in. The results below are for a decided format of `yyyy-MM-dd`.

|Input|Result|
|-|-|
|Text `2026-03-01`|Extracted as written|
|Text `2026-3-1`, `2026/03/01`|Extraction fails. A value that differs from the decided format by even one character is wrong|
|A cell entered as a date|Extracted as `2026-03-01` even if it shows as `3/1/2026` on screen|
|A date cell that also contains a time|Extraction fails. The decided format cannot hold a time|

Columns that contain a time follow the same rules as date columns. We recommend that you enter them as text, and you write them exactly in the format decided in the schema. A cell entered with an Excel date or time format is converted to the decided format and extracted. But if the cell contains a part that the decided format cannot hold, extraction fails instead of cutting that part off.

|Column|Example of a decided format|Entered as text|Cell entered with an Excel format|
|-|-|-|-|
|Date|`yyyy-MM-dd`|`2026-03-01`|A cell with only a date is extracted. If it contains a time, extraction fails|
|Date and time|`yyyy-MM-dd HH:mm:ss`|`2026-03-01 10:30:00`|Extracted. A cell with only a date becomes `2026-03-01 00:00:00`|
|Time|`HH:mm`|`13:45`|Extracted as `13:45`. If the cell contains seconds, extraction fails|
|Duration|`hh\:mm`|`02:30`|Extraction fails. Enter durations only as text|

- A **time** is a time of day, such as 13:45 every day, and a **duration** is a length, such as 2 hours 30 minutes. In Excel, both show with the same time format, but you decide the kind of column when you design the schema.
- The format also decides whether to write a time in 24-hour form or with AM and PM, and whether to write seconds. If the format is `HH:mm`, `13:45` is correct, and `1:45 PM` and `13:45:00` are wrong values.

## Records with a complex schema

Some sheets repeat a group of several columns in one row, as when one student has several groups of a subject and a score. The headers of such a sheet get long, like `Subjects[0].Subject`, `Subjects[0].Score`, `Subjects[1].Subject`, `Subjects[1].Score`.

Do not write such headers by hand. Make them with the standard header generator and paste them in. You can also fill in the data before the headers are decided. [Generating and using standard headers](../guide-common/standard-header.md) explains how.

## What to read next

[Checking data by extracting it](./02-extract.md) explains how to check a sheet on your own PC after you edit it and before you submit it.

---

[Contents](../README.md)
