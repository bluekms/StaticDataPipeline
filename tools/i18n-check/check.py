#!/usr/bin/env python3
"""Docs 의 번역 문서를 한글 문서(Docs/ko)와 견주어 보는 기계 검사.

사용법:
    python tools/i18n-check/check.py                 # 모든 언어
    python tools/i18n-check/check.py --lang en ja    # 일부 언어
    python tools/i18n-check/check.py --record        # 지금의 한글 문서를 번역의 기준으로 적어 둠

오류가 하나라도 있으면 종료 코드 1 을 반환한다. 경고만 있으면 0 이다.
검사 항목은 같은 폴더의 README.md 에 적혀 있다.
"""
from __future__ import annotations

import argparse
import hashlib
import html
import json
import re
import sys
import unicodedata
from collections import Counter
from dataclasses import dataclass, field
from pathlib import Path

SOURCE_LANG = "ko"
TARGET_LANGS = ["en", "ja", "zh-Hans", "zh-Hant"]

MS_LEARN_LOCALE = {
    "ko": "ko-kr",
    "en": "en-us",
    "ja": "ja-jp",
    "zh-Hans": "zh-cn",
    "zh-Hant": "zh-tw",
}

HANGUL = re.compile(r"[\u1100-\u11ff\u3130-\u318f\uac00-\ud7a3]")
KANA = re.compile(r"[\u3040-\u30ff]")
ARROWS = re.compile(r"[\u2190-\u21ff\u27f0-\u27ff\u2900-\u297f]")
SOURCES_FILE = "sources.json"
FENCE = re.compile(r"^(\s*)(`{3,}|~{3,})(.*)$")
HEADING = re.compile(r"^(#{1,6})\s+(.*?)\s*#*\s*$")
LIST_ITEM = re.compile(r"^\s*(?:[-*+]|\d+[.)])\s+")
TABLE_SEPARATOR = re.compile(r"^\s*\|?\s*:?-+:?\s*(\|\s*:?-+:?\s*)*\|?\s*$")
LINK = re.compile(r"(!?)\[((?:[^\[\]]|\[[^\[\]]*\])*)\]\(([^()\s]*(?:\([^()\s]*\)[^()\s]*)*)\)")
INLINE_CODE = re.compile(r"(`+)(.+?)\1")

# 한쪽 글자체에만 있는 글자. 섞여 들어간 것을 잡는 용도라 흔한 글자만 둔다.
SIMPLIFIED_ONLY = set("这们为个来时说对还发经过现东车长门问间开关头见观让认设计读词语调谁证试该请课资责输边达运进远连选适逻遗释钟铁银错键阅队际难顶项顺须预领题颜风验鱼鸟麦黄点齐龙复杂处备变体优传储创动务单卖厂压县号听员围图团坚块声够实宽层岁币师带帮广应库张归录态总战户报护择损据换数无旧显术机权条极构标样检档业乐汇汉没济满灵热爱状环确离种积称窗笔类红级线组细终结给统继续缓编网罗职联节范获虽视规览觉订记讲许识译误说贝购费赋赶转软载较辑执")
TRADITIONAL_ONLY = set("這們為個來時說對還發經過現東車長門問間開關頭見觀讓認設計讀詞語調誰證試該請課資責輸邊達運進遠連選適邏遺釋鐘鐵銀錯鍵閱隊際難頂項順須預領題顏風驗魚鳥麥黃點齊龍複雜處備變體優傳儲創動務單賣廠壓縣號聽員圍圖團堅塊聲夠實寬層歲幣師帶幫廣應庫張歸錄態總戰戶報護擇損據換數無舊顯術機權條極構標樣檢檔業樂匯漢沒濟滿靈熱愛狀環確離種積稱窗筆類紅級線組細終結給統繼續緩編網羅職聯節範獲雖視規覽覺訂記講許識譯誤說貝購費賦趕轉軟載較輯執")
COMMON = SIMPLIFIED_ONLY & TRADITIONAL_ONLY
SIMPLIFIED_ONLY -= COMMON
TRADITIONAL_ONLY -= COMMON


@dataclass
class CodeBlock:
    info: str
    lines: list[str]
    start: int


