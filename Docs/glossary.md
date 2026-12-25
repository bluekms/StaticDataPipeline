# 단어집

Docs 의 다섯 언어 문서(ko, en, ja, zh-Hans, zh-Hant)가 따르는 유일한 용어 기준입니다. 번역하거나 고치기 전에 읽습니다. 규칙은 [i18n/rules.md](./i18n/rules.md) 에 있습니다.

- 기존 항목은 다시 만들지 않고 추가하거나 수정만 합니다. 용어를 바꿀 때는 이 파일을 먼저 고치고 다섯 언어 문서 전체에 함께 반영한 뒤 [결정 기록](./i18n/decisions.md) 에 이유를 남깁니다.
- 한국어 칸은 한글 문서의 낱말입니다. 영어, 일본어, 중국어 간체 칸은 도구와 Sdp 가 내는 문구(Messages.resx, Messages.ja.resx, Messages.zh-Hans.resx)의 낱말을 우선했습니다. 문서의 본문이 인용한 문구와 다른 낱말을 쓰지 않게 하기 위해서입니다.
- 중국어 번체는 대만 용법(zh-TW)입니다. 간체를 글자만 바꾼 것이 아닙니다.
- 비고의 "resx" 는 배포된 문구가 이미 쓰는 낱말이라는 뜻이고 "제안", "자체 결정" 은 이 단어집을 만들면서 정한 낱말이라는 뜻입니다. 자체 결정한 낱말은 [결정 기록](./i18n/decisions.md) 에 모아 두었습니다.
- "## 낱말" 과 "## 쓰지 않는 낱말" 의 표는 [기계 검사](../tools/i18n-check/README.md) 가 읽습니다. 절 이름과 칸 순서를 바꾸지 않습니다.

## 낱말

### Sdp 의 개념과 선언

| 한국어 | English | 日本語 | 简体中文 | 繁體中文 | 비고 |
|---|---|---|---|---|---|
| 레코드 | record | レコード | 记录 | 記錄 | 번체 제안. Microsoft Learn zh-tw 의 C# 문서가 記錄 를 쓴다. 로그(記錄)와 겹치므로 로그는 日誌 로 둔다. C# 키워드를 말할 때는 모든 언어에서 record |
| 테이블 | table | テーブル | 表 | 資料表 | 번체 제안. 대만은 資料表 가 표준 |
| 뷰 | view | ビュー | 视图 | 檢視 | 번체 제안 |
| 파라미터 | parameter | パラメーター | 参数 | 參數 | 번체 제안 |
| 컬럼 | column | 列 | 列 | 欄 | 번체 제안. 대만 Excel 은 欄 이 세로, 列 이 가로다. 간체의 列(세로)을 번체에서 그대로 두면 뜻이 뒤집힌다. 컬럼 이름은 일문 列名, 간체 列名, 번체 欄名 |
| 파라미터와 컬럼의 구분 | parameter / column | パラメーター / 列 | 参数 / 列 | 參數 / 欄 | 고칠 곳이 C# 선언이면 파라미터, 시트나 CSV 면 컬럼. 이름을 글자로 적어 가리키는 자리(외래 키 대상 컬럼, 조건 컬럼, GroupBy 컬럼)는 컬럼. 번체 제안 |
| Attribute, 낱낱은 [Key] 꼴 | attribute, [Key] | Attribute, [Key] | Attribute, [Key] | Attribute, [Key] | 일문, 중문은 Attribute 이름을 영문 그대로 두기로 정해져 있다. 일문 resx 는 낱말 없이 [X] 만 적는다([X] を適用). 문장에 낱말이 꼭 필요하면 일문 属性, 간체 特性, 번체 屬性 이 Microsoft Learn 용어이나 번체 屬性 은 프로퍼티와 겹친다 |
| 키 | key | キー | 键 | 鍵 | 번체 제안. Microsoft Learn zh-tw 는 外鍵, 主鍵 과 索引鍵 을 섞어 쓴다. 간체 键 과 나란히 가도록 鍵 을 골랐다. 대안 索引鍵 |
| 키 컬럼 | key column | キー列 | 键列 | 鍵欄 | 일문, 간체는 resx. 번체 제안 |
| 외래 키 | FK | 外部キー | 外键 | 外鍵 | 번체 제안(Microsoft Learn zh-tw EF Core 문서의 제목이 外鍵). 대안 外部索引鍵. 영문 문구는 FK 로 줄여도 되지만 문서 본문은 foreign key 로 풀어 쓰기를 권한다 |
| 대상(문서), 타겟(진단과 오류 문구) | target | 参照先 (Attribute 를 적용하는 대상은 ターゲット, 일반적인 대상은 対象) | 目标 | 目標 | 번체 제안. 문서의 "가리키는 테이블" 도 일문은 参照先のテーブル 로 옮긴다 |
| enum | enum | enum | enum | enum | 옮기지 않는다. 列挙型, 枚举, 列舉 를 쓰지 않는다 |
| enum 멤버 | enum member | enum のメンバー | enum 的成员 | enum 的成員 | resx. 번체 제안 |
| enum 키 | enum key | enum キー | enum 键 | enum 鍵 | 제안. 키를 enum 으로 선언한 것. 강타입 래퍼와 구별한다 |
| 바탕 타입 | underlying type | 基になる型 | 基础类型 | 基礎型別 | resx. 번체 제안. 간체 基元类型(기본 타입)과 글자가 비슷하니 주의 |
| 소스 제너레이터 | source generator | ソース ジェネレーター | 源生成器 | 原始碼產生器 | 일문, 간체는 resx 이고 Microsoft Learn 과 같다. 번체 제안: Microsoft Learn zh-tw 에는 來源產生器 와 原始碼產生器 가 함께 나온다. 뜻이 바로 읽히는 原始碼產生器 를 골랐다 |
| 이 프로젝트 | this project | このプロジェクト | 此项目 | 此專案 | 일문, 간체, 번체 제안 |
| StaticDataManager, 예제에서는 GameStaticData | StaticDataManager | StaticDataManager | StaticDataManager | StaticDataManager | 매니저, manager, マネージャー, 管理器 를 단독으로 쓰지 않는다 |
| ~를 상속한 타입 | type derived from ~ | ~ を継承した型 | 继承 ~ 的类型 | 繼承 ~ 的型別 | 일문, 간체, 번체 제안. サブクラス, 子类, 子類別 를 쓰지 않는다 |
| [StaticDataRecord] 를 붙인 레코드 | record with [StaticDataRecord] | [StaticDataRecord] を適用したレコード | 使用了 [StaticDataRecord] 的记录 | 套用了 [StaticDataRecord] 的記錄 | 일문, 간체는 resx. 번체 제안 |
| 중첩 레코드 | nested record | ネストされたレコード | 嵌套记录 | 巢狀記錄 | 일문, 간체는 resx 의 ネストされた, 嵌套 에서. 번체 제안 |
| 단일 값 | single-value | 単一値 | 单值 | 單一值 | 일문, 간체는 resx. 번체 제안 |
| 기본 타입 | primitive type | プリミティブ型 | 基元类型 | 基本型別 | 번체 제안. Microsoft Learn zh-tw 는 基本類型 을 쓴다. 型別 로 맞췄다. 대안 基元型別 |
| 강타입 래퍼 | strongly typed wrapper | 厳密に型指定されたラッパー | 强类型包装 | 強型別包裝 | 번체 제안 |
| 스키마 | schema | スキーマ | 架构 | 結構描述 | 일문, 간체, 번체 제안. 번체 結構描述 는 Microsoft Learn zh-tw 용어. 간체는 정하기 어렵다. 구조(폴더 구조, 자료구조)와 구별한다 |
| 타입, 형식 | type, format | 型 / 形式 | 类型 / 格式 | 型別 / 格式 | 번체 제안. Microsoft Learn zh-tw 는 類型 과 型別 를 섞어 쓴다. 型別 로 통일한다 |
| 배열, Set, Dictionary | array, set, dictionary | 配列, Set, Dictionary | 数组, Set, Dictionary | 陣列, Set, Dictionary | 번체 제안 |
| 컬렉션 | collection | コレクション | 集合 | 集合 | 번체 제안 |
| 원소 | element | 要素 | 元素 | 元素 | 번체 제안 |
| 단일 컬럼 컬렉션 / 다중 컬럼 컬렉션 | single-column collection / multi-column collection | 単一列コレクション / 複数列コレクション | 单列集合 / 多列集合 | 單欄集合 / 多欄集合 | 영문, 번체 제안. 문서의 "한 셀에 이어 적는 컬렉션", "여러 셀에 나누어 적는 컬렉션" 은 풀어 쓴 말이므로 그대로 풀어서 옮긴다 |
| 구간 | interval | 区間 | 区间 | 區間 | 번체 제안 |
| 범위 | range | 範囲 | 范围 | 範圍 | 번체 제안. 번체에서 스코프를 範圍 로 옮기지 않는다 |
| 진단 | diagnostic | 診断 | 诊断 | 診斷 | 일문, 간체는 resx. 번체 제안 |
| 진단 코드 | diagnostic code | 診断コード | 诊断代码 | 診斷代碼 | 제안. 찾아보기 문서 제목 |
| 표준 헤더 | standard header | 標準ヘッダー | 标准表头 | 標準表頭 | 제안 |
| 헤더 생성기, 표준 헤더 생성기 | header generator, standard header generator | ヘッダー生成ツール, 標準ヘッダー生成ツール | 表头生成工具, 标准表头生成工具 | 表頭產生工具, 標準表頭產生工具 | 영문은 낱말 표. 일문, 간체, 번체 제안: 추출기를 抽出ツール, 提取工具 로 정한 것에 맞췄다. 한글처럼 줄여서 "생성기" 로 쓴 곳도 줄이지 않는다 |
| 추출 | extraction, extract | 抽出 | 提取 | 擷取 | 번체 제안. 대만은 extract 를 擷取 로 쓴다. 대안 提取, 匯出 |
| 추출기 | extractor | 抽出ツール | 提取工具 | 擷取工具 | 번체 제안 |
| 데이터 작업자 | data author | データ担当者 | 数据人员 | 資料人員 | 자체 결정. 직군 이름(기획자, 프로그래머)으로 좁히지 않는다 |
| 코드 작업자 | code author | コード担当者 | 代码人员 | 程式人員 | 자체 결정 |
| 네 단계, ~ 단계 (데이터 작업자, 코드 작업자, 빌드 파이프라인, 런타임) | the four stages, ~ stage | 4 つの段階, ~ の段階 | 四个阶段, ~ 阶段 | 四個階段, ~ 階段 | 자체 결정. 따라 하기의 "N단계" 와 다른 낱말로 옮긴다(아래 줄) |
| N단계, N번 (따라 하기의 순서) | step N | 手順 N | 第 N 步 | 步驟 N | 제안. 한글은 둘 다 단계지만 영어 stage / step, 일문 段階 / 手順, 중문 阶段 / 步骤 로 가른다 |
| 빌드 파이프라인 | build pipeline | ビルド パイプライン | 生成管道 | 建置管線 | 제안. 간체는 Microsoft Learn 용어. 대안 构建流水线 |
| 빌드 파이프라인 담당 / 런타임 통합 담당 | build pipeline owner / runtime integration owner | ビルド パイプライン担当 / ランタイム統合担当 | 生成管道负责人 / 运行时集成负责人 | 建置管線負責人 / 執行階段整合負責人 | 제안 |
| 런타임 | runtime | ランタイム | 运行时 | 執行階段 | 일문, 간체는 resx. 번체는 Microsoft Learn zh-tw. "실행 중에", "실행할 때" 는 at run time / 実行時 / 运行时 / 執行時 |
| 정적 데이터 | static data | 静的データ | 静态数据 | 靜態資料 | 제안 |
| TableSet 의 파라미터 이름 | TableSet parameter name | TableSet のパラメーター名 | TableSet 的参数名 | TableSet 的參數名稱 | 제안. [ForeignKey] 의 첫 인자 설명에서 되풀이된다 |
| 조건 컬럼 / 조건 값 | condition column / condition value | 条件列 / 条件値 | 条件列 / 条件值 | 條件欄 / 條件值 | 条件値, 条件值 은 resx. 나머지 제안 |
| 묶음 (여러 컬럼의 묶음) | group | グループ | 组 | 群組 | 일문, 간체는 resx(連続しているグループ, 连续的组). 번체 제안. "테이블과 뷰의 묶음" 은 TableAndViewSet 을 가리키므로 a set of tables and views / テーブルとビューの組 / 表和视图的组合 / 資料表與檢視的組合 |
| 번호를 붙인 헤더, 칸 ([0], [1]) | numbered header, numbered column | 番号付きヘッダー, 番号付きの列 | 带编号表头, 带编号的列 | 帶編號表頭, 帶編號的欄 | 헤더 쪽은 resx. 나머지 제안. 한글 문서의 "칸" 은 번호가 붙은 컬럼 하나를 가리킨다 |

