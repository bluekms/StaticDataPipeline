<!-- source: Docs/ko/guide-common/standard-header.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# Generating and using standard headers

This document explains how to make the headers of a record with a complex schema with the standard header generator and put them in a sheet. It is for both data authors and code authors.

## Standard headers

Sdp maps the columns of a sheet to the parameters of a record by name. When the names are the same, the data of that column goes into that parameter.

Data is written in a sheet split into columns, but the program groups those columns into data structures such as a record inside a record or an array. A **standard header** expresses, through column names, where in the data structure each column goes.

When the data structure is simple, it is enough to write the column names the same as the parameter names.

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

You can write such headers by hand.

When several columns form one group, like a subject and a score, and that group repeats, the headers get long. In this example, one student has two or three groups of a subject and a score.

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

The rules for making standard headers are as follows.

|Declaration in the record|Standard header|
|-|-|
|Single-value parameter|The parameter name|
|Nested record|Joined with `.`, as in `Parent.Child`|
|Collection written across several cells|Numbered, as in `Name[0]`, `Name[1]`. If the element is a record, the header continues as `Subjects[0].Subject`, `Subjects[0].Score`|
|Collection written in one cell (`[SingleColumnCollection]`)|One parameter name|
|Column name that differs from the parameter name (`[ColumnName]`)|The name written in `[ColumnName("column name in the sheet")]`|

When the parameters of a group increase or the number of groups changes, you have to match the headers again from the start. The **standard header generator** `StaticDataHeaderGenerator` does this work for you.

## Generating headers

The standard header generator reads the record `.cs` files and makes the standard headers as a Markdown document. Run it after the record declarations are complete. The executable is in the same tools zip as the extractor.

To make the headers of one record, use the `header` command.

```bash
./StaticDataHeaderGenerator.exe header --record-path ./Records --record-name StudentRecord --output-file ./Headers/Student.md
```

|Argument|Meaning|
|-|-|
|`header`|Command that makes the headers of one record|
|`--record-path`|Folder that contains the record `.cs` files|
|`--record-name`|Name of the record to make headers for|
|`--output-file`|Markdown file to write the headers to. If you omit it, the headers are printed only to the console|

`./Headers/Student.md` is created.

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

- `Headers (List)` is a list with one header on each line. Use it to check by eye.
- `Headers (TSV)` is one line of headers joined by tabs. Use it to paste into a sheet.

To make the headers of all records with `[StaticDataRecord]` at once, use the `all-header` command. One file gets one section for each record.

```bash
./StaticDataHeaderGenerator.exe all-header --record-path ./Records --output-file ./Headers/AllHeaders.md
```

|Argument|Meaning|
|-|-|
|`all-header`|Command that makes the headers of all records with `[StaticDataRecord]`|
|`--record-path`|Folder that contains the record `.cs` files|
|`--output-file`|Markdown file to write the headers to|

If the schema changed and you edited a record, generate the headers again. If you always keep the generated file in the same place, anyone can find the latest headers in that file.

## Pasting into a sheet

1. Open the generated Markdown file and copy the one line under `Headers (TSV)` for the record. Do not copy the ` ``` ` lines above and below it.
2. In the corresponding sheet of the workbook, select the one cell where the header starts.
3. Paste. Each tab moves to the next cell, and one header row is filled.

After you paste, make sure that the headers match the data below them. The header generator makes headers in the declaration order of the record and knows nothing about the data in the sheet. In the following cases, if you paste the whole line, the headers and the data do not line up.

- The column order of the sheet differs from the parameter order of the record
- A column that is not in the record, such as a memo, sits in between

In these cases, write the correct header for each column while you look at `Headers (List)`, or paste and then match the order of the data columns to the headers. The extractor finds columns by header name, so either column order works.

All columns in the standard headers must be in the sheet. If even one is missing, extraction fails and the extractor tells you which header is missing. If the data for a column is not ready yet, agree with the data author first.

## Filling in data before the headers are decided

You can fill in data before the record declaration is complete. To do this, keep one row above the header row for temporary names that are easy to recognize.

If you decided that the standard headers start at cell B3, lay out the sheet like this.

|       | **A** | **B**       | **C** | **D**        | **E**      | **F**           | **G**         |
|-------|-------|-------------|-------|--------------|------------|-----------------|---------------|
| **1** |       | Report card |       |              |            |                 |               |
| **2** |       | No.         | Name  | Math subject | Math score | English subject | English score |
| **3** |       |             |       |              |            |                 |               |
| **4** |       | 1           | Alice | Math         | 90         | English         | 85            |
| **5** |       | 2           | Bob   | Math         | 70         | English         | 95            |

- Row 2 holds temporary names for people to read. The extractor does not read rows above the header row.
- Row 3 is the place for the standard headers. When the record is complete, paste the generated headers at cell B3.
- The header generator makes the headers of three groups, the maximum count. If there are two subjects, as in this sheet, delete the `Subjects[2].Subject` and `Subjects[2].Score` headers after you paste.
- Fill in the data from row 4.
- Tell the extractor the cell where the standard headers start. For this sheet, it is `--start-cell B3`. Row 2, with the temporary names, is not a header.

You can keep row 2 after you paste the standard headers. You can then recognize the columns from row 2 instead of the long standard headers.

## Collection counts and headers

For a collection written across several cells, the number of groups in the headers that the header generator makes depends on how you wrote `[Length]`.

|Declaration|Headers that the header generator makes|Groups allowed in the sheet|
|-|-|-|
|`[Length(3)]`|Three, from `[0]` to `[2]`|Exactly three|
|`[Length(1, 3)]`|Three, the maximum count|One to three. Delete the headers of the groups that you do not use|
|No `[Length]`|One, the first group `[0]`|One or more. Continue with `[1]`, `[2]` for as many as you need|

- The numbers must continue from 0 with no gaps.
- `[0]` must be there. For a collection that can have no columns, declare the minimum as 0, as in `[Length(0, 3)]`.
- If the sheet has more groups than the declared count, extraction fails.
- A declaration whose minimum and maximum are the same, such as `[Length(3, 3)]`, is an error. Write `[Length(3)]`.
- `[Length]` can also be used on a collection written in one cell. In that case, the headers do not change, and the extractor checks the number of values written in the cell.

## When the schema changes

When the schema changes, correct the record and the headers of the sheet together. If the data structure changed, such as the composition or the number of groups, generate the standard headers again and apply them to the header row of the sheet.

If the headers of the sheet and the record do not match, the extractor tells you. It shows which header is missing, together with the headers of the sheet and the headers of the record side by side. The bold text in the example below is a mark that this document added to show where the two differ.

<pre>
[Error] Sheet 'Grades' of workbook 'StudentReport' (record StudentRecord): Header 'Subjects[0].Subject' not found in the sheet.
Start cell of the header row: A1
Sheet headers: { Id, Name, <b>MathSubject</b>, Subjects[0].Score, Subjects[1].Subject, Subjects[1].Score, Subjects[2].Subject, Subjects[2].Score }
Record headers: { Id, Name, <b>Subjects[0].Subject</b>, Subjects[0].Score, Subjects[1].Subject, Subjects[1].Score, Subjects[2].Subject, Subjects[2].Score }
</pre>

## What to read next

- [`StaticDataHeaderGenerator`](../reference/tools/StaticDataHeaderGenerator.md) explains all options of the standard header generator.
- [Collections](../reference/types/collections.md) and [Nested records](../reference/types/nested-records.md) explain how to declare collections and nested records.
- [Checking data by extracting it](../guide-data/02-extract.md) explains how to check a sheet after you edit it.

---

[Contents](../README.md)
