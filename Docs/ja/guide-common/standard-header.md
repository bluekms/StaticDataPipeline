<!-- source: Docs/ko/guide-common/standard-header.md @ 890fa4621c66b74f6ee969571be5eb8d746b7241 -->

# 標準ヘッダーの生成と使用

スキーマが複雑なレコードのヘッダーを標準ヘッダー生成ツールで作り、シートに入れる方法を説明します。データ担当者とコード担当者の両方が読むドキュメントです。

## 標準ヘッダー

Sdp はシートの列とレコードのパラメーターを名前でマッピングします。名前が同じなら、その列のデータがそのパラメーターに入ります。

データはシートに列として分けて書きますが、プログラムはそれらの列を、レコードの中のレコードや配列のようなデータ構造にまとめて使います。複数の列がデータ構造のどの位置に入るかを列名で表現したものが、**標準ヘッダー**です。

データ構造が単純なら、列名とパラメーター名を同じにするだけで十分です。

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

このようなヘッダーは手で書けば済みます。

科目と点数のように複数の列が 1 つのグループになっていて、そのグループが繰り返されると、ヘッダーが長くなります。1 人の生徒に、科目と点数のグループが 2 つか 3 つある例です。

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

標準ヘッダーを作る規則は次のとおりです。

|レコードの宣言|標準ヘッダー|
|-|-|
|単一値のパラメーター|パラメーター名|
|ネストされたレコード|`Parent.Child` のように `.` でつなげます|
|複数のセルに分けて書くコレクション|`Name[0]`、`Name[1]` のように番号を付けます。要素がレコードの場合は `Subjects[0].Subject`、`Subjects[0].Score` と続きます|
|1 つのセルにつなげて書くコレクション (`[SingleColumnCollection]`)|パラメーター名 1 つ|
|列名がパラメーター名と異なる場合 (`[ColumnName]`)|`[ColumnName("シートの列名")]` に書いた名前|

グループのパラメーターが増えたり、グループの数が変わったりすると、ヘッダーを最初から合わせ直す必要があります。この作業は**標準ヘッダー生成ツール** `StaticDataHeaderGenerator` が代わりに行います。

## ヘッダーの生成

標準ヘッダー生成ツールは、レコードの `.cs` ファイルを読み取り、標準ヘッダーを Markdown ドキュメントとして作成します。レコードの宣言が完成してから実行します。実行ファイルは抽出ツールと同じツールの zip に入っています。

1 つのレコードのヘッダーを作るときは、`header` コマンドを使います。

```bash
./StaticDataHeaderGenerator.exe header --record-path ./Records --record-name StudentRecord --output-file ./Headers/Student.md
```

|引数|意味|
|-|-|
|`header`|1 つのレコードのヘッダーを作るコマンド|
|`--record-path`|レコードの `.cs` ファイルがあるフォルダー|
|`--record-name`|ヘッダーを作るレコードの名前|
|`--output-file`|ヘッダーを書き込む Markdown ファイル。省略すると、コンソールにだけ出力します|

`./Headers/Student.md` が作成されます。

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

- `Headers (List)` はヘッダーを 1 行に 1 つずつ書いた一覧です。目で確認するときに見ます。
- `Headers (TSV)` はヘッダーをタブでつなげた 1 行です。シートに貼り付けるときに使います。

`[StaticDataRecord]` を適用したすべてのレコードのヘッダーを一度に作るときは、`all-header` コマンドを使います。1 つのファイルに、レコードごとの節が 1 つずつ作成されます。

```bash
./StaticDataHeaderGenerator.exe all-header --record-path ./Records --output-file ./Headers/AllHeaders.md
```

|引数|意味|
|-|-|
|`all-header`|`[StaticDataRecord]` を適用したすべてのレコードのヘッダーを作るコマンド|
|`--record-path`|レコードの `.cs` ファイルがあるフォルダー|
|`--output-file`|ヘッダーを書き込む Markdown ファイル|

スキーマが変わってレコードを修正した場合は、ヘッダーを生成し直します。生成したファイルをいつも同じ場所に置いておけば、誰でもそのファイルから最新のヘッダーを見つけられます。

## シートへの貼り付け

