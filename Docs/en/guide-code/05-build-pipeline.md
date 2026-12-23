<!-- source: Docs/ko/guide-code/05-build-pipeline.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# Setting up a build pipeline

This document explains how to set up the pipeline so that Sdp's checks run automatically each time data or code is submitted. Sdp does not require a build pipeline. Every step in this document is the same as a command that you run by hand, so you can move each one to a step that runs a shell command in any CI product.

## What you can run automatically

Sdp runs its checks at three points. If you run the three steps in order, you find all the errors in the data and the code before deployment.

|Step|Run|Error|
|-|-|-|
|1. Project build|`dotnet build`|<ul><li>Defects in record, table, and TableSet declarations</li><li>Defects in view and ViewSet declarations</li></ul>|
|2. CSV extraction|`ExcelColumnExtractor`|<ul><li>Headers that are not in the sheet</li><li>Cell values that do not match the type</li><li>Values outside a condition such as `[Range]`</li><li>Duplicate keys</li></ul>|
|3. Load check|A test that calls `LoadAsync` once|<ul><li>Foreign keys that point to a value that is not in another sheet</li><li>Data that breaks a rule written in `Validate`</li><li>Errors that occur while a view is built</li></ul>|

Each of the three steps returns a nonzero exit code when it fails, so the pipeline stops at the step that failed.

## Prerequisites

|What you need|Description|
|-|-|
|.NET SDK|Builds the project and runs the tests|
|The extractor `ExcelColumnExtractor`|A single executable. It runs without .NET installed. There are separate versions for Windows and Linux, and [Installation](../reference/installation.md) explains how to get them|
|Record folder and workbook folder|If the two folders are in different repositories, get both|

The commands in this document are written for the `MyGame` folder from [Getting started](../01-getting-started.md). The executable names are for Windows. On Linux, leave out `.exe`.

## 1. Project build

```bash
dotnet build
```

If a declaration has a defect, the build fails with an error that starts with `SDP`. This step runs without workbooks or CSV files, so put it first. [Diagnostic codes](../reference/diagnostics.md) explains what each error means.

## 2. CSV extraction

```bash
./ExcelColumnExtractor.exe --record-path ./Records --excel-path ./Excels --output-path ./csv
```

|Argument|Meaning|
|-|-|
|`--record-path`|Folder that contains the record `.cs` files|
|`--excel-path`|Folder that contains the workbooks|
|`--output-path`|Folder to write the CSV files to. The extractor creates it if it does not exist|

This is the same command that data authors run on their own PCs. [Checking data by extracting it](../guide-data/02-extract.md) explains how to read the errors.

### Exit codes

|Exit code|Meaning|
|-|-|
|`0`|Extraction succeeded and the CSV files were written|
|`1`|Extraction failed. A sheet or record has an error, an argument is wrong, or a specified path does not exist|

- **If there is even one error, the extractor writes no CSV files at all.** A folder in which only some sheets were newly extracted never goes on to the next step.
- Earlier CSV files in the output folder stay as they are after a failed extraction. If the pipeline goes on to the next step without checking the exit code, it uses the earlier CSV files. Set up the pipeline to stop when the exit code is not 0.

### Splitting extraction results into folders

If you specify `--version`, the extractor creates a folder with that name under the output folder and writes the CSV files there. Use it when you want to keep the results separate by build number or date.

```bash
./ExcelColumnExtractor.exe --record-path ./Records --excel-path ./Excels --output-path ./csv --version 1.2.0
```

|Argument|Meaning|
|-|-|
|`--version`|Name of the folder to create under the output folder. In this example, the CSV files are written to `./csv/1.2.0`|
|`--force`|Overwrites files even if the folder specified with `--version` already contains files|

If the folder specified with `--version` already contains files, the extractor fails without overwriting them. To extract again under the same name, also specify `--force`.

### Logs

The extractor writes logs to the console. If you specify a folder with `--log-path`, it also writes them to a file.

