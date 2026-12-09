# 更新日志 / Changelog

发布说明的事实来源。版本号来自 git tag:推 `v1.1` → CI 构建并把下面对应小节作为 Release 正文发布。
本节格式被 `.github/workflows/release.yml` 解析,**小节名必须与 tag 完全一致**(`## v1.1`,不是 `## [1.1]`)。

This file is the source of truth for release notes. Pushing a `vX.Y.Z` tag makes CI build the AppImage
and publish the matching section below as the release body — keep the heading exactly equal to the tag.

## v1.5 – 2026-11-20

### 新增 / Added

- **贴图白名单勾选(两级:用途大类 → 目录,默认折叠)** —— 「shader 白名单」的同一套机制搬到贴图:
  勾上「贴图同分辨率」后列出本机 `art/particles/` 下每张可重压缩的 BC7 `.dds`(怪物/法线/图集外不列),
  **按两级折叠**:一级 6 个用途桶(技能与战斗 / 环境与地面 / 大师特效 / 联盟与升华 / 共享资源库 / 根目录散图),
  二级是目录(大目录如 environment_effects、masters 拆到第二层,同桶内 <8 文件的碎目录并进「其他小目录」)。
  **同分辨率与降分辨率共用一份剔除名单**(二者是同一 codec 的互斥分支,「取消 = 这张图别碰」不代表
  「只许另一半碰」);命中集随模式变(平滑 alpha 同分辨率拒、降分辨率转 BC3),故**按模式缓存扫描结果**、
  切模式即取缓存或重扫,不为另一模式重跑。扫描走**低成本 `DdsCodec.TryProbe`**——只解 mip0 判 alpha、
  用算术推结果字节数,与真 `TryCompress` 的接受/拒绝和精确尺寸逐 fixture 对齐(测试钉死),否则 1 万张
  贴图全跑 BC7 解码 + BC1/BC3 编码太慢。桶名/组名:一级桶名是既定 6 个(与类别列表同风格),二级组名
  只在官方术语表(`scripts/mine-zh-names.py` 挖的 334 对)**全译末段词元**时显示繁体,否则显示磁盘原目录名
  ——贴图目录名不是游戏术语,官方表只覆盖 19% 词元,硬拼会造出 `ninjacop/bleednova` 的假名(「别自造用户
  可见的名字」),故行级一律磁盘原名。取消勾选的贴图两模式都完全不处理(不压缩、不回退置空);剔除随
  设置/档案持久化,计划门不等 GUI。CLI 等价 `--texture-exclude`;`plan` 的 `whitelist` 计数现含贴图剔除。
  核心 529 项(+12:probe↔codec 一致性、taxonomy 分桶、贴图剔除集成含已应用客户端扫描),GUI 无头新增
  贴图白名单门控用例(出现/折叠/两级/长尾合并/三态/搜索/落盘/主框联动),test-all 双门槛加 `--texture-exclude`
  冒烟,gui-shot 两级展开出图核对(确认嵌套 Expander + VirtualizingStackPanel 真画得出行、未塌成 0)。
  *The shader whitelist's mechanism, ported to textures: ticking「贴图同分辨率」lists every compressible BC7
  `.dds` under `art/particles/` (monsters/normals/out-of-root skipped) in a **two-level fold** — six purpose
  buckets (skills & combat / environment & ground / masters / leagues & ascendancy / shared library / root
  loose) over per-directory groups (big directories split to a second level, sub-8-file dirs merged per bucket).
  **One exclusion list is shared by same-res and downscale** (exclusive branches of one codec), but the accepted
  set is mode-dependent, so scans are **cached per mode** and switching modes reseeds or rescans without redoing
  the other. The scan uses a low-cost `DdsCodec.TryProbe` (decodes only mip0, computes output size
  arithmetically) whose accept/reject and exact byte count are pinned equal to the real `TryCompress` — running
  full BC7 decode + BC1/BC3 encode on ~10k textures would be far too slow. Bucket names are the six fixed labels;
  a directory shows a 繁體 name only when the official glossary fully covers its leaf tokens, otherwise the raw
  disk name (texture dirs aren't game terms — the glossary covers only ~19% of their tokens, and forcing it
  would invent names for `ninjacop`/`bleednova`). Unticked textures stay completely untouched in both modes;
  removals persist with settings/profiles and gate the plan without a scan. CLI: `--texture-exclude`. Core 529
  (+12), new GUI headless cases and a `--texture-exclude` smoke gate in both release scripts.*