@dataclass
class Table:
    rows: int
    columns: int
    start: int


@dataclass
class Link:
    is_image: bool
    text: str
    target: str
    line: int


@dataclass
class Doc:
    path: Path
    raw: bytes
    lines: list[str] = field(default_factory=list)
    headings: list[tuple[int, str, int]] = field(default_factory=list)
    blocks: list[CodeBlock] = field(default_factory=list)
    tables: list[Table] = field(default_factory=list)
    links: list[Link] = field(default_factory=list)
    inline_code: list[str] = field(default_factory=list)
    list_items: int = 0
    prose: list[tuple[int, str]] = field(default_factory=list)
    marked: list[tuple[int, str]] = field(default_factory=list)


@dataclass
class Report:
    errors: list[str] = field(default_factory=list)
    warnings: list[str] = field(default_factory=list)

    def error(self, where: str, message: str) -> None:
        self.errors.append(f"{where}: {message}")

    def warn(self, where: str, message: str) -> None:
        self.warnings.append(f"{where}: {message}")


def split_table_row(line: str) -> list[str]:
    body = line.strip()
    if body.startswith("|"):
        body = body[1:]
    if body.endswith("|") and not body.endswith("\\|"):
        body = body[:-1]
    cells: list[str] = []
    current = []
    in_code = False
    index = 0
    while index < len(body):
        char = body[index]
        if char == "\\" and index + 1 < len(body) and body[index + 1] == "|":
            current.append("\\|")
            index += 2
            continue
        if char == "`":
            in_code = not in_code
        if char == "|" and not in_code:
            cells.append("".join(current))
            current = []
        else:
            current.append(char)
        index += 1
    cells.append("".join(current))
    return cells


def parse(path: Path) -> Doc:
    raw = path.read_bytes()
    doc = Doc(path=path, raw=raw)
    text = raw.decode("utf-8", errors="replace")
    doc.lines = text.split("\n")
    fence: str | None = None
    block: CodeBlock | None = None
    table: Table | None = None
    for number, line in enumerate(doc.lines, start=1):
        fence_match = FENCE.match(line)
        if fence is None and fence_match:
            fence = fence_match.group(2)
            block = CodeBlock(info=fence_match.group(3).strip(), lines=[], start=number)
            table = None
            continue
        if fence is not None:
            if fence_match and fence_match.group(2).startswith(fence) and not fence_match.group(3).strip():
                doc.blocks.append(block)
                fence = None
                block = None
            else:
                block.lines.append(line)
            continue

        stripped = line.strip()
        if stripped.startswith("|"):
            if table is None:
                table = Table(rows=0, columns=len(split_table_row(line)), start=number)
                doc.tables.append(table)
            if not TABLE_SEPARATOR.match(line):
                table.rows += 1
        else:
            table = None

        heading = HEADING.match(line)
        if heading:
            doc.headings.append((len(heading.group(1)), heading.group(2), number))
        if LIST_ITEM.match(line):
            doc.list_items += 1
        for match in LINK.finditer(line):
            doc.links.append(Link(bool(match.group(1)), match.group(2), match.group(3), number))
        for match in INLINE_CODE.finditer(line):
            doc.inline_code.append(match.group(2).strip())
        without_code = INLINE_CODE.sub(" ", line)
        without_targets = LINK.sub(lambda m: m.group(2), without_code)
        doc.prose.append((number, without_targets))
        doc.marked.append((number, INLINE_CODE.sub("`", line)))
    if fence is not None and block is not None:
        doc.blocks.append(block)
    return doc


def slugify(heading: str) -> str:
    text = INLINE_CODE.sub(lambda m: m.group(2), heading)
    text = LINK.sub(lambda m: m.group(2), text)
    text = text.replace("*", "").strip().lower()
    text = re.sub(r"[^\w\- ]", "", text)
    return text.replace(" ", "-")


def title_of(doc: Doc) -> str:
    for level, text, _ in doc.headings:
        if level == 1:
            return text
    return ""


def anchors_of(doc: Doc) -> set[str]:
    seen: Counter[str] = Counter()
    result: set[str] = set()
    for _, text, _ in doc.headings:
        slug = slugify(text)
        count = seen[slug]
        seen[slug] += 1
        result.add(slug if count == 0 else f"{slug}-{count}")
    return result


