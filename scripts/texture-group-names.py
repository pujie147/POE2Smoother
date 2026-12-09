#!/usr/bin/env python3
"""art/particles 二级目录 → 繁體组名表(src/PsRules/Labels/texture-group-names.json)。

贴图没有官方逐文件名对照(客户端表只覆盖 metadata 类别),所以中文名只做到**二级组**这一层:
组 = art/particles/ 下路径的前两段(与 C# `TextureTaxonomy.GroupOf` 同定义,两处必须一致)。
每个词元都必须在 mine-zh-names.py 挖出的官方术语表里,才参与拼合;任何一个词元查不到,整组标
「自译·含未译词元」并把未译部分保留原文——绝不为贴图造词(「别自造用户可见的名字」,docs/zh-labels.md)。
行级一律显示磁盘原名。一级桶名是固定的 6 个,写死在 C#(见 TextureTaxonomy),不在本表。

拼名只看**末段**(二级组的辨识部分):`masters/ninjacop` 译 ninjacop、`totem` 译 totem,
父段由一级桶表达,不重复进名。

输入:
  --terms   mine-zh-names.py terms 产出的 terms.tsv(english<TAB>official_zh<TAB>…)
  --paths   pscli dump-paths --filter art/particles/ 的输出(全量路径,一行一条)
  --out     JSON 落地位置

用法:
  python3 -I scripts/texture-group-names.py --terms /tmp/zhmine/terms.tsv \
      --paths /tmp/particles.txt --out src/PsRules/Labels/texture-group-names.json
"""
import argparse, json, re, collections

MONSTER = re.compile(r"monster", re.I)
TOKEN = re.compile(r"[a-z]+|[0-9]+")
CJK = re.compile(r"[一-鿿]")

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--terms", required=True)
    ap.add_argument("--paths", required=True)
    ap.add_argument("--out", required=True)
    args = ap.parse_args()

    gloss = {}
    with open(args.terms, encoding="utf-8") as f:
        for line in f:
            parts = line.rstrip("\n").split("\t")
            if len(parts) >= 2 and parts[0] != "english":
                gloss[parts[0].strip().lower()] = parts[1].strip()

    # 组 = 前两段路径;计数按 .dds 非怪物非法线(与白名单候选同口径,法线后缀跳过)。
    def group_of(rest):
        segs = rest.split("/")[:-1]        # 去掉文件名
        return "/".join(segs[:2]) if segs else "(root)"
    normal = re.compile(r"(_n|_normal|_norm)\.dds$", re.I)

    files = collections.Counter()
    with open(args.paths, encoding="utf-8") as f:
        for line in f:
            p = line.strip()
            if not p.lower().endswith(".dds") or MONSTER.search(p) or normal.search(p):
                continue
            files[group_of(p[len("art/particles/"):])] += 1

    def lookup(token):
        # 精确优先(《charges=暴擊球》不能被词干劫持),再试复数词干;s/es 只在整段命中时接受。
        for cand in (token, token.removesuffix("es"), token.removesuffix("s")):
            if cand in gloss:
                return gloss[cand]
        return None

    def compose(seg):
        # 拼合约定同 shader 表:中文段直连、数字并入前段,未译词元保留原文并用空格隔开——
        # 「藥劑 effects」可读,「environmenteffects」是灾难。全段都译不出时返回空,运行时退回原名。
        segments, translated, untranslated = [], 0, 0
        for t in TOKEN.findall(seg):
            if t.isdigit():
                if segments:
                    segments[-1] += t
                else:
                    segments.append(t)
                continue
            hit = lookup(t)
            if hit:
                translated += 1
                if segments and not CJK.search(segments[-1][-1]):
                    segments.append(hit)
                elif segments:
                    segments[-1] += hit
                else:
                    segments.append(hit)
            else:
                untranslated += 1
                segments.append(t)
        if not translated:
            return "", "untranslated"
        return " ".join(segments), ("自译(词表)" if not untranslated else "自译·含未译词元")

    labels = {}
    for grp, n in files.items():
        if grp == "(root)":
            labels[grp] = {"zh": "根目录散图", "src": "新译", "files": n, "raw": "(root)"}
            continue
        leaf = grp.split("/")[-1]
        zh, src = compose(leaf)
        labels[grp] = {"zh": zh, "src": src, "files": n, "raw": leaf}

    doc = {"generatedFrom": "scripts/texture-group-names.py + terms from scripts/mine-zh-names.py",
           "note": "组键=art/particles/ 下前两段路径;zh 空=词表无覆盖,运行时显示 raw",
           "labels": dict(sorted(labels.items()))}
    with open(args.out, "w", encoding="utf-8") as f:
        json.dump(doc, f, ensure_ascii=False, indent=1)
        f.write("\n")
    src = collections.Counter(v["src"] for v in labels.values())
    print(f"groups: {len(labels)} ({', '.join(f'{k} {v}' for k, v in sorted(src.items()))})")
    for probe in ["masters/ninjacop", "environment_effects/tempest_league", "totem",
                  "lib/jav", "fxlib/tileables", "traps", "heralds"]:
        v = labels.get(probe)
        if v:
            print(f"   {probe:32} -> {(v['zh'] or v['raw'])!r} [{v['src']}]")

if __name__ == "__main__":
    main()
