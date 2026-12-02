# 깨진 Excel 파일 — 추출 단계 실수 시나리오의 입력

정상 Excel 파일(`Science/Excel`)의 시트 하나를 한 가지 방식으로 망가뜨린 파일들이다.
틀린 자리는 노란 셀에 굵은 진홍 글씨로 표시했고, 그 셀의 메모에 설명과 전후 값을 적었다.
제목 줄이 있는 시트는 제목 오른쪽에, A1 에서 시작하는 시트는 헤더 행의 레코드 밖 컬럼에 `[깨진 예] 이름: 설명` 을 적었다.
컬럼이 지워지거나 밀려 바뀐 셀이 많은 경우는 셀을 칠하지 않고 이 설명만 있다.

폴더는 `<Excel 파일>/<시트>/` 로 나뉘어 정상 Excel 파일과 그 안의 시트 구조를 그대로 따르고, 파일 이름이 사례 이름이다.
예를 들어 `Science/Elements/ElementsSheetRenamed.xlsx` 는 `Science/Excel/Science.xlsx` 의 Elements 시트를 망가뜨린 것이다.
테스트는 `ScenarioWorkspace.UseBroken("<Excel 파일>/<시트>/<사례>")` 로 작업 폴더의 정상 Excel 파일을 그 파일로 덮어쓴 뒤 추출기를 돌린다.
정상 Excel 파일이 바뀌면 여기의 파일들도 같이 고쳐야 한다. Excel 로 열어 고치되 노란 표시와 메모는 유지한다.

| 파일 | 설명 | 추출기가 말해야 하는 것 |
|---|---|---|
| `Science/Elements/ElementsSheetRenamed.xlsx` | 시트 이름을 Element(단수)로 바꿨다. 레코드가 가리키는 시트 이름과 같아야 한다. | `Sheet 'Elements' not found in workbook 'Science'. Sheets in the workbook: Element` |
| `Science/Elements/ElementOxidationAboveMax.xlsx` | 산소의 흔한 산화수를 최대 산화수(2)보다 큰 3 으로 적었다. 흔한 산화수는 최대 산화수 이하여야 한다. | `' in column 'CommonOxidation' (cell J5) must be less than or equal to value '` / `' in column 'MaxOxidation' (cell L5)` |
| `Science/Elements/ElementOxidationBelowMin.xlsx` | 탄소의 흔한 산화수를 최소 산화수(-4)보다 작은 -5 로 적었다. 흔한 산화수는 최소 산화수 이상이어야 한다. | `' in column 'CommonOxidation' (cell J4) must be greater than or equal to value '` / `' in column 'MinOxidation' (cell K4)` |
| `Science/Elements/ElementBoilingBelowMelting.xlsx` | 철의 끓는점 3134 의 첫 자리를 잘못 눌러 1134 로 적었다. 녹는점(1811)보다 낮다. 끓는점은 녹는점보다 높아야 한다. | `Value '1134' in column 'BoilingPointK' (cell H6) must be greater than value '1811' in column 'MeltingPointK' (cell G6)` |
| `Science/Elements/ElementIsotopeRangeReversed.xlsx` | 금의 가장 무거운 동위원소 질량수 210 에서 0 을 빠뜨려 21 로 적었다. 가장 가벼운 것(168)보다 작다. | `Value '21' in column 'Isotopes.Heaviest' (cell P7) must be greater than or equal to value '168' in column 'Isotopes.Lightest' (cell O7)` |
