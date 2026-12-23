#!/usr/bin/env python3
"""번역 문서의 링크 앵커를 한글 문서의 제목 대응에 맞춰 고친다.

번역 문서는 제목을 옮기므로 앵커(#...)가 달라진다. 번역 문서의 제목은 한글 문서와
개수와 순서가 같으므로, 한글 앵커가 가리키는 제목의 순번을 찾아 번역 문서의 같은
순번 제목으로 앵커를 다시 만든다. 한글 앵커가 그대로 남은 링크만 고친다.

사용법:
    python tools/i18n-check/fix_anchors.py             # 모든 언어
    python tools/i18n-check/fix_anchors.py --lang ja   # 일부 언어
"""
from __future__ import annotations

import argparse
import sys
from collections import Counter
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from check import LINK, SOURCE_LANG, TARGET_LANGS, parse, slugify, split_target, title_of  # noqa: E402
from check import FENCE  # noqa: E402


def ordered_anchors(doc) -> list[str]:
    seen: Counter[str] = Counter()
    result: list[str] = []
    for _, text, _ in doc.headings:
        slug = slugify(text)
        count = seen[slug]
        seen[slug] += 1
        result.append(slug if count == 0 else f"{slug}-{count}")
    return result


def replace_outside_code(text: str, replace) -> str:
    """check.py 의 parse 와 같은 줄만 본다: 코드 블록과 첫 줄의 원본 표시는 건너뛴다."""
    lines = text.split("\n")
    fence = None
    for index, line in enumerate(lines):
        match = FENCE.match(line)
        if fence is None and match:
            fence = match.group(2)
            continue
        if fence is not None:
            if match and match.group(2).startswith(fence) and not match.group(3).strip():
                fence = None
            continue
        if index == 0 and line.startswith("<!-- source:"):
            continue
        lines[index] = LINK.sub(replace, line)
    return "\n".join(lines)


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--lang", nargs="*", default=TARGET_LANGS)
    args = parser.parse_args()
    root = Path(__file__).resolve().parent.parent.parent
    source_root = root / "Docs" / SOURCE_LANG
    total = 0
    for lang in args.lang:
        lang_root = root / "Docs" / lang
        for path in sorted(lang_root.rglob("*.md")):
            rel = path.relative_to(lang_root)
            text = path.read_text(encoding="utf-8")
            changed = 0
            titles = 0
            source_links = iter(parse(source_root / rel).links) if (source_root / rel).exists() else iter(())
            # 번역 문서의 README.md 에는 한글 문서를 가리키는 안내 문단의 링크가 하나 더 있다
            notice = "../ko/README.md" if rel.as_posix() == "README.md" else None
            target_count = sum(1 for link in parse(path).links if link.target != notice)
            same_count = len(parse(source_root / rel).links) == target_count if (source_root / rel).exists() else False

            def replace(match):
                nonlocal changed, titles
                target = match.group(3)
                if target == notice:
                    return match.group(0)
                source_link = next(source_links, None) if same_count else None
                link_text = match.group(2)
                link_path, anchor = split_target(target)
                if "://" in link_path or match.group(1):
                    return match.group(0)
                source_target = (source_root / rel).parent / link_path if link_path else source_root / rel
                lang_target = path.parent / link_path if link_path else path
                if not source_target.exists() or not lang_target.exists():
                    return match.group(0)
                source_doc = parse(source_target)
                lang_doc = parse(lang_target)
                # 한글 문서가 대상 문서의 제목을 링크 글자로 쓴 곳은 번역 문서의 제목으로 맞춘다
                if source_link is not None and link_path and source_link.text.strip("`* ") == title_of(source_doc).strip("`* "):
                    expected = title_of(lang_doc)
                    if expected and link_text.strip("`* ") != expected.strip("`* "):
                        link_text = f"**{expected}**" if link_text.startswith("**") and link_text.endswith("**") else expected
                        titles += 1
                new_anchor = anchor
                if anchor:
                    source_anchors = ordered_anchors(source_doc)
                    lang_anchors = ordered_anchors(lang_doc)
                    if anchor not in lang_anchors and anchor in source_anchors and len(source_anchors) == len(lang_anchors):
                        new_anchor = lang_anchors[source_anchors.index(anchor)]
                        changed += 1
                suffix = f"#{new_anchor}" if anchor else ""
                return f"{match.group(1)}[{link_text}]({link_path}{suffix})"

            new_text = replace_outside_code(text, replace)
            if new_text != text:
                path.write_text(new_text, encoding="utf-8", newline="\n")
                print(f"Docs/{lang}/{rel.as_posix()}: 앵커 {changed}개, 링크 글자 {titles}개")
                total += changed + titles
    print(f"고친 곳 {total}개")
    return 0


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    sys.exit(main())