def blob_hash(path: Path) -> str:
    """git 이 이 파일에 붙이는 blob 해시. `git diff <해시> HEAD:<경로>` 로 그때와 지금을 견줄 수 있다."""
    data = path.read_bytes().replace(b"\r\n", b"\n")
    return hashlib.sha1(b"blob %d\0" % len(data) + data).hexdigest()


def load_sources(script_dir: Path) -> dict[str, dict[str, str]]:
    path = script_dir / SOURCES_FILE
    return json.loads(path.read_text(encoding="utf-8")) if path.exists() else {}


def record_sources(script_dir: Path, source_root: Path, source_files: list[str], langs: list[str]) -> None:
    sources = load_sources(script_dir)
    for lang in langs:
        sources[lang] = {rel: blob_hash(source_root / rel) for rel in source_files}
    text = json.dumps(sources, ensure_ascii=False, indent=2, sort_keys=True) + "\n"
    (script_dir / SOURCES_FILE).write_bytes(text.encode("utf-8"))


def load_forbidden(root: Path, report: Report) -> dict[str, list[tuple[str, str, list[str]]]]:
    """Docs/glossary.md 의 '쓰지 않는 낱말' 표를 읽는다: | 언어 | 쓰지 않는 낱말 | 대신 쓰는 낱말 | 비고 |"""
    glossary = root / "Docs" / "glossary.md"
    result: dict[str, list[tuple[str, str, list[str]]]] = {lang: [] for lang in TARGET_LANGS}
    if not glossary.exists():
        report.error("Docs/glossary.md", "단어집이 없습니다")
        return result
    in_section = False
    for line in glossary.read_text(encoding="utf-8").split("\n"):
        if line.startswith("## "):
            in_section = line.strip() == "## 쓰지 않는 낱말"
            continue
        if not in_section or not line.strip().startswith("|") or TABLE_SEPARATOR.match(line):
            continue
        cells = [cell.strip() for cell in split_table_row(line)]
        if len(cells) < 3 or cells[0] not in result:
            continue
        exceptions: list[str] = []
        if len(cells) > 3 and cells[3].startswith("예외:"):
            exceptions = [item.strip() for item in cells[3][len("예외:"):].split(",") if item.strip()]
        for word in cells[1].split(","):
            word = word.strip().strip("`")
            if word:
                result[cells[0]].append((word, cells[2], exceptions))
    return result


def check_glossary_terms(root: Path, report: Report) -> None:
    """낱말 표의 다섯 언어 칸이 모두 채워졌는지 본다."""
    glossary = root / "Docs" / "glossary.md"
    if not glossary.exists():
        return
    in_section = False
    for number, line in enumerate(glossary.read_text(encoding="utf-8").split("\n"), start=1):
        if line.startswith("## "):
            in_section = line.strip() == "## 낱말"
            continue
        if not in_section or not line.strip().startswith("|") or TABLE_SEPARATOR.match(line):
            continue
        cells = [cell.strip() for cell in split_table_row(line)]
        if cells and cells[0] == "한국어":
            continue
        if len(cells) < 5 or any(not cell for cell in cells[:5]):
            report.error(f"Docs/glossary.md:{number}", "다섯 언어 칸 가운데 빈 칸이 있습니다")


def load_allowlist(script_dir: Path) -> list[tuple[str, str, str]]:
    """allowlist.tsv: 언어<TAB>파일(Docs/<언어>/ 기준, * 는 전부)<TAB>허용할 글자열"""
    path = script_dir / "allowlist.tsv"
    entries: list[tuple[str, str, str]] = []
    if not path.exists():
        return entries
    for line in path.read_text(encoding="utf-8").split("\n"):
        if not line.strip() or line.startswith("#"):
            continue
        parts = line.split("\t")
        if len(parts) >= 3:
            entries.append((parts[0], parts[1], parts[2]))
    return entries


def strip_allowed(text: str, lang: str, rel: str, allowlist: list[tuple[str, str, str]]) -> str:
    for allowed_lang, allowed_file, allowed_text in allowlist:
        if allowed_lang in ("*", lang) and allowed_file in ("*", rel):
            text = text.replace(allowed_text, "")
    return text


