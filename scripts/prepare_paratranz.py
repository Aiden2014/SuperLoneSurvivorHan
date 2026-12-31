"""从游戏运行时采集和旧版 CSV 生成 ParaTranz 新版本文件，仅读写本地。"""

import argparse
import base64
import csv
import hashlib
import re
from collections import Counter, defaultdict
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED


ROOT = Path(__file__).resolve().parents[1]
AUX = ("area", "extra", "item", "messenger", "noun", "option", "summary")
CONTROL = re.compile(r"[\x00-\x1f\x7f]")
DIALOGUE = re.compile(r"(?:^|:)(?:say |chrsay |reply |let speech=|choice |remark )", re.I)


def make_key(source):
    # 只处理第一列。第二列包括空格、脚本控制字符在内必须与游戏完全一致。
    prefix = CONTROL.sub(" ", source).strip()
    if not source:
        raise ValueError("空原文不能生成 Key")
    if len(source) <= 255 and prefix == source and source.lower() != "key":
        return source
    digest = hashlib.sha256(source.encode("utf-8")).hexdigest()[:16]
    return f"{prefix[:238]}_{digest}"


def read_capture(path):
    locations = {}
    with path.open(encoding="utf-8-sig") as f:
        for line in f:
            room, encoded = line.rstrip("\r\n").split("\t")
            source = base64.b64decode(encoded, validate=True).decode("utf-8")
            if source and not source.startswith("D:/Archive/Code/Tools/TELEPLAY 2 For Unity"):
                locations.setdefault(source, room)
    if not locations:
        raise ValueError("未读到游戏原文")
    return locations


def read_translations(*paths):
    translations = {}
    for path in paths:
        with path.open(encoding="utf-8-sig", newline="") as f:
            for _, source, text in csv.reader(f, strict=True):
                if source in translations and translations[source] != text:
                    raise ValueError(f"{path} 同一原文有不同译文：{source[:60]}")
                translations[source] = text
    return translations


def extra_sources(current, old):
    additions = defaultdict(dict)
    for source, room in current.items():
        for category, pattern in (
            ("area", r"(?:^|:)area \[([^\]]+)\]"),
            ("messenger", r"(?:^|:)chrsay ([^,\[]+),\["),
        ):
            for name in re.findall(pattern, source):
                additions[category].setdefault(name, room)
    # 物品名在主脚本中是标识符，显示名另走 item 表。
    for item in ("crumpled reminder", "e.stairs key", "cups of coffee"):
        if item in current:
            additions["item"][item] = current[item]

    def messages(scripts):
        for script in scripts:
            for msg in re.findall(r"add psycholog,\[([^\]]+)\]", script):
                yield re.sub(r"\s*\((?:sane|psycho) [+-]\d+\)", "", msg).strip()

    for msg in sorted(set(messages(current)) - set(messages(old))):
        if msg:
            additions["summary"][msg] = "psycholog"
    return additions


def reference_lookup(previous):
    # 用重叠的原文片段找校对参考。即便非常相似，也不写入上传表的译文列。
    def fragments(text):
        return {text[i:i + 16] for i in range(len(text) - 15)}

    index = defaultdict(list)
    sizes = {}
    for source, translation in previous.items():
        if not translation or source == translation:
            continue
        pieces = fragments(source)
        sizes[source] = len(pieces)
        for part in pieces:
            index[part].append(source)

    def lookup(source):
        pieces = fragments(source)
        hits = Counter(s for part in pieces for s in index.get(part, ()))
        score, match = max(((2 * count / (len(pieces) + sizes[s]), s)
                            for s, count in hits.items()), default=(0, ""))
        return (match, previous[match]) if score >= 0.45 else ("", "")

    return lookup


def write_csv(path, rows):
    with path.open("x", newline="", encoding="utf-8-sig") as f:
        csv.writer(f).writerows(rows)


def review_hint(name, source, items):
    if name != "strings.csv":
        return "显示文本候选"
    if source in items:
        return "物品标识，显示名见 item 表"
    if DIALOGUE.search(source):
        return "含对白或选项，保留新版指令"
    if ":" in source:
        return "脚本，核对是否有可见文字"
    if any(char in source for char in "|/?!") or source.endswith("."):
        return "独立文本候选"
    return "疑似内部标识，先核对用途"


def prepare(capture, resources, output):
    current = read_capture(capture)
    inputs = [resources / "strings.csv"]
    supplement = resources / "strings-paratranz-missing.csv"
    if supplement.exists():
        inputs.append(supplement)
    old = read_translations(*inputs)
    tables = {"strings.csv": (current, old)}
    additions = extra_sources(current, old)
    for category in AUX:
        name = f"strings-{category}.csv"
        prior = read_translations(resources / name)
        locations = dict.fromkeys(prior, "") | additions[category]
        tables[name] = locations, prior

    lookup = reference_lookup({s: t for s, t in old.items() if s not in current})
    pending = [["文件", "首次出现", "核对提示", "Key", "新版完整原文", "相似旧原文（仅参考）", "旧译文（仅参考）"]]
    files = {}
    stats = [["文件", "总数", "已沿用", "其中原译相同", "待核对", "长原文"]]
    for name, (locations, prior) in tables.items():
        rows = []
        keys = set()
        for source, room in locations.items():
            key = make_key(source)
            if key in keys or len(key) > 255:
                raise ValueError(f"{name} Key 冲突或过长：{key}")
            keys.add(key)
            text = prior.get(source, "")
            rows.append([key, source, text])
            if not text:
                reference = lookup(source) if name == "strings.csv" else ("", "")
                hint = review_hint(name, source, tables["strings-item.csv"][0])
                pending.append([name, room, hint, key, source, *reference])
        files[name] = rows
        filled = sum(bool(t) for _, s, t in rows)
        stats.append([name, len(rows), filled, sum(s == t for _, s, t in rows),
                      len(rows) - filled, sum(len(s) > 255 for s in locations)])

    output.mkdir(parents=True, exist_ok=False)
    upload = output / "upload"
    upload.mkdir()
    with ZipFile(output / "upload.zip", "x", ZIP_DEFLATED) as archive:
        for name, rows in files.items():
            write_csv(upload / name, rows)
            archive.write(upload / name, name)
    write_csv(output / "review.csv", pending)
    write_csv(output / "old-only.csv", [["本次未采集到的旧原文", "旧译文"]] +
              [[s, t] for s, t in old.items() if s not in current])
    write_csv(output / "counts.csv", stats)
    for row in stats:
        print(*row, sep="\t")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("capture", type=Path, help="每行是房间名、制表符、UTF-8 原文的 Base64")
    parser.add_argument("output", type=Path, help="新的输出目录，不覆盖已有版本")
    parser.add_argument("--resources", type=Path, default=ROOT / "resources",
                        help="旧版 CSV 所在目录")
    args = parser.parse_args()
    prepare(args.capture, args.resources, args.output)
