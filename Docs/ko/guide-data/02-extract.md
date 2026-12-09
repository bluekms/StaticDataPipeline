# 추출해서 데이터 확인

시트를 고친 뒤 올리기 전에 자기 PC 에서 추출기를 실행해 데이터를 확인하는 방법을 설명합니다. 추출기는 CSV 를 만들면서 헤더와 셀 값을 검사하므로, 실행해 보면 잘못 적은 곳을 바로 알 수 있습니다.

```mermaid
flowchart LR
    Edit["시트 수정"] --> Run["추출기 실행"]
    Run -->|성공| Push["데이터 올리기"]
    Run -->|오류| Edit
```

## 준비할 것

|필요한 것|설명|
|-|-|
|추출기 `ExcelColumnExtractor.exe`|실행 파일 하나입니다. .NET 을 설치하지 않아도 실행됩니다. 받는 방법은 [설치](../reference/installation.md) 에서 설명합니다|
|레코드 폴더|코드 작업자가 레코드를 선언한 `.cs` 파일이 있는 폴더입니다. 코드 저장소를 최신화해 둡니다|
|Excel 폴더|확인할 `.xlsx` 파일이 있는 폴더입니다|

## 실행

레코드 폴더, Excel 폴더, CSV 를 내보낼 폴더를 지정합니다.

```bash
./ExcelColumnExtractor.exe --record-path ./Records --excel-path ./Excels --output-path ./csv
```

헤더가 `A1` 이 아닌 셀에서 시작하는 프로젝트라면 스키마에서 정한 셀을 `--start-cell` 로 지정합니다.

```bash
./ExcelColumnExtractor.exe --record-path ./Records --excel-path ./Excels --output-path ./csv --start-cell B3
```

- **Excel 파일을 열어 둔 채로 실행해도 됩니다.** 다만 저장한 내용만 읽습니다. 고친 뒤에는 저장하고 실행합니다.
- 매번 같은 명령을 쓰므로 `.bat` 파일로 만들어 두면 더블 클릭으로 실행할 수 있습니다.

```bat
@echo off
ExcelColumnExtractor.exe --record-path .\Records --excel-path .\Excels --output-path .\csv
pause
```

## 성공했을 때

마지막 줄에 완료 문구가 나옵니다.

```
2026-12-08 17:53:25 [Information] 추출 완료 (1061ms)
```

출력 폴더에는 시트마다 `{파일}.{시트}.csv` 가 만들어집니다. 열어 보면 프로그램이 사용하는 컬럼만 들어 있습니다.

```
Id,Name,Price,Category
1,Potion,100,Consumable
2,Sword,5000,Weapon
3,Shield,4000,Armor
```

## 오류 읽는 법

오류는 어느 Excel 파일의 어느 시트인지로 시작합니다. 셀 값이 문제이면 셀 주소와 헤더 이름을 함께 알려 줍니다.

```
[Error] 'GameItems' Excel 파일의 'Items' 시트 (레코드 ItemRecord): 셀 D3('Price')의 '2000000' 값은 '0'에서 '1000000' 사이여야 합니다.
[Error] 추출하지 못했습니다. 오류가 난 레코드 1개. CSV 파일은 쓰지 않았습니다.
```

이 오류는 `GameItems.xlsx` 의 `Items` 시트에서 셀 D3 의 값이 범위를 벗어났다는 뜻입니다. 셀 D3 을 고치고 저장한 뒤 다시 실행합니다.

오류가 하나라도 있으면 CSV 는 하나도 만들어지지 않습니다. 오류를 고치고 다시 실행했을 때 다른 오류가 나올 수 있으니 완료 문구가 나올 때까지 되풀이합니다.