1. 作成された Markdown ファイルを開き、該当するレコードの `Headers (TSV)` の下の 1 行をコピーします。上下の ` ``` ` の行はコピーしません。
2. Excel ファイルの該当するシートで、ヘッダーの開始セルを 1 つ選択します。
3. 貼り付けます。タブごとに次のセルへ進み、ヘッダーの 1 行が入力されます。

貼り付けたあとは、ヘッダーとその下のデータが合っているかを確認します。ヘッダー生成ツールはレコードの宣言の順にヘッダーを作り、シートのデータについては何も知りません。次の場合は、1 行をまるごと貼り付けるとヘッダーとデータがずれます。

- シートの列の順序がレコードのパラメーターの順序と異なる場合
- メモのように、レコードにない列が間にある場合

このような場合は、`Headers (List)` を見ながら列ごとに合うヘッダーを書くか、貼り付けたあとでデータの列の順序をヘッダーに合わせます。抽出ツールはヘッダー名で列を探すので、列の順序はどちらでもかまいません。

標準ヘッダーにある列はすべてシートに必要です。1 つでも欠けていると抽出が失敗し、どのヘッダーがないかを抽出ツールが知らせます。データがまだ準備できていない列がある場合は、先にデータ担当者と調整します。

## ヘッダーが決まる前のデータ入力

レコードの宣言が完成していなくても、データは先に入力できます。ヘッダー行の上に、わかりやすい仮の名前を書く行を 1 つ用意する方法です。

標準ヘッダーの開始セルを B3 に決めた場合は、シートを次のように構成します。

|       | **A** | **B**  | **C** | **D**    | **E**    | **F**    | **G**    |
|-------|-------|--------|-------|----------|----------|----------|----------|
| **1** |       | 成績表 |       |          |          |          |          |
| **2** |       | 番号   | 名前  | 数学科目 | 数学点数 | 英語科目 | 英語点数 |
| **3** |       |        |       |          |          |          |          |
| **4** |       | 1      | Alice | Math     | 90       | English  | 85       |
| **5** |       | 2      | Bob   | Math     | 70       | English  | 95       |

- 2 行目は人が読むための仮の名前です。抽出ツールはヘッダー行より上にある行を読み取りません。
- 3 行目は標準ヘッダーを入れる場所です。レコードが完成したら、生成したヘッダーをセル B3 に貼り付けます。
- ヘッダー生成ツールは最大個数である 3 グループ分のヘッダーを作ります。このシートのように科目が 2 つの場合は、貼り付けたあとで `Subjects[2].Subject`、`Subjects[2].Score` のヘッダーを削除します。
- 4 行目からデータを入力します。
- 抽出ツールには標準ヘッダーの開始セルを指定します。このシートでは `--start-cell B3` です。仮の名前を書いた 2 行目はヘッダーではありません。

標準ヘッダーを貼り付けたあとも、2 行目はそのまま残しておいてかまいません。長い標準ヘッダーの代わりに、2 行目を見て列を見分けられます。

## コレクションの個数とヘッダー

複数のセルに分けて書くコレクションは、`[Length]` の書き方によって、ヘッダー生成ツールが作るヘッダーのグループ数が変わります。

|宣言|ヘッダー生成ツールが作るヘッダー|シートに置けるグループ|
|-|-|-|
|`[Length(3)]`|`[0]` から `[2]` までの 3 つ|ちょうど 3 つ|
|`[Length(1, 3)]`|最大個数である 3 つ|1 つから 3 つ。使わないグループのヘッダーは削除します|
|`[Length]` なし|最初のグループである `[0]` の 1 つ|1 つ以上。`[1]`、`[2]` を必要なだけ続けて書きます|

- 番号は 0 から抜けなく続いている必要があります。
- `[0]` は必ず必要です。列がなくてもよいコレクションは、`[Length(0, 3)]` のように最小を 0 で宣言します。
- 宣言した個数を超えるグループがシートにあると、抽出が失敗します。
- `[Length(3, 3)]` のように最小と最大が同じ宣言はエラーです。`[Length(3)]` と書きます。
- `[Length]` は 1 つのセルにつなげて書くコレクションにも適用できます。その場合、ヘッダーは変わらず、セルに書いた値の個数を抽出ツールが検査します。

## スキーマが変わった場合

スキーマが変わったら、レコードとシートのヘッダーをあわせて修正します。グループの構成や個数のようにデータ構造が変わった場合は、標準ヘッダーを生成し直して、シートのヘッダー行に反映します。

シートのヘッダーとレコードが合っていないと、抽出ツールが知らせます。どのヘッダーがないかとあわせて、シートのヘッダーとレコードのヘッダーを並べて表示します。下の例の太字は、異なっている箇所をこのドキュメントで示したものです。

<pre>
[Error] Excel ファイル 'StudentReport' のシート 'Grades' (レコード StudentRecord): シートにヘッダー 'Subjects[0].Subject' がありません。
ヘッダー行の開始セル: A1
シートのヘッダー: { Id, Name, <b>数学科目</b>, Subjects[0].Score, Subjects[1].Subject, Subjects[1].Score, Subjects[2].Subject, Subjects[2].Score }
レコードのヘッダー: { Id, Name, <b>Subjects[0].Subject</b>, Subjects[0].Score, Subjects[1].Subject, Subjects[1].Score, Subjects[2].Subject, Subjects[2].Score }
</pre>

## 次に読むもの

- 標準ヘッダー生成ツールのすべてのオプションは [`StaticDataHeaderGenerator`](../reference/tools/StaticDataHeaderGenerator.md) で説明します。
- コレクションとネストされたレコードを宣言する方法は、[コレクション](../reference/types/collections.md)と[ネストされたレコード](../reference/types/nested-records.md)で説明します。
- シートを修正したあとで確認する方法は、[抽出によるデータの確認](../guide-data/02-extract.md)で説明します。

---

[目次](../README.md)