### 시트와 Excel

| 한국어 | English | 日本語 | 简体中文 | 繁體中文 | 비고 |
|---|---|---|---|---|---|
| 시트 | sheet | シート | 工作表 | 工作表 | 번체 제안 |
| 셀 | cell | セル | 单元格 | 儲存格 | 번체 제안. 셀 주소 표기는 "cell E4", "セル E4", "单元格 E4", "儲存格 E4" |
| 행 | row | 行 | 行 | 列 | 번체 제안. 대만 Excel 은 가로가 列 이다. "7행" 은 row 7 / 7 行目 / 第 7 行 / 第 7 列 |
| 헤더 | header | ヘッダー | 表头 | 表頭 | 번체 제안. 대안 標題(Excel zh-TW 의 標題列). 標頭 는 HTTP 헤더 느낌이라 피했다 |
| 레코드 헤더 / 시트 헤더 | record header / sheet header | レコードのヘッダー / シートのヘッダー | 记录表头 / 工作表表头 | 記錄表頭 / 工作表表頭 | resx. 번체 제안 |
| 헤더 행 | header row | ヘッダー行 | 表头行 | 表頭列 | resx. 번체 제안. 번체는 行 이 아니라 列 |
| 데이터 행 | data row | データ行 | 数据行 | 資料列 | resx. 번체 제안 |
| 헤더가 시작하는 셀, 시작 셀 | start cell | 開始セル | 起始单元格 | 起始儲存格 | resx. 번체 제안 |
| 셀 주소 | cell address | セルのアドレス | 单元格地址 | 儲存格位址 | resx. 번체 제안 |
| Excel 파일 | workbook | Excel ファイル | Excel 文件 | Excel 檔案 | 번체 제안. 영문만 workbook 이다(일부러 정한 것). ブック, 工作簿, 活頁簿 를 쓰지 않는다 |
| 값 | value | 値 | 值 | 值 | 번체 제안. 필드, フィールド, 字段 를 쓰지 않는다 |
| 비어 있다 | empty | 空 | 空 | 空白 | 일문, 간체는 resx(空です, 为空). 번체 제안: 儲存格為空白 |
| 빈 셀 / 빈 문자열 | empty cell / empty string | 空のセル / 空の文字列 | 空单元格 / 空字符串 | 空白儲存格 / 空字串 | 제안 |
| 값이 없을 수 있는 컬럼 | column that can have no value | 値がない場合がある列 | 可以没有值的列 | 可以沒有值的欄 | 제안. 데이터 작업자 문서에서는 nullable 이라고 적지 않고 풀어 쓴다. 코드 작업자 문서에서도 한글이 풀어 쓴 곳은 풀어 쓴다 |
| 표시 (값이 없다는 표시) | marker | 目印 | 标记 | 標記 | 제안. [NullString] 에 적는 글자. 대안 placeholder / 記号 / 占位符 |
| 구분자 | separator | 区切り文字 | 分隔符 | 分隔符號 | resx. 번체는 Microsoft Learn zh-tw. delimiter 를 쓰지 않는다 |
| 수식 | formula | 数式 | 公式 | 公式 | resx. 번체 제안 |
| 서식 (셀 서식) | cell format, formatting | 書式 | 单元格格式 | 儲存格格式 | 제안. 한글은 서식(Excel)과 형식(yyyy-MM-dd 같은 값의 모양)을 가른다. 일문은 書式 / 形式 로 갈리지만 중문은 둘 다 格式 이므로 서식 쪽에 单元格, 儲存格 를 붙여 가른다 |
| 숫자 서식 | number format | 表示形式 | 数字格式 | 數值格式 | resx. 번체 제안 |
| 서식의 이름: 일반 / 텍스트 | General / Text | 標準 / 文字列 | 常规 / 文本 | 通用格式 / 文字 | 일문, 간체는 resx 이고 각 언어 Excel 화면의 이름과 같다. 번체 제안(Excel zh-TW 화면 이름) |
| 백분율, 통화, 천 단위 구분 | percentage, currency, thousands separator | パーセンテージ, 通貨, 桁区切り | 百分比, 货币, 千位分隔符 | 百分比, 貨幣, 千分位分隔符號 | 제안. 각 언어 Excel 의 서식 이름 |
| 날짜 / 시각 / 기간 | date / time / duration | 日付 / 時刻 / 期間 | 日期 / 时间 / 时长 | 日期 / 時間 / 時間長度 | 日付, 時刻, 日期, 时间 은 resx. 나머지 제안. 시각은 하루 가운데 한 때, 기간은 길이(TimeSpan). 영문은 설명이 필요한 곳에서 time of day 로 풀어 쓴다 |
| 지역 설정 | regional settings | 地域の設定 | 区域设置 | 地區設定 | 제안 |
| 정렬 / 필터 | sort / filter | 並べ替え / フィルター | 排序 / 筛选 | 排序 / 篩選 | 제안. 각 언어 Excel 화면 이름 |
| 시트 숨기기 / 숨기기를 풀다 | hide a sheet / unhide | 非表示 / 再表示 | 隐藏 / 取消隐藏 | 隱藏 / 取消隱藏 | resx. 번체 제안 |
| 값으로 붙여 넣다 | paste as values | 値として貼り付ける | 粘贴为值 | 貼上為值 | resx. 번체 제안 |
| 대소문자를 구분한다 | case-sensitive | 大文字と小文字を区別する | 区分大小写 | 區分大小寫 | resx. 번체 제안 |
| 공백 (값 앞뒤의) | leading or trailing whitespace | 前後の空白 | 前后的空白 | 前後的空白 | resx. 번체 제안 |
| 줄바꿈 | line break | 改行 | 换行 | 換行 | resx. 번체 제안 |
| 쉼표 / 큰따옴표 / 탭 | comma / double quote / tab | カンマ / 二重引用符 / タブ | 逗号 / 双引号 / 制表符 | 逗號 / 雙引號 / Tab 字元 | 引用符, 制表符 는 resx. 나머지 제안 |
| 문자열 | string | 文字列 | 字符串 | 字串 | 제안. 일문은 Excel 의 텍스트 서식 이름도 文字列 이다. 타입 이름 `string` 은 그대로 |
| 숫자 | number, numeric | 数値 | 数值 | 數值 | resx(数値型, 数值类型). 번체 제안 |
| 정규식 | regular expression | 正規表現 | 正则表达式 | 規則運算式 | 제안. 번체는 Microsoft Learn zh-tw. 대안 正規表示式 |
| 패턴 | pattern | パターン | 模式 | 模式 | resx. 번체 제안 |
| 프로그램이 사용하는 컬럼 | column the program uses | プログラムが使う列 | 程序使用的列 | 程式使用的欄 | 제안. 01-sheet 에서 되풀이되는 말이라 한 가지로 맞춘다 |
| 데이터 스키마 설계 | designing the data schema | データ スキーマの設計 | 数据架构设计 | 資料結構描述設計 | 제안. 간체는 스키마 낱말을 정한 뒤 다시 맞춘다 |

