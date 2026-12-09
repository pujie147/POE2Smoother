#!/usr/bin/env python3
"""docs/shader-simplify.md §3 的逐文件名实测表 → src/PsRules/Labels/shader-names.json。

GUI 的 shader 白名单行需要「每个文件都有繁体中文名」,而名字权威来源就是这张人工核对过、
按 docs/zh-labels.md 惯例标注了对照来源的表(既有对照 / 新译 / 自译(词表) / 自译·含未译词元)。
游戏更新后重跑实测(见 docs §5)→ 重生成 §3 → 再跑本脚本即可,不手改 JSON。

用法: python3 scripts/shader-names.py [--doc docs/shader-simplify.md] [--out src/PsRules/Labels/shader-names.json]
"""
import argparse, json, os, re, sys

ROW = re.compile(r"^\|\s*(✅|◐[^|]*|✗[^|]*)\s*\|\s*`?([^`|]+?)`?\s*\|\s*([^|]+?)\s*\|\s*(\d+)\s*\|\s*([^|]+?)\s*\|\s*([^|]+?)\s*\|")

def main():
    here = os.path.dirname(os.path.abspath(__file__))
    root = os.path.dirname(here)
    ap = argparse.ArgumentParser()
    ap.add_argument("--doc", default=os.path.join(root, "docs", "shader-simplify.md"))
    ap.add_argument("--out", default=os.path.join(root, "src", "PsRules", "Labels", "shader-names.json"))
    args = ap.parse_args()

    labels = {}
    dupes = 0
    seen_roots = {}
    with open(args.doc, encoding="utf-8") as f:
        for line in f:
            m = ROW.match(line)
            if not m:
                continue
            status, name, group, copies, zh, source = m.groups()
            name = name.strip().lower()
            zh = zh.strip()
            source = source.strip()
            # 新译(本表) → 新译;自译(词表)/自译·含未译词元/既有对照原样保留(与文档用词一致)。
            source = {"新译(本表)": "新译", "自译(词表)": "自译(词表)",
                      "自译·含未译词元": "自译·含未译词元", "既有对照": "既有对照"}.get(source, source)
            if name in labels:
                # 同名行(多根合并)名字应当一致;不一致要人工看表,不静默覆盖。
                if labels[name]["zh"] != zh:
                    print(f"conflict: {name}: {labels[name]['zh']} vs {zh}", file=sys.stderr)
                    sys.exit(1)
                dupes += 1
                seen_roots[name] = seen_roots.get(name, "") + "+" + group
                continue
            labels[name] = {"zh": zh, "src": source, "root": group, "files": int(copies)}
            seen_roots[name] = group

    if len(labels) < 3500:
        print(f"only {len(labels)} names parsed — the table changed shape?", file=sys.stderr)
        sys.exit(1)

    out = {"generatedFrom": "docs/shader-simplify.md §3 (regenerate with scripts/shader-names.py)",
           "labels": dict(sorted(labels.items()))}
    with open(args.out, "w", encoding="utf-8") as f:
        json.dump(out, f, ensure_ascii=False, indent=1, sort_keys=True)
        f.write("\n")
    src_count = {}
    for v in labels.values():
        src_count[v["src"]] = src_count.get(v["src"], 0) + 1
    print(f"names: {len(labels)} (dup rows skipped: {dupes})")
    print("sources:", ", ".join(f"{k} {v}" for k, v in sorted(src_count.items())))

if __name__ == "__main__":
    main()