The log messages follow the display language of the OS that runs the pipeline. [Installation](../reference/installation.md#language-of-the-messages-from-the-tools) explains how to lock the logs to one language.

## 3. Load check

The extractor does not do checks that compare values with another sheet, such as foreign keys and views. Those checks run when the data is loaded. `Validate` code that you write also runs only at load. The following checks run only at load.

- Whether the values of columns with `[ForeignKey]` and `[SwitchForeignKey]` exist in the table they point to
- `Validate` overridden in a table
- `Validate` overridden in a type derived from `StaticDataManager`
- The constructor of a view and `Validate` overridden in a view

If you add a test that loads the extracted CSV files once, you can run these checks before deployment too.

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

- `LoadAsync` loads and validates every table in the TableSet. If you have a ViewSet, it also builds and validates every view. If there is an error, it throws an exception, so the test fails.
- Change `"./csv"` so that it points to the output folder of step 2 from the location where the test runs.
- If you have no separate test project, you can do the same checks by calling `LoadAsync` in the startup code of the program. In that case, however, you find the errors only after deployment.

A foreign key error has the same form as an extractor error and tells you which value in which sheet is wrong.

```
Sheet 'Quests' of workbook 'GameItems': Value '9' of 'QuestRecord.RewardItemId' not found in 'ItemTable.Id'.
```

[Validating references between tables](./02-foreign-keys.md) explains how to declare foreign keys, and [Load and lookup](./03-load.md) explains the checks and exceptions at load.

## Where to put the extracted CSV files

Sdp does not decide where you put the extracted CSV files. The program only needs to be able to read the CSV files from the folder that it passes to `LoadAsync`. Teams commonly choose one of the following.

- Deploy them together with the built assembly.
- Submit them to the repository and version them together with the code.
- Upload them by version to artifact storage outside the repository, and have the program download them at startup.

[Using Sdp in Unity](./06-unity.md) explains where to put the CSV files in a Unity project.

## Optional: updating the standard header file

A team that has records with a complex schema can also regenerate the standard header file in the pipeline. Run the command below each time a record changes and always keep the result in the same place. Then the people who edit sheets can find the latest headers without running the header generator themselves.

```bash
./StaticDataHeaderGenerator.exe all-header --record-path ./Records --output-file ./Headers/AllHeaders.md
```

|Argument|Meaning|
|-|-|
|`all-header`|Command that generates the headers of every record with `[StaticDataRecord]`|
|`--record-path`|Folder that contains the record `.cs` files|
|`--output-file`|Markdown file to write the headers to. The header generator creates the folder if it does not exist|

The header generator also returns `0` on success and `1` on failure. Only teams that need this step add it. Teams that write headers by hand, or whose members each run the header generator themselves, do not need it. [Generating and using standard headers](../guide-common/standard-header.md) explains the rules of the standard header and how to use it.

## Example setup

The setup in this section is only one example. Sdp does not enforce it. Decide the repositories, branches, and deployment method to suit your team.

In this example, data authors and code authors can submit changes without waiting for each other. It assumes a team that keeps Excel and the code in different repositories.

Each of the two repositories has two branches.

|Branch|Meaning|
|-|-|
|`latest`|The branch that authors merge into. An author can merge a change first even if it does not yet match the other repository|
|`stable`|Points to the commit of the last successful deployment. People do not change it. CI moves it|

![Example build pipeline setup. When latest of Excel or the code changes, the pipeline goes through project build, standard header generation, CSV extraction, load check, and deployment, and then promotes to stable.](./images/build-pipeline-flow.svg)

The yellow boxes are work that authors do, the blue boxes are steps that CI runs, and the purple box is the artifact storage that holds the output.

1. Build the project from code `latest`. Build it even in a run where only Excel changed, because the load check loads the CSV files with the built code.
2. If a record changed, generate the standard header. If extraction fails, send it with the failure notification. Only teams that need this step add it.
3. Extract the CSV files from Excel `latest` and record `latest`, and upload them to artifact storage.
4. Download the uploaded CSV files and run the load check.
5. Deploy the code and CSV files that passed the checks.
6. If the deployment succeeds, move `stable` of the code and Excel to the commits used in this run. This is called promotion.

If any step fails, stop the pipeline and notify the authors. Nothing is promoted, so `stable` does not change.

This setup does not require these checks to pass before a merge into `latest`. An author must be able to merge first even when the change on one side alone makes extraction fail. Otherwise that author has to wait for the other side.

Promotion does not create or upload anything new. It only makes `stable` point to a commit that already exists. The CSV files are output that comes from the code and Excel, so they are not promoted.

The commits that are promoted are the commits that the pipeline fetched when it started. If a new change is merged into `latest` during the run, the next run checks that change.

It is better to split changes into small pieces and merge often. When a change is small, the cause of a failure is easy to find, so you can fix it right away. `latest` is deployed as soon as it passes, so the changes of other authors do not wait long either.

### What to set up together

When you build the pipeline, set up the following three things together.

- Let only one pipeline run at a time. If two runs proceed together, the run that started first can promote later, and `stable` can go back to an earlier commit.
- At extraction, pass the run number of the pipeline to `--version` so that each run has its own CSV folder. Upload that folder to artifact storage, and use only the folder of this run for the load check and deployment. [Splitting extraction results into folders](#splitting-extraction-results-into-folders) explains `--version`.
- The standard header is generated by reading only the record `.cs` files. So to find out whether a record changed, check whether the changes that came into this run modified files in the record folder. If the record folder is unchanged, the standard header is unchanged too, so skip this step.

### When the change on one side is merged first

This is the case where a code author adds a column to a record first. Extraction fails because the sheet has no header for it. It passes after a data author looks at the standard header and adds the column to the sheet.

![A code author adds a column first. 1. The code author adds a column to the record and merges into code latest. CI generates the standard header, but CSV extraction fails because the sheet has no header. 2. CI notifies the data author of the new header. Nothing is promoted and stable stays the same. 3. The data author adds the column in Excel and merges into Excel latest. In CI, the build, extraction, load check, and deployment all succeed. 4. CI promotes the code and Excel to stable.](./images/merge-order-code-first.svg)

This is the case where a data author adds a column to a sheet first. The extractor does not extract columns that are not in the record, so the deployment goes through without a failure. The CSV at this point does not have the new column. After the column is added to the record, the new column is in the CSV from the next deployment on.

![A data author adds a column first. 1. The data author adds a column in Excel and merges into Excel latest. The column that is not in the record is ignored, so in CI the build, extraction, load check, and deployment all succeed. 2. CI promotes the code and Excel to stable. 3. The code author adds the column to the record and merges into code latest. In CI, the build, standard header generation, extraction, load check, and deployment all succeed. 4. CI promotes the code and Excel to stable.](./images/merge-order-data-first.svg)

This is the case where a data author renames a column in a sheet first. Extraction fails because the record looks for the old name. After a code author fixes the record, the two changes are deployed together. If the code side makes the rename first, only the order is reversed and the result is the same.

![A data author renames a column first. 1. The data author renames the column in Excel and merges into Excel latest. The record has the old name, so CSV extraction fails in CI. 2. CI notifies the code author that the record must change. Nothing is promoted and stable stays the same. 3. The code author renames the column in the record and merges into code latest. In CI, the build, standard header generation, extraction, load check, and deployment all succeed. 4. CI promotes the code and Excel to stable.](./images/merge-order-rename.svg)

## What to read next

- [`ExcelColumnExtractor`](../reference/tools/ExcelColumnExtractor.md) and [`StaticDataHeaderGenerator`](../reference/tools/StaticDataHeaderGenerator.md) explain all the options of the extractor and the standard header generator.
- [Validation](../reference/validation.md) explains the full list of checks done at build, extraction, and load.
- [Using Sdp in Unity](./06-unity.md) explains the setup for a Unity project.

---

[Contents](../README.md)