### 로드, 조회, 검증

| 한국어 | English | 日本語 | 简体中文 | 繁體中文 | 비고 |
|---|---|---|---|---|---|
| 로드 (테이블) | load | ロード | 加载 | 載入 | 일문, 간체는 resx. 번체 제안. Microsoft Learn ja 는 読み込み 를 쓰지만 문구가 ロード 이므로 ロード |
| 생성 (뷰) | build | ビルド | 构建 | 建置 | 일문, 간체는 resx(ビューのビルド, 视图构建). 번체 제안. 한글은 뷰 생성이다 |
| 다시 로드 | reload | 再ロード | 重新加载 | 重新載入 | 제안 |
| 처음 로드 | first load | 最初のロード | 首次加载 | 首次載入 | 제안 |
| 동시 로드 | concurrent load | 同時ロード | 并发加载 | 並行載入 | resx. 번체 제안. LoadAsync 를 겹쳐 부르는 경우. 테이블끼리 "병렬로" 는 in parallel / 並列 / 并行 / 平行 |
| 조회 | lookup, look up | 検索 | 查询 | 查詢 | 제안. 일문 대안 照会, 参照(参照 는 외래 키 쪽과 겹쳐 피했다) |
| 찾다 (키로 찾기) | find | 検索する | 查找 | 尋找 | 제안. 문구의 "찾을 수 없습니다" 는 아래 서술어 줄 |
| 선언 | declaration, declare | 宣言 | 声明 | 宣告 | 일문, 간체는 resx. 번체는 Microsoft Learn zh-tw |
| 검증, 유효성 검사 | validation, validate | 検証 | 验证 | 驗證 | 일문, 간체는 resx(外部キーの検証, 外键验证). 번체 제안 |
| 검사 | check | 検査 | 检查 | 檢查 | resx. 번체 제안. 한글 문서가 검증과 검사를 섞어 쓰므로 원문의 낱말을 따라 둘을 가른다 |
| 로드 검사 | load check | ロード検査 | 加载检查 | 載入檢查 | 제안. 05-build-pipeline 의 세 번째 단계 이름 |
| 참조 (테이블 사이의 참조) | reference | 参照 | 引用 | 參考 | 일문, 간체는 resx(参照する, 引用). 번체는 Microsoft Learn zh-tw. 대안 參照 |
| 가리키다 | point to, refer to | 指す | 指向 | 指向 | 일문은 낱말 표(外部キーが指すもの). 간체, 번체 제안 |
| 불변 | immutable | 不変 | 不可变 | 不可變 | 제안. 번체는 Microsoft Learn zh-tw 확인 |
| 불변 자료구조 | immutable data structure | 不変のデータ構造 | 不可变数据结构 | 不可變資料結構 | 제안 |
| 자료구조, 구조 | data structure, structure | データ構造, 構造 | 数据结构, 结构 | 資料結構, 結構 | 제안. 스키마와 구별한다 |
| 스냅샷 | snapshot | スナップショット | 快照 | 快照 | 제안 |
| 원자적으로 교체 | atomically replace | アトミックに置き換える | 以原子方式替换 | 以原子方式替換 | 제안. 영문 대안 swap atomically. Microsoft Learn zh-tw 의 不可部分完成 는 어색해 쓰지 않았다 |
| 인덱스 | index | インデックス | 索引 | 索引 | 제안 |
| 키 인덱스 | key index | キー インデックス | 键索引 | 鍵索引 | 제안 |
| 리플렉션 | reflection | リフレクション | 反射 | 反映 | 제안. 번체는 Microsoft Learn zh-tw 가 反映. 대만 개발자 사이에서는 反射 도 흔하다 |
| 코드 스트리핑 | code stripping | コード ストリッピング | 代码剥离 | 程式碼剝離 | 제안. 유니티 매뉴얼의 각 언어 용어 |
| 매핑 | mapping, map | マッピング | 映射 | 對應 | 간체는 resx 의 映射器 에서. 번체는 Microsoft Learn zh-tw |
| 파싱 | parsing | 解析 | 解析 | 剖析 | 제안 |
| 읽기 델리게이트 | read delegate | 読み取りデリゲート | 读取委托 | 讀取委派 | 제안. 영문 대안 reader delegate, read callback |
| 메인 스레드 | main thread | メイン スレッド | 主线程 | 主執行緒 | 제안 |
| 스레드 / 스레드 풀 | thread / thread pool | スレッド / スレッド プール | 线程 / 线程池 | 執行緒 / 執行緒集區 | 제안 |
| 비동기 | asynchronous | 非同期 | 异步 | 非同步 | 제안 |
| 예외 | exception | 例外 | 异常 | 例外狀況 | 제안. 번체는 Microsoft Learn zh-tw 확인. C# 의 Exception 을 가리킬 때만 쓴다 |
| 예외를 던지다 | throw | スローする | 引发 | 擲回 | 제안. Microsoft Learn 용어. 간체 대안 抛出, 번체 대안 拋出 |
| 오류 | error | エラー | 错误 | 錯誤 | 번체 제안 |
| 경고 | warning | 警告 | 警告 | 警告 | 제안 |
| 문구, 오류 문구 | message, error message | メッセージ, エラー メッセージ | 消息, 错误消息 | 訊息, 錯誤訊息 | 제안 |
| 로그 | log | ログ | 日志 | 日誌 | 일문, 간체는 resx. 번체 제안: Microsoft Learn zh-tw 의 記錄 는 레코드와 겹쳐 쓰지 않는다 |
| 로그 레벨 | log level | ログ レベル | 日志级别 | 日誌層級 | resx. 번체 제안 |
| 로거 | logger | ロガー | 日志记录器 | 日誌記錄器 | 자체 결정. 번체는 레코드(記錄)와 가르려고 日誌記錄器 로 적는다 |
| 생성자 | constructor | コンストラクター | 构造函数 | 建構函式 | resx. 번체는 Microsoft Learn zh-tw 확인 |
| 재정의 | override | オーバーライド | 重写 | 覆寫 | 제안 |
| 상속 | inherit, derive | 継承 | 继承 | 繼承 | 제안 |
| 프로퍼티 | property | プロパティ | 属性 | 屬性 | 일문, 간체, 번체 제안. 컴파일러가 만든 C# 프로퍼티를 읽는 쪽과 Attribute 자신의 프로퍼티에만 쓴다 |
| 멤버 | member | メンバー | 成员 | 成員 | resx. 번체 제안. enum 멤버와 클래스의 멤버 |
| 인자 | argument | 引数 | 实参 | 引數 | 일문은 resx. 번체는 Microsoft Learn zh-tw. 간체 제안: 파라미터(参数)와 가르려고 实参 을 골랐다. resx 에는 参数值 가 한 번 나온다 |
| 타입 인자 | type argument | 型引数 | 类型实参 | 型別引數 | 제안 |
| 네임스페이스 | namespace | 名前空間 | 命名空间 | 命名空間 | resx. 번체 제안 |
| 기본 생성자 | primary constructor | プライマリ コンストラクター | 主构造函数 | 主要建構函式 | 제안. Microsoft Learn 용어 |
| 파일 범위 네임스페이스 | file-scoped namespace | ファイル スコープの名前空間 | 文件范围的命名空间 | 檔案範圍的命名空間 | 제안. Microsoft Learn 용어 |

### 빌드, 도구, 배포