def is_punctuation(char: str) -> bool:
    return unicodedata.category(char).startswith(("P", "S"))


def broken_bold(line: str) -> list[int]:
    """CommonMark 의 규칙으로 열리거나 닫히지 않는 ** 의 위치(1부터)를 돌려준다."""
    result: list[int] = []
    positions = [match.start() for match in re.finditer(r"(?<!\*)\*\*(?!\*)", line)]
    for order, index in enumerate(positions):
        before = line[index - 1] if index > 0 else " "
        after = line[index + 2] if index + 2 < len(line) else " "
        opening = order % 2 == 0
        if opening:
            if after.isspace() or (is_punctuation(after) and not (before.isspace() or is_punctuation(before))):
                result.append(index + 1)
        else:
            if before.isspace() or (is_punctuation(before) and not (after.isspace() or is_punctuation(after))):
                result.append(index + 1)
    return result


def split_target(target: str) -> tuple[str, str]:
    if "#" in target:
        path, anchor = target.split("#", 1)
        return path, anchor
    return target, ""


def normalize_external(target: str, lang: str) -> str:
    return target.replace(f"learn.microsoft.com/{MS_LEARN_LOCALE[lang]}/", "learn.microsoft.com/<locale>/")


def check_file_format(doc: Doc, where: str, report: Report) -> None:
    if doc.raw.startswith(b"\xef\xbb\xbf"):
        report.error(where, "BOM 이 있습니다")
    if b"\r\n" in doc.raw:
        report.error(where, "줄 끝이 CRLF 입니다")
    if doc.raw and not doc.raw.endswith(b"\n"):
        report.error(where, "파일 끝에 빈 줄이 없습니다")
    for number, line in enumerate(doc.lines, start=1):
        if line != line.rstrip():
            report.error(f"{where}:{number}", "줄 끝에 공백이 있습니다")


RESX_SUFFIX = {"ko": ".ko.resx", "en": ".resx", "ja": ".ja.resx", "zh-Hans": ".zh-Hans.resx", "zh-Hant": ".zh-Hant.resx"}
RESX_DATA = re.compile(r'<data name="([^"]+)"[^>]*>\s*<value>(.*?)</value>', re.S)


def load_resources(root: Path) -> dict[str, dict[str, list[re.Pattern]]]:
    """리소스 문구를 언어별로 읽어 '리소스 이름 -> 문구 줄의 정규식 목록' 으로 돌려준다."""
    result: dict[str, dict[str, list[re.Pattern]]] = {lang: {} for lang in RESX_SUFFIX}
    for folder in sorted(root.glob("*/Resources")):
        for lang, suffix in RESX_SUFFIX.items():
            path = folder / f"Messages{suffix}"
            if not path.exists():
                continue
            for name, value in RESX_DATA.findall(path.read_text(encoding="utf-8")):
                patterns: list[re.Pattern] = []
                for line in html.unescape(value).splitlines():
                    line = line.strip()
                    literal = re.sub(r"\{\d+[^}]*\}", "", line)
                    if len(literal.strip()) < 6:
                        continue
                    parts = re.split(r"\{\d+[^}]*\}", line)
                    patterns.append(re.compile(".+?".join(re.escape(part) for part in parts)))
                if patterns:
                    result[lang][f"{folder.parent.name}.{name}"] = patterns
    return result


def plain_text(doc: Doc) -> str:
    text = html.unescape("\n".join(doc.lines))
    return re.sub(r"</?b>", "", text).replace("\\|", "|")


def check_resources(
    lang: str,
    where: str,
    source: Doc,
    target: Doc,
    resources: dict[str, dict[str, list[re.Pattern]]],
    report: Report,
) -> None:
    """한글 문서가 인용한 리소스 문구는 번역 문서에도 그 언어의 리소스 문구 그대로 있어야 한다."""
    source_text = plain_text(source)
    target_text = plain_text(target)
    for name, patterns in resources[SOURCE_LANG].items():
        if not all(pattern.search(source_text) for pattern in patterns):
            continue
        translated = resources[lang].get(name)
        if not translated:
            continue
        if not all(pattern.search(target_text) for pattern in translated):
            report.error(where, f"한글 문서가 인용한 리소스 문구 {name} 이 이 언어의 리소스 문구 그대로 실려 있지 않습니다")