오류 문구는 PC 의 표시 언어를 따릅니다. 한국어, 영어, 일본어, 중국어(간체, 번체)로 나오고 그 밖의 언어에서는 영문으로 나옵니다. 이 문서의 예는 한글입니다. 언어를 고정하는 방법은 [설치](../reference/installation.md#도구가-내는-문구의-언어) 에서 설명합니다.

### 자주 보는 오류

|오류|원인|고치는 방법|
|-|-|-|
|`시트에 'Price' 헤더가 없습니다.`|프로그램이 사용하는 컬럼이 시트에 없거나 헤더 이름이 다릅니다|헤더 이름을 스키마에서 정한 이름으로 고칩니다. 오류 아래에 시트의 헤더와 레코드의 헤더가 나란히 나오니 비교합니다|
|`헤더 대소문자가 다릅니다. 레코드 헤더: 'Price', 시트 헤더: 'price'`|헤더의 대소문자가 다릅니다|레코드 헤더와 같게 고칩니다|
|`셀 E3('Category')의 'weapon' 값은 enum 'ItemCategory'의 멤버여야 합니다.`|enum 컬럼에 목록에 없는 이름을 적었습니다. 대소문자가 다른 경우가 많습니다|스키마에서 정한 이름으로 고칩니다|
|`셀 D3('Price')의 '오천' 값을 int 타입으로 읽을 수 없습니다.`|숫자 컬럼에 숫자가 아닌 값을 적었습니다|숫자로 고칩니다|
|`셀 D3('Price')의 '2000000' 값은 '0'에서 '1000000' 사이여야 합니다.`|값이 스키마에서 정한 범위를 벗어났습니다|범위 안의 값으로 고칩니다. 범위가 바뀌어야 한다면 코드 작업자에게 알립니다|
|`'Id' 키 컬럼의 '1' 값이 2행과 3행에 중복되어 있습니다.`|행마다 달라야 하는 컬럼에 같은 값이 두 번 있습니다|한쪽 값을 고칩니다|
|`'GameItems' Excel 파일에 'Items' 시트가 없습니다. Excel 파일에 있는 시트: Item`|시트 이름이 스키마에서 정한 이름과 다릅니다|시트 이름을 고칩니다|

헤더가 없다는 오류는 다음처럼 나옵니다. 시트 헤더가 비어 있다면 헤더가 시작하는 셀이 맞는지 확인합니다.

```
[Error] 'GameItems' Excel 파일의 'Items' 시트 (레코드 ItemRecord): 시트에 'Price' 헤더가 없습니다.
헤더 행의 시작 셀: A1
시트 헤더: { Id, Name, Memo, Cost, Category, Tags }
레코드 헤더: { Id, Name, Price, Category, Tags }
```

### 레코드 쪽의 오류

오류가 시트가 아니라 레코드 선언을 가리키는 경우가 있습니다. 이때는 시트에서 고칠 것이 없으므로 오류 문구를 코드 작업자에게 전달합니다.

## 추출기가 검사하지 않는 것

**다른 시트의 값을 가리키는 컬럼은 추출기가 검사하지 않습니다.** 퀘스트의 보상 아이템 ID 가 아이템 시트에 실제로 있는지 같은 검사입니다. 추출기는 시트를 하나씩 읽기 때문에 다른 시트의 값을 알지 못합니다.

이 검사는 데이터를 로드할 때 합니다. 추출이 성공했는데 올린 뒤에 이런 오류가 나왔다면 가리키는 쪽과 가리켜지는 쪽 시트의 값을 함께 확인합니다. 오류는 추출기와 같은 모양으로 어느 시트의 어느 값인지 알려 줍니다.

```
'Excel' Excel 파일의 'Teacher' 시트: 'TeacherRecord.SchoolName'의 'Nowhere University' 값이 'SchoolTable.Name'에 없습니다.
```

## 다음에 읽을 것

- 추출기의 모든 옵션은 [`ExcelColumnExtractor`](../reference/tools/ExcelColumnExtractor.md) 에서 설명합니다.
- 추출과 로드에서 하는 검사의 전체 목록은 [유효성 검사](../reference/validation.md) 에서 설명합니다.
- 헤더가 긴 시트는 [표준 헤더 생성과 사용](../guide-code/02-standard-header.md) 을 읽습니다.

---

[목차](../README.md)