| 한국어 | English | 日本語 | 简体中文 | 繁體中文 | 비고 |
|---|---|---|---|---|---|
| 프로젝트 빌드, 프로젝트를 빌드하다 | project build, build the project | プロジェクトのビルド | 项目生成, 生成项目 | 專案建置, 建置專案 | 일문, 간체는 resx(プロジェクトのビルド出力, 项目生成输出). 번체 제안. 간체 대안 构建 |
| 코드 생성, 생성하다 | code generation, generate | コード生成, 生成する | 代码生成, 生成 | 程式碼產生, 產生 | resx. 번체 제안 |
| 분석기 | analyzer | アナライザー | 分析器 | 分析器 | Microsoft Learn ja, zh-tw 확인. 간체 제안 |
| 어셈블리 | assembly | アセンブリ | 程序集 | 組件 | 일문, 간체는 resx. 번체는 Microsoft Learn zh-tw |
| 어셈블리 정의 | assembly definition | アセンブリ定義 | 程序集定义 | 組件定義 | 제안. 유니티 용어 |
| 컴파일, 컴파일러 | compile, compiler | コンパイル, コンパイラ | 编译, 编译器 | 編譯, 編譯器 | resx 와 Microsoft Learn. 일문은 コンパイラー 가 아니라 コンパイラ |
| 컴파일 오류 | compile error | コンパイル エラー | 编译错误 | 編譯錯誤 | resx. 번체 제안 |
| 라이브러리 | library | ライブラリ | 库 | 程式庫 | resx(ランタイム ライブラリ, 运行时库). 번체 제안 |
| 도구 | tool | ツール | 工具 | 工具 | 제안 |
| 실행 파일 | executable | 実行ファイル | 可执行文件 | 可執行檔 | 제안 |
| 명령 | command | コマンド | 命令 | 命令 | resx. 번체 제안 |
| 옵션 | option | オプション | 选项 | 選項 | resx. 번체 제안 |
| 인자 표의 머리줄: 인자 / 뜻 | Argument / Meaning | 引数 / 意味 | 参数 / 含义 | 引數 / 意義 | 제안. 간체는 명령줄 인자에 한해 参数 를 쓴다(命令行参数 가 굳은 말이다) |
| 종료 코드 | exit code | 終了コード | 退出代码 | 結束代碼 | 제안. Microsoft Learn 용어 |
| 환경 변수 | environment variable | 環境変数 | 环境变量 | 環境變數 | 제안. 번체는 Microsoft Learn zh-tw 확인 |
| 표시 언어 | display language | 表示言語 | 显示语言 | 顯示語言 | 제안. Windows 설정 화면의 이름 |
| 문화권 | culture | カルチャ | 区域性 | 文化特性 | 제안. Microsoft Learn 용어 |
| 언어 리소스 | language resources | 言語リソース | 语言资源 | 語言資源 | 제안 |
| 콘솔 | console | コンソール | 控制台 | 主控台 | resx. 번체는 Microsoft Learn zh-tw 확인 |
| 폴더 | folder | フォルダー | 文件夹 | 資料夾 | 번체 제안. directory, ディレクトリ, 目录 를 쓰지 않는다 |
| 파일 | file | ファイル | 文件 | 檔案 | resx. 번체 제안 |
| 경로 | path | パス | 路径 | 路徑 | resx. 번체 제안 |
| 확장자 | extension | 拡張子 | 扩展名 | 副檔名 | resx. 번체 제안 |
| 프로젝트 | project | プロジェクト | 项目 | 專案 | resx. 번체 제안 |
| 프로젝트 파일 | project file | プロジェクト ファイル | 项目文件 | 專案檔 | 제안. 번체는 Microsoft Learn zh-tw 확인 |
| 패키지 | package | パッケージ | 包 | 套件 | 제안. 번체는 Microsoft Learn zh-tw 확인 |
| 의존 dll | dependency DLLs | 依存 DLL | 依赖 DLL | 相依 DLL | 제안 |
| 참조 (dll, 패키지를 참조) | reference | 参照 | 引用 | 參考 | 제안. Microsoft Learn 용어 |
| 코드 / 소스 | code / source | コード / ソース | 代码 / 源代码 | 程式碼 / 原始碼 | resx. 번체 제안 |
| 데이터 | data | データ | 数据 | 資料 | 제안 |
| 프로그램 / 애플리케이션 | program / application | プログラム / アプリケーション | 程序 / 应用程序 | 程式 / 應用程式 | 프로그램은 resx. 나머지 제안 |
| 서버 / 클라이언트 | server / client | サーバー / クライアント | 服务器 / 客户端 | 伺服器 / 用戶端 | 제안 |
| 메모리 | memory | メモリ | 内存 | 記憶體 | 제안 |
| 테스트 | test | テスト | 测试 | 測試 | 제안 |
| 저장소 | repository | リポジトリ | 存储库 | 存放庫 | 제안. Microsoft Learn 용어. 간체 대안 仓库, 번체 대안 儲存庫 |
| 브랜치 | branch | ブランチ | 分支 | 分支 | 제안 |
| 머지 | merge | マージ | 合并 | 合併 | 제안 |
| 커밋 | commit | コミット | 提交 | 提交 | 제안. Microsoft Learn zh-tw 의 認可 는 어색해 쓰지 않았다 |
| 올리다 (데이터를 올리기 전에) | submit | 提出する | 提交 | 提交 | 제안. 한글이 버전 관리 도구를 정하지 않고 쓴 말이다. 대안 push / アップロード / 上传 / 上傳 |
| 배포 | deployment, deploy | デプロイ | 部署 | 部署 | 제안. NuGet 패키지 "배포" 는 distribute / 配布 / 分发 / 散發 로 따로 옮긴다 |
| 승격 | promotion, promote | 昇格 | 提升 | 升階 | 제안. 번체 대안 提升 |
| 보관소 | artifact storage | 保管場所 | 存储位置 | 儲存位置 | 제안. 저장소(리포지토리)와 다른 것이다 |
| 결과물 | output | 成果物 | 产物 | 產物 | 제안. 영문 대안 artifact |
| 구성 (빌드 파이프라인 구성) | setup, set up | 構成 | 配置 | 設定 | 제안 |
| 설치 | installation | インストール | 安装 | 安裝 | 제안 |
| 버전 | version | バージョン | 版本 | 版本 | resx. 번체 제안 |
| 플랫폼 | platform | プラットフォーム | 平台 | 平台 | 제안 |
| 에디터 (유니티) | Editor | エディター | 编辑器 | 編輯器 | 제안 |
| DI 컨테이너 | DI container | DI コンテナー | DI 容器 | DI 容器 | 제안. 번체는 Microsoft Learn zh-tw 확인 |
| 등록 | registration, register | 登録 | 注册 | 註冊 | 제안 |
| 스코프 | scope | スコープ | 作用域 | 作用域 | 제안. Microsoft Learn zh-tw 는 範圍 지만 범위(範圍)와 겹쳐 作用域 로 했다 |
| 요청 | request | 要求 | 请求 | 要求 | 제안. Microsoft Learn 용어. 일문 대안 リクエスト, 번체 대안 請求 |

### 문서의 틀

| 한국어 | English | 日本語 | 简体中文 | 繁體中文 | 비고 |
|---|---|---|---|---|---|
| 목차 | Contents | 目次 | 目录 | 目錄 | 제안 |
| 시작하기 | Getting started | クイック スタート | 入门 | 開始使用 | 자체 결정. 일문 はじめに 는 머리말로도 읽혀 소개(概要)와 헷갈리므로 クイック スタート 로 적는다 |
| 소개 | Introduction | 概要 | 简介 | 簡介 | 제안. 일문 대안 紹介 |
| 데이터 작업자 안내 / 코드 작업자 안내 | Guide for data authors / Guide for code authors | データ担当者向けガイド / コード担当者向けガイド | 数据人员指南 / 代码人员指南 | 資料人員指南 / 程式人員指南 | 자체 결정 |
| 찾아보기 | Reference | リファレンス | 参考 | 參考 | 제안 |
| 역할별로 읽는 순서 | Reading order by role | 役割別の読む順序 | 按角色的阅读顺序 | 依角色的閱讀順序 | 제안 |
| 다음에 읽을 것 | What to read next | 次に読むもの | 接下来阅读 | 接下來閱讀 | 제안. 대안은 Microsoft Learn 의 Next steps / 次のステップ / 后续步骤 / 後續步驟. 내용이 읽을 문서 목록이라 뜻대로 옮겼다 |
| 다음에 할 일 | What to do next | 次に行うこと | 接下来的操作 | 接下來的操作 | 제안. 06a, 06b 의 마지막 절 |
| 준비할 것 | Prerequisites | 準備するもの | 准备工作 | 準備工作 | 제안 |
| 예, 예제 | example | 例 | 示例 | 範例 | 제안 |
| 구성 예 | Example setup | 構成例 | 配置示例 | 設定範例 | 제안 |
| 주요 장점 | Key benefits | 主な利点 | 主要优点 | 主要優點 | 제안 |
| Sdp 동작 흐름 | How Sdp works | Sdp の動作の流れ | Sdp 的工作流程 | Sdp 的運作流程 | 제안 |
| 라이선스 | License | ライセンス | 许可证 | 授權條款 | 제안 |
| 표의 머리줄: 실행 / 오류 / 원인 / 고치는 방법 | Run / Error / Cause / Fix | 実行 / エラー / 原因 / 修正方法 | 执行 / 错误 / 原因 / 修复方法 | 執行 / 錯誤 / 原因 / 修正方法 | 제안. 머리줄은 명사로 적는다는 낱말 표 규칙을 따른다 |

### 문구의 서술어