def check_pair(
    lang: str,
    rel: str,
    source: Doc,
    target: Doc,
    docs: dict[str, Doc],
    forbidden: list[tuple[str, str, list[str]]],
    allowlist: list[tuple[str, str, str]],
    recorded: str | None,
    report: Report,
) -> None:
    where = f"Docs/{lang}/{rel}"
    check_file_format(target, where, report)

    # 번역의 기준이 된 한글 문서
    if recorded is None:
        report.error(where, f"{SOURCES_FILE} 에 기준이 된 한글 문서가 적혀 있지 않습니다")
    elif recorded != blob_hash(source.path):
        report.warn(
            where,
            f"한글 문서가 번역한 뒤에 바뀌었습니다. 바뀐 구간을 다시 옮겨야 합니다 "
            f"(git diff {recorded[:10]} HEAD:Docs/ko/{rel})")

    # 제목
    source_levels = [level for level, _, _ in source.headings]
    target_levels = [level for level, _, _ in target.headings]
    if source_levels != target_levels:
        report.error(where, f"제목의 개수나 단계가 다릅니다 (ko {len(source_levels)}개, {lang} {len(target_levels)}개)")

    # 코드 블록
    if len(source.blocks) != len(target.blocks):
        report.error(where, f"코드 블록 개수가 다릅니다 (ko {len(source.blocks)}, {lang} {len(target.blocks)})")
    for source_block, target_block in zip(source.blocks, target.blocks):
        at = f"{where}:{target_block.start}"
        if source_block.info != target_block.info:
            report.error(at, f"코드 블록의 언어 표시가 다릅니다 ('{source_block.info}' / '{target_block.info}')")
        source_text = "\n".join(source_block.lines)
        target_text = "\n".join(target_block.lines)
        if not HANGUL.search(source_text):
            if source_text != target_text:
                report.error(at, f"한글이 없는 코드 블록인데 한글 문서(ko:{source_block.start})와 내용이 다릅니다")
        elif len(source_block.lines) != len(target_block.lines):
            report.warn(at, f"코드 블록의 줄 수가 다릅니다 (ko:{source_block.start} {len(source_block.lines)}줄, {len(target_block.lines)}줄)")

    # 표
    source_shapes = [(table.rows, table.columns) for table in source.tables]
    target_shapes = [(table.rows, table.columns) for table in target.tables]
    if len(source_shapes) != len(target_shapes):
        report.error(where, f"표 개수가 다릅니다 (ko {len(source_shapes)}, {lang} {len(target_shapes)})")
    for source_table, target_table in zip(source.tables, target.tables):
        if (source_table.rows, source_table.columns) != (target_table.rows, target_table.columns):
            report.error(
                f"{where}:{target_table.start}",
                f"표의 모양이 다릅니다 (ko:{source_table.start} {source_table.rows}행 {source_table.columns}칸, "
                f"{target_table.rows}행 {target_table.columns}칸)")

    # 목록
    if source.list_items != target.list_items:
        report.error(where, f"목록 항목 수가 다릅니다 (ko {source.list_items}, {lang} {target.list_items})")

    # 링크와 그림. 번역 문서의 README 에는 한글 문서를 가리키는 안내 문단이 하나 더 있다
    if rel == "README.md":
        for index, link in enumerate(target.links):
            if link.target == "../ko/README.md":
                del target.links[index]
                break
        else:
            report.error(where, "한글 문서(../ko/README.md)를 가리키는 AI 번역 안내 문단이 없습니다")
    if len(source.links) != len(target.links):
        report.error(where, f"링크와 그림의 개수가 다릅니다 (ko {len(source.links)}, {lang} {len(target.links)})")
    source_paths = Counter(normalize_external(split_target(link.target)[0], SOURCE_LANG) for link in source.links)
    target_paths = Counter(normalize_external(split_target(link.target)[0], lang) for link in target.links)
    for path, count in (source_paths - target_paths).items():
        report.error(where, f"한글 문서에 있는 링크 대상이 {count}번 모자랍니다: {path or '(문서 안 앵커)'}")
    for path, count in (target_paths - source_paths).items():
        report.error(where, f"한글 문서에 없는 링크 대상이 {count}번 더 있습니다: {path or '(문서 안 앵커)'}")

    for link in target.links:
        at = f"{where}:{link.line}"
        path, anchor = split_target(link.target)
        if re.match(r"^[a-z]+://", path):
            if "learn.microsoft.com/" in path and f"learn.microsoft.com/{MS_LEARN_LOCALE[lang]}/" not in path:
                report.error(at, f"Microsoft Learn 링크의 언어가 {MS_LEARN_LOCALE[lang]} 이 아닙니다: {path}")
            continue
        if path:
            resolved = (target.path.parent / path).resolve()
            if not resolved.exists():
                # 5장 이후 문서처럼 한글 문서에서도 아직 없는 대상은 경고로만 알린다
                source_resolved = (source.path.parent / path).resolve()
                if source_resolved.exists():
                    report.error(at, f"링크 대상 파일이 없습니다: {link.target}")
                else:
                    report.warn(at, f"한글 문서에도 아직 없는 링크 대상입니다: {link.target}")
                continue
            target_doc_key = str(resolved)
        else:
            target_doc_key = str(target.path.resolve())
        if anchor and target_doc_key in docs:
            if anchor not in anchors_of(docs[target_doc_key]):
                report.error(at, f"앵커 '#{anchor}' 에 맞는 제목이 대상 문서에 없습니다: {link.target}")

    # 한글 문서에서 대상 문서의 제목을 링크 글자로 쓴 곳은 번역 문서에서도 대상 문서의 제목과 같아야 한다
    if len(source.links) == len(target.links):
        for source_link, target_link in zip(source.links, target.links):
            path, _ = split_target(target_link.target)
            if source_link.is_image or not path or re.match(r"^[a-z]+://", path):
                continue
            source_file = (source.path.parent / path).resolve()
            target_key = str((target.path.parent / path).resolve())
            if not source_file.exists() or target_key not in docs:
                continue
            if source_link.text.strip("`* ") != title_of(parse(source_file)).strip("`* "):
                continue
            expected = title_of(docs[target_key])
            if target_link.text.strip("`* ") != expected.strip("`* "):
                report.error(
                    f"{where}:{target_link.line}",
                    f"링크 글자 '{target_link.text}' 가 대상 문서의 제목 '{expected}' 와 다릅니다")

    # 인라인 코드
    source_code = Counter(code for code in source.inline_code if not HANGUL.search(code))
    target_code = Counter(code for code in target.inline_code if not HANGUL.search(code))
    for code, count in (source_code - target_code).items():
        report.warn(where, f"한글 문서의 인라인 코드가 {count}번 모자랍니다: `{code}`")
    # 한글이 든 인라인 코드(`<버전>`, 문구)는 옮겨 적으므로 그 개수만큼은 새 인라인 코드가 생긴다
    translated = sum(1 for code in source.inline_code if HANGUL.search(code))
    extra = target_code - source_code
    if sum(extra.values()) > translated:
        for code, count in extra.items():
            report.warn(where, f"한글 문서에 없는 인라인 코드가 {count}번 더 있습니다: `{code}`")

    # 글자
    for number, line in enumerate(target.lines, start=1):
        at = f"{where}:{number}"
        remaining = strip_allowed(line, lang, rel, allowlist)
        hangul = HANGUL.findall(remaining)
        if hangul:
            report.error(at, f"한글이 남아 있습니다: {''.join(hangul)[:30]}")
        if lang != "ja" and KANA.search(remaining):
            report.error(at, "가나 글자가 있습니다")
        if lang == "zh-Hans":
            mixed = sorted(set(remaining) & TRADITIONAL_ONLY)
            if mixed:
                report.error(at, f"번체 글자가 섞여 있습니다: {''.join(mixed)}")
        if lang == "zh-Hant":
            mixed = sorted(set(remaining) & SIMPLIFIED_ONLY)
            if mixed:
                report.error(at, f"간체 글자가 섞여 있습니다: {''.join(mixed)}")

    # 인라인 코드를 문장 부호 하나로 바꿔 놓고 ** 가 열리고 닫히는지 본다
    for number, line in target.marked:
        if broken_bold(line):
            report.error(f"{where}:{number}", "굵은 글씨가 열리거나 닫히지 않습니다. 문장 부호, 인라인 코드, 링크 바로 옆의 ** 를 확인하세요")

    for number, line in target.prose:
        at = f"{where}:{number}"
        if ARROWS.search(line):
            report.error(at, "화살표 문자가 있습니다")
        for word, instead, exceptions in forbidden:
            searched = line
            for exception in exceptions:
                searched = searched.replace(exception, " ")
            if lang == "en":
                found = re.search(rf"(?<![A-Za-z]){re.escape(word)}(?![A-Za-z])", searched, flags=re.IGNORECASE)
            else:
                found = word in searched
            if found:
                report.error(at, f"단어집에서 쓰지 않기로 한 낱말입니다: '{word}' (대신 '{instead}')")


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--root", default=None, help="저장소 루트 (기본값: 이 스크립트의 두 단계 위)")
    parser.add_argument("--lang", nargs="*", default=TARGET_LANGS, help="검사할 언어")
    parser.add_argument("--record", action="store_true", help="지금의 한글 문서를 검사할 언어의 번역 기준으로 적어 둔다")
    args = parser.parse_args()

    script_dir = Path(__file__).resolve().parent
    root = Path(args.root).resolve() if args.root else script_dir.parent.parent
    docs_root = root / "Docs"
    report = Report()
    forbidden = load_forbidden(root, report)
    check_glossary_terms(root, report)
    allowlist = load_allowlist(script_dir)
    resources = load_resources(root)

    source_root = docs_root / SOURCE_LANG
    source_files = sorted(str(path.relative_to(source_root)).replace("\\", "/") for path in source_root.rglob("*.md"))
    source_images = sorted(
        str(path.relative_to(source_root)).replace("\\", "/")
        for path in source_root.rglob("*")
        if path.is_file() and path.suffix.lower() in (".svg", ".png", ".jpg", ".gif"))

    if args.record:
        record_sources(script_dir, source_root, source_files, args.lang)
    sources = load_sources(script_dir)

    checked = 0
    for lang in args.lang:
        lang_root = docs_root / lang
        if not lang_root.is_dir():
            report.error(f"Docs/{lang}", "폴더가 없습니다")
            continue
        target_files = sorted(str(path.relative_to(lang_root)).replace("\\", "/") for path in lang_root.rglob("*.md"))
        for rel in sorted(set(source_files) - set(target_files)):
            report.error(f"Docs/{lang}/{rel}", "한글 문서에 있는 파일이 없습니다")
        for rel in sorted(set(target_files) - set(source_files)):
            report.error(f"Docs/{lang}/{rel}", "한글 문서에 없는 파일입니다")
        for rel in source_images:
            image = lang_root / rel
            if not image.exists():
                report.error(f"Docs/{lang}/{rel}", "한글 문서에 있는 그림이 없습니다")
            elif image.suffix.lower() == ".svg":
                text = image.read_text(encoding="utf-8", errors="replace")
                if HANGUL.search(text):
                    report.error(f"Docs/{lang}/{rel}", "그림에 한글이 남아 있습니다")
                if b"\r\n" in image.read_bytes():
                    report.error(f"Docs/{lang}/{rel}", "줄 끝이 CRLF 입니다")

        pairs = [rel for rel in source_files if rel in target_files]
        target_docs = {str((lang_root / rel).resolve()): parse(lang_root / rel) for rel in pairs}
        for rel in pairs:
            source = parse(source_root / rel)
            target = target_docs[str((lang_root / rel).resolve())]
            check_pair(lang, rel, source, target, target_docs, forbidden[lang], allowlist, sources.get(lang, {}).get(rel), report)
            check_resources(lang, f"Docs/{lang}/{rel}", source, target, resources, report)
            checked += 1

    for message in report.warnings:
        print(f"경고  {message}")
    for message in report.errors:
        print(f"오류  {message}")
    print(f"검사한 문서 {checked}개, 오류 {len(report.errors)}개, 경고 {len(report.warnings)}개")
    return 1 if report.errors else 0


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    sys.exit(main())