- **shader 白名单勾选(可折叠,默认折叠;分组 + 逐行繁体名)** —— 特效页勾上「shader 精简」后
  下方列出逐图白名单:后台对**本机客户端**现算结构谓词,**能被精简的文件全部列入、一个不漏**,
  按用途分桶(外观特效MTX/技能特效/通用著色图/环境特效/联赛地形/环境材质/其他),桶带三态总勾选、
  桶内按路径排序使同目录相邻,目录归属以灰色组键注在每行上——曾试过「桶→目录」两级,拿真实分布
  一算:MTX 的 200 张散在 114 个目录、spells 的 91 张散在 68 个,长尾合并后二级只剩 6 个具名组,
  树深一层换来的开关接近于零,遂拍平(贴图侧目录集中度高,仍保留两级)。搜索命中自动摊开桶,
  目录键本身也可检索。
  每行的繁体中文名逐字取自 `docs/shader-simplify.md` §3 实测表(3,787 名,新嵌入资源
  `PsRules/Labels/shader-names.json`,重生成脚本 `scripts/shader-names.py`):**既有对照/新译/**
  **自译(词表)/自译·含未译词元** 四种来源照抄表的标注并进悬停提示,查无此名退回磁盘原名——
  自译绝不冒充官方(表外名宁可不译)。列表带搜索框与「全部勾回/全部取消/重新扫描」。
  **默认全部勾上 = 与上一提交的行为完全一致**;取消勾选的那张图这次**完全不处理**——既不精简,
  也刻意**不**落回「谓词拒绝→回退置空」那条路(它是玩家显式保留的图)。列表默认折叠,展开后
  全长铺开随整页滚动(数百行,不给小滚动条)。剔除路径随设置与档案持久化,计划门不等 GUI 扫描:
  旧存档载入后第一次应用即生效;全部勾回即清空为「不限定」;客户端已应用时扫描改读**应用前的
  备份 index**——否则已精简的图会在 live index 里被谓词判成「不再变小」而拒绝,白名单会静默变空。
  CLI 等价 `--shader-exclude <路径,路径>`;`plan` 的 ignored 行下新增 `whitelist` 计数(JSON 只增不改)。
  核心 531 项(选项/序列化 5、计划/扫描/应用/重放 10、词条表 3、分类表 2 等),GUI 无头新增白名单
  门控用例(出现/折叠/分桶/行内目录键/繁体名/语言互换/桶三态点选/落盘/重开窗口/搜索/两按钮/档位联动),
  test-all 双门槛新增 CLI 白名单回路。
  *Ticking「shader 精简」reveals a per-graph whitelist (collapsible, folded by default) computed from
  your own client: the full simplifiable set — every accepted `.fxgraph`, none left out — bucketed by
  purpose (appearance MTX / skills / general graphs / environment / leagues / materials / misc) with a
  three-state master tick per bucket, rows sorted by path so same-directory entries stay adjacent and
  the directory rides as a grey key on each row (a two-level bucket→directory tree was built and then
  flattened: on the real client 114 MTX and 68 spell directories collapsed to 6 named groups, so the
  extra depth bought almost no switches; textures keep their two levels because their concentration
  profile differs). Search auto-expands hit buckets and the directory keys are searchable too, all
  ticked by default — behaviour byte-identical to before this feature. Every row
  carries its 繁體 name taken verbatim from the measured survey table (`docs/shader-simplify.md` §3,
  3,787 names, now shipped as `PsRules/Labels/shader-names.json`, regenerated by
  `scripts/shader-names.py`); the survey's four provenance tags ride into the row tooltip and a name
  the table lacks falls back to the disk filename instead of an invented translation. Unticking a
  graph leaves it completely untouched: neither simplified nor handed to fallback blanking (it is a
  graph the player explicitly keeps). Removals persist with settings and profiles and gate the plan
  even before the list is ever scanned; when the client is already patched the scan reads the
  pre-apply backup index so the list cannot silently empty out. CLI: `--shader-exclude`; `pscli plan`
  reports a `whitelist` count inside ignored. Core suite 531, new GUI headless gating cases (buckets,
  row dir keys, 繁體 names, language swap, three-state bucket ticks) and a new CLI whitelist loop in
  both release gates.*
- **压缩勾选框按档位解锁 + 应用影响按类型计数** —— 起因是一次「勾了 shader + 贴图同分辨率 + 降分辨率、应用后只有
  367 个生效」的困惑:数没算错,是贴图属**材质档**、整批被风险档静默跳过,而提示只藏在 tooltip 里。现在
  ①五个压缩勾选框按最低生效档解锁——fx 档开 shader/网格 LOD/减面三框,材质档开贴图两框(同分辨率与降分辨率
  **皆然**;二者是同一 codec 的互斥分支:勾降分辨率即整体取代同分辨率,不存在两步叠加,一个文件也绝不会双模式重计);
  档位调低时勾不上的项**自动解勾并在日志说明原因**,旧存档带着「勾了但档位不够」的状态首启也会被纠正
  (顺带修掉一个真 bug:取消「同分辨率」后残留的「降分辨率」勾选会经 `TextureEnabled` 悄悄继续压贴图);
  ②应用前确认面板与应用完成的状态行按类型列文件数——shader / 贴图(标注本次生效模式)/ 网格 LOD / 减面 /
  置空·合法空资源 / 置空·0 字节 / 其它(.ao 脚本手术、透明贴图),总计恒等于实际变更数(新 `src/PsRules/ImpactBreakdown.cs`)。
  规划与写盘行为零改动;CLI 的 `plan --json` 产物形状不变。核心 482 → 489(impact 分桶 7 项),
  另加 GUI 无头门控用例(档位解锁、降档解勾、母框联动、impact 行格式)。
  *The five render-compression check boxes now unlock by their minimum risk tier (fx for shader/mesh, material for
  BOTH texture boxes — same-res and downscale are exclusive branches of one codec, never two passes, so no file is
  ever counted twice), and lowering the tier unticks what it cannot honor, with a logged reason — this also fixes a
  real bug where a stale downscale tick kept compressing textures after the same-res master box was unticked
  (`TextureEnabled` OR-ed the two). Pre-apply confirmations and the post-apply status now break the change count
  down by kind (shader / textures per effective mode / mesh LOD / decimation / blanks as valid-empty vs 0-byte /
  other), summing exactly to the number of files written (new `PsRules/ImpactBreakdown.cs`). Planning and writing
  behavior untouched; the CLI plan JSON shape is unchanged.*
- **shader 精简从「2 个文件名白名单」扩为结构谓词** —— 旧判据按编译期写死的文件名挑图,每次应用实际只精简
  3 个文件。现在对三个 shader 根下每个 `.fxgraph` 现算结构谓词:输出寄存器必须全部落在直通安全集
  (取自实机已验证的 5 个样本),配对到粒子模拟/顶点几何/未知 temp 寄存器、留有孤儿寄存器、含 UV 滚动节点的
  图整图拒绝,版本/经济/缩小门槛照旧。本机客户端实测:**每次应用 367 个文件,原文 29.8MB → 写入 4.2MB(约
  14%)**;旧白名单文件 5/5 仍被接受;怪物玩法保护、忽略列表、`.pet`、还原链路一概不变,默认仍全关。
  淡入/脉动等时间数学被删属预期(与已验证基线同源);「效果仍可辨认」仍需按 §7.3 实机 A/B 终裁。
  普查(2026-11-23,buildid 26744644)同时纠正了三根内 `.fxgraph` 计数:6,729→6,733,全客户端 12,453→12,457。
  新文档 `docs/shader-simplify.md`:判定门次序、3,787 个文件名的实测状态(✅ 全命中 / ◐ 部分 / ✗+主拒因)、
 繁體中文对照(80 条照抄既有词条,其余标自译)与明确推迟项。
  *Shader simplification now decides per-graph by a structural predicate instead of 2 hardcoded filenames:
  paired output registers must all belong to the pass-through-safe set (taken from the 5 in-game-verified
  graphs); particle-simulation, vertex-geometry and unknown temp registers, orphan registers and UV-scroll
  nodes disqualify the whole graph. Measured on this client: 367 files per apply (was 3), 29.8 MB → 4.2 MB
  written (~14%), the 5 old whitelist files still accepted. Monster guard, ignore list, `.pet`, restore
  chain unchanged; still default-off and needs the §7.3 in-game A/B. New doc `docs/shader-simplify.md`
  carries the gate table and the measured per-filename status (3,787 names) with traditional-Chinese labels.*
- **特效页改成整页滚动** —— 渲染压缩勾选一出现,旧版式就把类别勾选区(那个自带小滚动条的深色盒子)挤得只剩
  几行:上面一排控件长高了,下面 `*` 行只能缩水。现在整页是一张大纸,装不下就翻这页,类别列表按全长展开,
  不再为谁让高度;页面滚动条保持常显,滚到哪、还有多长,一眼看得见。
  *The Effects tab scrolls as one page now: the compression toggles no longer steal vertical space
  from the category checklist — the list lays out at full height, the page scrolls, and its
  scrollbar stays visible instead of fading out when idle.*
- **滚动的页面可以用左键拖着翻** —— 主页、特效、设置三页,在空白处(底色、标题文字、边框)按住左键拖动即平移,
  触屏板/大屏上手快。在勾选框、滑块、文本框、下拉框、展开头、滚动条上按下**不会**触发拖拽,那些控件的点击、
  拖动、选字一律照旧。 *Left-button drag-to-pan on all three scrollable pages; presses that land on an
  interactive control (check box, slider, text box, combo, expander header, scrollbars) never start a pan.*
- **日志框右上角加了「清理 / Clear」** —— 它只清空屏幕上的日志:每条日志本来就是先落盘再上屏的,
  `logs/app.log`(路径见设置页)一行不少,连这次清理本身也在文件里留了一笔;想删的是满屏旧行,不是证据。
  *A 清理 / Clear button above the log box clears the view only — every line already lives in
  `logs/app.log`, which keeps the full trail including the clear itself.*

### 修复 / Fixed

- **重复应用同一套设置不再「回滚 + 原样重写」** —— 旧设计每次应用都先回到原始 index、再把全部变更
  重打一遍:第二次应用与第一次的计数一模一样(N 个文件 active),看起来像「已应用的没被认出来」。
  现在应用先用上次状态的 index 备份**预演计划**(备份就是回滚后的基线),把每项要写入的字节与
  state.json 里逐文件记录的 SHA 指纹对照:路径集合、字节大小、哈希全等 → 直接返回「已是最新」——
  不写文件、不新增备份、不动 index,状态页只更新预设/规则包路径等选择元数据;GUI 状态行、CLI
  `apply`(`already : identical re-apply` 行)与日志各自说明。**任何**差异(换档、换写法策略、换类别、
  压缩开关变化)都照常走原来的「回滚 + 全量重写」;预演出错也只会退回原路径——快路只允许跳过它
  能证明是 no-op 的工作。partial restore 之后重放保留集同样命中(计数 0 而非重写);GGPK 独立客户端
  基线是整容器拷贝、无法当 bundle index 打开,维持旧行为。核心 499 项(新增重放单元 8 项,3 处旧断言
  改为钉新语义并保留字节正确性校验),另加 GUI 双击重放场景与 test-all 双门禁场景。
  *Applying the same settings again used to roll back to the original index and re-write every byte
  unchanged — so the second apply counted the same N files as the first, looking like nothing had
  ever been recognized. Now apply first replays the plan against the backup index of the applied
  state (which IS the post-rollback baseline) and compares each replacement's size and SHA against
  the per-file fingerprints in state.json: identical sets return "already up to date" — no writes,
  no new backup, index untouched, only choice metadata refreshed. ANY difference (tier, blank
  style, categories, compression toggles) falls through to the historical full rollback + rewrite,
  and any failure of the probe itself does too: the fast path may only skip work it can prove is
  no-op. Re-applying the kept set after a partial restore hits the fast path as well; standalone
  GGPK installs keep the old behaviour (their backup is a whole-container copy, not a bundle
  index). Core suite 499 (8 new re-apply checks; 3 old assertions re-pinned to the new semantics,
  byte-correctness checks kept), plus a GUI double-click scenario and CLI gates in both scripts.*

### 移除 / Removed

- **忽略列表页左栏那棵「地面特效」逐项勾选树删掉了** —— 它和特效页的类别勾选是同一件事的两套界面。
  `skill.ground_effects` / `_v2` / `_v3` 本来就是特效页上三行普通的中英双语勾选,而「应用」时两条通道同时生效:
  勾选决定哪些类别进入处理(`ApplyRequest.CategoryFilter`),忽略列表再从被选中的类别里挑出不许动的路径。
  所以想让脚下那层异常地面留着,取消这三行即可,不必再有一棵树替我写前缀。
  *The ground-effect checkbox tree on the Ignore tab is gone: the Effects tab already shows those three
  categories as ordinary rows, and Apply honours both channels — the tick set decides which categories
  are processed, the ignore list then exempts paths inside them.*
  - **代价要说清:类别勾选不跨重启。** 每行的勾选状态每次刷新都从预设重新派生(换预设、换语言、重开程序
    都会把 `safe` 的 `skill.*` 重新打上勾)。要让地面特效长期不动,算数的是**忽略列表里那一行路径前缀**
    (如 `metadata/effects/spells/ground_effects/holy`),或把这套选择存成档案再载入。
    *Category ticks are re-derived from the preset on every refresh, so they are a per-session choice;
    a path prefix in the ignore list — or a saved profile — is what survives a restart.*
  - 旧版树已经写进 `ignore.txt` 的那些前缀**继续生效**:它们本来就是普通的忽略行,只是再也没有界面会显示它们。
    要放开就在忽略列表里删掉那一行。「恢复默认」会把列表换回内置默认,自定义行与注释一并去掉(按「保存」才落盘)。
    *Lines the tree already wrote stay in force — delete them in the list if you no longer want them.*
  - 随包词表 `src/PsRules/Labels/ground-effects-zh.json`(25 条目录级官方繁體名)与它的读取代码一并退场,
    `docs/zh-labels.md` 回到两张表。
  - **同批进来、故意留下的三处存储修复**:窗口启动时读 `ignore.txt`;GUI「生成规则包」与
    `pscli build-rules` 把内置默认**合并**进列表而不是覆盖(`IgnoreList.AppendMissing`);构造期的控件赋值
    一律挡在 `_loading` 窗口内。它们守的是玩家手写的行,和那棵树没有关系。
    *The three storage fixes that shipped with the tree stay — they protect hand-written ignore.txt lines.*
  - 测试:单元删 26 条(树的文本编辑语义 16 + 建树过滤 6 + 目录词表守卫 4),补 4 条盯合并语义
    (自定义行继续屏蔽 / 注释与空行不许动 / 去重 / 幂等),核心 495 → 473;headless GUI 删掉整段地面树回归,
    换成一段「改文本不许写盘 → 保存落盘 → 新窗口读回 → 构造期不许动 settings.json」。
    `tools/gui-shot` 留 `ignore-zh`(单栏版式照样得看图核),去掉 `ignore-ticked-zh`。

## v1.4 – 2026-11-17

### 新增 / Added

- **特效页的类别勾选改成中英双语**:每行现在是「中文 / English」,顺序跟设置页「语言」走
  (选 en 则英文名在前)。之前每行只显示一种语言,而中文模式下大多数技能行显示的其实是英文目录名
  ——真机 992 个类别里 656 个是技能目录,旧代码只在 `SkillLabels` 里备了 9 个元素名,其余一律中英文同串。
  *Every category row on the Effects tab now shows both languages, ordered by the Language setting.
  Previously one language per row, and for most skill folders the "Chinese" side was the English
  folder name: 656 of the 992 live categories are spell folders while only 9 element names were known.*
- 中文名来自新增的随包词表 `src/PsRules/Labels/labels-zh.json`(305 条,以类别 Id 为键,嵌进 DLL)。
  词表在**显示期**解析、不写回规则包,所以**旧规则包不用重新生成**就能看到新名字(重新生成要重扫整个 GGPK)。
  没收录的技能走中文前缀兜底:「技能: Crossbow Ballistas」。松散 shader 的名字不再带 `.fxgraph` 尾巴
  (类别 Id 保持不变,已有预设与档案照旧匹配)。搜索框两种语言都命中(输 `迷雾` 或 `Delirium` 同一个结果),
  行数统计也跟着语言:`128 个文件` / `128 files`。`pscli list-rules` 同步双语输出,并打印
  「词表已收录 N/M」——补词表时就看这个数。
  *Shipped `labels-zh.json` (305 ids, embedded) resolves at display time, so existing rule packs show
  the new names without a rebuild; unknown skills fall back to a Chinese prefix, and the CLI prints
  table coverage so the list can keep growing.*
- **技能名改成从客户端自己挖**,并且旧规则包不用重扫也全部有中文。上一版词表只写了 305 条、技能段只覆盖
  191 个,而本机规则包 992 个类别里有 **464 行一个汉字都没有**(全是 `skill.*`):一半是我漏写,另一半是因为
  「技能: X」前缀加在生成期,11-11 那份旧包根本没重扫过。
  *464 of 992 categories rendered with no Chinese at all — half missing table entries, half a stale pack
  that never got the prefix the builder now writes.*
  - 前缀移到**显示期**(`RulePack.LabelFor`):词表 → 包内标签 → 若结果不含汉字且命名空间已知,按
    「技能: / 环境: / 地形: / 外观: / 联赛: 」补框架。改完对同一份旧包量过一次:无汉字行 **464 → 0**。
  - 名字改为**直接读客户端的 ActiveSkills 表**:`.datc64` 其实是列式容器 + UTF-16LE 字符串池(**不是压缩的** —
    上一版报告说它压缩,是我用 `strings` 没加 `-el` 看错了),语言覆盖表与基础表行序一致、`Id` 列保持 ASCII,
    所以不需要 schema 就能按 Id 对齐取到本地化名。挖到 190 条官方名(新增 122、**改写我原先手写的 68**),
    词表到 427 条。
  - join 只做「剥掉最多两个类别前缀后的词元集合相等」,歧义一律丢弃。曾经的子串匹配把
    `cold_arcticarmour` 标成「電弧」(含 `arc`)、`bow_tornado_shot` 标成「龍捲風」(抓到德鲁伊的 `tornado`)、
    `flaming_wrath` 标成「雷霆」——一个共有名词不足以认定同一个技能,勾选项挂错名字会让人按错行下手。
  - 官方繁體名**逐字照抄,不转简体**:转出来的字符串会被当成官方名,而官方简体译法不总是逐字对应。
    于是这一列暂时繁體(官方)+ 简体(手写)并存 —— 装上 Steam 的简体中文语言包后按 `docs/zh-labels.md`
    再跑一遍,整列可换成官方简体名,混排自然消失。
  - 被官方名改写的 68 条说明了我自造名字的错处,尤其是**官方名不带武器/元素前缀**:`frost_wall` 官方是
    「冰牆」(我写「冰霜·霜墙」)、`contagion`「瘟疫」(我写「混沌·传染」)、`bow_snipe`「狙擊」(我写「弓·狙击」)、
    `crossbow_cluster_grenade`「集束擲彈」(我写「弩·集束榴弹」)。**能给官方名就别自己起名。**
  - 挖掘脚本与格式细节、重跑步骤记在 `docs/zh-labels.md`。
- **剩下没汉化的选项做完,整列统一到繁體**(上一版遗留:553 类只有「技能: 原名」框架,另有 229 条是我写的简体,
  同一列两种字体并存)。
  - 词表**拆成两个文件**,因为来源不同、可信度不同:`labels-zh.json`(270 条,客户端官方名逐字照抄)与
    `labels-zh-named.json`(720 条,我们起的名字)。分文件而不是加一个"来源字段",是为了让两者不可能各说各话;
    `pscli list-rules --json` 现在逐条给 `labelSource`(official/ours/framed)。
  - 官方名从 190 涨到 **270**:又挖了 `worldareas`/`acts`/`leaguenames`。**这推翻了上一版那条"开发编号没有官方名"** ——
    `env.g3_5` 其实是「龍蜥濕地」、`env.g2_town` 是「阿杜拉車隊」,只是那些表的 Id 形如 `G3_5`(CamelCase + 数字),
    用只认小写下划线的读法会整张表看成空。
  - 我们起的名字一律**对齐客户端自带的术语表**(`docs/zh-terms.md`,334 个 `[英文|繁體]` 对):官方 `crossbow` 是
    「十字弓」不是"弩"、`cold` 是「冰冷」不是"冰霜"、`herald` 是「捷光環」、`slam` 是「重擊」、`buff/debuff` 是
    「增益效果/減益效果」。上一版跳过这一步自造词,才有那 68 条被官方名顶掉。
  - **简体字形守卫**:测试用一份"简体专属字"黑名单扫两张表 + 显示期框架 + `Classify` 用词。黑名单刻意不含简繁同形字
    —— 过宽的清单会把客户端自己的「污垢頂峰」「平頂荒漠」判成违规,那种清单只会让人把它关掉。
  - 旧规则包里存的**简体框架**(`环境: Aow`)在显示期改写为繁體(`環境: Aow`):那一行已经有汉字,不走加框架的分支,
    不改就会一行一种字体。
  - 结果(用户本机 992 类):无汉字行 **0**、简体字形行 **0**,仅 2 类含义不明的编号仍是「環境: 原名」
    (`env.aow`、`env.map_uniquereactor_02`)。
- **界面其余纯英文文案改成「中文 / English」双语**:日志与状态里的 10 条(`已定位游戏…`、`规则包已生成…`、
  `应用后 0 个文件变更…`、规则包载入/读取失败、权限被拒)、`AppService`/定位器会显示到状态栏的 20 余条
  (游戏在运行、备份缺失、写后校验失败、按档位还原的几种拒绝理由)、文件选择器的筛选名,以及预设与语言下拉框的
  裸标签(现在写作「安全(默认)/ safe」「中文在前 / Chinese first」——**底层 token 仍是 `safe`/`zh`**,
  档案与规则包匹配不受影响,读取处做了两种形态的兼容)。异常堆栈保持原文,前面只加一句中文说明错在哪一步:
  那是提 issue 时要直接贴的东西,翻译它只会让两边对不上。范围外:`pscli` 的 72 条帮助/输出文本仍是英文。
- 挖掘脚本(`scripts/mine-zh-names.py`)与 GUI 出图工具(`tools/gui-shot/`,不在 sln 内、不参与发布门槛)**进仓库**了:
  前两轮的脚本都放在 `/tmp`,被清掉两次,`docs/zh-labels.md` 一度指向不存在的文件。
- 修一个显示缺陷:shader 行的英文长名把勾选行撑成两行(`TextTrimming` 在这种布局下要配 `MaxLines`+`NoWrap` 才生效)。
- 已知不足:技能段 656 个里仍有 466 个在 ActiveSkills 表里没有对应行(变体 `_02`/`_03`、机制类
  `attack_trails`/`ascension`、坐骑等)。其中约 370 个由我们按术语表译了名(仍标为 `ours`,不是官方名),
  其余含义不明的(`skill.grd_zones`、`skill.greybox`、`env.aow`)继续显示框架 + 英文原名,不硬凑。
- **忽略列表页左边新增「地面特效」逐项勾选树**(三层:地面特效 → 三个 `skill.ground_effects*` 类别 →
  具体效果目录)。动机:`safe` 预设含 `skill.*`,而**地面效果恰恰是默认就会被置空的那一类** —— 本机规则包里
  三行共 74 个文件(37 + 21 + 16),其中 55 个 `.ao` 属安全档,每次应用都会被剥掉 attachment;而「冰緩地面」
  「點燃地面」「奉獻地面」是要看的,不是要省的。之前只能手抄三行长路径,现在勾一下。
  - **树不存自己的状态**:勾选全部从右边那份列表的文本读回来(一个目录 = 一行路径前缀),所以手改文本、
    载入档案、恢复默认之后树都跟着变,不会出现"屏幕上说保护着、列表里没这行"。反过来按「保存」或真正应用时
    才落盘 —— 半途放弃的应用不许留下忽略行。
  - **目录从规则包现算**(`GroundEffectTree.Build`),不是写死的清单:客户端改版新增/改名一个地面效果时,
    写死的列表会让新目录悄悄落在保护之外,还会继续提供已经不存在的行。树里出现的必然是真会被写的文件
    (`ground_effects/crown_of_thorns/` 只有一个 `.ot`,规则包不含它,树里就没有它)。
    `skill.ground_slam_*`(裂地重擊)与 `skill.target_ground`(地面目標指示)名字里也带 ground,
    但那是技能特效与落点指示器,不进这棵树。
  - 勾父项只写**一行**(它的目录前缀),名下子项靠"被这行覆盖"显示为已勾。被覆盖的子项**勾上且灰掉**,
    tooltip 点名是上面哪一行在护着它 —— 子项没法单独取消,因为取消意味着删别人的行,一次点击不该假装做得到。
    顶层是唯一例外:`…/ground_effects` 覆盖不到 `…/ground_effects_v2`(前缀匹配要求后面跟 `/`),
    所以它一次写三行,取消也是删这三行。
  - 名字走**新增的第三张随包词表** `src/PsRules/Labels/ground-effects-zh.json`(25 条,键=路径前缀):
    只收客户端官方繁體,查得到的显示「奉獻地面 · holy」这种双写(目录名不许藏,它就是你写进列表的那串);
    官方给不出唯一名字的四个目录(`fire`、`ice`、`invisground`、`chimera_smoke`)**刻意不收**,
    显示目录原名。见 `docs/zh-labels.md`。
  - 连带修两处会吃掉这份存储的行为:窗口启动时**读 `ignore.txt`**(以前只在点「重新载入」时才读,
    重启后忽略列表回到内置默认、界面上看不见);`pscli build-rules` 与 GUI「生成规则包」以前会用规则包里那份
    **内置默认快照覆盖 `ignore.txt`**(`AppService.BuildRules` 从不传自定义列表),现在改成**合并进去**。
    否则点一次"生成规则包"就把刚勾好的保护静默抹掉,连磁盘一起。
    *A rule-pack rebuild used to rewrite ignore.txt from the built-in defaults; now that the ground
    tree keeps its state there, the defaults are merged in instead, and a fresh window reads the file
    back so the ticks survive a restart.*
  - 测试:单元 22 条(覆盖语义、注释/空行不许被动、幂等、合并、建树过滤)+ headless GUI 回归
    (含"勾一下不许直接写 ignore.txt"与重启往返:勾 → 保存 → 新窗口读回 → 树还是勾的);`tools/gui-shot` 多出 `ignore-zh` / `ignore-ticked-zh` 两张图,
    半选的顶层、勾着的类别行、灰掉的子目录在同一屏里同时成立。

- **主页新增「清理无人引用的遗留 bundle」面板 —— 补上一条 GUI 里走不通的死路**。形状是:自定义 bundle 还在
  `Bundles2/LibGGPK3/`,但 `state.json` 没了(本机是 11-15 那次写坏的:同分钟留下的 0 字节
  `state.json.corrupt-…` 与那个 bundle 目录)。于是两头都被堵:「应用」的守卫拒绝写入(`AppService.Apply`,
  它分不清这些 bundle 是当前补丁还是一份**旧客户端**留下的残骸 —— 客户端今天被 Steam 更新过,index 哈希
  `b5cca8e0…` 与 11 份备份共同的 `a8e4b382…` 已经不是一个东西),「还原」也拒绝(没有状态文件就不知道该用
  哪份备份,`没有已知备份路径`)。而报错文案给的出路只有命令行的 `--force` —— **GUI 里根本不传 Force**,
  玩家只能去开终端。
  - 面板只在"bundle 在、状态不在"时出现,判断只看 `GetStatus` 已经算出来的两个布尔值;文件名直接写在那行
    说明里,结果另起一行 —— 状态刷新**不许**覆盖结果行,否则"这些还被人引用所以我没删"这句最需要看见的话
    会在刷新完成的那一刻消失。
  - 清理**不是** `--force` 的别名:它先把当前 index 里所有记录指向的 bundle 路径收齐,只删没人引用的那些
    (复用每档还原一直在用的 `BackupManager.DeleteOrphanCustomBundles`),仍被引用的留在原地并明说。
    换句话说它永远不会制造悬空记录 —— 那正是 `--force` 会做的事。
  - 有状态文件时它一个都不动(那种情况「还原」才是正路),并照实回报 `StateExists`。
  - 测试:单元 8 条(有状态不动、仍被引用的不删且屏蔽照常生效、真残骸删掉且**不碰 index**、清完守卫放行、
    以及"没状态时还原确实走不通"这条前提本身)+ headless GUI 走真按钮(含后台扫描的等待条件用的是
    "结果行变了"而不是"按钮能点了"——后者只能证明点到了)。
  *The Home tab now offers a way out of the bundles-without-state dead end: it removes only the custom
  bundles no live index record references, so unlike `--force` it cannot leave dangling records — and
  it is the only route that does not require a terminal, since the GUI never passes Force.*

## v1.3 – 2026-11-16

### 变更 / Changed

- **「实验性资源」勾选拆成三档**:`safe`(默认,只做 `.ao` 脚本手术与 `.dds` 透明化)、
  `fx`(再把 `.pet`/`.epk`/`.fxgraph`/`.aoc` 置空)、`material`(再置空 `.mat`)。
  一次 `safe` + 全实验性在本机实测动过 73,581 个文件,其中 `.mat` 50,399 —— 旧版把这五类塞在同一个勾选里。
  GUI 换成「风险档」下拉框,选到材质时会在窗口内再确认并列出将被丢弃的原始字节数;CLI 是
  `--experimental safe|fx|material`,旧写法 `--include-experimental` 仍等于 `material`(语义没变)。
  *The single "experimental" tick became three tiers — `safe`, `fx`, `material` — because one tick
  bundled 50,399 shared materials with the effect-only blanking. The GUI is a risk-tier drop-down
  (material asks for an in-window confirmation listing the bytes to be discarded); the CLI gained
  `--experimental`, and `--include-experimental` still means `material`.*
- **置空不再写 0 字节,改写该格式的最小合法空资源**(2–42 字节,形状取自客户端自带的
  `empty.epk` / `00_null.pet` / `empty.mat` / `renderorder_02.fxgraph`)。「被置空的文件无害」因此不再依赖
  「还有谁在引用它」这个信息。想退回旧行为:GUI「写法策略」下拉框 / `--blank-style empty`。
  *Blanked files now get a minimal valid empty resource of their own format instead of 0 bytes, so
  safety no longer depends on knowing who references them; `--blank-style empty` restores the old bytes.*
- `RestoreResult.RestoredIndex` 只在「整个 index 被备份替换」时为真;逐文件还原改由
  `FilesRestored` / `FilesKept` 报告。

### 新增 / Added

- **按档位撤销**:`pscli restore --undo-tiers material` / 主页「还原范围」可以只撤材质、保住脚本手术;
  未撤销的条目继续被跟踪,部分还原后的索引会被认作「本工具留下的」而不会被误判成游戏更新。
  *Scoped restore: undo one tier and keep the rest suppressed; the partially restored index is still
  recognised as this tool's own work.*
- **`pscli health`(只读)**:把客户端日志里带资源路径的 CRIT/WARN 与本次写入的文件求交集,列出可疑项。
  日志里带路径的行很稀疏,所以「无告警」只是弱证据 —— 命令自己会这么说明。
  *`pscli health` crosses asset-path complaints in the client log with the files this run wrote.*
- **应用后读回校验**:提交完成后、写 `state.json` 之前,重新打开目标核对每条记录的 size/bundle 坐标,
  并对每个自定义 bundle 的首尾记录做内容哈希;不一致则还原备份且不留下描述不存在补丁的 state。
  *Post-apply verification re-opens the committed target and checks every record, restoring the
  backup on a mismatch instead of writing state describing a patch that is not there.*

- **渲染压缩(实验性,默认全关)**:与「置空」并列的另一条路 —— 保留视觉、降渲染负载。Effects tab 新增四个开关
  (贴图同分辨率 BC7→BC1、网格官方 LOD 替换、shader 精简、网格减面)+ 减面强度滑条 + 降分辨率激进取向;
  CLI `--compress-tex` / `--tex-downscale` / `--compress-shader` / `--mesh-lod` / `--mesh-decimate <0-100>`。
  双重门控(风险档 + 开关),启用某类压缩则该类不再置空;只动 `.dds`/`.fxgraph`/`.fmt`,跳过怪物/Gameplay 预告,
  **`.pet` 配置永不触碰**。贴图 codec 离线逐字节验证(BC7 解码 vs 独立 Python 移植在 26 样本/246 mip 一致;
  BC1 编码 vs 原型一致);同分辨率只压 opaque/cutout、平滑 alpha 拒绝,降分辨率档对软粒子用 BC3 保留柔和边缘
  (-75%)、opaque 用 BC1(-87%)。全部走既有备份/校验/还原链路,还原零改动。**仍需实机 A/B 才能转正**(见 docs §7.3)。
  *Render compression (experimental, off by default): another path beside blanking that keeps visuals but lowers
  render load — four toggles (same-res BC7→BC1 textures, official mesh LOD swap, shader simplification, mesh
  decimation) plus a decimation-strength slider and an aggressive downscale option. Dual-gated by risk tier and
  switch; a compressed class is no longer blanked. Only `.dds`/`.fxgraph`/`.fmt` are touched, monsters and gameplay
  telegraphs are skipped, and `.pet` configs are never modified. Texture codecs are verified byte-for-byte offline;
  same-res compresses only opaque/cutout (smooth alpha refused), while the downscale tier keeps soft particles soft
  via BC3 (-75%) and opaque via BC1 (-87%). Reuses the existing backup/verify/restore chain with zero-change
  restore. Still requires in-game A/B before promotion (docs §7.3).*

### 修复 / Fixed

- **`.ao` 脚本手术漏掉生产写法**:真机里 `AddEffectPack( "…epk" )` 用双引号、
  `AddAttached( '…', <lock>)` 第二参不是 `<root>`,旧正则一种都不匹配 —— 这些挂接调用从未被剥掉。
  现在引号与占位符两种形态都覆盖;赋值语句的右值降级成 `nil`,不再留下 `parent_ao.` 这种悬空残骸。
  *Script surgery missed the shapes production actually uses (double-quoted `AddEffectPack`,
  `<lock>` second arguments), and left `x = parent_ao.` residue behind; both are fixed.*
- 重启后「实验性资源」的选择不再被静默清掉(改档位后同理,恢复赋值全部排在 `_loading` 保护区内)。
  *The tier choice survives a restart; restoring it runs inside the construction guard.*

## v1.2 – 2026-11-12

### 新增 / Added

- **Windows 支持**:便携 ZIP(`PoE2Smoother-win-x64.zip`、`pscli-win-x64.zip`)与 AppImage 一起发布;
  自动识别 Steam(注册表、多库、盘符兜底)与独立客户端;写入被拒时 GUI 提供「以管理员身份重启」。
  *Windows support: portable ZIPs ship next to the AppImage; Steam (registry, multiple libraries,
  per-drive fallback) and the standalone client are detected automatically; the GUI offers
  "Run as admin" when a write is denied.*
- **独立客户端 `Content.ggpk`(实验性)**:vendor LibGGPK3 / LibBundledGGPK3,索引读写沿用同一套 bundle 逻辑;
  备份只导出容器内的索引,写入前有日志标记与磁盘空间检查。
  *Standalone `Content.ggpk` support (experimental): LibGGPK3 / LibBundledGGPK3 are vendored and the
  same bundle logic now runs over the in-container index; backups export only that index, and writes
  are journalled and free-space checked.*
- GUI 主页新增「浏览」按钮手动选择 `_.index.bin` / `Content.ggpk`,并显示目标类型。
  *The GUI gained a "Browse" button to pick `_.index.bin` / `Content.ggpk` by hand, and the home tab
  shows the target type.*
- 测试新增合成 GGPK 夹具,覆盖独立客户端的 apply / status / restore 全流程(CI 也会跑)。
  *Tests build a synthetic GGPK fixture and cover the standalone apply / status / restore cycle (CI included).*

### 修复 / Fixed

- 交叉发布 `-r win-x64` 会挑到 linux-x64 的 vendored 原生库;RID 选择现在先看 RID,再用宿主 OS 兜底。
  *Cross-publishing with `-r win-x64` used to pick the linux-x64 vendored natives; RID selection now
  prefers the RID and only falls back to the host OS.*

## v1.1 – 2026-11-11

### 新增 / Added

- **游戏更新后重新应用更安全**:还原改为逐文件一致性判断,只有内容仍等于本工具当时写入版本的文件才会被撤掉,
  已被游戏更新改过的文件直接跳过,不会把游戏降级回老版本。
  *Restore is now file-by-file aware: after a game update, only files still matching what this tool
  wrote are reverted, so restoring can no longer downgrade updated game files.*
- 新增「赞助」标签页,附支付宝收款码。
  *New Sponsor tab with an Alipay QR code.*
- 发布全自动化:推送 `vX.Y.Z` tag 即由 GitHub Actions 跑测试、构建 AppImage、创建 GitHub Release 并挂上产物,
  不再手工上传;README 也补上了下载入口(二进制从 v1.0 起就在 Releases 页上,但 README 从来没给过链接)。
  *Releases are now cut by pushing a `vX.Y.Z` tag: CI runs the gate, builds the AppImage and publishes it,
  replacing the manual upload. The README now links to the releases — the binaries were there since v1.0,
  but nothing pointed at them.*
- 版本号只有一个来源(git tag),GUI 标题旁新增版本显示,`pscli version` 与之保持一致。
  *The version now comes solely from the git tag; the GUI title shows it and `pscli version` agrees.*
- 英文 README([README.en.md](README.en.md))与本更新日志。
  *English README ([README.en.md](README.en.md)) and this changelog.*

### 变更 / Changed

- AppImage 打包工具(`appimagetool` 与其内嵌 runtime)纳入仓库,干净 clone 无需手动下载即可打包 AppImage。
  *The AppImage packer and its embedded runtime are now vendored, so a fresh clone can build the
  AppImage without a manual download.*
- 本地无 tag 构建的版本号由谎报 `1.0.0` 改为 `0.0.0-dev`。
  *Local builds without a tag now report `0.0.0-dev` instead of a stale `1.0.0`.*

### 修复 / Fixed

- README 删除「为什么要做这个工具」一节,安装步骤与下载链接保持一致。
  *README cleanup: the "why this tool" section is gone, and install steps match the download link.*