| 한국어 | English | 日本語 | 简体中文 | 繁體中文 | 비고 |
|---|---|---|---|---|---|
| 붙이다 ([X] 를 붙일 수 없습니다) | cannot be used on | 適用する ([X] を適用できません) | 使用, 用于 (不能使用 [X], [X] 只能用于 ~) | 套用 (不能套用 [X], [X] 只能套用於 ~) | 번체 제안. Microsoft Learn zh-tw 가 Attribute 에 套用 을 쓴다. 간체와 맞추려면 使用, 用於 |
| 찾을 수 없습니다 / ~에 없습니다 | not found | 見つかりません / ~ にありません | 找不到 / ~ 中没有 | 找不到 / ~ 中沒有 | 일문, 간체는 resx. 번체 제안 |
| ~(으)로 읽을 수 없습니다 / ~여야 합니다 | cannot be read as / must be | ~ として読み取れません / ~ でなければなりません | 无法将 ~ 读取为 ~ / 必须 | 無法將 ~ 讀取為 ~ / 必須 | 일문, 간체는 resx. 일문 resx 에는 ~ にしてください 꼴도 있다. 번체 제안 |
| 지원하지 않습니다 | is not supported | サポートされていません | 不受支持, 不支持 | 不支援 | 일문, 간체는 resx. 번체 제안 |
| 쓸 수 없습니다 | cannot be used | 使用できません | 不能使用 | 不能使用 | 일문, 간체는 resx. 번체 제안 |
| 추가합니다 | add | 追加します | 添加 | 新增 | 일문, 간체는 resx(追加されました, 添加了). 번체 제안 |
| nullable 일 수 없습니다 | cannot be nullable | nullable にできません | 不能是 nullable | 不能是 nullable | 일문, 간체는 resx. 간체 resx 에는 不能为 nullable 도 있다. 번체 제안 |
| 로드할 때 어느 조건과도 맞지 않습니다 | never matches any condition at load | ロード時にどの条件とも一致しません | 加载时不会与任何条件匹配 | 載入時不會與任何條件相符 | resx. 소스 제너레이터 진단 문구(Diagnostics 의 SwitchForeignKeyConditionValueInvalid, SwitchForeignKeyIntegralConditionValueInvalid, SwitchForeignKeyConditionValueNotParsable)에만 쓴다. 문서에서 풀어 쓸 때는 一致する条件がありません / 没有匹配的条件 / 沒有相符的條件 (Messages 의 SwitchFkConditionValueNotMatched) |
| 중복 | duplicate | 重複 | 重复 | 重複 | 일문, 간체는 resx. 번체 제안 |
| 오류로 멈춥니다 (프로젝트 빌드가) | the build fails with an error | エラーで停止します | 因错误而停止 | 因錯誤而停止 | 제안. 안내서에서 규칙 뒤에 되풀이되는 말 |
| 추출이 실패합니다 / 로드가 실패합니다 | extraction fails / the load fails | 抽出が失敗します / ロードが失敗します | 提取失败 / 加载失败 | 擷取失敗 / 載入失敗 | 일문, 간체는 resx 의 낱말. 번체 제안 |

### 번역하면서 추가한 낱말

| 한국어 | English | 日本語 | 简体中文 | 繁體中文 | 비고 |
|---|---|---|---|---|---|
| 문서 | document | ドキュメント | 文档 | 文件 | 자체 결정 (2026-12-24) |
| 함께 읽는 문서 | Read together with | あわせて読むドキュメント | 一并阅读的文档 | 一併閱讀的文件 | 자체 결정 (2026-12-24). README 의 목차 |
| 데이터 명세 | data specification | データ仕様 | 数据规格 | 資料規格 | 자체 결정 (2026-12-24) |
| 결함 (선언의 결함) | defect | 不備 | 缺陷 | 缺陷 | 자체 결정 (2026-12-24) |
| 이전 데이터, 예전 (다시 로드하기 전의 데이터) | old data, old | 古いデータ, 古い | 旧数据, 旧 | 舊資料, 舊 | 자체 결정 (2026-12-24). 그림의 표시도 같은 낱말로 적는다. 일문 그림의 좁은 표시에는 (旧), (新) 으로 적는다 |
| 작업 A, 한 작업 (한 요청이나 한 프레임처럼 한 번에 끝나는 일) | task A, one task | 処理 A, 1 つの処理 | 处理 A, 一次处理 | 工作 A, 一項工作 | 자체 결정 (2026-12-24). 데이터 작업자, 코드 작업자의 작업과 다른 낱말이다. 간체의 任务 는 예제의 퀘스트(任务)와 겹쳐 쓰지 않는다 |
| 완료 문구 | completion message | 完了メッセージ | 完成消息 | 完成訊息 | 자체 결정 (2026-12-24) |
| 임시 이름 | temporary name | 仮の名前 | 临时名称 | 暫時名稱 | 자체 결정 (2026-12-24) |
| 고정 (문구의 언어를 영문으로 고정) | lock | 固定する | 固定 | 固定 | 자체 결정 (2026-12-24) |
| 자리 표시자: `<버전>`, `{파일}.{시트}.csv`, `"파일"`, `"시트"`, `<레코드>` | `<version>`, `{file}.{sheet}.csv`, `"file"`, `"sheet"`, `<Record>` | `<バージョン>`, `{ファイル}.{シート}.csv`, `"ファイル"`, `"シート"`, `<レコード>` | `<版本>`, `{文件}.{工作表}.csv`, `"文件"`, `"工作表"`, `<记录>` | `<版本>`, `{檔案}.{工作表}.csv`, `"檔案"`, `"工作表"`, `<記錄>` | 자체 결정 (2026-12-24). 인라인 코드와 코드 블록 안의 한글 자리 표시자를 옮기는 낱말 |
| 실패 알림 | failure notification | 失敗通知 | 失败通知 | 失敗通知 | 자체 결정 (2026-12-24) |
| 실행, 실행 번호 (빌드 파이프라인이 한 번 도는 것) | run, run number | 実行, 実行番号 | 运行, 运行编号 | 執行, 執行編號 | 자체 결정 (2026-12-24) |
| 생성용 프로젝트 | project for generation | 生成用プロジェクト | 生成用项目 | 產生用專案 | 자체 결정 (2026-12-24). 06b 의 유니티 밖 코드 생성 |
| 소스 링크 | source link | ソース リンク | 源链接 | 原始碼連結 | 자체 결정 (2026-12-24) |
| 일반 생성자 | regular constructor | 通常のコンストラクター | 普通构造函数 | 一般建構函式 | 자체 결정 (2026-12-24). 기본 생성자(primary constructor)와 견주는 말 |
| 폴더 그림 | folder tree | フォルダー構成 | 文件夹结构 | 資料夾結構 | 자체 결정 (2026-12-24) |
| 내용 / 문서 (표의 머리줄) | Topic / Document | 内容 / ドキュメント | 内容 / 文档 | 內容 / 文件 | 자체 결정 (2026-12-24) |

| 아이템 / 퀘스트 / 보상 / 재화 / 몬스터 / 스킬 (예제의 게임 낱말) | item / quest / reward / currency / monster / skill | アイテム / クエスト / 報酬 / 通貨 / モンスター / スキル | 道具 / 任务 / 奖励 / 货币 / 怪物 / 技能 | 道具 / 任務 / 獎勵 / 貨幣 / 怪物 / 技能 | 자체 결정 (2026-12-24). 식별자(ItemTable, QuestRecord)는 그대로 둔다 |
| 분류 / 선행 퀘스트 / 최대 보유 수 | category / prerequisite quest / maximum stack size | 分類 / 前提クエスト / 最大所持数 | 分类 / 前置任务 / 最大持有数 | 分類 / 前置任務 / 最大持有數 | 자체 결정 (2026-12-24) |
| 메모 (프로그램이 사용하지 않는 컬럼) | memo, note | メモ | 备注 | 備註 | 자체 결정 (2026-12-24) |
| 값을 여러 개 담는 컬럼 | column that holds several values | 複数の値を持つ列 | 存放多个值的列 | 存放多個值的欄 | 자체 결정 (2026-12-24) |
| 호출 / 가상 호출 | call / virtual call | 呼び出し / 仮想呼び出し | 调用 / 虚调用 | 呼叫 / 虛擬呼叫 | 자체 결정 (2026-12-24) |
| 반환하다, 돌려주다 | return | 返す | 返回 | 傳回 | 자체 결정 (2026-12-24) |
| 클래스 / 메서드 / 함수 / 객체 / 변수 | class / method / function / object / variable | クラス / メソッド / 関数 / オブジェクト / 変数 | 类 / 方法 / 函数 / 对象 / 变量 | 類別 / 方法 / 函式 / 物件 / 變數 | 자체 결정 (2026-12-24) |
| static 필드 | static field | static フィールド | static 字段 | static 欄位 | 자체 결정 (2026-12-24). C# 의 필드다. CSV 의 값을 필드(字段)라고 적지 않는다는 것과 다른 이야기다 |
| 본문 (클래스의 본문) | body | 本体 | 主体 | 主體 | 자체 결정 (2026-12-24) |
| 목록 (전체 목록, 테이블 목록) | list | 一覧 | 列表 | 清單 | 자체 결정 (2026-12-24). 일문에서 `MultiIndex.Get` 이 돌려주는 것은 リスト |
| 안쪽 예외 | inner exception | 内側の例外 | 内部异常 | 內部例外狀況 | 자체 결정 (2026-12-24) |
| `partial`, `sealed` 를 붙이다 (키워드) | declare as, add | 指定する | 加上 | 加上 | 자체 결정 (2026-12-24). Attribute 를 붙이는 서술어(適用する, 使用, 套用)와 가른다 |
| 넣기 (유니티에 Sdp, dll 을 넣기) | add | 追加 | 添加 | 加入 | 자체 결정 (2026-12-24) |
| Unity 6.0 이상 / 6.0 미만 | Unity 6.0 or later / before 6.0 | Unity 6.0 以降 / 6.0 未満 | Unity 6.0 及以上 / 低于 Unity 6.0 | Unity 6.0 以上 / Unity 6.0 之前 | 자체 결정 (2026-12-24) |
| 유니티의 빌드 (IL2CPP 빌드, Mono 빌드, 빌드한 게임) | build | ビルド | 构建 | 建置 | 자체 결정 (2026-12-24). 간체는 `dotnet build` 의 프로젝트 빌드만 生成 이고 유니티 플레이어 빌드는 构建 이다 |
| 받다 (Releases 에서 파일을 받다) | download | ダウンロードする | 下载 | 下載 | 자체 결정 (2026-12-24). 저장소, 커밋, 패키지를 받는 것은 get / 取得する / 获取 / 取得. 간체에서 取得 를 쓰지 않는다 |
| 보관소에 올리다 | upload | アップロードする | 上传 | 上傳 | 자체 결정 (2026-12-24). 저장소에 올리는 것(submit, 提出する, 提交)과 가른다 |
| 선택: (제목 앞), (선택) | Optional: , (optional) | 任意: , (任意) | 可选：, （可选） | 選用：, （選用） | 자체 결정 (2026-12-24) |
| 따라 하는 순서 | Steps to follow | 作業の順序 | 操作顺序 | 操作順序 | 자체 결정 (2026-12-24) |
| 빌드 번호 / 셸 명령 | build number / shell command | ビルド番号 / シェル コマンド | 生成编号 / shell 命令 | 建置編號 / Shell 命令 | 자체 결정 (2026-12-24) |
| 스크립트 / 라벨 / 주소 / 중괄호 | script / label / address / braces | スクリプト / ラベル / アドレス / 中かっこ | 脚本 / 标签 / 地址 / 大括号 | 指令碼 / 標籤 / 位址 / 大括號 | 자체 결정 (2026-12-24) |
| 유니티 오브젝트 / 로깅 라이브러리 | Unity object / logging library | Unity オブジェクト / ログ ライブラリ | Unity 对象 / 日志库 | Unity 物件 / 日誌程式庫 | 자체 결정 (2026-12-24) |
| 제약 | limitation | 制約 | 限制 | 限制 | 자체 결정 (2026-12-24) |
| 패키지 관리자 / 배포판 / 임시 폴더 / 프로세스 | package manager / distribution / temporary folder / process | パッケージ マネージャー / ディストリビューション / 一時フォルダー / プロセス | 包管理器 / 发行版 / 临时文件夹 / 进程 | 套件管理員 / 發行版 / 暫存資料夾 / 處理序 | 자체 결정 (2026-12-24) |
| 기본값 | default value | 既定値 | 默认值 | 預設值 | 자체 결정 (2026-12-24) |
| 문구의 언어: 한글 / 영문 / 일문 / 중문 간체 / 중문 번체 | Korean / English / Japanese / Simplified Chinese / Traditional Chinese | 韓国語 / 英語 / 日本語 / 中国語 (簡体字) / 中国語 (繁体字) | 韩文 / 英文 / 日文 / 简体中文 / 繁体中文 | 韓文 / 英文 / 日文 / 簡體中文 / 繁體中文 | 자체 결정 (2026-12-24) |
| 절 (생성된 Markdown 의 절) / 이모지 / 리뷰 | section / emoji / review | 節 / 絵文字 / レビュー | 节 / 表情符号 / 评审 | 節 / 表情符號 / 審查 | 자체 결정 (2026-12-24) |

| 실행하다 (도구, 프로그램, 명령) | run | 実行する | 运行 | 執行 | 자체 결정 (2026-12-24). 간체는 Microsoft Learn zh-cn 의 쓰임(运行以下命令, 运行应用)을 따른다 |
| 작업자 (데이터, 코드를 가리지 않고 말할 때) | author | 担当者 | 数据人员和代码人员 | 作業人員 | 자체 결정 (2026-12-24) |
| 하는 일 (표의 머리) | What it does | 処理内容 | 操作 | 執行的工作 | 자체 결정 (2026-12-24) |
| 키가 아닌 컬럼 | column that is not the key | キー以外の列 | 非键列 | 非鍵的欄 | 자체 결정 (2026-12-24) |
| [문서] 에서 설명합니다 | is described in [문서] | [문서]で説明します | 在[문서]中说明 | 在[문서]中說明 | 자체 결정 (2026-12-24). 문서 전체에서 같은 꼴로 적는다 |
| 첫째 인자 / 둘째 인자 | first argument / second argument | 1 番目の引数 / 2 番目の引数 | 第一个实参 / 第二个实参 | 第一個引數 / 第二個引數 | 자체 결정 (2026-12-24) |
| 단계 (로드 순서, 파이프라인의 단계) | step | 手順 | 步骤 | 步驟 | 자체 결정 (2026-12-24). 네 역할의 단계(stage, 段階, 阶段, 階段)와 가른다 |
| CSV 매퍼 | CSV mapper | CSV マッパー | CSV 映射器 | CSV 對應器 | resx (2026-12-24). Diagnostics 의 UnsupportedMapperParameter, Sdp Messages 의 MapperNotSupported |
| 생성 대상 | generation target | 生成対象 | 生成目标 | 產生目標 | resx (2026-12-24). Diagnostics 의 RecordCannotBeGeneric, ContainingTypeMustBePartial |
| 제네릭 타입 | generic type | ジェネリック型 | 泛型类型 | 泛型型別 | resx (2026-12-24). Diagnostics 의 RecordCannotBeGeneric |
| 타입 파라미터 | type parameter | 型パラメーター | 类型参数 | 型別參數 | resx (2026-12-24). Diagnostics 의 StaticDataManagerTypeArgumentMustBeClosed. 타입 인자(型引数, 类型实参, 型別引數)와 가른다 |
| 닫힌 타입 | closed type | 閉じた型 | 封闭类型 | 封閉型別 | resx (2026-12-24). Diagnostics 의 StaticDataManagerTypeArgumentMustBeClosed |
| 경계 ([Range] 의 경계) | bound | 境界 | 边界 | 邊界 | resx (2026-12-24). Diagnostics 의 RangeBoundOutOfTypeRange |
| 숫자 형태 / 문자열 형태 ([Range] 를 적는 두 형태) | numeric form / string form | 数値の形式 / 文字列の形式 | 数值形式 / 字符串形式 | 數值形式 / 字串形式 | resx (2026-12-26). Diagnostics 의 RedundantStringRange. `[Range(0, 100)]` 이 숫자 형태, `[Range("A", "E")]` 가 문자열 형태다 |
| 안쪽 파라미터 (강타입 래퍼의) | inner parameter | 内側のパラメーター | 内部参数 | 內部參數 | resx (2026-12-24). Diagnostics 의 SingleValueRecordInnerMustBeNonNullable, ForeignKeyInsideTypeBrandingRecord |
| 지우다 (? 를 지우다) | remove | 削除する | 删除 | 刪除 | resx (2026-12-24). Diagnostics 와 SchemaInfoScanner Messages 의 SingleValueRecordInnerMustBeNonNullable |
| 한 글자 | single character | 1 文字 | 单个字符 | 單一字元 | resx (2026-12-24). Diagnostics 의 SwitchForeignKeyCharConditionValueInvalid |
| 공유하다 | share | 共有する | 共享 | 共用 | resx (2026-12-24). Diagnostics 의 ViewSetSharedByDifferentTableSets, ViewSetSharedByDifferentTableSetsDescription |
| 현재 값, 현재 개수 | current value, current count | 現在の値, 現在の個数 | 当前值, 当前个数 | 目前值, 目前個數 | resx (2026-12-24). Diagnostics 의 LengthMustBePositive, LengthMinimumMustBeNonNegative, FrozenDictionaryValueMustHaveSingleKey. "현재 {1}개" 는 currently {1} / 現在 {1} 個 / 当前 {1} 个 / 目前 {1} 個 (MultipleKeyAttributes) |
| 시그니처 | signature | シグネチャ | 签名 | 簽章 | resx (2026-12-24). Diagnostics 의 ViewSetSharedByDifferentTableSetsDescription |
| 뷰 팩토리 | view factory | ビューのファクトリ | 视图工厂 | 檢視工廠 | resx (2026-12-24). Diagnostics 의 ViewTargetsDifferentTableSetDescription |
| 타입 불일치 | type mismatch | 型の不一致 | 类型不匹配 | 型別不符 | resx (2026-12-24). Diagnostics 의 ViewTargetsDifferentTableSetDescription |
| 빌더 (ViewSet 의 파라미터를 채우는 것) | builder | ビルダー | 构建器 | 建置器 | resx (2026-12-24). Sdp Messages 의 ViewSetParameterMustBeNonNullable. 영문 문구는 이 낱말 없이 are always populated 로 적으므로 영문 칸만 제안 |
| 도움말 | help | ヘルプ | 帮助 | 說明 | resx (2026-12-24). CLICommonLibrary Messages 의 HelpOptionText, HelpCommandText |
| 필수 (옵션) | required | 必須 | 必填 | 必填 | resx (2026-12-24). CLICommonLibrary Messages 의 HelpRequiredWord, RequiredOptionMissing |
| 버전 정보 | version information | バージョン情報 | 版本信息 | 版本資訊 | resx (2026-12-24). CLICommonLibrary Messages 의 HelpVersionText |
| 로그 파일 | log file | ログ ファイル | 日志文件 | 日誌檔案 | resx (2026-12-24). CLICommonLibrary Messages 의 OptionLogPath |
| 덮어쓰다 | overwrite | 上書きする | 覆盖 | 覆蓋 | resx (2026-12-24). ExcelColumnExtractor Messages 의 DirectoryAlreadyHasFiles, OptionForce |
| 사본 | copy | コピー | 副本 | 複本 | resx (2026-12-24). ExcelColumnExtractor Messages 의 FileAlreadyOpen |
| 저장하다 | save | 保存する | 保存 | 儲存 | resx (2026-12-24). ExcelColumnExtractor Messages 의 FileAlreadyOpen, StaticDataHeaderGenerator Messages 의 HeaderFileSaved. "다시 저장하세요" 는 save it again / 保存し直してください / 另存为 / 另存為 (ExcelFileContentNotXlsx) |
| 수정 시각 | modified time | 更新時刻 | 修改时间 | 修改時間 | resx (2026-12-24). ExcelColumnExtractor Messages 의 FileUpdatedBeforeCapture |
| 하위 폴더 | subfolder | サブフォルダー | 子文件夹 | 子資料夾 | resx (2026-12-24). ExcelColumnExtractor Messages 의 OptionVersion |
| 패턴과 일치하다 | match pattern | パターンに一致する | 与模式匹配 | 符合模式 | resx (2026-12-24). SchemaInfoScanner Messages 의 InvalidCellValueWithPattern, Sdp Messages 의 MappedValuePatternMismatch |
| ~에서 ~ 사이여야 합니다 | must be between ~ and ~ | ~ から ~ までの範囲でなければなりません | 必须在 ~ 到 ~ 之间 | 必須介於 ~ 與 ~ 之間 | resx (2026-12-24). SchemaInfoScanner Messages 의 ValueOutOfRange, Sdp Messages 의 MappedValueOutOfRange |
| 구간이 겹칩니다 | intervals overlap | 区間が重なっています | 区间重叠 | 區間重疊 | resx (2026-12-24). SchemaInfoScanner, Sdp Messages 의 IntervalOverlap, IntervalOverlapAfterOpenEnd |
| 구간 사이가 비어 있습니다 | intervals have a gap | 区間の間に空きがあります | 区间之间有空缺 | 區間之間有空缺 | resx (2026-12-24). SchemaInfoScanner, Sdp Messages 의 IntervalGap |
| 복합키 | composite key | 複合キー | 复合键 | 複合鍵 | resx (2026-12-24). SchemaInfoScanner Messages 의 StaticDataRecordMustHaveAtMostOneKey |
| 순환 참조 | circular reference | 循環参照 | 循环引用 | 循環參考 | resx (2026-12-24). SchemaInfoScanner Messages 의 CircularReference |
| 정수 상수 | integer constant | 整数定数 | 整数常量 | 整數常數 | resx (2026-12-24). SchemaInfoScanner Messages 의 EnumMemberValueNotConstant |
| 문자 (쓸 수 없는 문자) | character | 文字 | 字符 | 字元 | resx (2026-12-24). SchemaInfoScanner Messages 의 ColumnNameContainsForbiddenCharacter |
| 최소 개수 / 최대 개수 | minimum / maximum | 最小個数 / 最大個数 | 最小个数 / 最大个数 | 最小個數 / 最大個數 | resx (2026-12-24). SchemaInfoScanner Messages 의 LengthMinimumMustBeNonNegative, LengthMinimumMustNotExceedMaximum, LengthMustBePositive. 영문 문구는 개수를 빼고 the minimum of [Length], the maximum 으로 적고 IndexedHeaderExceedsLength 만 maximum count 다 |
| 전체 이름 (네임스페이스를 포함한) | full name | 完全な名前 | 完整名称 | 完整名稱 | resx (2026-12-24). SchemaInfoScanner Messages 의 TypeNotDeclaredInRecordSources, StaticDataHeaderGenerator Messages 의 RecordNameAmbiguous, OptionRecordName |
| using 지시문 | using directive | using ディレクティブ | using 指令 | using 指示詞 | resx (2026-12-24). SchemaInfoScanner Messages 의 TypeNotDeclaredInRecordSources. 한글 문구는 낱말 없이 using 으로만 적는다 |
| 무시되다 | ignored | 無視されます | 忽略 | 忽略 | resx (2026-12-24). SchemaInfoScanner Messages 의 Ignored, ExcelColumnExtractor Messages 의 StartCellOverriddenByAttribute |
| 취소 (로드의 취소) | cancellation, canceled | キャンセル | 取消 | 取消 | resx (2026-12-24). Sdp Messages 의 LoadAsyncCanceled. 영문은 미국식 canceled |
| 로그 한 건 | one log entry | ログ 1 件 | 一条日志 | 一筆日誌 | 자체 결정 (2026-12-24). 로거를 한 번 불러 남긴 것. 그 안의 줄은 line, 行, 行, 行 |
| 에디터 창 | editor window | エディター ウィンドウ | 编辑器窗口 | 編輯器視窗 | 자체 결정 (2026-12-24). 유니티 매뉴얼의 각 언어 용어 |
| 화면 | screen | 画面 | 屏幕 | 畫面 | 자체 결정 (2026-12-24). guide-data/01-sheet 가 이미 쓰는 낱말 |

## 옮기지 않는 낱말

모든 언어에서 영문 그대로 둔다. 일문에서 가타카나로, 중문에서 한자로 바꾸지 않는다.

- 제품과 형식: Sdp, StaticDataPipeline, Excel, CSV, TSV, xlsx, Markdown, zip, dll, NuGet, .NET, .NET SDK, .NET Standard 2.1, C#, Roslyn, Unity(한글 문서의 "유니티" 도 Unity 로 적는다), IL2CPP, AOT, Mono, ASP.NET Core, Windows, Linux, OS, PC, CI, DI, PATH, APK, ICU, LTS, AI, Releases(GitHub 의 페이지 이름).
- Attribute: 낱말 Attribute 와 대괄호 꼴 전부. `[Key]`, `[ForeignKey]`, `[SwitchForeignKey]`, `[StaticDataRecord]`, `[Range]`, `[Length]`, `[NullString]`, `[ColumnName]`, `[RegularExpression]`, `[SingleColumnCollection]`, `[NoKeyIndex]`, `[Ignore]`, `[Interval]`, `[DateTimeFormat]`, `[TimeSpanFormat]`. KeyAttribute 꼴로 적지 않는다.
- C# 낱말: enum, nullable, non-nullable, partial, sealed, record(키워드를 말할 때), class, readonly, static, null, true, false, nameof, await, Set, Dictionary, GroupBy, `int`, `string`, `bool` 같은 타입 이름.
- 타입과 멤버 이름: TableSet, ViewSet, TableAndViewSet, StaticDataTable, StaticDataView, StaticDataManager, UniqueIndex, MultiIndex, GameStaticData 같은 예제 이름, LoadAsync, Current, Current.Tables, Current.Views, Validate, Get, TryGet, Records, ILogger, AggregateException, InnerExceptions, InvalidOperationException, KeyNotFoundException, FileNotFoundException, ImmutableArray, FrozenSet, FrozenDictionary, AddSingleton, AddScoped, IsExternalInit.
- 도구와 옵션: ExcelColumnExtractor, StaticDataHeaderGenerator, Sdp.SourceGenerator, `header`, `all-header`, `--record-path`, `--excel-path`, `--output-path`, `--start-cell`, `--version`, `--force`, `--log-path`, `--record-name`, `--output-file`, `--separator`, `--help`, `dotnet build`, `dotnet test`, `dotnet run`.
- 그 밖: 진단 번호 `SDPxxxx`, 로그 레벨 이름(Trace, Information, Warning, Error), 브랜치 이름 `latest`, `stable`, 유니티 화면과 폴더 이름(Inspector, Asset Labels, RoslynAnalyzer, StreamingAssets, Assets, link.xml, Managed Stripping Level), 헤더 생성기가 만드는 Markdown 의 제목(`Headers (List)`, `Headers (TSV)`), 예제의 시트와 컬럼 이름(Items, Price, Subjects[0].Score), 자리 표시자(`{파일}.{시트}.csv` 는 낱말만 옮긴다: `{file}.{sheet}.csv`).

## 언어별 표기

### 공통

- 낱말 표의 규칙을 그대로 따른다: 문장으로 끝나면 마침표, 값으로 끝나면 마침표 없음. 이름과 값은 작은따옴표, Attribute 는 대괄호. 화살표 문자를 쓰지 않는다(필요하면 `->`).
- 문서가 인용하는 문구(오류, 로그, 예외)는 그 언어의 resx 문구와 한 글자도 다르지 않아야 한다. 출력에 그대로 되비치는 예제의 글자(예제 코드의 예외 문구, 셀에 적은 값)는 그 언어로 옮긴 예제의 글자로 바꿔 싣는다. 문서의 예는 지어내지 않고 그 언어로 실제 실행해 얻은 출력을 쓴다. 본문의 낱말이 인용한 문구의 낱말과 어긋나지 않게 이 표의 resx 낱말을 우선한다.
- 파일 이름과 폴더 이름은 바꾸지 않는다. 제목은 옮기므로 문서 안 앵커(`#다음에-읽을-것`, `#1-설치`, `#도구가-내는-문구의-언어`, `#sdp-동작-흐름`, `#20-에서-달라진-것`, `#5-찾아보기`, `#3-c-9-에-맞춰-선언하기`, `#키가-enum-인-테이블을-가리킬-때`, `#키가-아닌-컬럼으로-찾기`, `#추출-결과를-폴더별로-나누기`, `#로그`, `#로그-보기`)는 언어마다 다시 만든다. GitHub 규칙은 소문자로 바꾸고 공백을 `-` 로 바꾸며 문장 부호를 지우고 한자, 가나는 남긴다. 다른 파일의 앵커를 가리키는 링크도 같이 고친다. 옮긴 뒤 링크를 모두 눌러 확인한다.
- Microsoft Learn 링크의 `ko-kr` 은 `en-us`, `ja-jp`, `zh-cn`, `zh-tw` 로 바꾼다. 유니티 매뉴얼 링크는 영문 그대로 둔다.
- 그림의 대체 글(alt)은 옮긴다. svg 는 언어 폴더마다 따로 두고 안의 글자를 옮긴다. 글꼴 이름도 그 언어의 글꼴로 바꾼다.
- 일문과 중문에서 굵은 글씨가 문장 부호로 끝나면 문장 부호를 굵은 글씨 밖에 둔다(`**…**。`). `。**` 바로 뒤에 글자가 오면 굵은 글씨가 닫히지 않는다. 굵은 링크는 `[**글자**](주소)` 로 적는다. `**[글자](주소)**` 는 앞뒤에 글자가 붙으면 굵게 보이지 않는다.
- 언어나 나라를 늘어놓는 곳은 그 문서의 모국어를 맨 앞에 두고, 나머지는 그 나라의 주류 언론이 나라를 늘어놓는 순서를 따른다. 한글: 한국어, 영어, 일본어, 중국어(간체, 번체). English: English, Chinese (Simplified, Traditional), Japanese, Korean. 日本語: 日本語, 英語, 中国語 (簡体字, 繁体字), 韓国語. 简体中文: 中文 (简体, 繁体), 英语, 日语, 韩语. 繁體中文: 中文 (繁體, 簡體), 英文, 日文, 韓文. 폴더 이름이나 코드 값처럼 고정된 나열은 바꾸지 않는다.
- 예제 코드 안의 한글 문자열(예외 문구, 주석)과 예제 시트의 한글 값(회복 아이템, 수학 과목)은 그 언어로 옮긴다. 식별자와 시트, 컬럼 이름은 그대로 둔다.

### English

- 2인칭(you)과 현재 시제. 따라 하는 순서는 명령형(Create a console project.). 설명은 평서문.
- 조동사는 must, cannot. should, can not 을 쓰지 않는다.
- 문장 속의 Sdp 낱말은 소문자 보통 명사(record, table, view, column). 타입 이름은 적힌 그대로(TableSet).
- 제목은 문장처럼 첫 글자만 대문자(Getting started, What to read next).
- Excel 파일은 workbook 으로 적는다(Workbook '{0}' not found. / the workbook name without the extension). 디스크의 파일 자체를 말할 때는 resx 의 옵션 설명처럼 xlsx file 을 쓸 수 있다(a folder containing xlsx files). Excel file 은 쓰지 않는다.
- 문구는 FK 로 줄여도 되지만 본문은 foreign key 로 풀어 쓴다.
- 쉼표 나열에는 옥스퍼드 쉼표를 쓴다. 따옴표는 곧은 따옴표.

### 日本語

- です, ます 체. 권하는 말은 ~してください. 표의 칸과 목록의 짧은 구는 체언으로 끝내도 된다.
- 문장 부호는 전각 、。 를 쓴다. 콜론은 반각 `: `(resx 와 같다). 괄호는 resx 처럼 반각에 앞을 한 칸 띄운다: `シート '{1}' (レコード {2})`.
- 일본어 글자와 영문, 숫자 사이는 반각 한 칸을 띄운다(resx: `Excel ファイル '{0}'`, `1 つ以上`, `{1} 行`). 인라인 코드 앞뒤도 같다. 문장 부호 앞뒤는 띄우지 않는다.
- 링크 글자가 일본어 글자로 시작하거나 끝나면 링크와 앞뒤 일본어 글자 사이를 띄우지 않는다(`初めての方は[クイック スタート](…)から`). 링크 글자가 영문, 숫자, 인라인 코드이면 띄운다.
- 가타카나 낱말이 이어지면 Microsoft 방식대로 사이를 반각 한 칸 띄운다(resx: ソース ジェネレーター, ログ ファイル, コンパイル エラー). 가타카나와 한자가 이어지면 붙인다(ヘッダー行, プリミティブ型).
- 장음 표기는 Microsoft 방식(ヘッダー, フォルダー, パラメーター, コンストラクター, サーバー). コンパイラ, ライブラリ, メモリ 는 장음 없이 적는다.
- 컬럼은 列, カラム 를 쓰지 않는다. Attribute 를 붙이는 서술어는 適用する, 付ける 를 쓰지 않는다.
- Excel 파일은 Excel ファイル. ブック 를 쓰지 않는다.
- 제목은 체언으로 끝낸다(レコードとテーブルの追加). 앵커에는 가나, 한자가 그대로 남는다.

### 简体中文

- 독자를 부르는 대명사는 되도록 쓰지 않고 请 ~ 으로 권한다(resx 와 같다). 꼭 필요하면 你 를 쓴다(Microsoft 간체 문체 지침).
- 문장 부호는 전각 ：，。（）、； 를 쓴다. 값을 감싼 괄호와 셀 주소 뒤의 헤더 이름 괄호는 반각으로 둔다: `单元格 {3} ('{4}')`, `(Column='{1}')`. 이름과 값의 작은따옴표는 반각 `'`. 본문에서 말을 인용할 때는 “ ” 를 쓴다.
- 한자와 영문, 숫자 사이는 반각 한 칸을 띄운다(resx: `Excel 文件 '{4}' 的工作表`, `第 {0} 行`, `{1} 个`). 인라인 코드 앞뒤도 같다. 전각 문장 부호 옆은 띄우지 않는다.
- Excel 파일은 Excel 文件. 工作簿 를 쓰지 않는다. 행은 行, 컬럼은 列.
- Attribute 를 붙이는 서술어는 使用, 用于.
- 하는 일을 가리키는 제목은 동사와 목적어 순서로 짧게 적는다(声明记录, 提取 CSV, 定义视图). 记录声明 같은 명사 꼴 제목을 쓰지 않는다. Microsoft Learn 간체 문서의 절차 제목이 이 꼴이다(创建应用, 运行应用). 대상이나 개념을 가리키는 제목은 명사구로 둔다(加载顺序, 日志).
- 도구, 프로그램, 명령을 실행하는 것은 运行(运行提取工具, 运行下面的命令). 검사나 단계가 수행되는 것은 执行(检查在加载时执行).

### 繁體中文

- 대만 용법으로 쓴다. 간체를 글자만 바꾸지 않는다. 자주 틀리는 낱말: 列(가로 행), 欄(세로 컬럼), 資料夾, 檔案, 型別, 資料表, 檢視, 參數, 引數, 字串, 程式碼, 專案, 建置, 載入, 物件, 預設, 工作表, 儲存格, 陣列, 執行階段, 組件, 套件, 主控台, 伺服器, 記憶體, 執行緒, 非同步.
- 독자를 부르는 대명사는 되도록 쓰지 않고 請 ~ 으로 권한다. 꼭 필요하면 您 을 쓴다(Microsoft Learn zh-tw 의 말투).
- 문장 부호는 전각 ：，。（）、； 를 쓰고 본문의 인용은 「 」 를 쓴다. 값의 작은따옴표와 값을 감싼 괄호는 간체와 같이 반각.
- 한자와 영문, 숫자 사이는 간체와 같이 반각 한 칸을 띄운다.
- Excel 파일은 Excel 檔案. 活頁簿 를 쓰지 않는다.
- 번체 문구 리소스(Messages.zh-Hant.resx, Diagnostics.zh-Hant.resx)가 있다. zh-TW 환경도 이 리소스의 문구를 낸다. 번체 문서의 출력 예에는 실제로 나오는 번체 문구를 싣는다.

## 쓰지 않는 낱말

기계 검사가 본문(코드 블록과 인라인 코드 밖)에서 찾는 낱말입니다. 한 칸에 여러 낱말을 적을 때는 쉼표로 나눕니다. 비고가 "예외:" 로 시작하면 그 뒤에 쉼표로 나눠 적은 낱말은 검사에서 뺍니다.

| 언어 | 쓰지 않는 낱말 | 대신 쓰는 낱말 | 비고 |
|---|---|---|---|
| en | Excel file, Excel files | workbook | 디스크의 파일 자체를 말할 때는 xlsx file |
| en | directory, directories | folder | |
| en | primary key | key | |
| en | subclass, subclasses | type derived from ~ | |
| en | delimiter | separator | |
| en | can not | cannot | |
| ja | カラム | 列 | |
| ja | ディレクトリ | フォルダー | |
| ja | サブクラス | ~ を継承した型 | |
| ja | ワークブック | Excel ファイル | |
| ja | 列挙型 | enum | |
| ja | マネージャー | StaticDataManager | 예외: パッケージ マネージャー |
| zh-Hans | 工作簿 | Excel 文件 | |
| zh-Hans | 枚举 | enum | |
| zh-Hans | 子类 | 继承 ~ 的类型 | |
| zh-Hans | 管理器 | StaticDataManager | 예외: 包管理器 |
| zh-Hant | 活頁簿 | Excel 檔案 | |
| zh-Hant | 列舉 | enum | |
| zh-Hant | 子類別 | 繼承 ~ 的型別 | |
| zh-Hant | 管理器 | StaticDataManager | |
| zh-Hant | 數據 | 資料 | 대만 용법이 아닌 낱말 |
| zh-Hant | 默認 | 預設 | 대만 용법이 아닌 낱말 |
| zh-Hant | 視圖 | 檢視 | 대만 용법이 아닌 낱말 |
| zh-Hant | 字符串 | 字串 | 대만 용법이 아닌 낱말 |
| zh-Hant | 內存 | 記憶體 | 대만 용법이 아닌 낱말 |
| zh-Hant | 線程 | 執行緒 | 대만 용법이 아닌 낱말 |
| zh-Hant | 異步 | 非同步 | 대만 용법이 아닌 낱말 |
| zh-Hant | 加載 | 載入 | 대만 용법이 아닌 낱말 |
| zh-Hant | 單元格 | 儲存格 | 대만 용법이 아닌 낱말 |
| zh-Hant | 文件夾 | 資料夾 | 대만 용법이 아닌 낱말 |
| zh-Hant | 數組 | 陣列 | 대만 용법이 아닌 낱말 |
| zh-Hant | 類型 | 型別 | 型別 로 통일한다 |
| zh-Hant | 服務器 | 伺服器 | 대만 용법이 아닌 낱말 |
