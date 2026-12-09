# Shader 精简:结构谓词与逐文件名实测一览 / Shader simplification: structural predicate and measured hit list

> 本页回答两个问题:**哪些 `.fxgraph` 每次应用会被精简、哪些为什么被拒**。
> 2026-11-23 起,判定不再看文件名:`FxGraphSimplify.TrySimplify`(`src/PsRules/Compression/FxGraphSimplify.cs`)
> 对三根内每个 `.fxgraph` 现算结构谓词。GUI「shader 精简」勾选框与 CLI `--compress-shader` 是总开关;
> GUI 勾选后还会列出**shader 白名单**(可折叠,默认折叠,展开/勾选时对本机客户端后台扫描现算):
> 谓词命中的 `.fxgraph`**全部列入**,按用途分两级(`ShaderTaxonomy`:外观特效MTX/技能特效/通用著色图/
> 环境特效/联赛地形/环境材质/其他 → 目录;桶与组三态总勾选,碎目录并入「其他小目录」),默认全勾,
> 取消勾选的图**完全不处理**——既不精简,也不像「谓词拒绝」那样回退置空(它是玩家显式保留的图)。
> 每行的繁體中文名逐字取自本页 §3(嵌入资源 `src/PsRules/Labels/shader-names.json`,由
> `scripts/shader-names.py` 从本表再生成):对照来源标注进悬停提示,表外名退回磁盘原名,不自造。
> CLI 对应 `--shader-exclude <路径,…>`;剔除列表随设置/档案持久化。
> 游戏更新后无需改代码:规则从**你自己的客户端索引**现算,与规则包同一哲学。

## 1. 判定规则(门次序,任一不过 = 不精简,回退按写策略处理)

| 门 | 内容 | 拒因代码 |
|---|---|---|
| 根 | 位于 `metadata/effects/`、`metadata/terrain/leagues/`、`metadata/materials/environment/`;路径含 `monster` 或命中忽略列表 → 跳过(玩法保护) | — |
| 编码 | UTF-16LE+BOM 或无 BOM UTF-8 受理;UTF-16BE 拒 | `编码` |
| 版本 | 仅 v6 图可重写(v3/4/5 是旧布局,现算法读不了 = **明确推迟项**,见 §4) | `版本` |
| P2 | 含 `RotateUV`/`FieldUvScaleMove` 节点 → UV 滚动承载方向信息,整图拒 | `P2` |
| P1 | 存在未配对、有 stage 或有 `InputX` 同名孪生、且非 `custom_parameter` 声明的寄存器 sink(B′/F1 stage 错配类,重写后会**无人写该寄存器 = 黑块**)→ 整图拒 | `P1` |
| P0 | 配对的输出寄存器必须全部 ∈ 直通安全集(`PassThroughRegisters`,29 名,取自实机已验证样本);粒子模拟/顶点几何/未知 temp 寄存器 → 整图拒 | `P0` |
| 经济 | `kept*2 ≥ 节点数` 或无可建链接(数学不占大头)→ 不值得写 | `经济` |
| 缩小 | 重写回原编码后必须真的更小 | `缩小` |

直通安全集(冻结常量,扩充须走 realcheck + 实机 A/B,见 §4):
`AlbedoColor、EmissiveColor、SpecularColor、SpecularPower、Glossiness、TbnNormal、TbnBasis、WorldNormal、
SubsurfaceColor、SubsurfaceTranslucency、SubsurfaceTranslucency3、SubsurfaceFrontScattering、FresnelColor、
IndirectColor、ReflectedColor、TbnFiberDir、WorldFiberDir、FiberRoughness、TangentRoughness、HighlightModifier、
Height、UV、WorldPos、PixelTmp5、VertexUV、VertexUV2、VertexColor、VertexProjectedPosition、VertexNormal`

## 2. 已实机验证的基线(旧白名单 2 名,谓词仍全收)

| 文件名 |繁體中文名 | 实测降幅 |
|---|---|---|
| `mask_fresnelstatic.fxgraph` | 靜態菲涅爾遮罩著色器 | 244KB→32KB |
| `mask_texturestatic.fxgraph` | 靜態紋理遮罩著色器 | 390KB→47KB |

全客户端同名文件 5 份(含 MT/联盟/怪物路径副本)实测 5/5 被谓词接受;怪物路径副本仍被玩法保护挡掉。

## 3. 逐文件名实测表(2026-11-23 本机客户端 buildid 26744644,realcheck-v2 跑真实代码)

共 **3787** 个唯一文件名(三个 ShaderRoots 内、已剔除路径含 `monster` 的玩法保护项)。
**每次应用命中 367 个文件**(其中全命中名 277 个、部分命中名 34 个),
原文 29.8 MB → 写入 4.22 MB(约 14%)。

状态图例:✅ = 同名文件全部命中;◐a/n = n 个同名文件中 a 个命中;**✗ 后跟主拒因**(同名多因时只列主因,
`/`后为次因)。同一文件名的不同副本内容不同、判定结果可以不同——这正是放弃文件名列举的原因。

中文列约定(惯例同 `docs/zh-labels.md`:名称列繁體逐字、正文简体):

- **既有对照**:逐字照抄 `src/PsRules/Labels/labels-zh-named.json` 的 `env.<文件名>` 词条(80 条);
- **新译**:两个已验证基线条目的新译繁体,用词对齐 `docs/zh-terms.md`;
- **自译(词表)**:按官方词表 + 既有对译用词逐词元拼合的直译,**不是官方名**,仅供辨认;
- **自译·含未译词元**:同上,但存在词表未覆盖的词元,保留原文。

| 状态 | 文件名 | 所属根 | 同名份数 | 繁體中文名 | 对照来源 |
|---|---|---|---|---|---|
| ✗版本 | `1141waterdrips.fxgraph` | environment | 1 | 滴水著色器 | 既有对照 |
| ✗版本 | `153railingsnow.fxgraph` | environment | 1 | 欄杆積雪著色器 | 既有对照 |
| ✗版本 | `153roofsnow.fxgraph` | environment | 1 | 屋頂積雪著色器 | 既有对照 |
| ✗版本 | `153snowheight.fxgraph` | environment | 1 | 積雪高度著色器 | 既有对照 |
| ✗版本 | `1_addalbedocoltoemissive.fxgraph` | effects | 1 | 1 疊加反照率色至自發光著色器 | 自译(词表) |
| ✗版本 | `2_emissive_noise_holes.fxgraph` | effects | 1 | 2 自發光噪聲 holes 著色器 | 自译·含未译词元 |
| ✗版本 | `2nddot.fxgraph` | effects | 1 | 2 nd 點著色器 | 自译·含未译词元 |
| ✗版本 | `2ptpbrspeccolour.fxgraph` | effects | 1 | 2 點 PBR 高光色著色器 | 自译(词表) |
| ✗版本 | `2ptspecgloss.fxgraph` | effects | 1 | 2 點高光光澤著色器 | 自译(词表) |
| ✗版本 | `2ptspecgloss_alb.fxgraph` | effects | 1 | 2 點高光光澤 alb 著色器 | 自译·含未译词元 |
| ✗版本 | `3_col_remap_alpha_and_emissive.fxgraph` | effects | 1 | 3 色重映射透明與自發光著色器 | 自译(词表) |
| ✗版本 | `4corner_colors.fxgraph` | effects | 1 | 4 corner 色 s 著色器 | 自译·含未译词元 |
| ✗P0 | `6ptflattening.fxgraph` | effects | 1 | 6 點 flatten 內 g 著色器 | 自译·含未译词元 |
| ✗P0 | `6ptinputs_flipbook.fxgraph` | effects | 1 | 6 點輸入 s 翻書動畫著色器 | 自译·含未译词元 |
| ✗P0 | `6ptlighting.fxgraph` | effects | 1 | 6 點光內 g 著色器 | 自译·含未译词元 |
| ✗P0 | `abyss_chasmobject_groundblend.fxgraph` | environment | 1 | 深淵深淵物體地面混合著色器 | 自译(词表) |
| ✅ | `activate_glyph_glow.fxgraph` | effects | 1 | 啟動符記發光著色器 | 自译(词表) |
| ✗版本 | `actualmaskedaddemissive.fxgraph` | effects | 15 | actual 遮罩疊加自發光著色器 | 自译·含未译词元 |
| ✗版本 | `adc_carttrails.fxgraph` | environment | 1 | adccart 軌跡著色器 | 自译·含未译词元 |
| ✗版本 | `add.fxgraph` | effects | 4 | 疊加著色器 | 自译(词表) |
| ✗版本 | `add_abr.fxgraph` | effects | 3 | 疊加 abr 著色器 | 自译·含未译词元 |
| ✗版本 | `add_abr_2.fxgraph` | effects | 1 | 疊加 abr2 著色器 | 自译·含未译词元 |
| ✗版本 | `add_abr_clralphaemi.fxgraph` | effects | 1 | 疊加 abrclr 透明 emi 著色器 | 自译·含未译词元 |
| ✗版本 | `add_abr_lightbringer.fxgraph` | effects | 1 | 疊加 abr 光 b 環 er 著色器 | 自译·含未译词元 |
| ✗版本 | `add_alpha_boost.fxgraph` | effects | 1 | 疊加透明 boost 著色器 | 自译·含未译词元 |
| ✗版本 | `add_alphamask.fxgraph` | environment | 1 | 疊加透明遮罩著色器 | 既有对照 |
| ✗版本 | `add_ambient.fxgraph` | effects | 1 | 疊加 ambient 著色器 | 自译·含未译词元 |
| ✗版本 | `add_ao_masked_pre.fxgraph` | effects | 1 | 疊加 AO 遮罩 pre 著色器 | 自译·含未译词元 |
| ✗版本 | `add_ao_pre.fxgraph` | effects | 1 | 疊加 AO pre 著色器 | 自译·含未译词元 |
| ✗版本 | `add_ao_scroll.fxgraph` | effects | 1 | 疊加 AO 捲動著色器 | 自译(词表) |
| ✗版本 | `add_contactglow_lite_alphatest.fxgraph` | effects | 1 | 疊加接觸發光精簡透明測試著色器 | 自译(词表) |
| ✗版本 | `add_edge_byalpha.fxgraph` | effects | 1 | 疊加邊緣按透明著色器 | 自译(词表) |
| ✗版本 | `add_edge_tip.fxgraph` | effects | 1 | 疊加邊緣端點著色器 | 自译(词表) |
| ✗版本 | `add_edgeglow.fxgraph` | effects | 1 | 疊加邊緣發光著色器 | 自译(词表) |
| ✗版本 | `add_emissive.fxgraph` | effects | 2 | 疊加自發光著色器 | 自译(词表) |
| ✗版本 | `add_emissive_tex.fxgraph` | effects | 1 | 疊加自發光紋理著色器 | 自译(词表) |
| ✗版本 | `add_fadein.fxgraph` | effects | 2 | 疊加淡出內著色器 | 自译(词表) |
| ✗版本 | `add_faketexture_reflection.fxgraph` | effects | 1 | 疊加 fake 紋理 reflection 著色器 | 自译·含未译词元 |
| ✗版本 | `add_fresnel_by_albedo.fxgraph` | effects | 1 | 疊加菲涅爾依反照率著色器 | 自译(词表) |
| ✗版本 | `add_glowalpha_masked.fxgraph` | effects | 1 | 疊加發光透明遮罩著色器 | 自译(词表) |
| ✗版本 | `add_glowalpha_masked_proj.fxgraph` | effects | 1 | 疊加發光透明遮罩 proj 著色器 | 自译·含未译词元 |
| ✗版本 | `add_highlightedge.fxgraph` | effects | 1 | 疊加高光邊緣著色器 | 自译(词表) |
| ✗版本 | `add_lite.fxgraph` | effects | 1 | 疊加精簡著色器 | 自译(词表) |
| ✗版本 | `add_lite_lite.fxgraph` | effects | 1 | 疊加精簡精簡著色器 | 自译(词表) |
| ✗版本 | `add_lite_lite_prelit.fxgraph` | effects | 1 | 疊加精簡精簡前置光照著色器 | 自译(词表) |
| ✗版本 | `add_lite_prelit.fxgraph` | effects | 1 | 疊加精簡前置光照著色器 | 自译(词表) |
| ✗版本 | `add_mask.fxgraph` | effects | 2 | 疊加遮罩著色器 | 自译(词表) |
| ✗版本 | `add_mask_scroll.fxgraph` | effects | 3 | 疊加遮罩捲動著色器 | 自译(词表) |
| ✗版本 | `add_mask_scroll2.fxgraph` | effects | 1 | 疊加遮罩捲動 2 著色器 | 自译(词表) |
| ✗P2 | `add_mask_scroll3.fxgraph` | effects | 1 | 疊加遮罩捲動 3 著色器 | 自译(词表) |
| ✗版本 | `add_mask_scroll3_prelit.fxgraph` | effects | 1 | 疊加遮罩捲動 3 前置光照著色器 | 自译(词表) |
| ✗版本 | `add_mask_scroll4.fxgraph` | effects | 2 | 疊加遮罩捲動 4 著色器 | 自译(词表) |
| ✗版本 | `add_mask_scroll_channel.fxgraph` | effects | 1 | 疊加遮罩捲動通道著色器 | 自译(词表) |
| ✗版本 | `add_mask_scroll_harlequin.fxgraph` | effects | 1 | 疊加遮罩捲動 harlequ 內著色器 | 自译·含未译词元 |
| ✗版本 | `add_mask_scroll_madcap.fxgraph` | effects | 1 | 疊加遮罩捲動 madcap 著色器 | 自译·含未译词元 |
| ✗版本 | `add_mask_scroll_ringmaster.fxgraph` | effects | 1 | 疊加遮罩捲動環主控著色器 | 自译(词表) |
| ✗版本 | `add_mask_scroll_x2.fxgraph` | effects | 1 | 疊加遮罩捲動 x2 著色器 | 自译·含未译词元 |
| ✗版本 | `add_mask_scroll_x2_nomuddle.fxgraph` | effects | 1 | 疊加遮罩捲動 x2 不泥地 dle 著色器 | 自译·含未译词元 |
| ✗版本 | `add_mask_scrollx2_black.fxgraph` | effects | 1 | 疊加遮罩捲動 x2 黑著色器 | 自译·含未译词元 |
| ✅ | `add_mask_scrollx3_glimwood.fxgraph` | effects | 1 | 疊加遮罩捲動 x3 glim 木著色器 | 自译·含未译词元 |
| ✗版本 | `add_masked_pulse.fxgraph` | effects | 1 | 疊加遮罩脈衝著色器 | 自译(词表) |
| ✗P2 | `add_projectiveuv.fxgraph` | effects | 1 | 疊加投射 iveUV 著色器 | 自译·含未译词元 |
| ✗版本 | `add_projectiveuv3.fxgraph` | effects | 1 | 疊加投射 iveUV3 著色器 | 自译·含未译词元 |
| ✗P2 | `add_projectiveuv_alt.fxgraph` | effects | 1 | 疊加投射 iveUValt 著色器 | 自译·含未译词元 |
| ✗P2 | `add_projectiveuv_mask.fxgraph` | effects | 1 | 疊加投射 iveUV 遮罩著色器 | 自译·含未译词元 |
| ✗版本 | `add_projectiveuv_mask2.fxgraph` | effects | 1 | 疊加投射 iveUV 遮罩 2 著色器 | 自译·含未译词元 |
| ✗版本 | `add_pulse.fxgraph` | effects | 2 | 疊加脈衝著色器 | 自译(词表) |
| ✗P2 | `add_pulse_lookup.fxgraph` | effects | 1 | 疊加脈衝查詢著色器 | 自译(词表) |
| ✗版本 | `add_pulse_polaris_black.fxgraph` | effects | 1 | 疊加脈衝 polaris 黑著色器 | 自译·含未译词元 |
| ✗版本 | `add_rgbasplit2.fxgraph` | effects | 1 | 疊加 RGBasplit2 著色器 | 自译·含未译词元 |
| ✗P2/版本 | `add_scroll.fxgraph` | effects | 2 | 疊加捲動著色器 | 自译(词表) |
| ✗版本 | `add_scroll_autocolor.fxgraph` | effects | 1 | 疊加捲動 au 至色著色器 | 自译·含未译词元 |
| ✗版本 | `add_scroll_byalbedo.fxgraph` | effects | 1 | 疊加捲動依反照率著色器 | 自译(词表) |
| ✗版本 | `add_scroll_texturing.fxgraph` | effects | 1 | 疊加捲動紋理著色器 | 自译(词表) |
| ✗版本 | `add_scroll_trail_scientist.fxgraph` | effects | 1 | 疊加捲動軌跡 scientist 著色器 | 自译·含未译词元 |
| ✗版本 | `add_split.fxgraph` | effects | 1 | 疊加 split 著色器 | 自译·含未译词元 |
| ✗版本 | `add_terrain.fxgraph` | effects | 1 | 疊加 ter 降雨著色器 | 自译·含未译词元 |
| ✗版本 | `add_tip.fxgraph` | effects | 2 | 疊加端點著色器 | 自译(词表) |
| ✗版本 | `add_waterlevel.fxgraph` | environment | 1 | 疊加水位著色器 | 既有对照 |
| ✗版本 | `add_x2.fxgraph` | effects | 1 | 疊加 x2 著色器 | 自译·含未译词元 |
| ✗版本 | `addalbedocoltoemissive.fxgraph` | effects | 1 | 疊加反照率色至自發光著色器 | 自译(词表) |
| ✗版本 | `addalbedocoltoemissive_prelight.fxgraph` | effects | 1 | 疊加反照率色至自發光前置光照著色器 | 自译(词表) |
| ✗版本 | `addalbedocoltoemissive_prelightfinal.fxgraph` | effects | 1 | 疊加反照率色至自發光前置光照最終著色器 | 自译(词表) |
| ✗版本 | `addalbedotoemissive.fxgraph` | effects | 1 | 疊加反照率至自發光著色器 | 自译(词表) |
| ✗版本 | `addemissive_mask.fxgraph` | effects | 2 | 疊加自發光遮罩著色器 | 自译(词表) |
| ✗版本 | `addemissiverandom_mask_prelighting.fxgraph` | effects | 1 | 疊加自發光隨機遮罩前置光照著色器 | 自译(词表) |
| ✗版本 | `addemissivetextoalbedoluminance.fxgraph` | effects | 1 | 疊加自發光紋理至反照率 lu 最小 ance 著色器 | 自译·含未译词元 |
| ✗版本 | `addgrittyness_albedo.fxgraph` | effects | 1 | 疊加砂礫感反照率著色器 | 自译(词表) |
| ✗版本 | `addgrittyness_albedo_custom.fxgraph` | effects | 1 | 疊加砂礫感反照率自訂著色器 | 自译(词表) |
| ✗版本 | `addgrittyness_albedo_tex.fxgraph` | effects | 1 | 疊加砂礫感反照率紋理著色器 | 自译(词表) |
| ✗版本 | `addgrittyness_albedo_texinit.fxgraph` | effects | 1 | 疊加砂礫感反照率紋理初始著色器 | 自译(词表) |
| ✗版本 | `addgrittyness_emissive.fxgraph` | effects | 1 | 疊加砂礫感自發光著色器 | 自译(词表) |
| ✗版本 | `addgrittyness_emissive_tex.fxgraph` | effects | 1 | 疊加砂礫感自發光紋理著色器 | 自译(词表) |
| ✗版本 | `addgrittyness_emissivewithmask.fxgraph` | effects | 1 | 疊加砂礫感自發光帶遮罩著色器 | 自译(词表) |
| ✗版本 | `addgrittyness_gloss.fxgraph` | effects | 1 | 疊加砂礫感光澤著色器 | 自译(词表) |
| ✗版本 | `addgrittyness_gloss_nomuddle_prelight.fxgraph` | effects | 1 | 疊加砂礫感光澤不泥地 dle 前置光照著色器 | 自译·含未译词元 |
| ✗版本 | `addgrittyness_inheritalbedo_emissive.fxgraph` | effects | 1 | 疊加砂礫感繼承反照率自發光著色器 | 自译(词表) |
| ✗版本 | `addgrittyness_inheritalbedo_emissive_time.fxgraph` | effects | 1 | 疊加砂礫感繼承反照率自發光時間著色器 | 自译(词表) |
| ✗版本 | `addgrittyness_specular.fxgraph` | effects | 1 | 疊加砂礫感高光著色器 | 自译(词表) |
| ✗版本 | `addgrittyness_sss.fxgraph` | effects | 1 | 疊加砂礫感 SSS 著色器 | 自译(词表) |
| ✅ | `addgrittynessnomuddle_emissive_emissiveaddtex.fxgraph` | effects | 1 | 疊加砂礫感不泥地 dle 自發光自發光疊加紋理著色器 | 自译·含未译词元 |
| ✗版本 | `addgrunge.fxgraph` | environment | 1 | 疊加污漬著色器 | 既有对照 |
| ✗版本 | `additive.fxgraph` | effects | 1 | 疊加著色器 | 自译(词表) |
| ✗版本 | `addmask.fxgraph` | effects | 1 | 疊加遮罩著色器 | 自译(词表) |
| ✗版本 | `addmask2.fxgraph` | effects | 1 | 疊加遮罩 2 著色器 | 自译(词表) |
| ✗版本 | `addmask_lod.fxgraph` | effects | 1 | 疊加遮罩 LOD 著色器 | 自译(词表) |
| ✗版本 | `addmask_prelight.fxgraph` | effects | 1 | 疊加遮罩前置光照著色器 | 自译(词表) |
| ✗版本 | `addmask_randompick_tex.fxgraph` | effects | 1 | 疊加遮罩隨機 pick 紋理著色器 | 自译·含未译词元 |
| ✗版本 | `addmask_texfinal.fxgraph` | effects | 1 | 疊加遮罩最終紋理著色器 | 自译(词表) |
| ✗版本 | `addmaskmovemuddletexbyalpha.fxgraph` | effects | 1 | 疊加遮罩移動混合紋理按透明著色器 | 自译(词表) |
| ✗版本 | `addmaskmuddletex.fxgraph` | effects | 1 | 疊加遮罩混合紋理著色器 | 自译(词表) |
| ✗版本 | `addmaskmuddletex_randompick_tex.fxgraph` | effects | 1 | 疊加遮罩混合紋理隨機 pick 紋理著色器 | 自译·含未译词元 |
| ✗版本 | `addmaskmuddletexbyalpha.fxgraph` | effects | 1 | 疊加遮罩混合紋理按透明著色器 | 自译(词表) |
| ✗版本 | `addmaskmuddletexrandom.fxgraph` | effects | 1 | 疊加遮罩混合紋理隨機著色器 | 自译(词表) |
| ✗版本 | `addmaskscalemoveuv.fxgraph` | effects | 1 | 疊加遮罩縮放移 UV 著色器 | 自译(词表) |
| ✗版本 | `addmaskscalemoveuv_lod.fxgraph` | effects | 1 | 疊加遮罩縮放移 UVLOD 著色器 | 自译(词表) |
| ✗版本 | `addmaskscalemoveuv_texfinal.fxgraph` | effects | 1 | 疊加遮罩縮放移 UV 最終紋理著色器 | 自译(词表) |
| ✗版本 | `addmaskscrollbyalpha_border.fxgraph` | effects | 2 | 疊加遮罩捲動按透明邊界著色器 | 自译(词表) |
| ✗版本 | `addmaskscrollbylifetime_border.fxgraph` | effects | 1 | 疊加遮罩捲動依生命期邊界著色器 | 自译(词表) |
| ✗版本 | `addmaskuvscale_muddletexbyalpha.fxgraph` | effects | 1 | 疊加遮罩 UVcale 混合紋理按透明著色器 | 自译·含未译词元 |
| ✗版本 | `addnormal.fxgraph` | effects | 1 | 疊加正常著色器 | 自译(词表) |
| ✗版本 | `addnormalaogloss_texinit.fxgraph` | effects | 1 | 疊加正常環境光遮蔽光澤紋理初始著色器 | 自译(词表) |
| ✗版本 | `addpbrdust.fxgraph` | effects | 1 | 疊加 PBR 塵土著色器 | 自译(词表) |
| ✗版本 | `addrainflow.fxgraph` | effects | 1 | 疊加降雨流動著色器 | 自译(词表) |
| ✗版本 | `addsss_mask.fxgraph` | effects | 1 | 疊加次表面散射遮罩著色器 | 自译(词表) |
| ✗版本 | `addx2.fxgraph` | effects | 1 | 疊加 x2 著色器 | 自译·含未译词元 |
| ✗版本 | `advglow_mask_scrollmuddle_pulse.fxgraph` | effects | 1 | adv 發光遮罩捲動泥地 dle 脈衝著色器 | 自译·含未译词元 |
| ✗版本 | `advglow_mask_scrollmuddle_pulse_albedo.fxgraph` | effects | 1 | adv 發光遮罩捲動泥地 dle 脈衝反照率著色器 | 自译·含未译词元 |
| ✗版本 | `aegisaurora.fxgraph` | effects | 1 | aegisaurora 著色器 | 自译·含未译词元 |
| ✅ | `afflictionscreenspacefog.fxgraph` | effects | 1 | affliction 螢幕空間霧著色器 | 自译·含未译词元 |
| ✗版本/P0 | `afterimage.fxgraph` | effects | 2 | afterimage 著色器 | 自译·含未译词元 |
| ✅ | `afterimage_sand.fxgraph` | effects | 1 | afterimage 沙著色器 | 自译·含未译词元 |
| ✅ | `agf_filthgradient.fxgraph` | environment | 1 | agffilth 漸層著色器 | 自译·含未译词元 |
| ✗P0 | `agf_myceliumblend.fxgraph` | environment | 1 | agfmycelium 混合著色器 | 自译·含未译词元 |
| ✗经济 | `agg_flowingblood.fxgraph` | environment | 1 | agg 流動內 g 血液著色器 | 自译·含未译词元 |
| ✗P0 | `aggorat_bloodgradient.fxgraph` | environment | 1 | aggorat 血液漸層著色器 | 自译·含未译词元 |
| ✗版本 | `aggorat_sacrificial.fxgraph` | environment | 1 | aggoratsacrificial 著色器 | 自译·含未译词元 |
| ✅ | `agt_desertdust.fxgraph` | environment | 1 | agtdesert 塵土著色器 | 自译·含未译词元 |
| ✗P0/版本 | `aimtargetposition.fxgraph` | effects | 2 | aimtarget 位置著色器 | 自译·含未译词元 |
| ✗版本 | `air.fxgraph` | effects | 1 | air 著色器 | 自译·含未译词元 |
| ✗P0 | `airresistancemultiplier.fxgraph` | effects | 1 | airresistance 多重 plier 著色器 | 自译·含未译词元 |
| ✗版本 | `alb.fxgraph` | effects | 2 | alb 著色器 | 自译·含未译词元 |
| ✗版本 | `albedo2col_byalpha.fxgraph` | effects | 1 | 反照率 2 色按透明著色器 | 自译(词表) |
| ✗版本 | `albedo_coloroverride.fxgraph` | effects | 1 | 反照率色覆寫著色器 | 自译(词表) |
| ✗版本 | `albedo_multiply_byresource.fxgraph` | effects | 1 | 反照率相乘依 resource 著色器 | 自译·含未译词元 |
| ✗版本 | `albedo_radialmulti.fxgraph` | effects | 1 | 反照率輻射多重著色器 | 自译(词表) |
| ✅ | `albedoadd_tex.fxgraph` | effects | 1 | 反照率疊加紋理著色器 | 自译(词表) |
| ✗版本 | `albedoemishueshift_byalpha_prelight.fxgraph` | effects | 1 | 反照率 emis 色調偏移按透明前置光照著色器 | 自译·含未译词元 |
| ✗版本 | `albedoemissaturation_byalpha.fxgraph` | effects | 1 | 反照率 emis 飽和度按透明著色器 | 自译·含未译词元 |
| ✗版本 | `albedohueshift_byalpha.fxgraph` | effects | 1 | 反照率色調偏移按透明著色器 | 自译(词表) |
| ✗版本 | `albedohueshift_byalpha_prelight.fxgraph` | effects | 1 | 反照率色調偏移按透明前置光照著色器 | 自译(词表) |
| ✗版本 | `albedohueshift_bytime.fxgraph` | effects | 1 | 反照率色調偏移隨時間著色器 | 自译(词表) |
| ✗版本 | `albedohueshift_fromalpha.fxgraph` | effects | 1 | 反照率色調偏移由透明著色器 | 自译(词表) |
| ✗版本 | `albedohueshift_fromalpha_prelight.fxgraph` | effects | 1 | 反照率色調偏移由透明前置光照著色器 | 自译(词表) |
| ✗版本 | `albedohueshift_fromalpha_prelightfinal.fxgraph` | effects | 1 | 反照率色調偏移由透明前置光照最終著色器 | 自译(词表) |
| ✗版本 | `albedomulti_byalpha.fxgraph` | effects | 1 | 反照率多重按透明著色器 | 自译(词表) |
| ✗版本 | `albedomulti_byalpha_texturinginit.fxgraph` | effects | 1 | 反照率多重按透明紋理初始著色器 | 自译(词表) |
| ✗版本 | `albedomulti_fromalpha.fxgraph` | effects | 1 | 反照率多重由透明著色器 | 自译(词表) |
| ✗版本 | `albedomulti_fromalpha_prelight.fxgraph` | effects | 1 | 反照率多重由透明前置光照著色器 | 自译(词表) |
| ✗版本 | `albedomulti_height.fxgraph` | effects | 1 | 反照率多重高度著色器 | 自译(词表) |
| ✗版本 | `albedomulti_height_prelightfinal.fxgraph` | effects | 2 | 反照率多重高度前置光照最終著色器 | 自译(词表) |
| ✅ | `albedomulti_tex.fxgraph` | effects | 1 | 反照率多重紋理著色器 | 自译(词表) |
| ✅ | `albedomulti_tex_texturinginit.fxgraph` | effects | 1 | 反照率多重紋理紋理初始著色器 | 自译(词表) |
| ✗P0 | `albedomultibyproximity.fxgraph` | effects | 1 | 反照率多重依 proximity 著色器 | 自译·含未译词元 |
| ✗版本 | `albedooverwrite.fxgraph` | effects | 1 | 反照率上方 write 著色器 | 自译·含未译词元 |
| ✗版本 | `albedosaturation.fxgraph` | effects | 1 | 反照率飽和度著色器 | 自译(词表) |
| ✗版本 | `albedosaturation_byalpha.fxgraph` | effects | 1 | 反照率飽和度按透明著色器 | 自译(词表) |
| ✗版本 | `albedosaturation_bytime.fxgraph` | effects | 1 | 反照率飽和度隨時間著色器 | 自译(词表) |
| ✗版本 | `albedosaturation_height.fxgraph` | effects | 1 | 反照率飽和度高度著色器 | 自译(词表) |
| ✗版本 | `albedosss_radialmulti.fxgraph` | effects | 1 | 反照率次表面散射輻射多重著色器 | 自译(词表) |
| ✗P0 | `along_groundprojected.fxgraph` | effects | 1 | 沿地面投射 ed 著色器 | 自译·含未译词元 |
| ✗P0 | `alongdirectioncone.fxgraph` | effects | 1 | 沿方向錐著色器 | 自译(词表) |
| ✗版本 | `alpha.fxgraph` | effects | 1 | 透明著色器 | 自译(词表) |
| ✗版本 | `alpha_bylum.fxgraph` | effects | 1 | 透明依 lum 著色器 | 自译·含未译词元 |
| ✗版本 | `alpha_driver.fxgraph` | effects | 1 | 透明 driver 著色器 | 自译·含未译词元 |
| ✗版本 | `alpha_emitalpha.fxgraph` | effects | 1 | 透明發射透明著色器 | 自译(词表) |
| ✗版本 | `alpha_extradecay.fxgraph` | effects | 1 | 透明額外 decay 著色器 | 自译·含未译词元 |
| ✗经济 | `alpha_fade.fxgraph` | effects | 1 | 透明淡出著色器 | 自译(词表) |
| ✅ | `alpha_fadebyscenecolliders.fxgraph` | effects | 1 | 透明淡出依 scene 色 liders 著色器 | 自译·含未译词元 |
| ✗版本 | `alpha_invert.fxgraph` | effects | 1 | 透明內 vert 著色器 | 自译·含未译词元 |
| ✗P0 | `alpha_lifetime_contactfade.fxgraph` | effects | 1 | 透明生命期接觸淡出著色器 | 自译(词表) |
| ✗P0 | `alpha_lifetime_mask.fxgraph` | effects | 1 | 透明生命期遮罩著色器 | 自译(词表) |
| ✗P0 | `alpha_lifetime_mask_prelight.fxgraph` | effects | 1 | 透明生命期遮罩前置光照著色器 | 自译(词表) |
| ✗P0 | `alpha_lifetime_mask_texturing.fxgraph` | effects | 1 | 透明生命期遮罩紋理著色器 | 自译(词表) |
| ✗版本 | `alpha_mod.fxgraph` | effects | 1 | 透明 mod 著色器 | 自译·含未译词元 |
| ✗版本 | `alpha_muddle_bymask.fxgraph` | effects | 1 | 透明泥地 dle 依遮罩著色器 | 自译·含未译词元 |
| ✗版本 | `alpha_muddle_bymasklum.fxgraph` | effects | 1 | 透明泥地 dle 依遮罩 lum 著色器 | 自译·含未译词元 |
| ✗版本 | `alpha_multi.fxgraph` | effects | 1 | 透明多重著色器 | 自译(词表) |
| ✗版本 | `alpha_multiply.fxgraph` | effects | 1 | 透明相乘著色器 | 自译(词表) |
| ✅ | `alpha_multiply_areastate.fxgraph` | effects | 1 | 透明相乘 areastate 著色器 | 自译·含未译词元 |
| ✅ | `alpha_multiply_timeline.fxgraph` | effects | 1 | 透明相乘時間軸著色器 | 自译(词表) |
| ✗版本 | `alpha_objectscale_mask.fxgraph` | effects | 1 | 透明物體縮放遮罩著色器 | 自译(词表) |
| ✗版本 | `alpha_overluminance.fxgraph` | effects | 1 | 透明上方 lu 最小 ance 著色器 | 自译·含未译词元 |
| ✗经济 | `alpha_roof_fade.fxgraph` | effects | 1 | 透明屋頂淡出著色器 | 自译(词表) |
| ✗版本 | `alpha_saturate.fxgraph` | effects | 1 | 透明 saturate 著色器 | 自译·含未译词元 |
| ✗版本 | `alpha_smoothstep.fxgraph` | effects | 2 | 透明平滑階著色器 | 自译(词表) |
| ✗版本 | `alpha_smoothstep_prelight.fxgraph` | effects | 2 | 透明平滑階前置光照著色器 | 自译(词表) |
| ✗版本 | `alpha_smoothstepfade.fxgraph` | effects | 1 | 透明平滑階淡出著色器 | 自译(词表) |
| ✗版本 | `alpha_switch.fxgraph` | effects | 1 | 透明 switch 著色器 | 自译·含未译词元 |
| ✗版本 | `alpha_terraindistance.fxgraph` | effects | 1 | 透明 ter 降雨距離著色器 | 自译·含未译词元 |
| ✗版本 | `alpha_texture_mask.fxgraph` | effects | 1 | 透明紋理遮罩著色器 | 自译(词表) |
| ✗P0 | `alpha_traildistance_mask.fxgraph` | effects | 1 | 透明軌跡距離遮罩著色器 | 自译(词表) |
| ✗版本 | `alpha_trailgradient_mask.fxgraph` | effects | 1 | 透明軌跡漸層遮罩著色器 | 自译(词表) |
| ✗版本 | `alpha_trailphase_mask.fxgraph` | effects | 1 | 透明軌跡相位遮罩著色器 | 自译(词表) |
| ✗版本 | `alpha_trailwidth_mask.fxgraph` | effects | 1 | 透明軌跡寬度遮罩著色器 | 自译(词表) |
| ✗P0 | `alpha_trailwidth_mask_spline.fxgraph` | effects | 1 | 透明軌跡寬度遮罩 sp 線著色器 | 自译·含未译词元 |
| ◐1/2 | `alpha_travellingfade.fxgraph` | effects | 2 | 透明 travell 內 g 淡出著色器 | 自译·含未译词元 |
| ✗版本 | `alpha_tweaks.fxgraph` | effects | 1 | 透明 tweaks 著色器 | 自译·含未译词元 |
| ✅ | `alphabysigilstages.fxgraph` | effects | 2 | 透明依印記 stages 著色器 | 自译·含未译词元 |
| ✗版本 | `alphaerosion.fxgraph` | effects | 1 | 透明侵蝕著色器 | 自译(词表) |
| ✗版本 | `alphafade_bias.fxgraph` | effects | 1 | 透明淡出偏置著色器 | 自译(词表) |
| ✗版本 | `alphafromemissive.fxgraph` | effects | 1 | 透明自自發光著色器 | 自译(词表) |
| ✗版本 | `alphamask.fxgraph` | effects | 1 | 透明遮罩著色器 | 自译(词表) |
| ✗版本 | `alphamulti_albedo.fxgraph` | effects | 1 | 透明多重反照率著色器 | 自译(词表) |
| ✗版本 | `alphamulti_albedo_prelight.fxgraph` | effects | 1 | 透明多重反照率前置光照著色器 | 自译(词表) |
| ✗版本 | `alphamulti_emissive_prelight.fxgraph` | effects | 1 | 透明多重自發光前置光照著色器 | 自译(词表) |
| ✗版本 | `alphasurfaceripples.fxgraph` | environment | 1 | 透明面漣漪著色器 | 既有对照 |
| ✗版本 | `alphatestconvert.fxgraph` | effects | 1 | 透明測試 convert 著色器 | 自译·含未译词元 |
| ✗版本 | `alphatestnoscaling.fxgraph` | effects | 1 | 透明測試不 scal 內 g 著色器 | 自译·含未译词元 |
| ✗P0 | `alphatestoperation.fxgraph` | effects | 1 | 透明測試 o 每 ation 著色器 | 自译·含未译词元 |
| ✗版本 | `alphatestthresh.fxgraph` | effects | 1 | 透明測試 thresh 著色器 | 自译·含未译词元 |
| ✗经济 | `alva_dissolve.fxgraph` | effects | 1 | alva 消散著色器 | 自译·含未译词元 |
| ✗版本 | `ambient.fxgraph` | effects | 1 | ambient 著色器 | 自译·含未译词元 |
| ◐2/4 | `ancestorfade.fxgraph` | effects | 4 | ances 至 r 淡出著色器 | 自译·含未译词元 |
| ✗版本 | `ancestorslam.fxgraph` | effects | 1 | ances 至 rslam 著色器 | 自译·含未译词元 |
| ✗P0 | `ancestorwarcry.fxgraph` | effects | 1 | ances 至 rwarcry 著色器 | 自译·含未译词元 |
| ✗P0 | `ancestorwarcry_f.fxgraph` | effects | 1 | ances 至 rwarcryf 著色器 | 自译·含未译词元 |
| ✗经济 | `ancientorder_spiritfade.fxgraph` | effects | 1 | ancien 至 rder 靈魂淡出著色器 | 自译·含未译词元 |
| ✗P0 | `angular_drag.fxgraph` | leagues | 1 | angulardrag 著色器 | 自译·含未译词元 |
| ✗P0 | `angularvelocityrandomrotation.fxgraph` | effects | 1 | angular 速度隨機旋轉著色器 | 自译·含未译词元 |
| ✗P0 | `animatedmeshemitter.fxgraph` | effects | 1 | 動畫網格發射器著色器 | 自译(词表) |
| ✗P0 | `animation_animationdata.fxgraph` | effects | 1 | 動畫動畫數據著色器 | 自译(词表) |
| ✗P0 | `animation_dynamictime.fxgraph` | effects | 1 | 動畫動態時間著色器 | 自译(词表) |
| ✗P0 | `animation_epkstacks.fxgraph` | effects | 1 | 動畫 EPKstacks 著色器 | 自译·含未译词元 |
| ✗P0 | `animation_epktime.fxgraph` | effects | 1 | 動畫 EPK 時間著色器 | 自译(词表) |
| ✗P0 | `animation_particletime.fxgraph` | effects | 4 | 動畫粒子時間著色器 | 自译(词表) |
| ✗P0 | `animation_plinth_liquid.fxgraph` | effects | 1 | 動畫 pl 內 th 液體著色器 | 自译·含未译词元 |
| ✗P0 | `animation_resources.fxgraph` | effects | 1 | 動畫 resources 著色器 | 自译·含未译词元 |
| ✗P0 | `animation_starttime.fxgraph` | effects | 1 | 動畫起始時間著色器 | 自译(词表) |
| ✗P0 | `animation_timeline.fxgraph` | effects | 6 | 動畫時間軸著色器 | 自译(词表) |
| ✗P0 | `animation_to_vertexcolor.fxgraph` | effects | 1 | 動畫至頂點色著色器 | 自译(词表) |
| ✗P0 | `animation_tochannel.fxgraph` | effects | 1 | 動畫寫入通道著色器 | 自译(词表) |
| ✗P0 | `animation_tochannel_prelight.fxgraph` | effects | 2 | 動畫寫入通道前置光照著色器 | 自译(词表) |
| ✗P0 | `animation_tochannelhueshift.fxgraph` | effects | 1 | 動畫寫入通道色調偏移著色器 | 自译(词表) |
| ✗P0 | `animation_tovertexchannel.fxgraph` | effects | 1 | 動畫至頂點通道著色器 | 自译(词表) |
| ✗P0 | `animation_tovtxmask.fxgraph` | effects | 1 | 動畫至頂點遮罩著色器 | 自译(词表) |
| ✗P0 | `animation_volcanoctrl.fxgraph` | effects | 1 | 動畫 volca 不控制著色器 | 自译·含未译词元 |
| ✗P0 | `animationctrls.fxgraph` | effects | 2 | 動畫控制著色器 | 自译(词表) |
| ✗版本 | `anisotropicspecular.fxgraph` | effects | 1 | anisotropic 高光著色器 | 自译·含未译词元 |
| ✗版本 | `ant_dustgradient.fxgraph` | environment | 1 | ant 塵土漸層著色器 | 自译·含未译词元 |
| ✗P0 | `antigravity.fxgraph` | effects | 1 | antigravity 著色器 | 自译·含未译词元 |
| ✗版本 | `ao_emissive_hdr.fxgraph` | effects | 2 | AO 自發光 HDR 著色器 | 自译(词表) |
| ✗版本/P0 | `ao_emissive_hdr_texturing.fxgraph` | effects | 2 | AO 自發光 HDR 紋理著色器 | 自译(词表) |
| ✗版本 | `ao_glow.fxgraph` | effects | 1 | AO 發光著色器 | 自译(词表) |
| ✗版本 | `ao_glow_byalpha.fxgraph` | effects | 1 | AO 發光按透明著色器 | 自译(词表) |
| ✗版本 | `ao_glow_height.fxgraph` | effects | 1 | AO 發光高度著色器 | 自译(词表) |
| ✗版本 | `ao_roughness.fxgraph` | effects | 1 | AO 粗糙 ness 著色器 | 自译·含未译词元 |
| ✗版本 | `aotex.fxgraph` | effects | 1 | 環境光遮蔽紋理著色器 | 自译(词表) |
| ✗版本 | `arcane_cloak.fxgraph` | effects | 1 | 奧術 cloak 著色器 | 自译·含未译词元 |
| ✗版本 | `arcane_cloak_scalemoveuv.fxgraph` | effects | 1 | 奧術 cloak 縮放移 UV 著色器 | 自译·含未译词元 |
| ✗版本 | `arcane_col_rgb_layer2.fxgraph` | effects | 1 | 奧術色 RGB layer2 著色器 | 自译·含未译词元 |
| ✗版本 | `arcane_col_rgb_layer3.fxgraph` | effects | 1 | 奧術色 RGB layer3 著色器 | 自译·含未译词元 |
| ✗版本 | `arcane_col_rgb_mult.fxgraph` | effects | 1 | 奧術色 RGB 相乘著色器 | 自译(词表) |
| ✅ | `archnemesis_scorchdecal.fxgraph` | effects | 1 | archnemesisscorch 貼花著色器 | 自译·含未译词元 |
| ✗P2 | `archnemesis_wpskin.fxgraph` | effects | 1 | archnemesis 世界位置皮膚著色器 | 自译·含未译词元 |
| ✗版本 | `arcticfrost.fxgraph` | effects | 1 | arctic 霜著色器 | 自译·含未译词元 |
| ✗P0 | `arcticwolf_override.fxgraph` | effects | 1 | arcticwolf 覆寫著色器 | 自译·含未译词元 |
| ✗P0 | `arcticwolf_override_base.fxgraph` | effects | 1 | arcticwolf 覆寫基礎著色器 | 自译·含未译词元 |
| ✗P0 | `arcticwolf_override_translucency.fxgraph` | effects | 1 | arcticwolf 覆寫 translucency 著色器 | 自译·含未译词元 |
| ✗P0 | `arcticwolf_tochannel.fxgraph` | effects | 1 | arcticwolf 寫入通道著色器 | 自译·含未译词元 |
| ✗P0 | `armorcrumblingctrl.fxgraph` | effects | 1 | armorcrumbl 內 g 控制著色器 | 自译·含未译词元 |
| ✗P0 | `armorfx_ctrls.fxgraph` | effects | 1 | armor 特效控制著色器 | 自译·含未译词元 |
| ✅ | `armour_glow.fxgraph` | effects | 1 | 護甲發光著色器 | 自译(词表) |
| ✗版本 | `armour_shader_tweaks_demonic.fxgraph` | effects | 1 | 護甲著色器 tweaksdemonic 著色器 | 自译·含未译词元 |
| ✗版本 | `armour_shader_tweaks_pandemonium.fxgraph` | effects | 1 | 護甲著色器 tweaksp 與 emonium 著色器 | 自译·含未译词元 |
| ✗版本 | `armour_stain.fxgraph` | effects | 1 | 護甲 sta 內著色器 | 自译·含未译词元 |
| ✗版本 | `armourmasking.fxgraph` | effects | 1 | 護甲遮罩內 g 著色器 | 自译·含未译词元 |
| ✗版本 | `arrow_ammo_type.fxgraph` | effects | 1 | arrowammotype 著色器 | 自译·含未译词元 |
| ✗P0 | `arrow_backdrop.fxgraph` | effects | 1 | arrow 後 drop 著色器 | 自译·含未译词元 |
| ✗版本 | `ashy.fxgraph` | effects | 1 | 灰燼 y 著色器 | 自译·含未译词元 |
| ✗P0 | `assembleandshatter.fxgraph` | effects | 1 | assemble 與碎裂著色器 | 自译·含未译词元 |
| ✗版本 | `assemblemace.fxgraph` | effects | 1 | assemblemace 著色器 | 自译·含未译词元 |
| ✗P0 | `assemblerotation.fxgraph` | effects | 1 | assemble 旋轉著色器 | 自译·含未译词元 |
| ✗版本 | `at_2.fxgraph` | effects | 1 | at2 著色器 | 自译·含未译词元 |
| ✗版本 | `at_pjkz.fxgraph` | effects | 1 | atpjkz 著色器 | 自译·含未译词元 |
| ✗版本 | `atlassymbols.fxgraph` | effects | 1 | 圖集 symbols 著色器 | 自译·含未译词元 |
| ✗P0 | `atlastentacle.fxgraph` | effects | 1 | 圖集 tentacle 著色器 | 自译·含未译词元 |
| ✗版本 | `atlaswires.fxgraph` | effects | 1 | 圖集 wires 著色器 | 自译·含未译词元 |
| ✗版本 | `atmosphericperspective.fxgraph` | environment | 1 | atmospheric 每高光 tive 著色器 | 自译·含未译词元 |
| ✗版本 | `attract_player_to_object.fxgraph` | effects | 1 | attractplayer 至物體著色器 | 自译·含未译词元 |
| ✗经济 | `aura_crtl.fxgraph` | effects | 1 | 光環 crtl 著色器 | 自译·含未译词元 |
| ✗P0 | `auraaffected.fxgraph` | effects | 1 | 光環 affected 著色器 | 自译·含未译词元 |
| ✗P0 | `auramesh.fxgraph` | effects | 1 | 光環網格著色器 | 自译(词表) |
| ✗P0 | `auramesh_angle.fxgraph` | effects | 1 | 光環網格 angle 著色器 | 自译·含未译词元 |
| ✗版本 | `baby_blood.fxgraph` | effects | 1 | ba 依血液著色器 | 自译·含未译词元 |
| ✗版本 | `ball_inside.fxgraph` | effects | 1 | b 全內著色器 | 自译·含未译词元 |
| ✗版本 | `ball_inside_fsnl.fxgraph` | effects | 1 | b 全內 fsnl 著色器 | 自译·含未译词元 |
| ✗版本 | `ball_inside_fsnl2y.fxgraph` | effects | 1 | b 全內 fsnl2 y 著色器 | 自译·含未译词元 |
| ✗版本 | `ball_outer.fxgraph` | effects | 1 | b 全外層著色器 | 自译·含未译词元 |
| ✗版本 | `ballgraph.fxgraph` | effects | 1 | b 全圖著色器 | 自译·含未译词元 |
| ✗版本 | `bannerelement_fire.fxgraph` | effects | 1 | bannerelement 火焰著色器 | 自译·含未译词元 |
| ✗版本 | `bannerelement_ice.fxgraph` | effects | 1 | bannerelement 冰著色器 | 自译·含未译词元 |
| ✗版本 | `bannerelement_lightning.fxgraph` | effects | 1 | bannerelement 閃電著色器 | 自译·含未译词元 |
| ✅ | `bannerfade.fxgraph` | effects | 1 | banner 淡出著色器 | 自译·含未译词元 |
| ✅ | `bannerglow.fxgraph` | effects | 1 | banner 發光著色器 | 自译·含未译词元 |
| ✗P0 | `banners_emblem.fxgraph` | environment | 1 | bannersemblem 著色器 | 自译·含未译词元 |
| ✗P0 | `banners_fabric.fxgraph` | environment | 1 | bannersfabric 著色器 | 自译·含未译词元 |
| ✗P0 | `banners_form.fxgraph` | environment | 1 | bannersform 著色器 | 自译·含未译词元 |
| ✗P0 | `banners_grime.fxgraph` | environment | 1 | bannersgrime 著色器 | 自译·含未译词元 |
| ✗P0 | `banners_pattern.fxgraph` | environment | 1 | banners 圖樣著色器 | 自译·含未译词元 |
| ✅ | `banners_subsurface.fxgraph` | environment | 1 | banners 子面著色器 | 自译·含未译词元 |
| ✗版本 | `barrier.fxgraph` | effects | 1 | barrier 著色器 | 自译·含未译词元 |
| ✅ | `barrierfade_tlp.fxgraph` | effects | 1 | barrier 淡出 tlp 著色器 | 自译·含未译词元 |
| ✗版本 | `base.fxgraph` | effects | 1 | 基礎著色器 | 自译(词表) |
| ✗P0 | `basectrls.fxgraph` | effects | 1 | 基礎控制著色器 | 自译(词表) |
| ✗P0 | `baseelevation.fxgraph` | effects | 2 | 基礎 elevation 著色器 | 自译·含未译词元 |
| ✗P0 | `basematerial.fxgraph` | effects | 1 | 基礎材質著色器 | 自译(词表) |
| ✗P0 | `basematerial_phys.fxgraph` | effects | 1 | 基礎材質 phys 著色器 | 自译·含未译词元 |
| ✗版本 | `basic_alphalumatex.fxgraph` | effects | 1 | 基礎透明 luma 紋理著色器 | 自译·含未译词元 |
| ✗版本 | `basic_colour_lunar.fxgraph` | effects | 1 | 基礎色 lunar 著色器 | 自译·含未译词元 |
| ✗版本 | `basic_colourmip.fxgraph` | effects | 1 | 基礎色 MIP 著色器 | 自译(词表) |
| ✗版本 | `basic_colournovtxdata.fxgraph` | effects | 1 | 基礎色不頂點數據著色器 | 自译(词表) |
| ✗版本 | `basic_colournovtxdata_clamp.fxgraph` | effects | 1 | 基礎色不頂點數據鉗制著色器 | 自译(词表) |
| ✗版本 | `basic_colournovtxdata_env.fxgraph` | effects | 1 | 基礎色不頂點數據環境著色器 | 自译(词表) |
| ✗版本 | `basic_flipbook.fxgraph` | effects | 1 | 基礎翻書動畫著色器 | 自译(词表) |
| ✗版本 | `basic_flipbookloop.fxgraph` | effects | 3 | 基礎翻書動畫循環著色器 | 自译(词表) |
| ✗版本 | `basic_flipbooklooppbr.fxgraph` | effects | 1 | 基礎翻書動畫循環 PBR 著色器 | 自译(词表) |
| ✗版本 | `basic_flipbookpbr.fxgraph` | effects | 1 | 基礎翻書動畫 PBR 著色器 | 自译(词表) |
| ✗版本 | `basic_flipbooksmoke_vertr.fxgraph` | effects | 1 | 基礎翻書動畫煙 vertr 著色器 | 自译·含未译词元 |
| ✗版本 | `basic_slash.fxgraph` | effects | 1 | 基礎 sl 灰燼著色器 | 自译·含未译词元 |
| ✗版本 | `basic_wavescroll.fxgraph` | effects | 1 | 基礎波 croll 著色器 | 自译·含未译词元 |
| ✗版本 | `basiccolour.fxgraph` | effects | 1 | 基礎色著色器 | 自译(词表) |
| ✗版本 | `basiccolour_alpha.fxgraph` | effects | 1 | 基礎色透明著色器 | 自译(词表) |
| ✗版本 | `basiccolour_border.fxgraph` | effects | 1 | 基礎色邊界著色器 | 自译(词表) |
| ✗版本 | `basiccolour_clamp.fxgraph` | effects | 1 | 基礎色鉗制著色器 | 自译(词表) |
| ✗版本 | `basiccolour_mirror.fxgraph` | effects | 1 | 基礎色鏡像著色器 | 自译(词表) |
| ✗P0 | `basiccolour_novertex.fxgraph` | effects | 1 | 基礎色不頂點著色器 | 自译(词表) |
| ✗版本 | `basiccolour_rgbasplit.fxgraph` | effects | 1 | 基礎色 RGBasplit 著色器 | 自译·含未译词元 |
| ✗版本 | `basiccolour_solidcolor.fxgraph` | effects | 1 | 基礎色實體色著色器 | 自译(词表) |
| ✗版本 | `basiccolourdispersion.fxgraph` | effects | 1 | 基礎色 dis 每 sion 著色器 | 自译·含未译词元 |
| ✗版本 | `basiccolourlod.fxgraph` | effects | 1 | 基礎色 LOD 著色器 | 自译(词表) |
| ✗版本 | `basiccolournormalspec.fxgraph` | effects | 1 | 基礎色正常高光著色器 | 自译(词表) |
| ✗版本 | `basiccolournormalspec_clamp.fxgraph` | effects | 1 | 基礎色正常高光鉗制著色器 | 自译(词表) |
| ✗版本 | `basiccolournormalspec_mirroronce.fxgraph` | effects | 1 | 基礎色正常高光鏡像單次著色器 | 自译(词表) |
| ✗版本 | `basiccolournormalspectiled.fxgraph` | effects | 1 | 基礎色正常高光平鋪 d 著色器 | 自译·含未译词元 |
| ✗版本 | `basiccolourwithchormaabb.fxgraph` | effects | 1 | 基礎色帶 chormaabb 著色器 | 自译·含未译词元 |
| ✗版本 | `basicfade_fresnel.fxgraph` | effects | 1 | 基礎淡出菲涅爾著色器 | 自译(词表) |
| ✗版本 | `basicfade_luminance.fxgraph` | effects | 1 | 基礎淡出 lu 最小 ance 著色器 | 自译·含未译词元 |
| ✗版本 | `basicpbr.fxgraph` | effects | 3 | 基礎 PBR 著色器 | 自译(词表) |
| ✗版本 | `basicpbrspeccolouralpha.fxgraph` | effects | 1 | 基礎 PBR 高光色透明著色器 | 自译(词表) |
| ✗版本 | `basicwater.fxgraph` | effects | 1 | 基礎水著色器 | 自译(词表) |
| ✗版本 | `basicwaterminus.fxgraph` | environment | 1 | 基礎水面遮減著色器 | 既有对照 |
| ✗P0 | `bat_fly.fxgraph` | effects | 2 | batfly 著色器 | 自译·含未译词元 |
| ✗版本 | `battleroot_state.fxgraph` | effects | 1 | battlerootstate 著色器 | 自译·含未译词元 |
| ✗版本 | `bcr_blightglow.fxgraph` | environment | 1 | bcrb 光發光著色器 | 自译·含未译词元 |
| ✗版本 | `bcr_dustlayer.fxgraph` | environment | 1 | bcr 塵土 layer 著色器 | 自译·含未译词元 |
| ✗版本 | `bcr_wetness.fxgraph` | environment | 1 | bcr 濕潤著色器 | 自译·含未译词元 |
| ✗P0 | `beam_source_lock.fxgraph` | effects | 1 | 光束 source 鎖定著色器 | 自译·含未译词元 |
| ✗版本 | `beam_trailc.fxgraph` | effects | 1 | 光束軌跡 c 著色器 | 自译·含未译词元 |
| ✗版本 | `beamedge.fxgraph` | effects | 1 | 光束邊緣著色器 | 自译(词表) |
| ✗版本 | `beamgeometry.fxgraph` | effects | 1 | 光束 geometry 著色器 | 自译·含未译词元 |
| ✗P0 | `beamtornado.fxgraph` | effects | 1 | 光束龍捲風著色器 | 自译(词表) |
| ✗版本 | `beamuvfix.fxgraph` | effects | 1 | 光束 UV 修正著色器 | 自译(词表) |
| ✗版本 | `beamuvfix2.fxgraph` | effects | 1 | 光束 UV 修正 2 著色器 | 自译(词表) |
| ✗P0 | `beastreaction.fxgraph` | effects | 4 | beastreaction 著色器 | 自译·含未译词元 |
| ✗P0 | `beastreaction_compute.fxgraph` | effects | 5 | beastreactioncompute 著色器 | 自译·含未译词元 |
| ✗P0 | `beatingheart.fxgraph` | effects | 1 | beat 內 gheart 著色器 | 自译·含未译词元 |
| ✗版本 | `bell_freeze.fxgraph` | effects | 2 | 鐘形 freeze 著色器 | 自译·含未译词元 |
| ✗版本/P0 | `bellhit_echo.fxgraph` | effects | 2 | 鐘形擊中回盪著色器 | 自译(词表) |
| ✗版本 | `bellhit_echoblur.fxgraph` | effects | 1 | 鐘形擊中回盪模糊著色器 | 自译(词表) |
| ✗版本/P0 | `bellhit_echoshake.fxgraph` | effects | 2 | 鐘形擊中回盪 shake 著色器 | 自译·含未译词元 |
| ✗P0 | `bellhit_mp_echo.fxgraph` | effects | 1 | 鐘形擊中 mp 回盪著色器 | 自译·含未译词元 |
| ✗版本 | `bellhit_mp_echoblur.fxgraph` | effects | 1 | 鐘形擊中 mp 回盪模糊著色器 | 自译·含未译词元 |
| ✗P0 | `bellhit_mp_echoshake.fxgraph` | effects | 1 | 鐘形擊中 mp 回盪 shake 著色器 | 自译·含未译词元 |
| ✗版本 | `bellstate_mask.fxgraph` | effects | 2 | 鐘形 state 遮罩著色器 | 自译·含未译词元 |
| ✗版本 | `bg.fxgraph` | effects | 2 | bg 著色器 | 自译·含未译词元 |
| ✅ | `bgy_dirtgradient.fxgraph` | environment | 1 | bgydirt 漸層著色器 | 自译·含未译词元 |
| ✗版本 | `biofilm_vein_glow.fxgraph` | effects | 1 | biofilmve 內發光著色器 | 自译·含未译词元 |
| ✗P0 | `bird_fly.fxgraph` | effects | 1 | birdfly 著色器 | 自译·含未译词元 |
| ✅ | `bkc_addiridescence.fxgraph` | effects | 1 | bkc 疊加 iridescence 著色器 | 自译·含未译词元 |
| ✗版本 | `black.fxgraph` | effects | 1 | 黑著色器 | 自译(词表) |
| ✗版本 | `black_coloronly.fxgraph` | effects | 1 | 黑色僅著色器 | 自译(词表) |
| ✅ | `blackdoubtreveal.fxgraph` | effects | 1 | 黑 doubt 顯現著色器 | 自译·含未译词元 |
| ✗版本 | `blackhole.fxgraph` | effects | 2 | 黑 hole 著色器 | 自译·含未译词元 |
| ✗版本 | `blackhole_armour.fxgraph` | effects | 1 | 黑 hole 護甲著色器 | 自译·含未译词元 |
| ✗版本 | `blackhole_suck.fxgraph` | effects | 1 | 黑 hole 吸入著色器 | 自译·含未译词元 |
| ✗版本 | `blendtexheight.fxgraph` | effects | 1 | 混合紋理高度著色器 | 自译(词表) |
| ✗版本 | `blinkring.fxgraph` | effects | 1 | bl 內 k 環著色器 | 自译·含未译词元 |
| ✗P0 | `bloating.fxgraph` | effects | 1 | bloat 內 g 著色器 | 自译·含未译词元 |
| ◐1/2 | `blood.fxgraph` | effects | 2 | 血液著色器 | 自译(词表) |
| ✗版本 | `blood_bar_dynamic.fxgraph` | effects | 1 | 血液 bar 動態著色器 | 自译·含未译词元 |
| ✗版本 | `blood_frenzy.fxgraph` | effects | 1 | 血液 frenzy 著色器 | 自译·含未译词元 |
| ✗版本 | `blood_mask.fxgraph` | effects | 2 | 血液遮罩著色器 | 自译(词表) |
| ✗版本 | `blood_pool.fxgraph` | effects | 2 | 血液 pool 著色器 | 自译·含未译词元 |
| ✗P0 | `blood_runes.fxgraph` | leagues | 1 | 血液符文 s 著色器 | 自译·含未译词元 |
| ✗版本 | `blood_shape.fxgraph` | effects | 1 | 血液 shape 著色器 | 自译·含未译词元 |
| ✗版本 | `blood_skin.fxgraph` | effects | 1 | 血液皮膚著色器 | 自译(词表) |
| ✗版本 | `blood_skin_2ndpass.fxgraph` | effects | 1 | 血液皮膚 2 nd 遍著色器 | 自译·含未译词元 |
| ✗版本 | `blood_stain.fxgraph` | effects | 1 | 血液 sta 內著色器 | 自译·含未译词元 |
| ✗P0 | `blood_statue.fxgraph` | effects | 2 | 血液 statue 著色器 | 自译·含未译词元 |
| ✗版本 | `blood_tree.fxgraph` | effects | 1 | 血液樹木著色器 | 自译(词表) |
| ✗P0 | `blood_veins.fxgraph` | effects | 1 | 血液 ve 內 s 著色器 | 自译·含未译词元 |
| ✗版本 | `blooddecal_worldmask.fxgraph` | environment | 1 | 血液貼花世界遮罩著色器 | 自译(词表) |
| ✅ | `bloodmask.fxgraph` | effects | 1 | 血液遮罩著色器 | 自译(词表) |
| ✗版本 | `bloodmaskmultiplicative.fxgraph` | environment | 1 | 血液遮罩相乘著色器 | 既有对照 |
| ✗版本 | `bloodopaque.fxgraph` | environment | 1 | 血液不透明著色器 | 既有对照 |
| ✗版本 | `bloodreveal_radial_particle.fxgraph` | effects | 1 | 血液顯現輻射粒子著色器 | 自译(词表) |
| ✗P0 | `bloodribbon_base.fxgraph` | effects | 1 | 血液緞帶基礎著色器 | 自译(词表) |
| ✗版本 | `bloodstainingtriplanar.fxgraph` | environment | 1 | 血液三面染色著色器 | 既有对照 |
| ✗版本 | `bloodwater.fxgraph` | effects | 1 | 血液水著色器 | 自译(词表) |
| ✗版本 | `blur_centerimpact.fxgraph` | effects | 1 | 模糊中心 impact 著色器 | 自译·含未译词元 |
| ✗版本 | `blur_centerobject.fxgraph` | effects | 3 | 模糊中心物體著色器 | 自译(词表) |
| ✗P0 | `blur_centerparticle.fxgraph` | effects | 1 | 模糊中心粒子著色器 | 自译(词表) |
| ✗版本 | `blur_direction.fxgraph` | effects | 1 | 模糊方向著色器 | 自译(词表) |
| ✗P0 | `blur_motionblur.fxgraph` | effects | 1 | 模糊 motion 模糊著色器 | 自译·含未译词元 |
| ✗版本 | `blur_point.fxgraph` | effects | 1 | 模糊 po 內 t 著色器 | 自译·含未译词元 |
| ✗版本 | `blur_ribbonparticles.fxgraph` | effects | 1 | 模糊緞帶粒子著色器 | 自译(词表) |
| ✗P0 | `blur_screenspace.fxgraph` | effects | 1 | 模糊螢幕空間著色器 | 自译(词表) |
| ✗版本 | `blur_sphere.fxgraph` | effects | 1 | 模糊球體著色器 | 自译(词表) |
| ✗版本 | `blur_sphere2.fxgraph` | effects | 1 | 模糊球體 2 著色器 | 自译(词表) |
| ✗P0 | `blur_ss.fxgraph` | effects | 1 | 模糊 ss 著色器 | 自译·含未译词元 |
| ✗版本 | `blur_worldnormals.fxgraph` | effects | 1 | 模糊世界正常 s 著色器 | 自译·含未译词元 |
| ✗版本 | `bnt_vertexheightalphablend.fxgraph` | environment | 1 | bnt 頂點高度透明混合著色器 | 自译·含未译词元 |
| ✗版本 | `bnt_worldspacewetnessgradient.fxgraph` | environment | 1 | bnt 世界空間濕潤漸層著色器 | 自译·含未译词元 |
| ✗版本 | `body_chargeup.fxgraph` | effects | 1 | bodychargeup 著色器 | 自译·含未译词元 |
| ✗版本 | `body_glow.fxgraph` | effects | 1 | body 發光著色器 | 自译·含未译词元 |
| ✗版本 | `bombparameters.fxgraph` | effects | 1 | bombparameters 著色器 | 自译·含未译词元 |
| ✗版本 | `bombpulsingglow.fxgraph` | effects | 1 | bombpuls 內 g 發光著色器 | 自译·含未译词元 |
| ✗版本 | `bombrandomrotation.fxgraph` | effects | 1 | bomb 隨機旋轉著色器 | 自译·含未译词元 |
| ✗版本 | `bombscaleheight.fxgraph` | effects | 1 | bomb 縮放高度著色器 | 自译·含未译词元 |
| ✗版本 | `bone_armour_sp.fxgraph` | effects | 1 | 骨護甲 sp 著色器 | 自译·含未译词元 |
| ✗版本 | `boneaxisalignedboxemitter.fxgraph` | effects | 1 | 骨 axisaligned 盒發射器著色器 | 自译·含未译词元 |
| ✅ | `boneblastrune.fxgraph` | effects | 1 | 骨 b 末符文著色器 | 自译·含未译词元 |
| ✗版本/P0 | `boneboxemitter.fxgraph` | effects | 2 | 骨盒發射器著色器 | 自译(词表) |
| ✗P0 | `bonecircleaxisemitter.fxgraph` | effects | 1 | 骨圓 axis 發射器著色器 | 自译·含未译词元 |
| ✗P0 | `bonecircleemitter.fxgraph` | effects | 1 | 骨圓發射器著色器 | 自译(词表) |
| ✗P0 | `bonecylinderaxisemitter.fxgraph` | effects | 1 | 骨圓柱 axis 發射器著色器 | 自译·含未译词元 |
| ✗P0 | `bonecylinderemitter.fxgraph` | effects | 1 | 骨圓柱發射器著色器 | 自译(词表) |
| ✗P0 | `bonedirectionallineemitter.fxgraph` | effects | 1 | 骨方向線發射器著色器 | 自译(词表) |
| ✗P0 | `bonedirectionalspeedlineemitter.fxgraph` | effects | 1 | 骨方向 speed 線發射器著色器 | 自译·含未译词元 |
| ✗P0 | `bonedirectionalspeedtubeemitter.fxgraph` | effects | 1 | 骨方向 speedtube 發射器著色器 | 自译·含未译词元 |
| ✗P0 | `bonelineemitter.fxgraph` | effects | 1 | 骨線發射器著色器 | 自译(词表) |
| ✗P0 | `bonepointemitter.fxgraph` | effects | 1 | 骨點發射器著色器 | 自译(词表) |
| ✗P0 | `bonepointemitter_centeredxy.fxgraph` | effects | 1 | 骨點發射器中心 edxy 著色器 | 自译·含未译词元 |
| ✗P0 | `bonepointemitter_custom.fxgraph` | effects | 1 | 骨點發射器自訂著色器 | 自译(词表) |
| ✅ | `bonesbloodmask.fxgraph` | effects | 3 | 骨 s 血液遮罩著色器 | 自译·含未译词元 |
| ✗P0 | `bonesphereemitter.fxgraph` | effects | 1 | 骨球體發射器著色器 | 自译(词表) |
| ✗版本 | `bonetornadoupdate.fxgraph` | effects | 1 | 骨龍捲風更新著色器 | 自译(词表) |
| ✗P0 | `bonetubeemitter.fxgraph` | effects | 1 | 骨 tube 發射器著色器 | 自译·含未译词元 |
| ✗P0 | `bonuscomplete.fxgraph` | effects | 1 | bonuscomplete 著色器 | 自译·含未译词元 |
| ✗P0 | `bounceboxbox.fxgraph` | effects | 1 | 彈跳盒盒著色器 | 自译(词表) |
| ✗P0 | `bounceboxbox_scaledoffset.fxgraph` | effects | 1 | 彈跳盒盒縮放 d 偏移著色器 | 自译·含未译词元 |
| ✗P0 | `bounceboxsphere.fxgraph` | effects | 1 | 彈跳盒球體著色器 | 自译(词表) |
| ✗P0 | `bouncecapsulesphere.fxgraph` | effects | 1 | 彈跳 capsule 球體著色器 | 自译·含未译词元 |
| ✗版本/P0 | `bouncegroundbox.fxgraph` | effects | 2 | 彈跳地面盒著色器 | 自译(词表) |
| ✗P0 | `bouncegroundsphere.fxgraph` | effects | 1 | 彈跳地面球體著色器 | 自译(词表) |
| ✗P0 | `bounceregpolygonbox.fxgraph` | effects | 1 | 彈跳 regpolygon 盒著色器 | 自译·含未译词元 |
| ✗P0 | `bouncescenecolliderssphere.fxgraph` | effects | 1 | 彈跳 scene 色 liders 球體著色器 | 自译·含未译词元 |
| ✗P0 | `bouncescreendepth.fxgraph` | effects | 1 | 彈跳螢幕深度著色器 | 自译(词表) |
| ✗P0 | `bouncespheresphere.fxgraph` | effects | 2 | 彈跳球體球體著色器 | 自译(词表) |
| ✗版本 | `bow_grad.fxgraph` | effects | 1 | bowgrad 著色器 | 自译·含未译词元 |
| ✗P0 | `boxemitter.fxgraph` | effects | 1 | 盒發射器著色器 | 自译(词表) |
| ✗P0 | `boxexplosion.fxgraph` | effects | 2 | 盒爆炸著色器 | 自译(词表) |
| ✗版本 | `boxtransition_fade.fxgraph` | effects | 1 | 盒過渡淡出著色器 | 自译(词表) |
| ✗版本 | `brainshock.fxgraph` | effects | 1 | b 降雨 shock 著色器 | 自译·含未译词元 |
| ✗版本 | `breach_wp_glow.fxgraph` | effects | 1 | breach 世界位置發光著色器 | 自译·含未译词元 |
| ✗版本 | `breach_wp_shader.fxgraph` | effects | 1 | breach 世界位置著色器 | 自译·含未译词元 |
| ✗版本 | `breachclip.fxgraph` | effects | 1 | breachclip 著色器 | 自译·含未译词元 |
| ✗P0 | `breachflickerstrike_beam.fxgraph` | effects | 1 | breachflickerstrike 光束著色器 | 自译·含未译词元 |
| ✗版本 | `breakingoceanwaves.fxgraph` | effects | 1 | 碎裂內 gocean 波著色器 | 自译·含未译词元 |
| ✗P0 | `breakingoceanwaveswetness.fxgraph` | effects | 1 | 碎裂內 gocean 波濕潤著色器 | 自译·含未译词元 |
| ✗版本 | `breakingwavesfootstepsplashtrigger.fxgraph` | effects | 1 | 碎裂內 g 波 foot 階 pl 灰燼 trigger 著色器 | 自译·含未译词元 |
| ✗版本 | `breakingwavesoffset.fxgraph` | effects | 1 | 碎裂內 g 波偏移著色器 | 自译·含未译词元 |
| ✗版本 | `breakingwavestriggercondition.fxgraph` | effects | 1 | 碎裂內 g 波 trigger 條件著色器 | 自译·含未译词元 |
| ✗版本 | `breathcylindertrail.fxgraph` | effects | 1 | breath 圓柱軌跡著色器 | 自译·含未译词元 |
| ✗版本 | `bridge_side_bars.fxgraph` | leagues | 1 | bridge 側 bars 著色器 | 自译·含未译词元 |
| ✗版本 | `bridge_side_boreal.fxgraph` | leagues | 1 | bridge 側 boreal 著色器 | 自译·含未译词元 |
| ✗版本 | `bridge_surface_graph.fxgraph` | leagues | 1 | bridge 面圖著色器 | 自译·含未译词元 |
| ✗版本 | `bridgebeamfade_prelight.fxgraph` | leagues | 1 | bridge 光束淡出前置光照著色器 | 自译·含未译词元 |
| ✗版本 | `brightness_cosmos.fxgraph` | effects | 1 | 明亮 nesscosmos 著色器 | 自译·含未译词元 |
| ✗版本 | `brightnessbyalpha.fxgraph` | effects | 1 | 明亮 ness 按透明著色器 | 自译·含未译词元 |
| ✗版本 | `brightnessfromvertcolor.fxgraph` | effects | 2 | 明亮 ness 自 vert 色著色器 | 自译·含未译词元 |
| ✗版本 | `broadcastcondition.fxgraph` | effects | 1 | broadcast 條件著色器 | 自译·含未译词元 |
| ✗P0 | `broadcastleadcondition.fxgraph` | effects | 1 | broadcastlead 條件著色器 | 自译·含未译词元 |
| ✗P0 | `bubble.fxgraph` | effects | 1 | 氣泡著色器 | 自译(词表) |
| ✗版本 | `buff_buzz.fxgraph` | effects | 1 | 增益 buzz 著色器 | 自译·含未译词元 |
| ✗版本 | `bugs_gorecoat.fxgraph` | effects | 1 | bugsgorecoat 著色器 | 自译·含未译词元 |
| ✅ | `bullfade.fxgraph` | effects | 1 | bull 淡出著色器 | 自译·含未译词元 |
| ✗版本 | `burn.fxgraph` | effects | 1 | burn 著色器 | 自译·含未译词元 |
| ✅ | `burn_flesh_away.fxgraph` | effects | 1 | burnfleshaway 著色器 | 自译·含未译词元 |
| ✗版本 | `burning_cloth.fxgraph` | effects | 1 | burn 內 g 布料著色器 | 自译·含未译词元 |
| ✗版本 | `burning_grd.fxgraph` | effects | 1 | burn 內 g 地面著色器 | 自译·含未译词元 |
| ✅ | `burning_vignette.fxgraph` | effects | 1 | burn 內 gvignette 著色器 | 自译·含未译词元 |
| ✗版本 | `burningarrow.fxgraph` | effects | 2 | burn 內 garrow 著色器 | 自译·含未译词元 |
| ✗版本 | `burningarrow_glow.fxgraph` | effects | 1 | burn 內 garrow 發光著色器 | 自译·含未译词元 |
| ✗P0 | `burninglegion.fxgraph` | effects | 1 | burn 內 glegion 著色器 | 自译·含未译词元 |
| ✗版本 | `burnt_down.fxgraph` | effects | 4 | burntdown 著色器 | 自译·含未译词元 |
| ✗版本 | `butterfly.fxgraph` | effects | 1 | butterfly 著色器 | 自译·含未译词元 |
| ✗版本 | `bw_colortweaks.fxgraph` | effects | 1 | bw 色 tweaks 著色器 | 自译·含未译词元 |
| ✗版本 | `bw_glow_scroll.fxgraph` | effects | 1 | bw 發光捲動著色器 | 自译·含未译词元 |
| ✗P0 | `calculatedangularvelocity.fxgraph` | effects | 1 | 計算 ulatedangular 速度著色器 | 自译·含未译词元 |
| ✗P0 | `cameradepthbias.fxgraph` | effects | 1 | 相機深度偏置著色器 | 自译(词表) |
| ✗版本 | `camerafade.fxgraph` | effects | 1 | 相機淡出著色器 | 自译(词表) |
| ✗版本 | `camerafade_noise.fxgraph` | effects | 1 | 相機淡出噪聲著色器 | 自译(词表) |
| ✗版本 | `cameraposiridescency_emissive.fxgraph` | effects | 1 | 相機 posiridescency 自發光著色器 | 自译·含未译词元 |
| ✗版本 | `cameraposiridescency_spec.fxgraph` | effects | 1 | 相機 posiridescency 高光著色器 | 自译·含未译词元 |
| ✗版本 | `canarymat.fxgraph` | effects | 1 | canarymat 著色器 | 自译·含未译词元 |
| ✅ | `cancelfade.fxgraph` | effects | 1 | cancel 淡出著色器 | 自译·含未译词元 |
| ✗经济 | `candlemaker_glowdriver.fxgraph` | effects | 1 | c 與 lemaker 發光 driver 著色器 | 自译·含未译词元 |
| ✗版本 | `canopytree_blend.fxgraph` | environment | 1 | 樹冠混合著色器 | 既有对照 |
| ✗版本 | `cape_glowgraph.fxgraph` | effects | 1 | cape 發光圖著色器 | 自译·含未译词元 |
| ✗P0 | `capeemissive.fxgraph` | effects | 1 | cape 自發光著色器 | 自译·含未译词元 |
| ✗版本 | `celestial_addstar.fxgraph` | effects | 1 | 天體疊加星著色器 | 自译(词表) |
| ✗版本 | `celestial_albdeo.fxgraph` | effects | 1 | 天體 albdeo 著色器 | 自译·含未译词元 |
| ✗版本 | `celestial_crack.fxgraph` | effects | 1 | 天體裂紋著色器 | 自译(词表) |
| ✗版本 | `celestial_crack_fixscreen.fxgraph` | effects | 1 | 天體裂紋修正螢幕著色器 | 自译(词表) |
| ✗版本 | `celestial_gold_mask_fixscreen.fxgraph` | effects | 1 | 天體金遮罩修正螢幕著色器 | 自译(词表) |
| ✗版本/P0 | `celestial_mask.fxgraph` | effects | 3 | 天體遮罩著色器 | 自译(词表) |
| ✗版本 | `celestial_mask_add_tex.fxgraph` | effects | 1 | 天體遮罩疊加紋理著色器 | 自译(词表) |
| ✗版本 | `celestial_mask_fixscreen.fxgraph` | effects | 1 | 天體遮罩修正螢幕著色器 | 自译(词表) |
| ✗版本 | `celestial_mask_fixscreen_advance.fxgraph` | effects | 1 | 天體遮罩修正螢幕 advance 著色器 | 自译·含未译词元 |
| ✗版本 | `celestial_space.fxgraph` | effects | 1 | 天體空間著色器 | 自译(词表) |
| ✗版本 | `celestial_stars.fxgraph` | effects | 1 | 天體星星著色器 | 自译(词表) |
| ✗版本 | `celestial_stars_projected.fxgraph` | effects | 1 | 天體星星投射 ed 著色器 | 自译·含未译词元 |
| ✅ | `celestial_trans.fxgraph` | effects | 1 | 天體 trans 著色器 | 自译·含未译词元 |
| ✗版本 | `celestialize.fxgraph` | effects | 2 | 天體 ize 著色器 | 自译·含未译词元 |
| ✗版本 | `celestialmaterial.fxgraph` | effects | 1 | 天體材質著色器 | 自译(词表) |
| ✗版本 | `celestialmaterial_projective.fxgraph` | effects | 1 | 天體材質投射 ive 著色器 | 自译·含未译词元 |
| ✗版本 | `celestialsentinel.fxgraph` | effects | 2 | 天體 sent 內 el 著色器 | 自译·含未译词元 |
| ✅ | `chainattachglow.fxgraph` | effects | 1 | 連鎖 attach 發光著色器 | 自译·含未译词元 |
| ✗P0 | `chainconstraint.fxgraph` | effects | 1 | 連鎖 const 降雨 t 著色器 | 自译·含未译词元 |
| ✗版本 | `chaindissolve.fxgraph` | effects | 1 | 連鎖消散著色器 | 自译(词表) |
| ✗版本 | `chainemit.fxgraph` | effects | 1 | 連鎖發射著色器 | 自译(词表) |
| ✗经济 | `chainglow.fxgraph` | effects | 1 | 連鎖發光著色器 | 自译(词表) |
| ✗P0 | `chainmask.fxgraph` | effects | 1 | 連鎖遮罩著色器 | 自译(词表) |
| ✗P0 | `chaintentacle.fxgraph` | effects | 1 | 連鎖 tentacle 著色器 | 自译·含未译词元 |
| ✗版本 | `chaintotrail.fxgraph` | effects | 1 | 連鎖至軌跡著色器 | 自译(词表) |
| ✗P0 | `chaintotube.fxgraph` | effects | 1 | 連鎖至 tube 著色器 | 自译·含未译词元 |
| ✗版本 | `chainuv.fxgraph` | effects | 1 | 連鎖 UV 著色器 | 自译(词表) |
| ✗版本 | `challengetotemflag.fxgraph` | environment | 1 | 挑戰圖騰旗幟著色器 | 既有对照 |
| ✗版本 | `challengetotemflag_ruthless.fxgraph` | environment | 1 | 殘酷挑戰圖騰旗幟著色器 | 既有对照 |
| ✗版本 | `changemat.fxgraph` | effects | 1 | chan 寶石 at 著色器 | 自译·含未译词元 |
| ✗版本 | `changematns.fxgraph` | effects | 1 | chan 寶石 atns 著色器 | 自译·含未译词元 |
| ✗版本 | `changematns_alpha.fxgraph` | effects | 1 | chan 寶石 atns 透明著色器 | 自译·含未译词元 |
| ✗P0/版本 | `channel_hueshift.fxgraph` | effects | 2 | 通道色調偏移著色器 | 自译(词表) |
| ◐1/2 | `channel_lookupcolor.fxgraph` | effects | 2 | 通道查詢色著色器 | 自译(词表) |
| ✅ | `channel_lookupcolor_prelight.fxgraph` | effects | 2 | 通道查詢色前置光照著色器 | 自译(词表) |
| ✅ | `channel_randomness.fxgraph` | effects | 1 | 通道隨機 ness 著色器 | 自译·含未译词元 |
| ✗P0/版本 | `channel_rgbmultiplier.fxgraph` | effects | 2 | 通道 RGB 多重 plier 著色器 | 自译·含未译词元 |
| ✗版本 | `channeladd_albedo.fxgraph` | effects | 1 | 通道疊加反照率著色器 | 自译(词表) |
| ✅ | `channelingcrusher_dagger.fxgraph` | effects | 1 | 通道內 gcrusherdagger 著色器 | 自译·含未译词元 |
| ✅ | `channeltochannel.fxgraph` | effects | 1 | 通道寫入通道著色器 | 自译(词表) |
| ✅ | `channeltochannel_prelight.fxgraph` | effects | 2 | 通道寫入通道前置光照著色器 | 自译(词表) |
| ✗版本 | `channeltochannel_smoothstep_prelight.fxgraph` | effects | 1 | 通道寫入通道平滑階前置光照著色器 | 自译(词表) |
| ✗版本 | `chaosed.fxgraph` | effects | 1 | 混沌 ed 著色器 | 自译·含未译词元 |
| ✗版本 | `chaosed_green.fxgraph` | effects | 1 | 混沌 ed 綠著色器 | 自译·含未译词元 |
| ✗版本 | `chaosenergycolor.fxgraph` | effects | 1 | 混沌 energy 色著色器 | 自译·含未译词元 |
| ✗版本 | `chaosorb_shimmeryglow.fxgraph` | effects | 1 | 混沌 orb 閃動 y 發光著色器 | 自译·含未译词元 |
| ✗P0 | `characterblink.fxgraph` | effects | 1 | characterbl 內 k 著色器 | 自译·含未译词元 |
| ✗版本 | `charactermercury_coat.fxgraph` | effects | 1 | charactermercurycoat 著色器 | 自译·含未译词元 |
| ✗P0 | `charge_emitterlocking.fxgraph` | effects | 1 | charge 發射器鎖定內 g 著色器 | 自译·含未译词元 |
| ✗版本 | `chargesmulti.fxgraph` | effects | 1 | charges 多重著色器 | 自译·含未译词元 |
| ✗P0 | `chargeup_ctrl_update.fxgraph` | effects | 2 | chargeup 控制更新著色器 | 自译·含未译词元 |
| ✗P0 | `chargeup_ctrls.fxgraph` | effects | 2 | chargeup 控制著色器 | 自译·含未译词元 |
| ✗版本 | `chilled_secondpass.fxgraph` | effects | 1 | 冰緩第二遍著色器 | 自译(词表) |
| ✗版本 | `chomped_down_byboundingbox.fxgraph` | effects | 2 | chompeddown 依 bound 內 g 盒著色器 | 自译·含未译词元 |
| ✗版本 | `chronorewind.fxgraph` | effects | 1 | chro 不 re 風著色器 | 自译·含未译词元 |
| ✗P0 | `circleemitter.fxgraph` | effects | 1 | 圓發射器著色器 | 自译(词表) |
| ✗P0 | `circleemitter_chargeintensity.fxgraph` | effects | 1 | 圓發射器 charge 內 tensity 著色器 | 自译·含未译词元 |
| ✗版本 | `circleemittertobone.fxgraph` | effects | 1 | 圓發射器至骨著色器 | 自译(词表) |
| ✗版本 | `claw_grad.fxgraph` | effects | 1 | 爪 grad 著色器 | 自译·含未译词元 |
| ✅ | `cloud_emissiveflicker.fxgraph` | effects | 1 | 雲自發光 flicker 著色器 | 自译·含未译词元 |
| ✗版本 | `cloudedges.fxgraph` | effects | 1 | 雲邊緣著色器 | 自译(词表) |
| ✗P0 | `cloudshadows.fxgraph` | effects | 1 | 雲 hadows 著色器 | 自译·含未译词元 |
| ✗版本 | `col_add.fxgraph` | effects | 1 | 色疊加著色器 | 自译(词表) |
| ✗版本 | `col_add_lite.fxgraph` | effects | 1 | 色疊加精簡著色器 | 自译(词表) |
| ✗版本 | `col_add_masked_by_height.fxgraph` | effects | 1 | 色疊加遮罩依高度著色器 | 自译(词表) |
| ✗版本 | `col_albedo_override.fxgraph` | effects | 1 | 色反照率覆寫著色器 | 自译(词表) |
| ✗版本 | `col_edge.fxgraph` | effects | 1 | 色邊緣著色器 | 自译(词表) |
| ✗版本 | `col_fresnelfade.fxgraph` | effects | 1 | 色菲涅爾淡出著色器 | 自译(词表) |
| ✗版本 | `col_fromalpha_remap.fxgraph` | effects | 1 | 色由透明重映射著色器 | 自译(词表) |
| ✗版本 | `col_multi.fxgraph` | effects | 1 | 色多重著色器 | 自译(词表) |
| ✗版本 | `col_multi_prelight.fxgraph` | effects | 1 | 色多重前置光照著色器 | 自译(词表) |
| ✗版本 | `col_multi_pulse.fxgraph` | effects | 1 | 色多重脈衝著色器 | 自译(词表) |
| ✗版本 | `col_normalglossspec.fxgraph` | effects | 3 | 色正常光澤高光著色器 | 自译(词表) |
| ✗版本 | `col_pulse.fxgraph` | effects | 1 | 色脈衝著色器 | 自译(词表) |
| ✗版本 | `col_pulse_notex.fxgraph` | effects | 1 | 色脈衝不紋理著色器 | 自译(词表) |
| ✗版本 | `col_remap.fxgraph` | effects | 1 | 色重映射著色器 | 自译(词表) |
| ✗版本 | `col_remap_emissive.fxgraph` | effects | 1 | 色重映射自發光著色器 | 自译(词表) |
| ✗版本 | `col_remap_prelight.fxgraph` | effects | 1 | 色重映射前置光照著色器 | 自译(词表) |
| ✗版本 | `col_rgb_mult.fxgraph` | effects | 1 | 色 RGB 相乘著色器 | 自译(词表) |
| ✗版本 | `col_rgb_mult_variance.fxgraph` | effects | 1 | 色 RGB 相乘差著色器 | 自译(词表) |
| ✗版本 | `col_scroll.fxgraph` | effects | 1 | 色捲動著色器 | 自译(词表) |
| ✗版本 | `col_smoothstep.fxgraph` | effects | 1 | 色平滑階著色器 | 自译(词表) |
| ✗版本 | `col_smoothstep_prelight.fxgraph` | effects | 1 | 色平滑階前置光照著色器 | 自译(词表) |
| ✗版本 | `col_terraincontactglow.fxgraph` | effects | 1 | 色 ter 降雨接觸發光著色器 | 自译·含未译词元 |
| ✗版本 | `cold_smoke.fxgraph` | effects | 1 | 冰冷煙著色器 | 自译(词表) |
| ✗版本 | `collapse_uvs.fxgraph` | effects | 1 | 色 lapseUV 著色器 | 自译·含未译词元 |
| ✗版本 | `collapse_vtx_uvs.fxgraph` | effects | 1 | 色 lapse 頂點 UV 著色器 | 自译·含未译词元 |
| ✗版本 | `collapsetogrd_byboundingbox.fxgraph` | effects | 1 | 色 lapse 至地面依 bound 內 g 盒著色器 | 自译·含未译词元 |
| ✗版本 | `collision.fxgraph` | effects | 1 | 色 lision 著色器 | 自译·含未译词元 |
| ✗版本 | `color.fxgraph` | effects | 3 | 色著色器 | 自译(词表) |
| ✗版本 | `color_2.fxgraph` | effects | 1 | 色 2 著色器 | 自译(词表) |
| ✗版本 | `color_black.fxgraph` | effects | 1 | 色黑著色器 | 自译(词表) |
| ✗版本 | `color_emissivemulti_terraindistance.fxgraph` | effects | 1 | 色自發光多重 ter 降雨距離著色器 | 自译·含未译词元 |
| ✗版本 | `color_highlightedge_orionport.fxgraph` | effects | 1 | 色高光邊緣 orionport 著色器 | 自译·含未译词元 |
| ✗版本 | `color_invert.fxgraph` | effects | 2 | 色內 vert 著色器 | 自译·含未译词元 |
| ✗P0 | `color_lifetime_albedohue_prelight.fxgraph` | effects | 1 | 色生命期反照率色調前置光照著色器 | 自译(词表) |
| ✗P0 | `color_lifetime_albedohue_texturing.fxgraph` | effects | 1 | 色生命期反照率色調紋理著色器 | 自译(词表) |
| ✗P0 | `color_lifetime_albedomulti.fxgraph` | effects | 1 | 色生命期反照率多重著色器 | 自译(词表) |
| ✗P0 | `color_lifetime_albedomulti_prelighting.fxgraph` | effects | 1 | 色生命期反照率多重前置光照著色器 | 自译(词表) |
| ✗P0 | `color_lifetime_albedomulti_texturing.fxgraph` | effects | 1 | 色生命期反照率多重紋理著色器 | 自译(词表) |
| ✗P0 | `color_lifetime_albedosaturation.fxgraph` | effects | 1 | 色生命期反照率飽和度著色器 | 自译(词表) |
| ✗P0 | `color_lifetime_albedosaturation_prelight.fxgraph` | effects | 1 | 色生命期反照率飽和度前置光照著色器 | 自译(词表) |
| ✗P0 | `color_lifetime_albedosaturation_texturing.fxgraph` | effects | 1 | 色生命期反照率飽和度紋理著色器 | 自译(词表) |
| ✗P0 | `color_lifetime_emissivehue.fxgraph` | effects | 1 | 色生命期自發光色調著色器 | 自译(词表) |
| ✗P0 | `color_lifetime_emissivehue_prelighting.fxgraph` | effects | 1 | 色生命期自發光色調前置光照著色器 | 自译(词表) |
| ✗P0 | `color_lifetime_emissivehue_texturing.fxgraph` | effects | 1 | 色生命期自發光色調紋理著色器 | 自译(词表) |
| ✗P0 | `color_lifetime_emissivemulti.fxgraph` | effects | 1 | 色生命期自發光多重著色器 | 自译(词表) |
| ✗P0 | `color_lifetime_emissivemulti_prelighting.fxgraph` | effects | 1 | 色生命期自發光多重前置光照著色器 | 自译(词表) |
| ✗P0 | `color_lifetime_emissivemulti_texturing.fxgraph` | effects | 1 | 色生命期自發光多重紋理著色器 | 自译(词表) |
| ✗P0 | `color_lifetime_emissivesaturation.fxgraph` | effects | 1 | 色生命期自發光飽和度著色器 | 自译(词表) |
| ✗P0 | `color_lifetime_emissivesaturation_prelighting.fxgraph` | effects | 1 | 色生命期自發光飽和度前置光照著色器 | 自译(词表) |
| ✗P0 | `color_lifetime_emissivesaturation_texturing.fxgraph` | effects | 1 | 色生命期自發光飽和度紋理著色器 | 自译(词表) |
| ✗P0 | `color_lifetime_indirectlight.fxgraph` | effects | 1 | 色生命期內 di 矩形光著色器 | 自译·含未译词元 |
| ✗P0 | `color_lifetime_subsurfacehue.fxgraph` | effects | 1 | 色生命期子面色調著色器 | 自译(词表) |
| ✗P0 | `color_lifetime_subsurfacehue_prelighting.fxgraph` | effects | 1 | 色生命期子面色調前置光照著色器 | 自译(词表) |
| ✗P0 | `color_lifetime_subsurfacehue_texturing.fxgraph` | effects | 1 | 色生命期子面色調紋理著色器 | 自译(词表) |
| ✗P0 | `color_lifetime_subsurfacemulti.fxgraph` | effects | 1 | 色生命期子面多重著色器 | 自译(词表) |
| ✗P0 | `color_lifetime_subsurfacemulti_prelighting.fxgraph` | effects | 1 | 色生命期子面多重前置光照著色器 | 自译(词表) |
| ✗P0 | `color_lifetime_subsurfacemulti_texturing.fxgraph` | effects | 1 | 色生命期子面多重紋理著色器 | 自译(词表) |
| ✗P0 | `color_lifetime_subsurfacesaturation.fxgraph` | effects | 1 | 色生命期子面飽和度著色器 | 自译(词表) |
| ✗P0 | `color_lifetime_subsurfacesaturation_prelighting.fxgraph` | effects | 1 | 色生命期子面飽和度前置光照著色器 | 自译(词表) |
| ✗P0 | `color_lifetime_subsurfacesaturation_texturing.fxgraph` | effects | 1 | 色生命期子面飽和度紋理著色器 | 自译(词表) |
| ✗版本 | `color_multi_tex.fxgraph` | effects | 1 | 色多重紋理著色器 | 自译(词表) |
| ✗版本 | `color_prelight.fxgraph` | effects | 1 | 色前置光照著色器 | 自译(词表) |
| ✗版本 | `color_pulse.fxgraph` | effects | 1 | 色脈衝著色器 | 自译(词表) |
| ✗版本 | `color_trailphase_albedohueshift.fxgraph` | effects | 1 | 色軌跡相位反照率色調偏移著色器 | 自译(词表) |
| ✗版本 | `color_trailphase_albedomulti.fxgraph` | effects | 1 | 色軌跡相位反照率多重著色器 | 自译(词表) |
| ✗版本 | `color_trailphase_albedomulti_prelight.fxgraph` | effects | 1 | 色軌跡相位反照率多重前置光照著色器 | 自译(词表) |
| ✗P0 | `color_trailphase_albedomulti_tex.fxgraph` | effects | 1 | 色軌跡相位反照率多重紋理著色器 | 自译(词表) |
| ✗版本 | `color_trailphase_emissivehueshift.fxgraph` | effects | 1 | 色軌跡相位自發光色調偏移著色器 | 自译(词表) |
| ✗版本 | `color_trailphase_emissivemulti.fxgraph` | effects | 1 | 色軌跡相位自發光多重著色器 | 自译(词表) |
| ✗P0 | `color_trailphase_emissivemulti_prelight.fxgraph` | effects | 1 | 色軌跡相位自發光多重前置光照著色器 | 自译(词表) |
| ✗P0 | `color_trailphase_emissivemulti_tex.fxgraph` | effects | 2 | 色軌跡相位自發光多重紋理著色器 | 自译(词表) |
| ✗版本 | `color_trailphase_sssmulti.fxgraph` | effects | 1 | 色軌跡相位次表面散射相乘著色器 | 自译(词表) |
| ✗版本 | `color_trailtime_albedomulti.fxgraph` | effects | 1 | 色軌跡時間反照率多重著色器 | 自译(词表) |
| ✗版本 | `color_trailtime_emissivehueshift.fxgraph` | effects | 1 | 色軌跡時間自發光色調偏移著色器 | 自译(词表) |
| ✗版本 | `color_trailtime_emissivemulti.fxgraph` | effects | 1 | 色軌跡時間自發光多重著色器 | 自译(词表) |
| ✗版本 | `color_trailwidth_albedohueshift.fxgraph` | effects | 1 | 色軌跡寬度反照率色調偏移著色器 | 自译(词表) |
| ✗版本 | `color_trailwidth_albedomulti.fxgraph` | effects | 1 | 色軌跡寬度反照率多重著色器 | 自译(词表) |
| ✗版本 | `color_trailwidth_emissivehueshift.fxgraph` | effects | 1 | 色軌跡寬度自發光色調偏移著色器 | 自译(词表) |
| ✗版本 | `color_trailwidth_emissivemulti.fxgraph` | effects | 1 | 色軌跡寬度自發光多重著色器 | 自译(词表) |
| ✗P0 | `color_trailwidth_ssshueshift.fxgraph` | effects | 1 | 色軌跡寬度次表面散射色調偏移著色器 | 自译(词表) |
| ✗版本 | `color_trailwidth_sssmulti.fxgraph` | effects | 1 | 色軌跡寬度次表面散射相乘著色器 | 自译(词表) |
| ✗版本 | `color_tweaks.fxgraph` | effects | 1 | 色 tweaks 著色器 | 自译·含未译词元 |
| ✗版本 | `color_vibrance.fxgraph` | effects | 1 | 色飽和度增強著色器 | 自译(词表) |
| ✗版本 | `colorcontrast_albedo.fxgraph` | effects | 1 | 色對比反照率著色器 | 自译(词表) |
| ✗版本 | `colorcontrast_albedo_prelight.fxgraph` | effects | 1 | 色對比反照率前置光照著色器 | 自译(词表) |
| ✗版本 | `colorcontrast_emissive.fxgraph` | effects | 1 | 色對比自發光著色器 | 自译(词表) |
| ✗版本 | `colorcontrast_emissive_prelight.fxgraph` | effects | 1 | 色對比自發光前置光照著色器 | 自译(词表) |
| ✗版本 | `colorcontrast_subsurface.fxgraph` | effects | 1 | 色對比子面著色器 | 自译(词表) |
| ✗版本 | `colorcontrast_subsurface_prelight.fxgraph` | effects | 1 | 色對比子面前置光照著色器 | 自译(词表) |
| ✗版本 | `colormultiplyglow.fxgraph` | effects | 2 | 色相乘發光著色器 | 自译(词表) |
| ✗版本 | `colortransition_byalpha.fxgraph` | effects | 1 | 色過渡按透明著色器 | 自译(词表) |
| ✗版本 | `colortransition_emissive_bytime.fxgraph` | effects | 1 | 色過渡自發光隨時間著色器 | 自译(词表) |
| ✗版本 | `colorv_albedo.fxgraph` | effects | 1 | 色 v 反照率著色器 | 自译·含未译词元 |
| ✗版本 | `colorv_albedoadd_texture.fxgraph` | effects | 1 | 色 v 反照率疊加紋理著色器 | 自译·含未译词元 |
| ✗版本 | `colorv_contactglow.fxgraph` | effects | 1 | 色 v 接觸發光著色器 | 自译·含未译词元 |
| ✗版本 | `colorv_emissive.fxgraph` | effects | 1 | 色 v 自發光著色器 | 自译·含未译词元 |
| ✗P0/版本 | `colorv_emissiveadd_texture.fxgraph` | effects | 2 | 色 v 自發光疊加紋理著色器 | 自译·含未译词元 |
| ✗版本 | `colorv_vibranceglow.fxgraph` | effects | 1 | 色 v 飽和度增強發光著色器 | 自译·含未译词元 |
| ✗P0 | `comboring_behavior.fxgraph` | effects | 1 | combo 環 behavior 著色器 | 自译·含未译词元 |
| ✗P0 | `concavityshape_direction.fxgraph` | effects | 1 | concavityshape 方向著色器 | 自译·含未译词元 |
| ✗P0 | `concavityshape_direction_trail.fxgraph` | effects | 1 | concavityshape 方向軌跡著色器 | 自译·含未译词元 |
| ✗P0 | `concavityshape_radial.fxgraph` | effects | 1 | concavityshape 輻射著色器 | 自译·含未译词元 |
| ✗P0 | `condition_collision.fxgraph` | effects | 1 | 條件色 lision 著色器 | 自译·含未译词元 |
| ✗版本 | `condition_distance.fxgraph` | effects | 1 | 條件距離著色器 | 自译(词表) |
| ✗P0 | `condition_epktime.fxgraph` | effects | 2 | 條件 EPK 時間著色器 | 自译(词表) |
| ✗P0 | `condition_explosion.fxgraph` | effects | 1 | 條件爆炸著色器 | 自译(词表) |
| ✗版本 | `condition_life.fxgraph` | effects | 1 | 條件 life 著色器 | 自译·含未译词元 |
| ✗P0 | `condition_lifetime.fxgraph` | effects | 1 | 條件生命期著色器 | 自译(词表) |
| ✗版本 | `condition_nextframe.fxgraph` | effects | 1 | 條件 next 幀著色器 | 自译·含未译词元 |
| ✗P0 | `condition_orphaned.fxgraph` | effects | 1 | 條件 orphaned 著色器 | 自译·含未译词元 |
| ✗版本 | `condition_particlegroupid.fxgraph` | effects | 1 | 條件粒子群組 id 著色器 | 自译·含未译词元 |
| ✗P0 | `condition_shatter.fxgraph` | effects | 1 | 條件碎裂著色器 | 自译(词表) |
| ✗P0 | `condition_sigilstages.fxgraph` | effects | 1 | 條件印記 stages 著色器 | 自译·含未译词元 |
| ✗P0 | `condition_timeline.fxgraph` | effects | 3 | 條件時間軸著色器 | 自译(词表) |
| ✗P0/版本 | `condition_timelineresume.fxgraph` | effects | 2 | 條件時間軸 resume 著色器 | 自译·含未译词元 |
| ✗版本 | `condition_to_tmp.fxgraph` | effects | 1 | 條件至 tmp 著色器 | 自译·含未译词元 |
| ✗版本 | `conditional_hide.fxgraph` | effects | 1 | 條件 al 隱藏著色器 | 自译·含未译词元 |
| ✗P0 | `conditions_to_tmp.fxgraph` | effects | 1 | 條件 s 至 tmp 著色器 | 自译·含未译词元 |
| ✗版本 | `constant.fxgraph` | effects | 1 | constant 著色器 | 自译·含未译词元 |
| ✗版本 | `contactfadeparticle.fxgraph` | effects | 1 | 接觸淡出粒子著色器 | 自译(词表) |
| ✗版本 | `contactglow.fxgraph` | effects | 3 | 接觸發光著色器 | 自译(词表) |
| ✅ | `contactprojectivedecal.fxgraph` | effects | 1 | 接觸投射 ive 貼花著色器 | 自译·含未译词元 |
| ✗版本 | `contactrender.fxgraph` | effects | 1 | 接觸 r 結束 er 著色器 | 自译·含未译词元 |
| ✅ | `contactrenderprojectivedecal.fxgraph` | effects | 1 | 接觸 r 結束 er 投射 ive 貼花著色器 | 自译·含未译词元 |
| ✗版本 | `contacttex.fxgraph` | effects | 1 | 接觸紋理著色器 | 自译(词表) |
| ✗版本 | `contactzbias.fxgraph` | effects | 1 | 接觸 z 偏置著色器 | 自译·含未译词元 |
| ✗版本 | `copperwire.fxgraph` | effects | 1 | cop 每 wire 著色器 | 自译·含未译词元 |
| ✗版本 | `core.fxgraph` | effects | 1 | 核心著色器 | 自译(词表) |
| ✗版本 | `core_init.fxgraph` | effects | 1 | 核心初始著色器 | 自译(词表) |
| ✗版本 | `core_sscolor.fxgraph` | effects | 1 | 核心 ss 色著色器 | 自译·含未译词元 |
| ✗版本 | `core_ssdriven_glow.fxgraph` | effects | 1 | 核心 ssdriven 發光著色器 | 自译·含未译词元 |
| ✗版本 | `core_surfacedistance_glow.fxgraph` | effects | 1 | 核心面距離發光著色器 | 自译(词表) |
| ✗P0 | `corpse_bloating.fxgraph` | effects | 1 | corpsebloat 內 g 著色器 | 自译·含未译词元 |
| ✗P0 | `corpse_bloodtypes.fxgraph` | effects | 2 | corpse 血液 types 著色器 | 自译·含未译词元 |
| ✗版本 | `corpse_suck.fxgraph` | effects | 1 | corpse 吸入著色器 | 自译·含未译词元 |
| ✗版本 | `corpse_suck_2nd.fxgraph` | effects | 1 | corpse 吸入 2 nd 著色器 | 自译·含未译词元 |
| ✗P0 | `corpseglow.fxgraph` | effects | 1 | corpse 發光著色器 | 自译·含未译词元 |
| ✗P0 | `corpseselection.fxgraph` | effects | 1 | corpseselection 著色器 | 自译·含未译词元 |
| ✗P0 | `corridor_end.fxgraph` | effects | 1 | corridor 結束著色器 | 自译·含未译词元 |
| ✗版本 | `corruption_levels.fxgraph` | effects | 1 | corru 點 ion 位 s 著色器 | 自译·含未译词元 |
| ✗版本 | `cosmic_swirls.fxgraph` | effects | 1 | cosmicswirls 著色器 | 自译·含未译词元 |
| ✗版本 | `crack_001cn.fxgraph` | effects | 1 | 裂紋 001 cn 著色器 | 自译·含未译词元 |
| ✗版本 | `cracksurfacematerial.fxgraph` | effects | 1 | 裂紋 urface 材質著色器 | 自译·含未译词元 |
| ✗版本 | `crashingoceanwaves.fxgraph` | effects | 1 | cr 灰燼內 gocean 波著色器 | 自译·含未译词元 |
| ✗版本 | `crashingoceanwaveswetness.fxgraph` | effects | 1 | cr 灰燼內 gocean 波濕潤著色器 | 自译·含未译词元 |
| ✗版本 | `crashingwavestriggercondition.fxgraph` | effects | 1 | cr 灰燼內 g 波 trigger 條件著色器 | 自译·含未译词元 |
| ✗版本 | `cratercontrols.fxgraph` | effects | 1 | cratercontrols 著色器 | 自译·含未译词元 |
| ✗P0 | `craterfissure.fxgraph` | effects | 1 | craterfissure 著色器 | 自译·含未译词元 |
| ✗P0 | `craterfissure_decal.fxgraph` | effects | 1 | craterfissure 貼花著色器 | 自译·含未译词元 |
| ✗版本 | `craterscale_by_alpha.fxgraph` | effects | 1 | crater 縮放依透明著色器 | 自译·含未译词元 |
| ✗版本 | `crucibleforge_glow.fxgraph` | effects | 1 | crucibleforge 發光著色器 | 自译·含未译词元 |
| ✗P0 | `crumble.fxgraph` | effects | 1 | crumble 著色器 | 自译·含未译词元 |
| ✗版本 | `crystal_orb_spin.fxgraph` | effects | 1 | 晶體 orbsp 內著色器 | 自译·含未译词元 |
| ✗版本 | `crystalback_crack_pulse.fxgraph` | effects | 1 | 晶體後裂紋脈衝著色器 | 自译(词表) |
| ✅ | `crystaldepth.fxgraph` | environment | 1 | 晶體深度著色器 | 既有对照 |
| ✗P0/版本 | `crystallinerefraction.fxgraph` | effects | 2 | 晶體線折射著色器 | 自译(词表) |
| ✗版本 | `crystalskin.fxgraph` | effects | 2 | 冰晶 k 內著色器 | 自译·含未译词元 |
| ✗版本 | `csi_icecore.fxgraph` | environment | 1 | csi 冰核心著色器 | 自译·含未译词元 |
| ✗版本 | `csi_icefadeworldposition.fxgraph` | environment | 1 | csi 冰淡出世界位置著色器 | 自译·含未译词元 |
| ✗P0 | `cullbybonelength.fxgraph` | effects | 1 | cull 依骨長度著色器 | 自译·含未译词元 |
| ✗P0 | `cullbyledge.fxgraph` | effects | 1 | cull 依 l 邊緣著色器 | 自译·含未译词元 |
| ✗P0 | `cullbyscenecolliders.fxgraph` | effects | 1 | cull 依 scene 色 liders 著色器 | 自译·含未译词元 |
| ✗P0 | `cullbyscenecolliders_emitcalc.fxgraph` | effects | 1 | cull 依 scene 色 liders 發射計算著色器 | 自译·含未译词元 |
| ✗P0 | `cullbyscenecolliders_update.fxgraph` | leagues | 1 | cull 依 scene 色 liders 更新著色器 | 自译·含未译词元 |
| ✗P0 | `cullbysigilstages.fxgraph` | effects | 1 | cull 依印記 stages 著色器 | 自译·含未译词元 |
| ✗版本 | `cullmodenone.fxgraph` | effects | 1 | cullmode 無著色器 | 自译·含未译词元 |
| ✗P0 | `curlnoise_emitpos.fxgraph` | effects | 1 | 捲曲噪聲發射 pos 著色器 | 自译·含未译词元 |
| ✗版本 | `curlnoise_wind.fxgraph` | effects | 1 | 捲曲噪聲風著色器 | 自译(词表) |
| ✗版本 | `curlnoise_wind_xy.fxgraph` | effects | 1 | 捲曲噪聲風 xy 著色器 | 自译·含未译词元 |
| ✅ | `cusrtom_fadebytime_nooverride.fxgraph` | effects | 1 | cusr 至 m 隨時間淡出不覆寫著色器 | 自译·含未译词元 |
| ✅ | `custom.fxgraph` | effects | 1 | 自訂著色器 | 自译(词表) |
| ✗P0 | `custom_3dlight_lifetime.fxgraph` | effects | 1 | 自訂 3 d 光生命期著色器 | 自译·含未译词元 |
| ✗P0 | `custom_3dlightbolt.fxgraph` | effects | 1 | 自訂 3 d 光光彈著色器 | 自译·含未译词元 |
| ✗P0 | `custom__expeditionboxexplosion_directional.fxgraph` | effects | 1 | 自訂 expedition 盒爆炸方向著色器 | 自译·含未译词元 |
| ✗版本 | `custom_actorsizeemitscale.fxgraph` | effects | 1 | 自訂 ac 至 rsize 發射縮放著色器 | 自译·含未译词元 |
| ✅ | `custom_addgrittyness_emissive.fxgraph` | effects | 1 | 自訂疊加砂礫感自發光著色器 | 自译(词表) |
| ✗P0 | `custom_additional_scale_timelinefloat.fxgraph` | effects | 1 | 自訂疊加 itional 縮放時間軸浮點著色器 | 自译·含未译词元 |
| ✅ | `custom_albedoadd_tex.fxgraph` | effects | 5 | 自訂反照率疊加紋理著色器 | 自译(词表) |
| ✗经济 | `custom_albedoclamp.fxgraph` | effects | 1 | 自訂反照率鉗制著色器 | 自译(词表) |
| ✗P0 | `custom_alongdirection.fxgraph` | effects | 1 | 自訂沿方向著色器 | 自译(词表) |
| ✗版本 | `custom_alongwind.fxgraph` | effects | 1 | 自訂沿風著色器 | 自译(词表) |
| ✅ | `custom_alpha_multiply.fxgraph` | effects | 1 | 自訂透明相乘著色器 | 自译(词表) |
| ✗P0 | `custom_alpha_timeline_mask.fxgraph` | effects | 1 | 自訂透明時間軸遮罩著色器 | 自译(词表) |
| ✗版本/P0 | `custom_alphamultitime.fxgraph` | effects | 2 | 自訂透明多重時間著色器 | 自译(词表) |
| ✗经济 | `custom_alphatimelinefloat.fxgraph` | effects | 1 | 自訂透明時間軸浮點著色器 | 自译(词表) |
| ✅ | `custom_anger_pass.fxgraph` | effects | 1 | 自訂 anger 遍著色器 | 自译·含未译词元 |
| ✗P0 | `custom_animated_field_uvsmask.fxgraph` | effects | 1 | 自訂動畫場 UV 遮罩著色器 | 自译(词表) |
| ✗P0 | `custom_animated_particle.fxgraph` | effects | 2 | 自訂動畫粒子著色器 | 自译(词表) |
| ✗P0 | `custom_animation_dynamictime.fxgraph` | effects | 1 | 自訂動畫動態時間著色器 | 自译(词表) |
| ✗P0 | `custom_animation_epktime.fxgraph` | effects | 2 | 自訂動畫 EPK 時間著色器 | 自译(词表) |
| ✗P0 | `custom_animation_lifetime.fxgraph` | effects | 1 | 自訂動畫生命期著色器 | 自译(词表) |
| ✗P0 | `custom_animation_starttime.fxgraph` | effects | 1 | 自訂動畫起始時間著色器 | 自译(词表) |
| ✗P0 | `custom_animation_timeline.fxgraph` | effects | 11 | 自訂動畫時間軸著色器 | 自译(词表) |
| ◐1/2 | `custom_animation_tochannel.fxgraph` | effects | 2 | 自訂動畫寫入通道著色器 | 自译(词表) |
| ✅ | `custom_animationdata.fxgraph` | effects | 1 | 自訂動畫數據著色器 | 自译(词表) |
| ✗P0 | `custom_animctrl.fxgraph` | leagues | 1 | 自訂 anim 控制著色器 | 自译·含未译词元 |
| ✗P0 | `custom_anvil_echo.fxgraph` | effects | 1 | 自訂 anvil 回盪著色器 | 自译·含未译词元 |
| ✅ | `custom_ao_glow.fxgraph` | effects | 1 | 自訂 AO 發光著色器 | 自译(词表) |
| ✗P0 | `custom_arcticwolf_override_emission.fxgraph` | effects | 1 | 自訂 arcticwolf 覆寫 emission 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_arrowvolley.fxgraph` | effects | 2 | 自訂 arrowvolley 著色器 | 自译·含未译词元 |
| ✗P0/版本 | `custom_assembleandshatter.fxgraph` | effects | 5 | 自訂 assemble 與碎裂著色器 | 自译·含未译词元 |
| ✗P0 | `custom_attackcharge.fxgraph` | effects | 1 | 自訂 attackcharge 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_attract_by_distance.fxgraph` | effects | 1 | 自訂 attract 依距離著色器 | 自译·含未译词元 |
| ✗P0 | `custom_attractbugs.fxgraph` | effects | 1 | 自訂 attractbugs 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_barrelrolling.fxgraph` | effects | 1 | 自訂 barrelroll 內 g 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_beamrender.fxgraph` | effects | 1 | 自訂光束 r 結束 er 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_beamtrailing.fxgraph` | effects | 1 | 自訂光束軌跡內 g 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_beastreaction.fxgraph` | effects | 2 | 自訂 beastreaction 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_beastreaction_noattraction.fxgraph` | effects | 3 | 自訂 beastreaction 不 attraction 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_beastreaction_projectile.fxgraph` | effects | 2 | 自訂 beastreaction 投射 ile 著色器 | 自译·含未译词元 |
| ✗版本 | `custom_bell_freeze.fxgraph` | effects | 1 | 自訂鐘形 freeze 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_bellhit_echo.fxgraph` | effects | 1 | 自訂鐘形擊中回盪著色器 | 自译(词表) |
| ✗版本 | `custom_bellstate_mask.fxgraph` | effects | 1 | 自訂鐘形 state 遮罩著色器 | 自译·含未译词元 |
| ✗P0 | `custom_bend.fxgraph` | effects | 1 | 自訂 b 結束著色器 | 自译·含未译词元 |
| ✗P0 | `custom_bf_antigravity.fxgraph` | effects | 1 | 自訂 bfantigravity 著色器 | 自译·含未译词元 |
| ✅ | `custom_bf_emissive_mult_tex.fxgraph` | effects | 1 | 自訂 bf 自發光相乘紋理著色器 | 自译·含未译词元 |
| ✗P0 | `custom_bf_rotationaroundcenter.fxgraph` | effects | 1 | 自訂 bf 繞軸旋轉中心著色器 | 自译·含未译词元 |
| ✗P0 | `custom_blood.fxgraph` | effects | 2 | 自訂血液著色器 | 自译(词表) |
| ✗P0 | `custom_bloodblade.fxgraph` | effects | 1 | 自訂血液 blade 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_bloodboil_intensity.fxgraph` | effects | 1 | 自訂血液 b 油內 tensity 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_bloodcrystal.fxgraph` | effects | 2 | 自訂血液晶體著色器 | 自译(词表) |
| ✗P0 | `custom_bloodmask.fxgraph` | effects | 2 | 自訂血液遮罩著色器 | 自译(词表) |
| ✗P0 | `custom_blur.fxgraph` | effects | 1 | 自訂模糊著色器 | 自译(词表) |
| ✗P0 | `custom_blur_centerobject.fxgraph` | effects | 1 | 自訂模糊中心物體著色器 | 自译(词表) |
| ✗P0 | `custom_bonedirectionallineemitter.fxgraph` | effects | 1 | 自訂骨方向線發射器著色器 | 自译(词表) |
| ✗P0 | `custom_bonelineemitter.fxgraph` | effects | 2 | 自訂骨線發射器著色器 | 自译(词表) |
| ✗P0 | `custom_bonelinesegmentemitter.fxgraph` | effects | 2 | 自訂骨線 egment 發射器著色器 | 自译·含未译词元 |
| ✗P0 | `custom_bonepointemitter.fxgraph` | effects | 1 | 自訂骨點發射器著色器 | 自译(词表) |
| ✗P0/版本 | `custom_bonetubeemitter.fxgraph` | effects | 5 | 自訂骨 tube 發射器著色器 | 自译·含未译词元 |
| ✗P0 | `custom_boxemitter.fxgraph` | effects | 2 | 自訂盒發射器著色器 | 自译(词表) |
| ✗P0 | `custom_boxemitterwave.fxgraph` | effects | 1 | 自訂盒發射器波著色器 | 自译(词表) |
| ✗P0 | `custom_boxexplosion.fxgraph` | effects | 3 | 自訂盒爆炸著色器 | 自译(词表) |
| ✗P0 | `custom_boxexplosion_nontl.fxgraph` | effects | 1 | 自訂盒爆炸不 ntl 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_branchemitter.fxgraph` | effects | 2 | 自訂 branch 發射器著色器 | 自译·含未译词元 |
| ✗P0 | `custom_buffintensity.fxgraph` | effects | 1 | 自訂增益內 tensity 著色器 | 自译·含未译词元 |
| ✗经济 | `custom_calledshots.fxgraph` | effects | 1 | 自訂 c 全 edshots 著色器 | 自译·含未译词元 |
| ◐1/2 | `custom_camerafade.fxgraph` | effects | 2 | 自訂相機淡出著色器 | 自译(词表) |
| ✅ | `custom_cancelfade.fxgraph` | effects | 1 | 自訂 cancel 淡出著色器 | 自译·含未译词元 |
| ✗P0 | `custom_cannonshatterupdate.fxgraph` | effects | 1 | 自訂 can 不 n 碎裂更新著色器 | 自译·含未译词元 |
| ✗P0 | `custom_castglowoncontact.fxgraph` | effects | 1 | 自訂 cast 發光 on 接觸著色器 | 自译·含未译词元 |
| ✗P2 | `custom_chain.fxgraph` | effects | 1 | 自訂連鎖著色器 | 自译(词表) |
| ✗P0 | `custom_chainconstraint.fxgraph` | effects | 3 | 自訂連鎖 const 降雨 t 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_chaingrd_update.fxgraph` | effects | 1 | 自訂連鎖地面更新著色器 | 自译(词表) |
| ✗P0 | `custom_chainhook.fxgraph` | effects | 1 | 自訂連鎖 hook 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_chainorientation.fxgraph` | effects | 1 | 自訂連鎖 orientation 著色器 | 自译·含未译词元 |
| ✗版本/P0 | `custom_chaintotrail.fxgraph` | effects | 2 | 自訂連鎖至軌跡著色器 | 自译(词表) |
| ✗P0 | `custom_chaintotube_timeline.fxgraph` | effects | 1 | 自訂連鎖至 tube 時間軸著色器 | 自译·含未译词元 |
| ✅ | `custom_channel_lookupcolor.fxgraph` | effects | 2 | 自訂通道查詢色著色器 | 自译(词表) |
| ✅ | `custom_channel_lookupcolor_02.fxgraph` | effects | 1 | 自訂通道查詢色 02 著色器 | 自译(词表) |
| ✅ | `custom_channel_rgbmultiplier.fxgraph` | effects | 1 | 自訂通道 RGB 多重 plier 著色器 | 自译·含未译词元 |
| ✗版本 | `custom_chargeintensity.fxgraph` | effects | 1 | 自訂 charge 內 tensity 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_chillaurascale.fxgraph` | effects | 1 | 自訂 chill 光環縮放著色器 | 自译·含未译词元 |
| ✗P0 | `custom_chilled.fxgraph` | effects | 1 | 自訂冰緩著色器 | 自译(词表) |
| ✗经济 | `custom_chorma_emissive.fxgraph` | effects | 1 | 自訂 chorma 自發光著色器 | 自译·含未译词元 |
| ✗P0 | `custom_circleemitter.fxgraph` | effects | 1 | 自訂圓發射器著色器 | 自译(词表) |
| ✗P2 | `custom_clouds_blurry.fxgraph` | effects | 1 | 自訂雲模糊 ry 著色器 | 自译·含未译词元 |
| ✗经济 | `custom_colorchange.fxgraph` | effects | 2 | 自訂色 change 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_comboring_behavior.fxgraph` | effects | 2 | 自訂 combo 環 behavior 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_concavityshape_direction_trail.fxgraph` | effects | 2 | 自訂 concavityshape 方向軌跡著色器 | 自译·含未译词元 |
| ✗P0 | `custom_condition_animateddistance.fxgraph` | effects+leagues | 2 | 自訂條件動畫距離著色器 | 自译(词表) |
| ✗P0 | `custom_condition_distance.fxgraph` | effects | 1 | 自訂條件距離著色器 | 自译(词表) |
| ✗P0/版本 | `custom_condition_lifetime.fxgraph` | effects | 5 | 自訂條件生命期著色器 | 自译(词表) |
| ✗P0 | `custom_condition_timeline.fxgraph` | effects | 1 | 自訂條件時間軸著色器 | 自译(词表) |
| ✗P0 | `custom_condition_timelineresume.fxgraph` | effects | 1 | 自訂條件時間軸 resume 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_conditionhandling.fxgraph` | effects | 2 | 自訂條件 h 與 l 內 g 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_crumblecondition.fxgraph` | effects | 1 | 自訂 crumble 條件著色器 | 自译·含未译词元 |
| ✗P0 | `custom_crystalfade.fxgraph` | effects | 2 | 自訂晶體淡出著色器 | 自译(词表) |
| ✗P0 | `custom_cull.fxgraph` | effects | 1 | 自訂 cull 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_cullingnormalfix.fxgraph` | effects | 2 | 自訂 cull 內 g 正常修正著色器 | 自译·含未译词元 |
| ✗P0 | `custom_cullparticle.fxgraph` | effects | 1 | 自訂 cull 粒子著色器 | 自译·含未译词元 |
| ✗P0 | `custom_cullparticles_bytimelinefloat.fxgraph` | effects | 1 | 自訂 cull 粒子隨時間線浮點著色器 | 自译·含未译词元 |
| ✗P0 | `custom_curlnoise_emitpos.fxgraph` | effects | 3 | 自訂捲曲噪聲發射 pos 著色器 | 自译·含未译词元 |
| ✗版本 | `custom_curlnoise_wind.fxgraph` | effects | 1 | 自訂捲曲噪聲風著色器 | 自译(词表) |
| ✗P0 | `custom_customdata.fxgraph` | effects | 1 | 自訂自訂數據著色器 | 自译(词表) |
| ✗P0 | `custom_custommaterial.fxgraph` | effects | 5 | 自訂自訂材質著色器 | 自译(词表) |
| ✗P0 | `custom_custommaterial_uv2.fxgraph` | effects | 2 | 自訂自訂材質 UV 2 著色器 | 自译(词表) |
| ✗P0 | `custom_cylinderspline.fxgraph` | effects | 1 | 自訂圓柱 sp 線著色器 | 自译·含未译词元 |
| ✗P0 | `custom_damagetype_light.fxgraph` | effects | 1 | 自訂傷害類型光著色器 | 自译(词表) |
| ✅ | `custom_dangerwarning.fxgraph` | effects | 1 | 自訂 dangerwarn 內 g 著色器 | 自译·含未译词元 |
| ✗经济 | `custom_data_inheritoriginalalpha.fxgraph` | effects | 12 | 自訂數據繼承原點 al 透明著色器 | 自译·含未译词元 |
| ✗P0 | `custom_data_time.fxgraph` | effects | 1 | 自訂數據時間著色器 | 自译(词表) |
| ✗P0 | `custom_debuff_chaosdot.fxgraph` | effects | 1 | 自訂減益混沌點著色器 | 自译(词表) |
| ✗P0 | `custom_debuff_shocked.fxgraph` | effects | 2 | 自訂減益感電著色器 | 自译(词表) |
| ✅ | `custom_decalglow.fxgraph` | effects | 2 | 自訂貼花發光著色器 | 自译(词表) |
| ✗P0 | `custom_detailmap_normal.fxgraph` | effects | 1 | 自訂細節貼圖正常著色器 | 自译(词表) |
| ✗P1/P2 | `custom_dielectricspecgloss.fxgraph` | effects | 5 | 自訂電介質高光光澤著色器 | 自译(词表) |
| ✗P0 | `custom_dielectricspecglossbn.fxgraph` | effects | 1 | 自訂電介質高光光澤 bn 著色器 | 自译·含未译词元 |
| ✗P0/版本 | `custom_diffusiverefraction.fxgraph` | effects | 3 | 自訂 diffusive 折射著色器 | 自译·含未译词元 |
| ✗P0 | `custom_directionalcircle.fxgraph` | effects | 3 | 自訂方向圓著色器 | 自译(词表) |
| ✗P0 | `custom_directionalcircleemitter.fxgraph` | effects | 2 | 自訂方向圓發射器著色器 | 自译(词表) |
| ✗版本 | `custom_directionmask.fxgraph` | effects | 1 | 自訂方向遮罩著色器 | 自译(词表) |
| ✗P0 | `custom_directionovertime.fxgraph` | effects | 1 | 自訂方向上方時間著色器 | 自译(词表) |
| ✗P0 | `custom_displacement.fxgraph` | effects | 1 | 自訂位移著色器 | 自译(词表) |
| ✗P0 | `custom_displacement_local.fxgraph` | effects | 1 | 自訂位移局部著色器 | 自译(词表) |
| ✗P0 | `custom_displacement_world.fxgraph` | effects | 5 | 自訂位移世界著色器 | 自译(词表) |
| ✗P0 | `custom_displacement_world_overlife.fxgraph` | effects | 5 | 自訂位移世界隨生命著色器 | 自译(词表) |
| ✗P0 | `custom_displacement_world_radial.fxgraph` | effects | 1 | 自訂位移世界輻射著色器 | 自译(词表) |
| ✗P0 | `custom_displacement_world_tlf.fxgraph` | effects | 1 | 自訂位移世界軌跡生命著色器 | 自译(词表) |
| ✗P0 | `custom_displacement_world_vc.fxgraph` | effects | 1 | 自訂位移世界頂點色著色器 | 自译(词表) |
| ✗P0 | `custom_displacementparticle_world.fxgraph` | effects | 2 | 自訂位移粒子世界著色器 | 自译(词表) |
| ✗P0 | `custom_displayperemitter.fxgraph` | effects | 2 | 自訂 display 每發射器著色器 | 自译·含未译词元 |
| ✗版本 | `custom_dontcopy.fxgraph` | effects | 1 | 自訂 dontcopy 著色器 | 自译·含未译词元 |
| ✗经济 | `custom_dontcopy02.fxgraph` | effects | 1 | 自訂 dontcopy02 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_dynamiccondition.fxgraph` | effects | 1 | 自訂動態條件著色器 | 自译(词表) |
| ✗P0 | `custom_dynamicscale.fxgraph` | effects | 1 | 自訂動態縮放著色器 | 自译(词表) |
| ✗P0 | `custom_dynamicspawnpositionoverride.fxgraph` | effects | 1 | 自訂動態 spawn 位置覆寫著色器 | 自译·含未译词元 |
| ✗P0 | `custom_dynamictime.fxgraph` | effects | 1 | 自訂動態時間著色器 | 自译(词表) |
| ✗P0 | `custom_elapsedfromcondition.fxgraph` | effects | 1 | 自訂 elapsed 自條件著色器 | 自译·含未译词元 |
| ✗P0 | `custom_emergeloop.fxgraph` | effects | 1 | 自訂 emerge 循環著色器 | 自译·含未译词元 |
| ✅ | `custom_emissive.fxgraph` | effects | 1 | 自訂自發光著色器 | 自译(词表) |
| ✅ | `custom_emissive_mult.fxgraph` | effects | 1 | 自訂自發光相乘著色器 | 自译(词表) |
| ✅ | `custom_emissive_mult_bytimelinefloat_cyrstal.fxgraph` | effects | 1 | 自訂自發光相乘隨時間線浮點 cyrstal 著色器 | 自译·含未译词元 |
| ✅ | `custom_emissive_mult_bytimelinefloat_prelight.fxgraph` | effects | 1 | 自訂自發光相乘隨時間線浮點前置光照著色器 | 自译(词表) |
| ✅ | `custom_emissive_mult_bytimelinefloat_tex.fxgraph` | effects | 2 | 自訂自發光相乘隨時間線浮點紋理著色器 | 自译(词表) |
| ✅ | `custom_emissiveadd_tex.fxgraph` | effects | 1 | 自訂自發光疊加紋理著色器 | 自译(词表) |
| ✗经济 | `custom_emissivebydistance.fxgraph` | effects | 1 | 自訂自發光依距離著色器 | 自译(词表) |
| ✅ | `custom_emissivebyplayerdistance.fxgraph` | effects | 1 | 自訂自發光依 player 距離著色器 | 自译·含未译词元 |
| ◐1/2 | `custom_emissivemulti_height.fxgraph` | effects | 2 | 自訂自發光多重高度著色器 | 自译(词表) |
| ✅ | `custom_emissivemulttlp_tex.fxgraph` | effects | 1 | 自訂自發光相乘 tlp 紋理著色器 | 自译·含未译词元 |
| ✅ | `custom_emissivetime.fxgraph` | effects | 1 | 自訂自發光時間著色器 | 自译(词表) |
| ✗P0 | `custom_emitdirectiontarget_circle.fxgraph` | effects | 1 | 自訂發射方向 target 圓著色器 | 自译·含未译词元 |
| ✗P0 | `custom_emitdirectiontarget_local.fxgraph` | effects | 4 | 自訂發射方向 target 局部著色器 | 自译·含未译词元 |
| ✗P0 | `custom_emitdistributionbeam.fxgraph` | effects | 1 | 自訂發射 distribution 光束著色器 | 自译·含未译词元 |
| ✗P0 | `custom_emitdistributionbetweenbones.fxgraph` | effects | 2 | 自訂發射 distribution 之間骨 s 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_emitmasksimple.fxgraph` | effects | 4 | 自訂發射遮罩簡易著色器 | 自译(词表) |
| ✗P0 | `custom_emitoncond.fxgraph` | effects | 1 | 自訂發射 oncond 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_emitrotationtarget.fxgraph` | effects | 2 | 自訂發射旋轉 target 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_emitscale_circle.fxgraph` | effects | 1 | 自訂發射縮放圓著色器 | 自译(词表) |
| ✗P0 | `custom_emitscaleanimationdata.fxgraph` | effects | 2 | 自訂發射縮放動畫數據著色器 | 自译(词表) |
| ✗P0 | `custom_emitscalexyz.fxgraph` | effects | 1 | 自訂發射縮放 xyz 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_emitterdistribution.fxgraph` | effects | 1 | 自訂發射器 distribution 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_emittermask_vertical.fxgraph` | effects | 2 | 自訂發射器遮罩垂直著色器 | 自译(词表) |
| ✗P0 | `custom_emittermask_vertical_timeline.fxgraph` | effects | 1 | 自訂發射器遮罩垂直時間軸著色器 | 自译(词表) |
| ✗P0 | `custom_emitteroffsetlocal.fxgraph` | effects | 3 | 自訂發射器偏移局部著色器 | 自译(词表) |
| ✗P0 | `custom_emitteroffsettobone.fxgraph` | effects | 1 | 自訂發射器偏移至骨著色器 | 自译(词表) |
| ✗版本 | `custom_emitteroffsetworld.fxgraph` | effects | 1 | 自訂發射器偏移世界著色器 | 自译(词表) |
| ✗P0 | `custom_emitterrotatelocal.fxgraph` | effects | 1 | 自訂發射器旋轉局部著色器 | 自译(词表) |
| ✗P0 | `custom_emitterscale.fxgraph` | effects | 3 | 自訂發射器縮放著色器 | 自译(词表) |
| ✗P0 | `custom_emitterspheremask.fxgraph` | effects | 1 | 自訂發射器球體遮罩著色器 | 自译(词表) |
| ✗P0 | `custom_emitteruvs.fxgraph` | effects | 1 | 自訂發射器 UV 著色器 | 自译(词表) |
| ✗P0 | `custom_emitteruvs_tochannel.fxgraph` | effects | 1 | 自訂發射器 UV 寫入通道著色器 | 自译(词表) |
| ✗版本 | `custom_emitvelocityalong.fxgraph` | effects | 1 | 自訂發射速度沿著色器 | 自译(词表) |
| ✗版本 | `custom_emitvelocityworldxyz.fxgraph` | effects | 1 | 自訂發射速度世界 xyz 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_endurancebeat.fxgraph` | effects | 1 | 自訂結束 urancebeat 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_epk_scale.fxgraph` | effects | 1 | 自訂 EPK 縮放著色器 | 自译(词表) |
| ✅ | `custom_epk_step_texturestatic.fxgraph` | effects | 1 | 自訂 EPK 階靜態紋理著色器 | 自译(词表) |
| ✗P0 | `custom_epkfloatvelocitymultiplier.fxgraph` | effects | 1 | 自訂 EPK 浮點速度多重 plier 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_epkscalarchannel.fxgraph` | effects | 2 | 自訂 EPKscalar 通道著色器 | 自译·含未译词元 |
| ✗P0 | `custom_epkstack.fxgraph` | effects | 1 | 自訂 EPKstack 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_epktimethreshold.fxgraph` | effects | 1 | 自訂 EPK 時間 threshold 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_expandbyuv.fxgraph` | effects | 1 | 自訂擴展依 UV 著色器 | 自译(词表) |
| ✗P0 | `custom_eyeball_randseed.fxgraph` | effects | 1 | 自訂 eyeb 全隨機種子著色器 | 自译·含未译词元 |
| ✗P0 | `custom_eyeball_small.fxgraph` | effects | 1 | 自訂 eyeb 全小著色器 | 自译·含未译词元 |
| ✗P0 | `custom_eyeballanim.fxgraph` | effects | 1 | 自訂 eyeb 全 anim 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_eyelidanim.fxgraph` | effects | 1 | 自訂 eyelidanim 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_faceawayfromparent.fxgraph` | effects | 1 | 自訂 faceaway 自 parent 著色器 | 自译·含未译词元 |
| ✅ | `custom_faceglow.fxgraph` | effects | 1 | 自訂 face 發光著色器 | 自译·含未译词元 |
| ✗P0 | `custom_fade.fxgraph` | effects | 1 | 自訂淡出著色器 | 自译(词表) |
| ✅ | `custom_fade_bytimeline.fxgraph` | effects | 1 | 自訂淡出隨時間線著色器 | 自译(词表) |
| ✅ | `custom_fade_height.fxgraph` | effects | 1 | 自訂淡出高度著色器 | 自译(词表) |
| ✅ | `custom_fadebytime_nooverride.fxgraph` | effects | 3 | 自訂隨時間淡出不覆寫著色器 | 自译(词表) |
| ✅ | `custom_fadebytimeline.fxgraph` | effects | 1 | 自訂隨時間淡出線著色器 | 自译(词表) |
| ✅ | `custom_fadebytimelinefloat_prelight.fxgraph` | effects | 6 | 自訂隨時間淡出線浮點前置光照著色器 | 自译(词表) |
| ✅ | `custom_fadebytimelinefloat_prelight_02.fxgraph` | effects | 1 | 自訂隨時間淡出線浮點前置光照 02 著色器 | 自译(词表) |
| ✅ | `custom_fadebytimelinefloat_tex.fxgraph` | effects | 1 | 自訂隨時間淡出線浮點紋理著色器 | 自译(词表) |
| ✅ | `custom_fadebytimeonce_nooverride.fxgraph` | effects | 1 | 自訂隨時間淡出單次不覆寫著色器 | 自译(词表) |
| ✗版本 | `custom_fadeheight.fxgraph` | effects | 1 | 自訂淡出高度著色器 | 自译(词表) |
| ✅ | `custom_fadeparameter.fxgraph` | effects | 1 | 自訂淡出 parameter 著色器 | 自译·含未译词元 |
| ✅ | `custom_fadeparticles.fxgraph` | effects | 1 | 自訂淡出粒子著色器 | 自译(词表) |
| ✗P0 | `custom_fadereleased.fxgraph` | effects | 1 | 自訂淡出 released 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_fallenstarobjpos.fxgraph` | effects | 1 | 自訂 f 全 en 星 objpos 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_field_groundsplat_ripples.fxgraph` | effects | 1 | 自訂場地面貼花漣漪著色器 | 自译(词表) |
| ✗P0 | `custom_field_liquid_init.fxgraph` | effects | 1 | 自訂場液體初始著色器 | 自译(词表) |
| ✗P0 | `custom_field_liquid_init_triplanner.fxgraph` | effects | 6 | 自訂場液體初始 triplanner 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_field_liquid_trailsinit.fxgraph` | effects | 1 | 自訂場液體軌跡初始著色器 | 自译(词表) |
| ✗P0 | `custom_field_sand_init.fxgraph` | effects | 2 | 自訂場沙初始著色器 | 自译(词表) |
| ✗P0 | `custom_field_spheremask.fxgraph` | effects | 2 | 自訂場球體遮罩著色器 | 自译(词表) |
| ✗P2 | `custom_fieldsplash.fxgraph` | effects | 1 | 自訂場 pl 灰燼著色器 | 自译·含未译词元 |
| ✗P0/版本 | `custom_flagconstraint.fxgraph` | effects | 9 | 自訂旗幟 const 降雨 t 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_flagconstraint_fire.fxgraph` | effects | 1 | 自訂旗幟 const 降雨 t 火焰著色器 | 自译·含未译词元 |
| ✗P0 | `custom_flags.fxgraph` | effects | 2 | 自訂旗幟 s 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_flapping_wings.fxgraph` | effects | 3 | 自訂 flapp 內 g 翼著色器 | 自译·含未译词元 |
| ✗P0 | `custom_flareup.fxgraph` | effects | 1 | 自訂耀斑 up 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_flipbookrandompick_dielectricspecglossbn.fxgraph` | effects | 1 | 自訂翻書動畫隨機 pick 電介質高光光澤 bn 著色器 | 自译·含未译词元 |
| ✅ | `custom_foam_mask.fxgraph` | effects | 1 | 自訂 foam 遮罩著色器 | 自译·含未译词元 |
| ✗P0/版本 | `custom_forceemitonground.fxgraph` | effects | 7 | 自訂力發射 on 地面著色器 | 自译·含未译词元 |
| ✗P0 | `custom_forceemitteronground.fxgraph` | effects | 1 | 自訂力發射器 on 地面著色器 | 自译·含未译词元 |
| ✗P0 | `custom_forceonground.fxgraph` | effects | 4 | 自訂力 on 地面著色器 | 自译·含未译词元 |
| ✗版本 | `custom_fresnelglow_flash.fxgraph` | effects | 1 | 自訂菲涅爾發光閃光著色器 | 自译(词表) |
| ✅ | `custom_fresnelstatic.fxgraph` | effects | 1 | 自訂靜態菲涅爾著色器 | 自译(词表) |
| ✗P0 | `custom_fx_cyl_ctrls.fxgraph` | effects | 1 | 自訂特效 cyl 控制著色器 | 自译·含未译词元 |
| ✗P0 | `custom_fx_torus_ctrls.fxgraph` | effects | 2 | 自訂特效至 rus 控制著色器 | 自译·含未译词元 |
| ✗P0 | `custom_gameplayemitter.fxgraph` | effects | 1 | 自訂 gameplay 發射器著色器 | 自译·含未译词元 |
| ✗P0 | `custom_gasignitioncolour.fxgraph` | effects | 1 | 自訂 gasignition 色著色器 | 自译·含未译词元 |
| ✗版本 | `custom_gasignitionmask.fxgraph` | effects | 1 | 自訂 gasignition 遮罩著色器 | 自译·含未译词元 |
| ✗P0 | `custom_gasscaling.fxgraph` | effects | 1 | 自訂 gasscal 內 g 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_ghostduration.fxgraph` | effects | 1 | 自訂幽靈 duration 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_ghostsurge_timeline.fxgraph` | effects | 1 | 自訂幽靈湧浪時間軸著色器 | 自译(词表) |
| ✅ | `custom_glowalpha.fxgraph` | effects | 2 | 自訂發光透明著色器 | 自译(词表) |
| ✅ | `custom_glowcenter.fxgraph` | effects | 1 | 自訂發光中心著色器 | 自译(词表) |
| ✗经济 | `custom_glowend.fxgraph` | effects | 1 | 自訂發光結束著色器 | 自译(词表) |
| ✗P0 | `custom_gpdirrotate.fxgraph` | effects | 1 | 自訂 gpdir 旋轉著色器 | 自译·含未译词元 |
| ✗P0 | `custom_gravitymultiplier.fxgraph` | effects | 1 | 自訂 gravity 多重 plier 著色器 | 自译·含未译词元 |
| ✅ | `custom_grdembers.fxgraph` | effects | 2 | 自訂地面餘燼著色器 | 自译(词表) |
| ✗P0 | `custom_ground_ctrls.fxgraph` | effects | 1 | 自訂地面控制著色器 | 自译(词表) |
| ✗P0 | `custom_groundbloodrune_radial.fxgraph` | effects | 1 | 自訂地面血液符文輻射著色器 | 自译(词表) |
| ✗P0 | `custom_groundbreak.fxgraph` | effects | 1 | 自訂地面碎裂著色器 | 自译(词表) |
| ✗P0 | `custom_groundbreak_direction.fxgraph` | effects | 1 | 自訂地面碎裂方向著色器 | 自译(词表) |
| ✗P0 | `custom_groundbreak_direction_trail.fxgraph` | effects | 3 | 自訂地面碎裂方向軌跡著色器 | 自译(词表) |
| ✗P0 | `custom_groundbreak_direction_vc.fxgraph` | effects | 2 | 自訂地面碎裂方向頂點色著色器 | 自译(词表) |
| ✗P0 | `custom_groundbreak_radial.fxgraph` | effects | 9 | 自訂地面碎裂輻射著色器 | 自译(词表) |
| ✗P0 | `custom_groundcolor_triplanar.fxgraph` | effects | 1 | 自訂地面色三面著色器 | 自译(词表) |
| ✗版本 | `custom_grounddistancefade.fxgraph` | effects | 1 | 自訂地面距離淡出著色器 | 自译(词表) |
| ✗P0 | `custom_groundmesh.fxgraph` | effects | 1 | 自訂地面網格著色器 | 自译(词表) |
| ✗版本 | `custom_groundnormals.fxgraph` | effects | 2 | 自訂地面正常 s 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_groundnormals_triplanar.fxgraph` | effects | 1 | 自訂地面正常 s 三面著色器 | 自译·含未译词元 |
| ✗P0 | `custom_groundsplat.fxgraph` | effects | 1 | 自訂地面貼花著色器 | 自译(词表) |
| ✗P0 | `custom_groundsplat_directional.fxgraph` | effects | 2 | 自訂地面貼花方向著色器 | 自译(词表) |
| ✗P0 | `custom_groundsplat_groups.fxgraph` | effects | 1 | 自訂地面貼花群組 s 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_groundsplat_ripples.fxgraph` | effects | 1 | 自訂地面貼花漣漪著色器 | 自译(词表) |
| ✅ | `custom_groupuvs.fxgraph` | effects | 1 | 自訂群組 UV 著色器 | 自译(词表) |
| ✗P0 | `custom_growroots.fxgraph` | effects | 1 | 自訂 growroots 著色器 | 自译·含未译词元 |
| ✗版本/P0 | `custom_gushing.fxgraph` | effects | 5 | 自訂 gush 內 g 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_handspheremask_localposition.fxgraph` | effects | 2 | 自訂 h 與球體遮罩局部位置著色器 | 自译·含未译词元 |
| ✅ | `custom_healpulse_sphere.fxgraph` | effects | 1 | 自訂 heal 脈衝球體著色器 | 自译·含未译词元 |
| ✅ | `custom_heatfire.fxgraph` | effects | 1 | 自訂 heat 火焰著色器 | 自译·含未译词元 |
| ✗P0 | `custom_heatmask.fxgraph` | effects | 1 | 自訂 heat 遮罩著色器 | 自译·含未译词元 |
| ✅ | `custom_heatskull.fxgraph` | effects | 1 | 自訂 heat 骷髏著色器 | 自译·含未译词元 |
| ✗P0 | `custom_hide_particlecount.fxgraph` | effects | 1 | 自訂隱藏粒子 count 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_hidegroupsegments.fxgraph` | effects | 1 | 自訂隱藏群組 segments 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_hideshards.fxgraph` | effects | 1 | 自訂隱藏 s 硬 s 著色器 | 自译·含未译词元 |
| ✅ | `custom_huemask_texture.fxgraph` | effects | 1 | 自訂色調遮罩紋理著色器 | 自译(词表) |
| ◐1/2 | `custom_hueshift.fxgraph` | effects | 2 | 自訂色調偏移著色器 | 自译(词表) |
| ✅ | `custom_hueshift_texturestatic.fxgraph` | leagues | 1 | 自訂色調偏移靜態紋理著色器 | 自译(词表) |
| ✗经济 | `custom_hueshift_tlf.fxgraph` | effects | 1 | 自訂色調偏移軌跡生命著色器 | 自译(词表) |
| ✗P0 | `custom_impulse.fxgraph` | effects | 2 | 自訂 im 脈衝著色器 | 自译·含未译词元 |
| ✗经济 | `custom_inherit_groundalbedo_texcalc.fxgraph` | effects | 1 | 自訂繼承地面反照率紋理計算著色器 | 自译(词表) |
| ✗P0 | `custom_initialspawnpositionoverride.fxgraph` | effects | 1 | 自訂初始 ialspawn 位置覆寫著色器 | 自译·含未译词元 |
| ✅ | `custom_innercracks.fxgraph` | effects | 8 | 自訂內部裂紋著色器 | 自译(词表) |
| ✗P0 | `custom_innermaterial_local.fxgraph` | effects | 2 | 自訂內部材質局部著色器 | 自译(词表) |
| ✗P0 | `custom_innermaterial_localuv2.fxgraph` | effects | 2 | 自訂內部材質局部 UV2 著色器 | 自译(词表) |
| ✗P0 | `custom_innermaterial_world.fxgraph` | effects | 1 | 自訂內部材質世界著色器 | 自译(词表) |
| ◐1/3 | `custom_insideuvs.fxgraph` | effects | 3 | 自訂內 UV 著色器 | 自译(词表) |
| ✗P0 | `custom_invisible.fxgraph` | effects | 1 | 自訂內 visible 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_jacobsladder.fxgraph` | effects | 1 | 自訂 jacobsl 疊加 er 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_jitter.fxgraph` | effects | 1 | 自訂 jitter 著色器 | 自译·含未译词元 |
| ✗版本 | `custom_killonprojectiletransition.fxgraph` | effects | 1 | 自訂 killon 投射 ile 過渡著色器 | 自译·含未译词元 |
| ✗P0 | `custom_killshards.fxgraph` | effects | 1 | 自訂 kills 硬 s 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_kinematic_dualtensorrotation.fxgraph` | effects | 1 | 自訂 k 內 ematicdualtensor 旋轉著色器 | 自译·含未译词元 |
| ✗P0 | `custom_l_animation.fxgraph` | effects | 1 | 自訂 l 動畫著色器 | 自译·含未译词元 |
| ✗P0 | `custom_l_hide.fxgraph` | effects | 1 | 自訂 l 隱藏著色器 | 自译·含未译词元 |
| ✗P0 | `custom_lifetimeburstalong.fxgraph` | effects | 1 | 自訂生命期 burst 沿著色器 | 自译·含未译词元 |
| ✗版本 | `custom_lightningemitter.fxgraph` | effects | 4 | 自訂閃電發射器著色器 | 自译(词表) |
| ✗P0 | `custom_liquid_init.fxgraph` | effects | 1 | 自訂液體初始著色器 | 自译(词表) |
| ✗P0 | `custom_liquid_wavevelocity.fxgraph` | effects | 1 | 自訂液體波速度著色器 | 自译(词表) |
| ✗P0 | `custom_liquidvelocity.fxgraph` | effects | 1 | 自訂液體速度著色器 | 自译(词表) |
| ✗P0 | `custom_lockcannon.fxgraph` | effects | 1 | 自訂鎖定 can 不 n 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_lockgroup.fxgraph` | effects | 3 | 自訂鎖定群組著色器 | 自译(词表) |
| ✗版本 | `custom_lockleadposition.fxgraph` | effects | 2 | 自訂鎖定 lead 位置著色器 | 自译·含未译词元 |
| ✗P0 | `custom_locktoshape.fxgraph` | effects | 2 | 自訂鎖定至 shape 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_locustattraction.fxgraph` | effects | 1 | 自訂 locustattraction 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_locustspawnpoint.fxgraph` | effects | 1 | 自訂 locustspawnpo 內 t 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_logic.fxgraph` | effects | 7 | 自訂 logic 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_logic_alt.fxgraph` | effects | 1 | 自訂 logicalt 著色器 | 自译·含未译词元 |
| ✅ | `custom_lookupcolor.fxgraph` | effects | 1 | 自訂查詢色著色器 | 自译(词表) |
| ✗P0 | `custom_lookupcolorlerp.fxgraph` | effects | 3 | 自訂查詢色 lerp 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_magma.fxgraph` | effects | 1 | 自訂 magma 著色器 | 自译·含未译词元 |
| ✗版本 | `custom_mainuv_actorscale.fxgraph` | effects | 1 | 自訂主 UVac 至 r 縮放著色器 | 自译·含未译词元 |
| ◐1/2 | `custom_mask_animated_particle.fxgraph` | effects | 2 | 自訂遮罩動畫粒子著色器 | 自译(词表) |
| ✗P0 | `custom_mask_fresnel.fxgraph` | effects | 1 | 自訂遮罩菲涅爾著色器 | 自译(词表) |
| ✗P0 | `custom_mask_fresnelstatic.fxgraph` | effects | 2 | 自訂遮罩靜態菲涅爾著色器 | 自译(词表) |
| ✗P0 | `custom_mask_objectaxis.fxgraph` | effects | 1 | 自訂遮罩物體軸著色器 | 自译(词表) |
| ✗P0 | `custom_mask_sphere.fxgraph` | effects | 1 | 自訂遮罩球體著色器 | 自译(词表) |
| ✗版本 | `custom_mask_spherical_meshspace_static.fxgraph` | effects | 1 | 自訂遮罩球形網格空間靜態著色器 | 自译(词表) |
| ◐2/3 | `custom_mask_spherical_objectspace_static.fxgraph` | effects | 3 | 自訂遮罩球形物體空間靜態著色器 | 自译(词表) |
| ✅ | `custom_mask_texturestatic.fxgraph` | effects | 1 | 自訂遮罩靜態紋理著色器 | 自译(词表) |
| ✗P0 | `custom_mask_triplanartex.fxgraph` | effects | 4 | 自訂遮罩三面紋理著色器 | 自译(词表) |
| ✗P0/版本 | `custom_mask_uvs_static.fxgraph` | effects | 2 | 自訂遮罩 UV 靜態著色器 | 自译(词表) |
| ✗P0 | `custom_mask_uvs_static_02.fxgraph` | effects | 1 | 自訂遮罩 UV 靜態 02 著色器 | 自译(词表) |
| ✅ | `custom_mask_uvs_static_03.fxgraph` | effects | 1 | 自訂遮罩 UV 靜態 03 著色器 | 自译(词表) |
| ✗P0 | `custom_mask_weapon_texture.fxgraph` | effects | 11 | 自訂遮罩武器紋理著色器 | 自译(词表) |
| ✗经济 | `custom_materialfade.fxgraph` | effects | 1 | 自訂材質淡出著色器 | 自译(词表) |
| ✗P0 | `custom_meshangle.fxgraph` | effects | 1 | 自訂網格 angle 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_metalroughbn_uvclamp.fxgraph` | effects | 1 | 自訂金屬粗糙 bnUV 鉗制著色器 | 自译·含未译词元 |
| ✗P0 | `custom_moth_skin.fxgraph` | effects | 1 | 自訂 moth 皮膚著色器 | 自译·含未译词元 |
| ✗P0 | `custom_muddlepos_tex.fxgraph` | effects | 1 | 自訂泥地 dlepos 紋理著色器 | 自译·含未译词元 |
| ✅ | `custom_muddletextureuv2radialoffse.fxgraph` | effects | 1 | 自訂混合紋理 tureUV2 輻射 offse 著色器 | 自译·含未译词元 |
| ✗经济 | `custom_mult_bytimelinefloat_prelight.fxgraph` | effects | 1 | 自訂相乘隨時間線浮點前置光照著色器 | 自译(词表) |
| ✗P0 | `custom_multiquad.fxgraph` | effects | 1 | 自訂多重四著色器 | 自译(词表) |
| ✗P0 | `custom_multiquaduvs.fxgraph` | effects | 5 | 自訂多重四 UV 著色器 | 自译(词表) |
| ✅ | `custom_neck_hueshift.fxgraph` | effects | 1 | 自訂 neck 色調偏移著色器 | 自译·含未译词元 |
| ✗P0 | `custom_normal_local.fxgraph` | effects | 2 | 自訂正常局部著色器 | 自译(词表) |
| ✗P0 | `custom_normal_sample_tex.fxgraph` | effects | 1 | 自訂正常採樣紋理著色器 | 自译(词表) |
| ✗P0 | `custom_normaldetail_uv2.fxgraph` | effects | 1 | 自訂正常細節 UV 2 著色器 | 自译(词表) |
| ✗P0 | `custom_npcfade.fxgraph` | effects | 1 | 自訂 npc 淡出著色器 | 自译·含未译词元 |
| ✗P0 | `custom_offset_velocity_based.fxgraph` | effects | 1 | 自訂偏移速度基礎 d 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_offsetalong.fxgraph` | effects | 2 | 自訂偏移沿著色器 | 自译(词表) |
| ✗P0 | `custom_offsetlocal _uv2.fxgraph` | effects | 1 | 自訂偏移局部 UV 2 著色器 | 自译(词表) |
| ✗P0/版本 | `custom_offsetlocal.fxgraph` | effects | 11 | 自訂偏移局部著色器 | 自译(词表) |
| ✗P0 | `custom_offsetlocalbonebygroupid_randomnessfixed.fxgraph` | effects | 1 | 自訂偏移局部骨依群組 id 隨機 ness 修正 ed 著色器 | 自译·含未译词元 |
| ✗版本/P0 | `custom_offsetlocalbygroupid.fxgraph` | effects | 9 | 自訂偏移局部依群組 id 著色器 | 自译·含未译词元 |
| ✗经济 | `custom_offsetuv_material.fxgraph` | effects | 1 | 自訂偏移 UV 材質著色器 | 自译(词表) |
| ✗P0 | `custom_page_colour.fxgraph` | effects | 1 | 自訂 page 色著色器 | 自译·含未译词元 |
| ◐1/3 | `custom_parallaxuvspace.fxgraph` | effects | 3 | 自訂視差 UVpace 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_particleaim_wgd.fxgraph` | leagues | 1 | 自訂粒子 aimwgd 著色器 | 自译·含未译词元 |
| ✅ | `custom_particlecolortransition.fxgraph` | effects | 1 | 自訂粒子色過渡著色器 | 自译(词表) |
| ✗P0 | `custom_particleemissionctrl.fxgraph` | effects | 1 | 自訂粒子 emission 控制著色器 | 自译·含未译词元 |
| ✅ | `custom_particlefade_wgd.fxgraph` | leagues | 1 | 自訂粒子淡出 wgd 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_particleposition_scale_xyz.fxgraph` | effects | 1 | 自訂粒子位置縮放 XYZ 著色器 | 自译(词表) |
| ✗P0 | `custom_particlesemissionctrl.fxgraph` | effects | 2 | 自訂粒子 emission 控制著色器 | 自译·含未译词元 |
| ✅ | `custom_particlesepkfade.fxgraph` | effects | 1 | 自訂粒子 EPK 淡出著色器 | 自译(词表) |
| ◐1/2 | `custom_particlesfade.fxgraph` | effects | 2 | 自訂粒子淡出著色器 | 自译(词表) |
| ✗版本 | `custom_particlespawnmask.fxgraph` | effects | 1 | 自訂粒子 pawn 遮罩著色器 | 自译·含未译词元 |
| ✗P0 | `custom_pinspikes.fxgraph` | effects | 2 | 自訂 p 內尖刺著色器 | 自译·含未译词元 |
| ✅ | `custom_planetransition.fxgraph` | effects | 1 | 自訂面過渡著色器 | 自译(词表) |
| ✅ | `custom_playerproximityalpha.fxgraph` | effects | 1 | 自訂 playerproximity 透明著色器 | 自译·含未译词元 |
| ✅ | `custom_playerspheremask.fxgraph` | effects | 2 | 自訂 player 球體遮罩著色器 | 自译·含未译词元 |
| ✗P0 | `custom_pointattraction_lifetime.fxgraph` | effects | 3 | 自訂 po 內 tattraction 生命期著色器 | 自译·含未译词元 |
| ✗P0 | `custom_pointemitter.fxgraph` | effects | 1 | 自訂點發射器著色器 | 自译(词表) |
| ✗经济 | `custom_portalcol_tlp_tex.fxgraph` | effects | 1 | 自訂傳送門色 tlp 紋理著色器 | 自译·含未译词元 |
| ✅ | `custom_portalfade_tlp_tex.fxgraph` | effects | 1 | 自訂傳送門淡出 tlp 紋理著色器 | 自译·含未译词元 |
| ✅ | `custom_portalglow_tlp_tex.fxgraph` | effects | 1 | 自訂傳送門發光 tlp 紋理著色器 | 自译·含未译词元 |
| ✗P0 | `custom_portalscale_tlp.fxgraph` | effects | 1 | 自訂傳送門縮放 tlp 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_portalwiggle.fxgraph` | effects | 1 | 自訂傳送門 wiggle 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_posbind.fxgraph` | effects | 1 | 自訂 posb 內 d 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_prelight_sphere.fxgraph` | effects | 1 | 自訂前置光照球體著色器 | 自译(词表) |
| ✅ | `custom_prelight_texture.fxgraph` | effects | 1 | 自訂前置光照紋理著色器 | 自译(词表) |
| ✅ | `custom_primal_lookupcolor.fxgraph` | effects | 1 | 自訂 primal 查詢色著色器 | 自译·含未译词元 |
| ✗P0 | `custom_projectiveuvs.fxgraph` | effects | 1 | 自訂投射 iveUV 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_pulse_mask_fresnel.fxgraph` | effects | 2 | 自訂脈衝遮罩菲涅爾著色器 | 自译(词表) |
| ◐2/3 | `custom_pulse_sphere.fxgraph` | effects | 3 | 自訂脈衝球體著色器 | 自译(词表) |
| ✅ | `custom_pustule.fxgraph` | effects | 1 | 自訂 pustule 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_pxl_mask_fresnel_move.fxgraph` | effects | 1 | 自訂像素遮罩菲涅爾移動著色器 | 自译(词表) |
| ✗P0 | `custom_pxl_mask_objectaxis.fxgraph` | effects | 1 | 自訂像素遮罩物體軸著色器 | 自译(词表) |
| ✗P0 | `custom_pxl_mask_sphere.fxgraph` | effects | 4 | 自訂像素遮罩球體著色器 | 自译(词表) |
| ✗P0 | `custom_pxl_mask_sphere_prelight.fxgraph` | effects | 1 | 自訂像素遮罩球體前置光照著色器 | 自译(词表) |
| ✅ | `custom_pxl_mask_texture.fxgraph` | effects | 2 | 自訂像素遮罩紋理著色器 | 自译(词表) |
| ✗P0 | `custom_pxl_mask_triplanartex.fxgraph` | effects | 3 | 自訂像素遮罩三面紋理著色器 | 自译(词表) |
| ✅ | `custom_pxl_mask_uv2.fxgraph` | effects | 1 | 自訂像素遮罩 UV 2 著色器 | 自译(词表) |
| ✗P0 | `custom_r_animation.fxgraph` | effects | 1 | 自訂 r 動畫著色器 | 自译·含未译词元 |
| ✗P0 | `custom_r_channel.fxgraph` | effects | 1 | 自訂 r 通道著色器 | 自译·含未译词元 |
| ✗P0 | `custom_r_dispersed.fxgraph` | effects | 1 | 自訂 rdis 每 sed 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_r_hide.fxgraph` | effects | 1 | 自訂 r 隱藏著色器 | 自译·含未译词元 |
| ✗P0 | `custom_radial_ring_sheen_tex_tlf.fxgraph` | effects | 1 | 自訂輻射環 sheen 紋理軌跡生命著色器 | 自译·含未译词元 |
| ✗P0 | `custom_radial_ring_sheen_texfinal.fxgraph` | effects | 1 | 自訂輻射環 sheen 最終紋理著色器 | 自译·含未译词元 |
| ✗P0 | `custom_radialmask_scroll.fxgraph` | effects | 1 | 自訂輻射遮罩捲動著色器 | 自译(词表) |
| ✅ | `custom_randomnesstochannel.fxgraph` | effects | 2 | 自訂隨機 ness 寫入通道著色器 | 自译·含未译词元 |
| ✗P0 | `custom_raymask.fxgraph` | effects | 1 | 自訂 ray 遮罩著色器 | 自译·含未译词元 |
| ✗经济 | `custom_refractionglowmask.fxgraph` | effects | 1 | 自訂折射發光遮罩著色器 | 自译(词表) |
| ✗P0 | `custom_release.fxgraph` | effects | 2 | 自訂 release 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_resetscale.fxgraph` | effects | 1 | 自訂 reset 縮放著色器 | 自译·含未译词元 |
| ✗P0/版本 | `custom_revealparticles.fxgraph` | effects | 3 | 自訂顯現粒子著色器 | 自译(词表) |
| ✗P0 | `custom_revealparticles_corrupted.fxgraph` | effects | 1 | 自訂顯現粒子 corru 點 ed 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_revealparticles_divine.fxgraph` | effects | 1 | 自訂顯現粒子神聖著色器 | 自译(词表) |
| ✗P0 | `custom_revealparticlesonbiggerangle.fxgraph` | effects | 1 | 自訂顯現粒子 on 大 gerangle 著色器 | 自译·含未译词元 |
| ✗版本 | `custom_reviveopacity.fxgraph` | effects | 1 | 自訂 revive 不透明著色器 | 自译·含未译词元 |
| ✗版本 | `custom_ribbon_fixed_fps.fxgraph` | effects | 1 | 自訂緞帶修正 edfps 著色器 | 自译·含未译词元 |
| ✅ | `custom_ribbonfade.fxgraph` | effects | 1 | 自訂緞帶淡出著色器 | 自译(词表) |
| ✗版本 | `custom_ribbonsblur.fxgraph` | effects | 4 | 自訂緞帶 s 模糊著色器 | 自译·含未译词元 |
| ✗P0 | `custom_ringcontrols.fxgraph` | effects | 1 | 自訂環 controls 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_ringemitter.fxgraph` | effects | 2 | 自訂環發射器著色器 | 自译(词表) |
| ✗P0 | `custom_root_growth.fxgraph` | effects | 2 | 自訂 root 生長著色器 | 自译·含未译词元 |
| ✗P0 | `custom_roots.fxgraph` | effects | 6 | 自訂 roots 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_roots_uv2.fxgraph` | effects | 1 | 自訂 rootsUV 2 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_rosedriver.fxgraph` | effects | 1 | 自訂 rosedriver 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_rosehitglow.fxgraph` | effects | 1 | 自訂 rose 擊中發光著色器 | 自译·含未译词元 |
| ✗P0 | `custom_rotate_local.fxgraph` | effects | 3 | 自訂旋轉局部著色器 | 自译(词表) |
| ✗P0 | `custom_rotate_mesh_bytime.fxgraph` | effects | 1 | 自訂旋轉網格隨時間著色器 | 自译(词表) |
| ✗P0 | `custom_rotatetogroup.fxgraph` | leagues | 1 | 自訂旋轉至群組著色器 | 自译(词表) |
| ✗P0 | `custom_rotation_assembleandshatter.fxgraph` | effects | 1 | 自訂旋轉 assemble 與碎裂著色器 | 自译·含未译词元 |
| ✗P0 | `custom_rotationaroundcenter.fxgraph` | effects | 1 | 自訂繞軸旋轉中心著色器 | 自译(词表) |
| ✗P0 | `custom_rune_engrave.fxgraph` | effects | 1 | 自訂符文 en 墓著色器 | 自译·含未译词元 |
| ✗P0 | `custom_runeengrave.fxgraph` | effects | 1 | 自訂符文 en 墓著色器 | 自译·含未译词元 |
| ✗版本 | `custom_sand.fxgraph` | effects | 1 | 自訂沙著色器 | 自译(词表) |
| ✗P0 | `custom_sandflow.fxgraph` | effects | 2 | 自訂沙流動著色器 | 自译(词表) |
| ✗P0 | `custom_sandgravity.fxgraph` | effects | 1 | 自訂沙 gravity 著色器 | 自译·含未译词元 |
| ✗版本 | `custom_sandmat_overrides.fxgraph` | effects | 1 | 自訂沙 mat 覆寫 s 著色器 | 自译·含未译词元 |
| ✗版本 | `custom_sandsettings.fxgraph` | effects | 1 | 自訂沙 sett 內 gs 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_scale.fxgraph` | effects | 5 | 自訂縮放著色器 | 自译(词表) |
| ✗P0 | `custom_scale_by_height.fxgraph` | effects | 1 | 自訂縮放依高度著色器 | 自译(词表) |
| ✗P0 | `custom_scale_bytimelinefloat.fxgraph` | effects | 6 | 自訂縮放隨時間線浮點著色器 | 自译(词表) |
| ✗P0 | `custom_scale_bytimelinefloat_ground.fxgraph` | effects | 2 | 自訂縮放隨時間線浮點地面著色器 | 自译(词表) |
| ✗P0 | `custom_scale_corrupted.fxgraph` | effects | 1 | 自訂縮放 corru 點 ed 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_scale_divine.fxgraph` | effects | 1 | 自訂縮放神聖著色器 | 自译(词表) |
| ✗P0 | `custom_scale_overlife.fxgraph` | effects | 3 | 自訂縮放隨生命著色器 | 自译(词表) |
| ✗P0 | `custom_scale_overlife_surgetime_r.fxgraph` | effects | 1 | 自訂縮放隨生命湧浪時間 r 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_scale_overtlp.fxgraph` | effects | 1 | 自訂縮放上方 tlp 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_scale_proximity.fxgraph` | effects | 1 | 自訂縮放 proximity 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_scale_shake.fxgraph` | effects | 1 | 自訂縮放 shake 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_scale_shake_timeline.fxgraph` | effects | 1 | 自訂縮放 shake 時間軸著色器 | 自译·含未译词元 |
| ✗P0 | `custom_scale_timeline.fxgraph` | effects | 2 | 自訂縮放時間軸著色器 | 自译(词表) |
| ✗P0 | `custom_scale_timeline_03.fxgraph` | effects | 1 | 自訂縮放時間軸 03 著色器 | 自译(词表) |
| ✗P0 | `custom_scale_timelinefloat.fxgraph` | effects | 5 | 自訂縮放時間軸浮點著色器 | 自译(词表) |
| ✗P0 | `custom_scale_timelinefloat_bloom.fxgraph` | effects | 1 | 自訂縮放時間軸浮點 bloom 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_scale_tlf.fxgraph` | effects | 1 | 自訂縮放軌跡生命著色器 | 自译(词表) |
| ✗P0 | `custom_scale_to_aocenter.fxgraph` | effects | 3 | 自訂縮放至環境光遮蔽中心著色器 | 自译(词表) |
| ✗P0 | `custom_scale_xyz.fxgraph` | effects | 1 | 自訂縮放 XYZ 著色器 | 自译(词表) |
| ✗P0 | `custom_scale_xyz_overlife.fxgraph` | effects | 1 | 自訂縮放 XYZ 隨生命著色器 | 自译(词表) |
| ✗P0 | `custom_scale_xyz_timeline.fxgraph` | effects | 1 | 自訂縮放 XYZ 時間軸著色器 | 自译(词表) |
| ✗P0 | `custom_scalebycollisionsize.fxgraph` | effects | 1 | 自訂縮放依色 lisionsize 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_scalebytimelinefloat.fxgraph` | effects | 2 | 自訂縮放隨時間線浮點著色器 | 自译(词表) |
| ✗版本 | `custom_scalefromtimelineparameter.fxgraph` | effects | 1 | 自訂縮放自時間軸 parameter 著色器 | 自译·含未译词元 |
| ✅ | `custom_scalelocked_texturestatic.fxgraph` | effects | 1 | 自訂縮放鎖定 ed 靜態紋理著色器 | 自译·含未译词元 |
| ✗P0 | `custom_scaleoverlife.fxgraph` | effects | 1 | 自訂縮放隨生命著色器 | 自译(词表) |
| ✗P0 | `custom_scalesurge.fxgraph` | effects | 2 | 自訂鱗片 urge 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_scaletoground.fxgraph` | effects | 1 | 自訂縮放至地面著色器 | 自译(词表) |
| ✗P0 | `custom_scaletranslate_bytimelinefloat.fxgraph` | effects | 1 | 自訂縮放平移隨時間線浮點著色器 | 自译(词表) |
| ✗P0 | `custom_scaleuv2.fxgraph` | effects | 1 | 自訂縮放 UV2 著色器 | 自译(词表) |
| ✗P0 | `custom_scalexyz.fxgraph` | effects | 2 | 自訂縮放 xyz 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_scalez_primal.fxgraph` | effects | 1 | 自訂縮放 zprimal 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_scalez_vivid.fxgraph` | effects | 1 | 自訂縮放 zvivid 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_scalez_wild.fxgraph` | effects | 1 | 自訂縮放 zwild 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_screenblur.fxgraph` | effects | 1 | 自訂螢幕模糊著色器 | 自译(词表) |
| ◐1/2 | `custom_screenburn.fxgraph` | effects | 2 | 自訂螢幕 burn 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_screenspacefogflat_alphablend.fxgraph` | effects | 1 | 自訂螢幕空間霧 flat 透明混合著色器 | 自译·含未译词元 |
| ✅ | `custom_screenspacereflections.fxgraph` | effects | 1 | 自訂螢幕空間 reflections 著色器 | 自译·含未译词元 |
| ✗经济 | `custom_scroll_uvs.fxgraph` | effects | 1 | 自訂捲動 UV 著色器 | 自译(词表) |
| ✗P0 | `custom_shapeshifting_overlay.fxgraph` | effects | 1 | 自訂 shapeshift 內 g 疊加著色器 | 自译·含未译词元 |
| ✗P0 | `custom_shard_aoe.fxgraph` | effects | 1 | 自訂 s 硬環境光遮蔽 e 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_shard_indicatorraise.fxgraph` | effects | 1 | 自訂 s 硬內 dica 至 rraise 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_shardctrls.fxgraph` | effects | 1 | 自訂 s 硬控制著色器 | 自译·含未译词元 |
| ✗P0 | `custom_shardemitdir.fxgraph` | effects | 1 | 自訂 s 硬發射 dir 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_shardsfloating.fxgraph` | effects | 1 | 自訂 s 硬 s 浮點內 g 著色器 | 自译·含未译词元 |
| ✗经济 | `custom_shattermaterial.fxgraph` | effects | 1 | 自訂碎裂材質著色器 | 自译(词表) |
| ✗P0 | `custom_side_mask.fxgraph` | effects | 1 | 自訂側遮罩著色器 | 自译(词表) |
| ✅ | `custom_skin.fxgraph` | effects | 1 | 自訂皮膚著色器 | 自译(词表) |
| ✗P0 | `custom_skin_shock.fxgraph` | effects | 2 | 自訂皮膚 shock 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_snapcondition.fxgraph` | effects | 1 | 自訂 snap 條件著色器 | 自译·含未译词元 |
| ✗P0 | `custom_softlock_ribbons.fxgraph` | effects | 1 | 自訂柔和鎖定緞帶 s 著色器 | 自译·含未译词元 |
| ✗P0/版本 | `custom_soulattraction.fxgraph` | effects | 2 | 自訂靈魂 attraction 著色器 | 自译·含未译词元 |
| ✗版本 | `custom_soulnoise_wind.fxgraph` | effects | 2 | 自訂靈魂噪聲風著色器 | 自译(词表) |
| ✗P0 | `custom_spawnassembled.fxgraph` | effects | 1 | 自訂 spawnassembled 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_sphereemitter.fxgraph` | effects | 1 | 自訂球體發射器著色器 | 自译(词表) |
| ✗P0 | `custom_spherical_meshspace_bloodpulse_epk.fxgraph` | effects | 1 | 自訂球形網格空間血液脈衝 EPK 著色器 | 自译(词表) |
| ✗P0 | `custom_spherical_meshspace_timeline.fxgraph` | effects | 1 | 自訂球形網格空間時間軸著色器 | 自译(词表) |
| ✗P0 | `custom_spikeburst.fxgraph` | effects | 2 | 自訂尖刺 burst 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_splinetotrail.fxgraph` | effects+leagues | 4 | 自訂 sp 線至軌跡著色器 | 自译·含未译词元 |
| ✗P0 | `custom_spring.fxgraph` | effects | 2 | 自訂 sp 環著色器 | 自译·含未译词元 |
| ✗P0 | `custom_stabsize01.fxgraph` | effects | 2 | 自訂 stabsize01 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_stabsize02.fxgraph` | effects | 2 | 自訂 stabsize02 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_stackcount_hide.fxgraph` | effects | 1 | 自訂 stackcount 隱藏著色器 | 自译·含未译词元 |
| ✗P0 | `custom_stackscale.fxgraph` | effects | 1 | 自訂 stack 縮放著色器 | 自译·含未译词元 |
| ✗P0 | `custom_stars.fxgraph` | effects | 1 | 自訂星星著色器 | 自译(词表) |
| ✗P0 | `custom_state.fxgraph` | effects | 1 | 自訂 state 著色器 | 自译·含未译词元 |
| ✗经济 | `custom_subsurfacerefraction.fxgraph` | effects | 3 | 自訂子面折射著色器 | 自译(词表) |
| ✅ | `custom_subsurfaceuvs.fxgraph` | effects | 1 | 自訂子面 UV 著色器 | 自译(词表) |
| ✗P0 | `custom_surface_init.fxgraph` | effects | 1 | 自訂面初始著色器 | 自译(词表) |
| ✗P0 | `custom_surge_arm.fxgraph` | effects | 1 | 自訂湧浪 arm 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_surgeflow.fxgraph` | effects | 1 | 自訂湧浪流動著色器 | 自译(词表) |
| ✗P0 | `custom_syncedspawn.fxgraph` | effects | 1 | 自訂 syncedspawn 著色器 | 自译·含未译词元 |
| ✗经济 | `custom_tentacleemissive.fxgraph` | effects | 1 | 自訂 tentacle 自發光著色器 | 自译·含未译词元 |
| ✅ | `custom_textureatlas.fxgraph` | effects | 1 | 自訂紋理圖集著色器 | 自译(词表) |
| ✅ | `custom_texturestatic.fxgraph` | effects | 1 | 自訂靜態紋理著色器 | 自译(词表) |
| ✅ | `custom_texturestatic_uv2radialoffset.fxgraph` | effects | 1 | 自訂靜態紋理 UV 2 輻射偏移著色器 | 自译(词表) |
| ✗版本 | `custom_thinfilmiridescence_emissive.fxgraph` | effects | 1 | 自訂細 filmiridescence 自發光著色器 | 自译·含未译词元 |
| ✗P0 | `custom_threademitter.fxgraph` | effects | 1 | 自訂 thread 發射器著色器 | 自译·含未译词元 |
| ✗P0 | `custom_time.fxgraph` | effects | 1 | 自訂時間著色器 | 自译(词表) |
| ✗P0 | `custom_time_tovtxmask.fxgraph` | effects | 1 | 自訂時間至頂點遮罩著色器 | 自译(词表) |
| ✗P0 | `custom_timectrl.fxgraph` | effects | 1 | 自訂時間控制著色器 | 自译(词表) |
| ✗P0 | `custom_timeline.fxgraph` | effects | 1 | 自訂時間軸著色器 | 自译(词表) |
| ✗P0 | `custom_timelinecondition.fxgraph` | effects | 2 | 自訂時間軸條件著色器 | 自译(词表) |
| ✗P0 | `custom_timelinefloat_tocustomdata.fxgraph` | effects | 1 | 自訂時間軸浮點至自訂數據著色器 | 自译(词表) |
| ✗P0 | `custom_timelinefloat_tolifetime_02.fxgraph` | effects | 1 | 自訂時間軸浮點至生命期 02 著色器 | 自译(词表) |
| ✗P0 | `custom_timelinephysicsctrls.fxgraph` | effects | 1 | 自訂時間軸 physics 控制著色器 | 自译·含未译词元 |
| ✗P0 | `custom_timelineresume.fxgraph` | effects | 1 | 自訂時間軸 resume 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_timelinescale.fxgraph` | effects | 1 | 自訂時間軸縮放著色器 | 自译(词表) |
| ✗P0 | `custom_timelineshatter.fxgraph` | effects | 1 | 自訂時間軸碎裂著色器 | 自译(词表) |
| ✗P0 | `custom_timer.fxgraph` | effects | 1 | 自訂時間 r 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_to_vertexcolor.fxgraph` | effects | 1 | 自訂至頂點色著色器 | 自译(词表) |
| ✗P0 | `custom_tolifetime.fxgraph` | effects | 1 | 自訂至生命期著色器 | 自译(词表) |
| ✅ | `custom_tornadoelements.fxgraph` | effects | 1 | 自訂龍捲風 elements 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_tornadoshape.fxgraph` | effects | 2 | 自訂龍捲風 shape 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_tornadoshape_grp.fxgraph` | effects | 1 | 自訂龍捲風 shapegrp 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_totembase.fxgraph` | effects | 1 | 自訂圖騰基礎著色器 | 自译(词表) |
| ✗经济 | `custom_totemfade.fxgraph` | effects | 3 | 自訂圖騰淡出著色器 | 自译(词表) |
| ✅ | `custom_totemthemecolour.fxgraph` | effects | 1 | 自訂圖騰 theme 色著色器 | 自译·含未译词元 |
| ✅ | `custom_trailcylindermask.fxgraph` | effects | 1 | 自訂軌跡圓柱遮罩著色器 | 自译(词表) |
| ✗P0 | `custom_traillifetimedatatochannel.fxgraph` | effects | 2 | 自訂軌跡生命期數據寫入通道著色器 | 自译(词表) |
| ✗P0 | `custom_trailmeleeshape.fxgraph` | effects | 4 | 自訂軌跡 meleeshape 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_trailphase_emissivemulti_tex.fxgraph` | effects | 2 | 自訂軌跡相位自發光多重紋理著色器 | 自译(词表) |
| ✗版本 | `custom_trailphaseblur.fxgraph` | effects | 1 | 自訂軌跡相位模糊著色器 | 自译(词表) |
| ✗P0 | `custom_trailspline.fxgraph` | effects+leagues | 4 | 自訂軌跡 p 線著色器 | 自译·含未译词元 |
| ✗P0 | `custom_translate_along.fxgraph` | effects | 1 | 自訂平移沿著色器 | 自译(词表) |
| ✗P0 | `custom_translate_along_overlife.fxgraph` | effects | 1 | 自訂平移沿隨生命著色器 | 自译(词表) |
| ✗P0 | `custom_translate_group_local_overlife.fxgraph` | effects | 1 | 自訂平移群組局部隨生命著色器 | 自译(词表) |
| ✗P0 | `custom_translate_local_overlife_actorscale.fxgraph` | effects | 1 | 自訂平移局部隨生命 ac 至 r 縮放著色器 | 自译·含未译词元 |
| ✗P0 | `custom_translate_world_overtimeline.fxgraph` | effects | 1 | 自訂平移世界上方時間軸著色器 | 自译(词表) |
| ✗P0 | `custom_translateobjectlocal.fxgraph` | effects | 1 | 自訂平移物體局部著色器 | 自译(词表) |
| ✅ | `custom_translucencytex.fxgraph` | effects | 1 | 自訂 translucency 紋理著色器 | 自译·含未译词元 |
| ✗P0 | `custom_tremble.fxgraph` | effects | 2 | 自訂 tremble 著色器 | 自译·含未译词元 |
| ✗P1 | `custom_triplanar.fxgraph` | effects | 1 | 自訂三面著色器 | 自译(词表) |
| ✗P0 | `custom_triplanardielectricspecglossbn.fxgraph` | effects | 2 | 自訂三面電介質高光光澤 bn 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_triplanarmaterial.fxgraph` | effects | 2 | 自訂三面材質著色器 | 自译(词表) |
| ✗P0 | `custom_tube_wingsshape.fxgraph` | effects | 1 | 自訂 tube 翼 shape 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_tubeshape.fxgraph` | effects | 1 | 自訂 tubeshape 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_tubeworm.fxgraph` | effects | 1 | 自訂 tubeworm 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_tubeworms.fxgraph` | effects | 3 | 自訂 tubeworms 著色器 | 自译·含未译词元 |
| ✗版本 | `custom_tunneledges.fxgraph` | effects | 1 | 自訂 tunnel 邊緣著色器 | 自译·含未译词元 |
| ✗版本 | `custom_turbulence.fxgraph` | effects | 1 | 自訂 turbulence 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_updatespeedscale.fxgraph` | effects | 1 | 自訂更新 speed 縮放著色器 | 自译·含未译词元 |
| ✗P0 | `custom_updatewindscale.fxgraph` | effects | 1 | 自訂更新風縮放著色器 | 自译(词表) |
| ✗P0 | `custom_uv2_pbrmetallicopaquebn.fxgraph` | effects | 1 | 自訂 UV 2 PBR 金屬 lic 不透明 bn 著色器 | 自译·含未译词元 |
| ✗经济 | `custom_uv_addnormalaogloss_texinit.fxgraph` | effects | 1 | 自訂 UV 疊加正常環境光遮蔽光澤紋理初始著色器 | 自译(词表) |
| ✗经济 | `custom_uv_skew.fxgraph` | effects | 1 | 自訂 UV skew 著色器 | 自译·含未译词元 |
| ✗经济 | `custom_uv_to_vertexcolour.fxgraph` | effects | 1 | 自訂 UV 至頂點色著色器 | 自译(词表) |
| ✅ | `custom_uvbeam.fxgraph` | effects | 1 | 自訂 UV 光束著色器 | 自译(词表) |
| ✗P0 | `custom_uvfade.fxgraph` | effects | 1 | 自訂 UV 淡出著色器 | 自译(词表) |
| ✅ | `custom_uvmask.fxgraph` | effects | 1 | 自訂 UV 遮罩著色器 | 自译(词表) |
| ✅ | `custom_uvrandomness.fxgraph` | effects | 1 | 自訂 UV 隨機 ness 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_uvscroll.fxgraph` | effects | 1 | 自訂 UVcroll 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_uvwipe.fxgraph` | effects | 1 | 自訂 UVwipe 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_vc_groundbreak_direction.fxgraph` | effects | 2 | 自訂頂點色地面碎裂方向著色器 | 自译(词表) |
| ✗P0 | `custom_vc_to_morph.fxgraph` | effects | 1 | 自訂頂點色至 morph 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_veinscroll.fxgraph` | effects | 1 | 自訂 ve 內捲動著色器 | 自译·含未译词元 |
| ✗P0 | `custom_veinscroll_02.fxgraph` | effects | 1 | 自訂 ve 內捲動 02 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_velocityalong.fxgraph` | effects | 1 | 自訂速度沿著色器 | 自译(词表) |
| ✗P0 | `custom_velocitylocal.fxgraph` | effects | 1 | 自訂速度局部著色器 | 自译(词表) |
| ✗P0 | `custom_vertexcolour_emissivemask.fxgraph` | effects | 1 | 自訂頂點色自發光遮罩著色器 | 自译(词表) |
| ✗版本 | `custom_vertexdisplacement.fxgraph` | effects | 2 | 自訂頂點位移著色器 | 自译(词表) |
| ✗P0 | `custom_vertexmuddlemask.fxgraph` | effects | 1 | 自訂頂點泥地 dle 遮罩著色器 | 自译·含未译词元 |
| ✗P0 | `custom_vertexstretch.fxgraph` | effects | 1 | 自訂頂點拉伸著色器 | 自译(词表) |
| ✗P0 | `custom_vertexsuck_tlf.fxgraph` | effects | 1 | 自訂頂點吸入軌跡生命著色器 | 自译(词表) |
| ✗P0 | `custom_vines_render.fxgraph` | effects | 2 | 自訂 v 內 esr 結束 er 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_vines_shape.fxgraph` | effects | 1 | 自訂 v 內 esshape 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_vines_update.fxgraph` | effects | 5 | 自訂 v 內 es 更新著色器 | 自译·含未译词元 |
| ✗P0 | `custom_vinesgrd_render.fxgraph` | effects | 2 | 自訂 v 內 es 地面 r 結束 er 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_vinesgrd_update.fxgraph` | effects | 1 | 自訂 v 內 es 地面更新著色器 | 自译·含未译词元 |
| ✗P0 | `custom_vortex.fxgraph` | effects | 1 | 自訂 vor 紋理著色器 | 自译·含未译词元 |
| ✗P0 | `custom_vortexforce.fxgraph` | effects | 1 | 自訂 vor 紋理力著色器 | 自译·含未译词元 |
| ✗P0 | `custom_vtx.fxgraph` | effects | 1 | 自訂頂點著色器 | 自译(词表) |
| ✗P0 | `custom_vtx_bat_flight.fxgraph` | effects | 2 | 自訂頂點 batf 光著色器 | 自译·含未译词元 |
| ◐1/2 | `custom_vtx_curlnoise_displacement.fxgraph` | effects | 2 | 自訂頂點捲曲噪聲位移著色器 | 自译(词表) |
| ✗P0 | `custom_vtx_curlnoise_mask.fxgraph` | effects | 1 | 自訂頂點捲曲噪聲遮罩著色器 | 自译(词表) |
| ✗P0 | `custom_vtx_expand.fxgraph` | effects | 1 | 自訂頂點擴展著色器 | 自译(词表) |
| ✗版本 | `custom_vtx_fresnelglow.fxgraph` | effects | 1 | 自訂頂點菲涅爾發光著色器 | 自译(词表) |
| ✗P0 | `custom_vtx_mask_texture_multi.fxgraph` | effects | 4 | 自訂頂點遮罩紋理多重著色器 | 自译(词表) |
| ✗P0 | `custom_vtx_moth_wings.fxgraph` | effects | 3 | 自訂頂點 moth 翼著色器 | 自译·含未译词元 |
| ✗P0 | `custom_vtx_sandshape.fxgraph` | effects | 1 | 自訂頂點沙 shape 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_vtx_scale.fxgraph` | effects | 2 | 自訂頂點縮放著色器 | 自译(词表) |
| ✗P0 | `custom_vtx_tornadoshape.fxgraph` | effects | 1 | 自訂頂點龍捲風 shape 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_vtx_vertexsuck.fxgraph` | effects | 3 | 自訂頂點頂點吸入著色器 | 自译(词表) |
| ✗P0 | `custom_vtx_vertexsuckmeshp.fxgraph` | effects | 1 | 自訂頂點頂點吸入網格 p 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_vtx_vertexsuckmodel.fxgraph` | effects | 1 | 自訂頂點頂點吸入 model 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_vtxdisplacement.fxgraph` | effects | 2 | 自訂頂點位移著色器 | 自译(词表) |
| ✗P0 | `custom_vtxmaskspheredisplacement.fxgraph` | effects | 1 | 自訂頂點遮罩球體位移著色器 | 自译(词表) |
| ✗P0 | `custom_vtxoffset_timeline.fxgraph` | effects | 2 | 自訂頂點偏移時間軸著色器 | 自译(词表) |
| ✗P0 | `custom_vtxscale_timeline.fxgraph` | effects | 1 | 自訂頂點縮放時間軸著色器 | 自译(词表) |
| ✗P0 | `custom_vtxw_tolife.fxgraph` | effects | 1 | 自訂頂點 w 至 life 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_waterfall.fxgraph` | effects | 2 | 自訂水 f 全著色器 | 自译·含未译词元 |
| ✗P0 | `custom_waveripple_overlife.fxgraph` | effects | 1 | 自訂波漣漪隨生命著色器 | 自译(词表) |
| ✅ | `custom_weaponheat.fxgraph` | effects | 2 | 自訂武器 heat 著色器 | 自译·含未译词元 |
| ✅ | `custom_wild_lookupcolor.fxgraph` | effects | 1 | 自訂 wild 查詢色著色器 | 自译·含未译词元 |
| ✗P0 | `custom_wind.fxgraph` | effects | 1 | 自訂風著色器 | 自译(词表) |
| ✗版本 | `custom_windalongbonegroup.fxgraph` | effects | 1 | 自訂風沿骨群組著色器 | 自译(词表) |
| ✗P0 | `custom_windattraction.fxgraph` | effects | 1 | 自訂風 attraction 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_windattraction_timeline.fxgraph` | effects | 1 | 自訂風 attraction 時間軸著色器 | 自译·含未译词元 |
| ✗P0 | `custom_windvelocitymultiplier.fxgraph` | effects | 1 | 自訂風速度多重 plier 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_windvortex.fxgraph` | effects | 14 | 自訂風 vor 紋理著色器 | 自译·含未译词元 |
| ✗P0 | `custom_windvortex_along.fxgraph` | effects | 8 | 自訂風 vor 紋理沿著色器 | 自译·含未译词元 |
| ✗P0 | `custom_windvortex_locked.fxgraph` | effects | 1 | 自訂風 vor 紋理鎖定 ed 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_windvortex_onact.fxgraph` | effects | 2 | 自訂風 vor 紋理 onact 著色器 | 自译·含未译词元 |
| ✗P0 | `custom_wispanger_lookupcolor.fxgraph` | effects | 1 | 自訂飄絲 anger 查詢色著色器 | 自译·含未译词元 |
| ✗P0 | `custom_wispanger_lookupcolorepk.fxgraph` | effects | 1 | 自訂飄絲 anger 查詢色 EPK 著色器 | 自译·含未译词元 |
| ◐4/7 | `custom_wispchannel_lookupcolor.fxgraph` | effects | 7 | 自訂飄絲通道查詢色著色器 | 自译(词表) |
| ✗P0 | `custom_wispchannel_lookupcolorepk.fxgraph` | effects | 1 | 自訂飄絲通道查詢色 EPK 著色器 | 自译(词表) |
| ✅ | `custom_wispchannel_sacred.fxgraph` | effects | 1 | 自訂飄絲通道 sac 紅著色器 | 自译·含未译词元 |
| ✗P0 | `custom_wisps.fxgraph` | effects | 1 | 自訂飄絲著色器 | 自译(词表) |
| ✗P0 | `custom_worldmap_pathripple_ritual.fxgraph` | effects | 1 | 自訂世界地圖 path 漣漪 ritual 著色器 | 自译·含未译词元 |
| ✅ | `custom_wpc_sss_tlf.fxgraph` | leagues | 1 | 自訂世界位置 cSSS 軌跡生命著色器 | 自译·含未译词元 |
| ✗P0 | `custom_wsposemitter.fxgraph` | effects | 3 | 自訂 wspos 發射器著色器 | 自译·含未译词元 |
| ✗版本 | `custom_zbias.fxgraph` | effects | 1 | 自訂 z 偏置著色器 | 自译·含未译词元 |
| ✗版本 | `customcubemap.fxgraph` | effects | 1 | 自訂立方貼圖著色器 | 自译(词表) |
| ✗P0 | `customdata_spheremask.fxgraph` | effects | 1 | 自訂數據球體遮罩著色器 | 自译(词表) |
| ✗P0 | `customdata_volcanoctrl.fxgraph` | effects | 1 | 自訂數據 volca 不控制著色器 | 自译·含未译词元 |
| ✗版本/P0 | `customgravity.fxgraph` | effects | 2 | 自訂 gravity 著色器 | 自译·含未译词元 |
| ✗P0 | `customguidingwindworld.fxgraph` | effects | 1 | 自訂 guid 內 g 風世界著色器 | 自译·含未译词元 |
| ✗版本 | `customlifetime.fxgraph` | effects | 1 | 自訂生命期著色器 | 自译(词表) |
| ✗版本 | `customlookup.fxgraph` | effects | 1 | 自訂查詢著色器 | 自译(词表) |
| ✗版本 | `customtemp.fxgraph` | effects | 1 | 自訂 temp 著色器 | 自译·含未译词元 |
| ✗P0 | `customwindalong.fxgraph` | effects | 1 | 自訂風沿著色器 | 自译(词表) |
| ✗P0 | `customwindattraction.fxgraph` | effects | 4 | 自訂風 attraction 著色器 | 自译·含未译词元 |
| ✗P0 | `customwindattraction_areastate.fxgraph` | effects | 1 | 自訂風 attractionareastate 著色器 | 自译·含未译词元 |
| ✗P0 | `customwindattraction_scaled.fxgraph` | effects | 1 | 自訂風 attraction 縮放 d 著色器 | 自译·含未译词元 |
| ✗P0 | `customwindattractiontlp.fxgraph` | effects | 1 | 自訂風 attractiontlp 著色器 | 自译·含未译词元 |
| ✗P0 | `customwindlocalxyz.fxgraph` | effects | 1 | 自訂風局部 xyz 著色器 | 自译·含未译词元 |
| ✗P0 | `customwindlocalxyz_tlf.fxgraph` | effects | 1 | 自訂風局部 xyz 軌跡生命著色器 | 自译·含未译词元 |
| ✗版本 | `customwindomni.fxgraph` | effects | 1 | 自訂風 omni 著色器 | 自译·含未译词元 |
| ✗版本/P0 | `customwindturbulence.fxgraph` | effects | 3 | 自訂風 turbulence 著色器 | 自译·含未译词元 |
| ✗P0 | `customwindturbulence_speedscale.fxgraph` | effects | 1 | 自訂風 turbulencespeed 縮放著色器 | 自译·含未译词元 |
| ✗版本/P0 | `customwindvortex.fxgraph` | effects | 4 | 自訂風 vor 紋理著色器 | 自译·含未译词元 |
| ✗P0 | `customwindvortex_conditional.fxgraph` | effects | 1 | 自訂風 vor 紋理條件 al 著色器 | 自译·含未译词元 |
| ✗版本/P0 | `customwindworldxyz.fxgraph` | effects | 2 | 自訂風世界 xyz 著色器 | 自译·含未译词元 |
| ✗P0 | `customworld_field_groundsplat_radial.fxgraph` | effects | 1 | 自訂世界場地面貼花輻射著色器 | 自译(词表) |
| ✗P0 | `custon_rotationfixed.fxgraph` | effects | 2 | cus 至 n 旋轉修正 ed 著色器 | 自译·含未译词元 |
| ✗版本 | `cutout.fxgraph` | effects | 1 | 挖空著色器 | 自译(词表) |
| ✗版本 | `d_fog_ao_pass0.fxgraph` | effects | 2 | d 霧 AO 遍 0 著色器 | 自译·含未译词元 |
| ✗P0 | `damagetype_chaos.fxgraph` | effects | 1 | 傷害類型混沌著色器 | 自译(词表) |
| ✗P0 | `damagetype_cold.fxgraph` | effects | 1 | 傷害類型冰冷著色器 | 自译(词表) |
| ✗P0 | `damagetype_delirium.fxgraph` | effects | 1 | 傷害類型 delirium 著色器 | 自译·含未译词元 |
| ✗P0 | `damagetype_fire.fxgraph` | effects | 3 | 傷害類型火焰著色器 | 自译(词表) |
| ✗P0 | `damagetype_ghostflame.fxgraph` | effects | 1 | 傷害類型幽靈火焰著色器 | 自译(词表) |
| ✗P0 | `damagetype_light.fxgraph` | effects | 3 | 傷害類型光著色器 | 自译(词表) |
| ✗P0/版本 | `damagetype_phys.fxgraph` | effects | 3 | 傷害類型 phys 著色器 | 自译·含未译词元 |
| ✗P0 | `damagetype_poison.fxgraph` | effects | 1 | 傷害類型毒著色器 | 自译(词表) |
| ✗P0 | `damagetype_stygian.fxgraph` | effects | 1 | 傷害類型 stygian 著色器 | 自译·含未译词元 |
| ✅ | `dangerwarning.fxgraph` | effects | 1 | dangerwarn 內 g 著色器 | 自译·含未译词元 |
| ✗版本 | `darken_spec.fxgraph` | effects | 1 | 變暗高光著色器 | 自译(词表) |
| ✗版本 | `darkenergy.fxgraph` | effects | 1 | 變暗 ergy 著色器 | 自译·含未译词元 |
| ✗版本 | `darkentex.fxgraph` | effects | 1 | 變暗紋理著色器 | 自译(词表) |
| ✗版本 | `darkentex_after.fxgraph` | effects | 1 | 變暗紋理 after 著色器 | 自译·含未译词元 |
| ✗版本 | `darkentex_byalpha.fxgraph` | effects | 1 | 變暗紋理按透明著色器 | 自译(词表) |
| ✗版本 | `darkentex_byalphaprelight.fxgraph` | effects | 1 | 變暗紋理按透明前置光照著色器 | 自译(词表) |
| ✗版本 | `darkentex_bytime.fxgraph` | effects | 1 | 變暗紋理隨時間著色器 | 自译(词表) |
| ✗版本 | `darkentex_bytime_wpower.fxgraph` | effects | 1 | 變暗紋理隨時間世界位置 ower 著色器 | 自译·含未译词元 |
| ✗经济 | `darkentex_bytimelinefloat.fxgraph` | effects | 1 | 變暗紋理隨時間線浮點著色器 | 自译(词表) |
| ✗版本 | `darkentex_multi.fxgraph` | effects | 1 | 變暗紋理多重著色器 | 自译(词表) |
| ✗版本 | `darkentex_postlight.fxgraph` | effects | 1 | 變暗紋理 post 光著色器 | 自译·含未译词元 |
| ✗版本 | `darkentex_prelight.fxgraph` | effects | 1 | 變暗紋理前置光照著色器 | 自译(词表) |
| ✗P0 | `darkshard_debuff_shocked.fxgraph` | effects | 1 | 暗 s 硬減益感電著色器 | 自译·含未译词元 |
| ✗P0 | `darkshard_grdzone_shock.fxgraph` | effects | 1 | 暗 s 硬地面區域 shock 著色器 | 自译·含未译词元 |
| ✗P0 | `darkshard_lightninghit.fxgraph` | effects | 1 | 暗 s 硬閃電擊中著色器 | 自译·含未译词元 |
| ✗版本 | `darkstar_portal_subsurfaceuv.fxgraph` | effects | 1 | 暗星傳送門子面 UV 著色器 | 自译(词表) |
| ✗版本 | `darkstormcloud.fxgraph` | effects | 1 | 暗風暴雲著色器 | 自译(词表) |
| ✗版本 | `darkwoodportal_radialglowmask.fxgraph` | effects | 1 | 暗木傳送門輻射發光遮罩著色器 | 自译(词表) |
| ✗P0 | `dashskin.fxgraph` | effects | 2 | d 灰燼皮膚著色器 | 自译·含未译词元 |
| ✗版本 | `data_alphafromluminance.fxgraph` | effects | 1 | 數據透明自 lu 最小 ance 著色器 | 自译·含未译词元 |
| ✗版本 | `data_groundcolor.fxgraph` | effects | 1 | 數據地面色著色器 | 自译(词表) |
| ✗版本 | `data_groundcolor_triplanar.fxgraph` | effects | 1 | 數據地面色三面著色器 | 自译(词表) |
| ✗版本 | `data_groundglossiness.fxgraph` | effects | 1 | 數據地面光澤內 ess 著色器 | 自译·含未译词元 |
| ✗经济 | `data_groundnormals.fxgraph` | effects | 1 | 數據地面正常 s 著色器 | 自译·含未译词元 |
| ✗版本 | `data_groundnormals_triplanar.fxgraph` | effects | 1 | 數據地面正常 s 三面著色器 | 自译·含未译词元 |
| ✗经济 | `data_inheritnormals.fxgraph` | effects | 1 | 數據繼承正常 s 著色器 | 自译·含未译词元 |
| ✗经济 | `data_inheritnormals_blend.fxgraph` | effects | 2 | 數據繼承正常 s 混合著色器 | 自译·含未译词元 |
| ✗经济 | `data_inheritoriginalalpha.fxgraph` | effects | 1 | 數據繼承原點 al 透明著色器 | 自译·含未译词元 |
| ✗版本 | `data_inheritoriginalmaterial.fxgraph` | effects | 1 | 數據繼承原點 al 材質著色器 | 自译·含未译词元 |
| ✗版本 | `data_luminancefromalpha.fxgraph` | effects | 1 | 數據 lu 最小 ance 由透明著色器 | 自译·含未译词元 |
| ✗版本 | `data_luminancefromalpha_texturing.fxgraph` | effects | 1 | 數據 lu 最小 ance 由透明紋理著色器 | 自译·含未译词元 |
| ✗版本 | `data_samplenormals.fxgraph` | effects | 1 | 數據採樣正常 s 著色器 | 自译·含未译词元 |
| ✗版本 | `data_trailphase_to_vtxw.fxgraph` | effects | 1 | 數據軌跡相位至頂點 w 著色器 | 自译·含未译词元 |
| ✗版本 | `daytonight.fxgraph` | effects | 1 | day 至 night 著色器 | 自译·含未译词元 |
| ✗版本 | `ddr_fleshblend.fxgraph` | environment | 1 | ddrflesh 混合著色器 | 自译·含未译词元 |
| ✗P0 | `death_disintegratemask.fxgraph` | effects | 1 | death 崩解遮罩著色器 | 自译·含未译词元 |
| ✅ | `death_disintegratemask_tlp.fxgraph` | effects | 1 | death 崩解遮罩 tlp 著色器 | 自译·含未译词元 |
| ✗P0 | `debuff.fxgraph` | effects | 1 | 減益著色器 | 自译(词表) |
| ✗版本 | `debuff_armorbreak.fxgraph` | effects | 1 | 減益 armor 碎裂著色器 | 自译·含未译词元 |
| ✗P0 | `debuff_armorbreak_sundered.fxgraph` | effects | 1 | 減益 armor 碎裂日 de 紅著色器 | 自译·含未译词元 |
| ✗P0 | `debuff_chaosdot.fxgraph` | effects | 2 | 減益混沌點著色器 | 自译(词表) |
| ✗P0 | `debuff_chilled.fxgraph` | effects | 2 | 減益冰緩著色器 | 自译(词表) |
| ✗P0 | `debuff_chilled_obsidian.fxgraph` | effects | 1 | 減益冰緩 obsidian 著色器 | 自译·含未译词元 |
| ✗P0 | `debuff_exposure.fxgraph` | effects | 2 | 減益 exposure 著色器 | 自译·含未译词元 |
| ✗版本/P0 | `debuff_freeze.fxgraph` | effects | 4 | 減益 freeze 著色器 | 自译·含未译词元 |
| ✗版本 | `debuff_freezecore.fxgraph` | effects | 2 | 減益 freeze 核心著色器 | 自译·含未译词元 |
| ✗P0/版本 | `debuff_freezeparameters.fxgraph` | effects | 3 | 減益 freezeparameters 著色器 | 自译·含未译词元 |
| ✗版本 | `debuff_poisoned_mask.fxgraph` | effects | 1 | 減益毒 ed 遮罩著色器 | 自译·含未译词元 |
| ✗版本 | `debuff_scroll.fxgraph` | effects | 1 | 減益捲動著色器 | 自译(词表) |
| ✗P0 | `debuff_shocked.fxgraph` | effects | 6 | 減益感電著色器 | 自译(词表) |
| ✗P0 | `debuff_shocked_bronze.fxgraph` | effects | 1 | 減益感電青銅著色器 | 自译(词表) |
| ✗P0 | `debuff_shocked_purple.fxgraph` | effects | 1 | 減益感電紫著色器 | 自译(词表) |
| ✗版本 | `debuff_skin.fxgraph` | effects | 1 | 減益皮膚著色器 | 自译(词表) |
| ✗P0 | `debuffcharges_animationctrls.fxgraph` | effects | 1 | 減益 charges 動畫控制著色器 | 自译·含未译词元 |
| ✅ | `debuffctrls_tochannel.fxgraph` | effects | 1 | 減益控制寫入通道著色器 | 自译(词表) |
| ✗P0 | `debuffctrls_totranslatelocal.fxgraph` | effects | 1 | 減益控制至平移局部著色器 | 自译(词表) |
| ✗P0 | `debug.fxgraph` | effects | 1 | debug 著色器 | 自译·含未译词元 |
| ✗版本 | `decal_alphablend.fxgraph` | effects | 1 | 貼花透明混合著色器 | 自译(词表) |
| ✗版本 | `decal_alphablend_movetoback.fxgraph` | effects | 1 | 貼花透明混合移動至後著色器 | 自译(词表) |
| ✗经济 | `decal_alphacontrol.fxgraph` | environment | 1 | 貼花透明 control 著色器 | 自译·含未译词元 |
| ✗版本 | `decal_groundmuddle.fxgraph` | effects | 1 | 貼花地面泥地 dle 著色器 | 自译·含未译词元 |
| ✗版本 | `decal_groundmuddle_fade.fxgraph` | effects | 1 | 貼花地面泥地 dle 淡出著色器 | 自译·含未译词元 |
| ✗版本 | `decal_normalfade.fxgraph` | effects | 1 | 貼花正常淡出著色器 | 自译(词表) |
| ✗版本 | `decal_projective.fxgraph` | effects | 1 | 貼花投射 ive 著色器 | 自译·含未译词元 |
| ✗版本 | `decal_sampler.fxgraph` | effects | 1 | 貼花採樣 r 著色器 | 自译·含未译词元 |
| ✗版本 | `decal_sampler_dielectric_flipbook.fxgraph` | effects | 1 | 貼花採樣 r 電介質翻書動畫著色器 | 自译·含未译词元 |
| ✗版本 | `decal_sampler_dieletric.fxgraph` | effects | 1 | 貼花採樣 rdieletric 著色器 | 自译·含未译词元 |
| ✗版本 | `decal_scorched.fxgraph` | effects | 1 | 貼花 scorched 著色器 | 自译·含未译词元 |
| ✗版本 | `decal_size.fxgraph` | effects | 1 | 貼花 size 著色器 | 自译·含未译词元 |
| ✗经济 | `decal_tintcontrol.fxgraph` | environment | 1 | 貼花色調 control 著色器 | 自译·含未译词元 |
| ✗P0 | `deflect.fxgraph` | effects | 2 | deflect 著色器 | 自译·含未译词元 |
| ✅ | `delayedfate_colorswitch.fxgraph` | effects | 1 | delayedfate 色 switch 著色器 | 自译·含未译词元 |
| ✗P0 | `delirium_freeze.fxgraph` | effects | 1 | deliriumfreeze 著色器 | 自译·含未译词元 |
| ✗版本 | `delirium_freezeparameters.fxgraph` | effects | 1 | deliriumfreezeparameters 著色器 | 自译·含未译词元 |
| ✗版本 | `delvechildrenmat.fxgraph` | effects | 1 | delvechildrenmat 著色器 | 自译·含未译词元 |
| ✗版本 | `demoncloud.fxgraph` | effects | 1 | demon 雲著色器 | 自译·含未译词元 |
| ✗P0 | `demonform_timelinectrls.fxgraph` | effects | 1 | demonform 時間軸控制著色器 | 自译·含未译词元 |
| ✗P0 | `depth_lifetime_zbias.fxgraph` | effects | 1 | 深度生命期 z 偏置著色器 | 自译·含未译词元 |
| ✗P0 | `depthbasedfog.fxgraph` | effects | 2 | 深度基礎 d 霧著色器 | 自译·含未译词元 |
| ✗P0 | `depthbasedfog_lowered.fxgraph` | effects | 1 | 深度基礎 d 霧下 ed 著色器 | 自译·含未译词元 |
| ✗版本 | `depthbias.fxgraph` | effects | 1 | 深度偏置著色器 | 自译(词表) |
| ✗经济 | `depthdarken.fxgraph` | environment | 1 | 深度變暗著色器 | 自译(词表) |
| ✗版本 | `depthjitter.fxgraph` | effects | 1 | 深度 jitter 著色器 | 自译·含未译词元 |
| ✗版本 | `des_carpetwear.fxgraph` | environment | 1 | descarpetwear 著色器 | 自译·含未译词元 |
| ✗P0 | `desat.fxgraph` | effects | 1 | desat 著色器 | 自译·含未译词元 |
| ✗版本 | `desaturation.fxgraph` | effects | 1 | de 飽和度著色器 | 自译·含未译词元 |
| ✗版本 | `detail.fxgraph` | effects | 1 | 細節著色器 | 自译(词表) |
| ✗版本 | `detailglow.fxgraph` | effects | 1 | 細節發光著色器 | 自译(词表) |
| ✗版本 | `dielectric.fxgraph` | effects | 1 | 電介質著色器 | 自译(词表) |
| ✗版本/P1 | `dielectricspecgloss.fxgraph` | effects | 5 | 電介質高光光澤著色器 | 自译(词表) |
| ✗版本 | `dielectricspecgloss2.fxgraph` | effects | 1 | 電介質高光光澤 2 著色器 | 自译(词表) |
| ✗版本 | `dielectricspecgloss_col.fxgraph` | effects | 1 | 電介質高光光澤色著色器 | 自译(词表) |
| ✗P1 | `dielectricspecgloss_scrolling.fxgraph` | effects | 2 | 電介質高光光澤捲動內 g 著色器 | 自译·含未译词元 |
| ✗版本 | `dielectricspecglossbn.fxgraph` | effects | 2 | 電介質高光光澤 bn 著色器 | 自译·含未译词元 |
| ✗P1 | `dielectricspecglossflipbook.fxgraph` | effects | 1 | 電介質高光光澤翻書動畫著色器 | 自译(词表) |
| ✅ | `dieletricspecgloss_textureatlas.fxgraph` | effects | 1 | dieletric 高光光澤紋理圖集著色器 | 自译·含未译词元 |
| ✗P0 | `diffusiverefraction.fxgraph` | effects | 1 | diffusive 折射著色器 | 自译·含未译词元 |
| ✗版本 | `direbladewings.fxgraph` | effects | 1 | direblade 翼著色器 | 自译·含未译词元 |
| ✗P0 | `directional_mesh_ctrls.fxgraph` | effects | 1 | 方向網格控制著色器 | 自译(词表) |
| ✗版本 | `directionalblend.fxgraph` | environment | 1 | 方向混合著色器 | 既有对照 |
| ✗P0 | `directionalcircleemitter.fxgraph` | effects | 1 | 方向圓發射器著色器 | 自译(词表) |
| ✗版本 | `dirtemissive.fxgraph` | effects | 1 | dirt 自發光著色器 | 自译·含未译词元 |
| ✗版本 | `disablealphatesting.fxgraph` | effects | 1 | disable 透明測試內 g 著色器 | 自译·含未译词元 |
| ✗版本 | `disableculling.fxgraph` | effects | 1 | disablecull 內 g 著色器 | 自译·含未译词元 |
| ✗P0 | `disableearlyzoptimization.fxgraph` | effects | 1 | disableearlyzo 點 imization 著色器 | 自译·含未译词元 |
| ✗版本 | `disableginormals.fxgraph` | effects | 1 | disableg 內 ormals 著色器 | 自译·含未译词元 |
| ✗版本 | `disablelighting.fxgraph` | effects | 1 | disable 光內 g 著色器 | 自译·含未译词元 |
| ✗版本 | `disablephysicsunderground.fxgraph` | effects | 1 | disablephysic 日 der 地面著色器 | 自译·含未译词元 |
| ✗版本 | `disablerendering.fxgraph` | effects | 1 | disabler 結束 e 環著色器 | 自译·含未译词元 |
| ✗版本 | `disablereprojectedlight.fxgraph` | effects | 1 | disablere 投射 ed 光著色器 | 自译·含未译词元 |
| ✗版本 | `disablescreenspaceshadows.fxgraph` | effects | 1 | disable 螢幕空間陰影 s 著色器 | 自译·含未译词元 |
| ✗P0 | `disableshadows.fxgraph` | effects | 1 | disable 陰影 s 著色器 | 自译·含未译词元 |
| ✗版本 | `disablezwrites.fxgraph` | effects | 1 | disablezwrites 著色器 | 自译·含未译词元 |
| ✗P0 | `disintegrate_byobjectspace.fxgraph` | effects | 2 | 崩解依物體空間著色器 | 自译(词表) |
| ✗P0 | `disintegrate_byobjectspace_coin.fxgraph` | effects | 1 | 崩解依物體空間硬幣著色器 | 自译(词表) |
| ✗版本/P0 | `disintegrate_down_byboundingbox.fxgraph` | effects | 6 | 崩解 down 依 bound 內 g 盒著色器 | 自译·含未译词元 |
| ✅ | `disintegratemask_tlp.fxgraph` | effects | 1 | 崩解遮罩 tlp 著色器 | 自译·含未译词元 |
| ✗P0 | `disintergrate_debris.fxgraph` | effects | 1 | dis 內 tergratedebris 著色器 | 自译·含未译词元 |
| ✗P0 | `dispersionclamping_albedo.fxgraph` | effects | 1 | dis 每 sion 鉗制內 g 反照率著色器 | 自译·含未译词元 |
| ✗P0 | `displacement_local.fxgraph` | effects | 2 | 位移局部著色器 | 自译(词表) |
| ✗P0 | `displacement_local_overlife.fxgraph` | effects | 1 | 位移局部隨生命著色器 | 自译(词表) |
| ✗P0 | `displacement_world.fxgraph` | effects | 1 | 位移世界著色器 | 自译(词表) |
| ✗P0 | `displacement_world_overlife.fxgraph` | effects | 1 | 位移世界隨生命著色器 | 自译(词表) |
| ✗P0 | `displacementparticle_world_overlife.fxgraph` | effects | 1 | 位移粒子世界隨生命著色器 | 自译(词表) |
| ✗P0 | `distach_distance.fxgraph` | effects | 2 | distach 距離著色器 | 自译·含未译词元 |
| ✗P0 | `distributedmeshemitter.fxgraph` | effects | 1 | distributed 網格發射器著色器 | 自译·含未译词元 |
| ✗P0 | `distributetoshape.fxgraph` | effects | 1 | distribute 至 shape 著色器 | 自译·含未译词元 |
| ✗版本 | `ditheringoperation.fxgraph` | effects | 1 | dithe 環 o 每 ation 著色器 | 自译·含未译词元 |
| ✗P0 | `divine_damagetype_light.fxgraph` | effects | 1 | 神聖傷害類型光著色器 | 自译(词表) |
| ✗P2 | `divine_gold.fxgraph` | effects | 1 | 神聖金著色器 | 自译(词表) |
| ✗P2 | `divine_pages.fxgraph` | effects | 1 | 神聖 pages 著色器 | 自译·含未译词元 |
| ✗P0 | `djinncoinfade_main.fxgraph` | effects | 1 | dj 內 n 硬幣淡出主著色器 | 自译·含未译词元 |
| ✅ | `djinnfadetime_tochannel.fxgraph` | effects | 1 | dj 內 n 淡出時間寫入通道著色器 | 自译·含未译词元 |
| ✗版本 | `donttriggeronspawn.fxgraph` | effects | 1 | donttriggeronspawn 著色器 | 自译·含未译词元 |
| ✗版本 | `dor_darkengradient.fxgraph` | environment | 1 | dor 變暗漸層著色器 | 自译·含未译词元 |
| ✗版本 | `dor_dustblend.fxgraph` | environment | 1 | dor 塵土混合著色器 | 自译·含未译词元 |
| ✗版本 | `doublesided_normals.fxgraph` | effects | 1 | 雙側 d 正常 s 著色器 | 自译·含未译词元 |
| ✗P0 | `drag.fxgraph` | effects | 1 | drag 著色器 | 自译·含未译词元 |
| ✗版本 | `dreadforge_maskedaddtexemissive.fxgraph` | effects | 1 | dreadforge 遮罩疊加紋理自發光著色器 | 自译·含未译词元 |
| ✅ | `droplet_animated.fxgraph` | effects | 1 | droplet 動畫著色器 | 自译·含未译词元 |
| ✗P0 | `droptreshold.fxgraph` | effects | 1 | dro 點 reshold 著色器 | 自译·含未译词元 |
| ✗P0 | `droptreshold_scaleemitter.fxgraph` | effects | 1 | dro 點 reshold 縮放發射器著色器 | 自译·含未译词元 |
| ✅ | `druidicrunes_base.fxgraph` | effects | 1 | druidic 符文 s 基礎著色器 | 自译·含未译词元 |
| ✗版本 | `druidicrunes_basewolf.fxgraph` | effects | 1 | druidic 符文 s 基礎 wolf 著色器 | 自译·含未译词元 |
| ✗P0 | `druidicrunes_skills.fxgraph` | effects | 1 | druidic 符文 sskills 著色器 | 自译·含未译词元 |
| ✅ | `dt_disintegratemask2.fxgraph` | effects | 1 | dt 崩解遮罩 2 著色器 | 自译·含未译词元 |
| ✗版本 | `dust_lookup.fxgraph` | environment | 1 | 塵土查詢表著色器 | 既有对照 |
| ✗版本 | `dust_lookupworldheight.fxgraph` | environment | 1 | 塵土世界高度查詢著色器 | 既有对照 |
| ✗版本 | `dust_simple.fxgraph` | environment | 1 | 簡易塵土著色器 | 既有对照 |
| ✗P0 | `dust_triplanar.fxgraph` | environment | 1 | 塵土三面著色器 | 自译(词表) |
| ✗P0 | `dust_uv.fxgraph` | environment | 1 | 塵土 UV 著色器 | 自译(词表) |
| ✅ | `dustcolourtint.fxgraph` | environment | 1 | 塵土色調著色器 | 既有对照 |
| ✗版本 | `dustforaos.fxgraph` | environment | 1 | 環場景深塵土著色器 | 既有对照 |
| ✗版本 | `dynamic_accurate.fxgraph` | effects | 2 | 動態 accurate 著色器 | 自译·含未译词元 |
| ✗版本 | `dynamic_accurate_shavronnesfx.fxgraph` | effects | 1 | 動態 accurateshavronnes 特效著色器 | 自译·含未译词元 |
| ✗版本 | `dynamic_albedo_col_bright.fxgraph` | effects | 1 | 動態反照率色明亮著色器 | 自译(词表) |
| ◐1/2 | `dynamic_alpha_multiply.fxgraph` | effects | 2 | 動態透明相乘著色器 | 自译(词表) |
| ✅ | `dynamic_alpha_smoothstep.fxgraph` | effects | 1 | 動態透明平滑階著色器 | 自译(词表) |
| ✅ | `dynamic_alpha_smoothstep_02.fxgraph` | effects | 1 | 動態透明平滑階 02 著色器 | 自译(词表) |
| ✗版本 | `dynamic_ao_glow_scroll.fxgraph` | effects | 1 | 動態 AO 發光捲動著色器 | 自译(词表) |
| ✗版本 | `dynamic_color.fxgraph` | effects | 1 | 動態色著色器 | 自译(词表) |
| ✗版本 | `dynamic_color_fieryglow.fxgraph` | effects | 1 | 動態色 fiery 發光著色器 | 自译·含未译词元 |
| ✗版本 | `dynamic_color_speedboots.fxgraph` | effects | 1 | 動態色 speedboots 著色器 | 自译·含未译词元 |
| ✗经济 | `dynamic_fire_alpha_multiply.fxgraph` | effects | 1 | 動態火焰透明相乘著色器 | 自译(词表) |
| ✅ | `dynamic_glow.fxgraph` | effects | 1 | 動態發光著色器 | 自译(词表) |
| ✗P0 | `dynamic_hideparticlegroup.fxgraph` | effects | 1 | 動態隱藏粒子群組著色器 | 自译(词表) |
| ✗版本 | `dynamic_length_speedboots.fxgraph` | effects | 1 | 動態長度 speedboots 著色器 | 自译·含未译词元 |
| ✗经济 | `dynamic_scroll_detect.fxgraph` | effects | 1 | 動態捲動 detect 著色器 | 自译·含未译词元 |
| ✗版本 | `dynamic_vemissive_prelight.fxgraph` | effects | 1 | 動態 v 自發光前置光照著色器 | 自译·含未译词元 |
| ✗版本 | `dynamic_vibrance_albedo.fxgraph` | effects | 1 | 動態飽和度增強反照率著色器 | 自译(词表) |
| ✅ | `dynamic_wp_vert_glow.fxgraph` | effects | 1 | 動態世界位置 vert 發光著色器 | 自译·含未译词元 |
| ✗版本 | `edgeglow.fxgraph` | effects | 2 | 邊緣發光著色器 | 自译(词表) |
| ✗版本 | `edgewetnessfade.fxgraph` | environment | 1 | 邊緣濕潤淡出著色器 | 既有对照 |
| ✗版本 | `edgy.fxgraph` | effects | 1 | edgy 著色器 | 自译·含未译词元 |
| ✗P0 | `effect_burningsurface.fxgraph` | environment | 1 | effectburn 內 g 面著色器 | 自译·含未译词元 |
| ✗版本 | `effect_mirrorbasic.fxgraph` | environment | 1 | effect 鏡像基礎著色器 | 自译·含未译词元 |
| ✗P0 | `effect_surfaceglinting.fxgraph` | environment | 1 | effect 面 gl 內 t 內 g 著色器 | 自译·含未译词元 |
| ✗版本 | `effectorderdecals.fxgraph` | effects | 1 | effec 至 rder 貼花著色器 | 自译·含未译词元 |
| ✗版本 | `effectordereffects.fxgraph` | effects | 1 | effec 至 rdereffects 著色器 | 自译·含未译词元 |
| ✗版本 | `effectorderground.fxgraph` | effects | 1 | effec 至 rder 地面著色器 | 自译·含未译词元 |
| ✗版本 | `effectorderlast.fxgraph` | effects | 1 | effec 至 rder 末著色器 | 自译·含未译词元 |
| ✗版本 | `effectorderpreeffect.fxgraph` | effects | 1 | effec 至 rderpreeffect 著色器 | 自译·含未译词元 |
| ✗版本 | `elapsedfromcondition.fxgraph` | effects | 1 | elapsed 自條件著色器 | 自译·含未译词元 |
| ✗P0 | `elapsedfromconditionvtxr.fxgraph` | effects | 2 | elapsed 自條件頂點 r 著色器 | 自译·含未译词元 |
| ✗版本 | `elapsedtocondition.fxgraph` | effects | 1 | elapsed 至條件著色器 | 自译·含未译词元 |
| ✗版本 | `eldritch_dissolve.fxgraph` | effects | 1 | eldritch 消散著色器 | 自译·含未译词元 |
| ✗P0 | `element_ctrl.fxgraph` | effects | 1 | element 控制著色器 | 自译·含未译词元 |
| ✗P0 | `element_ctrl_albedo.fxgraph` | effects | 1 | element 控制反照率著色器 | 自译·含未译词元 |
| ✗版本 | `elusive.fxgraph` | effects | 1 | elusive 著色器 | 自译·含未译词元 |
| ✅ | `embersglowlut.fxgraph` | environment | 1 | 餘燼發光色調查找著色器 | 既有对照 |
| ✗版本 | `emerge.fxgraph` | effects | 1 | emerge 著色器 | 自译·含未译词元 |
| ✗P0 | `emergectrls.fxgraph` | effects | 1 | emerge 控制著色器 | 自译·含未译词元 |
| ✗版本 | `emissive scroll.fxgraph` | effects | 1 | 自發光捲動著色器 | 自译(词表) |
| ✗版本 | `emissive scroll_alpha.fxgraph` | effects | 1 | 自發光捲動透明著色器 | 自译(词表) |
| ✗版本 | `emissive.fxgraph` | effects | 1 | 自發光著色器 | 自译(词表) |
| ✗版本 | `emissive_by_animate.fxgraph` | effects | 1 | 自發光依 animate 著色器 | 自译·含未译词元 |
| ✅ | `emissive_byalbedo_prelit.fxgraph` | effects | 1 | 自發光依反照率前置光照著色器 | 自译(词表) |
| ✗版本 | `emissive_byalpha.fxgraph` | effects | 1 | 自發光按透明著色器 | 自译(词表) |
| ✅ | `emissive_bytimeline.fxgraph` | effects | 1 | 自發光隨時間線著色器 | 自译(词表) |
| ✗版本 | `emissive_center_add.fxgraph` | effects | 1 | 自發光中心疊加著色器 | 自译(词表) |
| ✗经济 | `emissive_clamp.fxgraph` | effects | 1 | 自發光鉗制著色器 | 自译(词表) |
| ✗版本 | `emissive_color.fxgraph` | effects | 1 | 自發光色著色器 | 自译(词表) |
| ✗版本 | `emissive_coloroverride.fxgraph` | effects | 1 | 自發光色覆寫著色器 | 自译(词表) |
| ✗版本 | `emissive_epk_fadeout_prelit.fxgraph` | effects | 1 | 自發光 EPK 淡出外前置光照著色器 | 自译(词表) |
| ✗经济 | `emissive_face_bytimeline.fxgraph` | effects | 1 | 自發光 face 隨時間線著色器 | 自译·含未译词元 |
| ✗版本 | `emissive_fade_all.fxgraph` | effects | 1 | 自發光淡出全著色器 | 自译(词表) |
| ✗P0 | `emissive_fadeoncondition.fxgraph` | effects | 1 | 自發光淡出 on 條件著色器 | 自译·含未译词元 |
| ✗版本 | `emissive_grayscale.fxgraph` | effects | 1 | 自發光灰縮放著色器 | 自译(词表) |
| ✗版本 | `emissive_ground_surface.fxgraph` | effects | 1 | 自發光地面面著色器 | 自译(词表) |
| ✗版本 | `emissive_height_multi.fxgraph` | effects | 1 | 自發光高度多重著色器 | 自译(词表) |
| ✗版本 | `emissive_mask.fxgraph` | effects | 2 | 自發光遮罩著色器 | 自译(词表) |
| ✗版本 | `emissive_mask_byalpha.fxgraph` | effects | 1 | 自發光遮罩按透明著色器 | 自译(词表) |
| ✗版本 | `emissive_mask_byglowalpha.fxgraph` | effects | 1 | 自發光遮罩依發光透明著色器 | 自译(词表) |
| ✗版本 | `emissive_maskedscalemoveuv.fxgraph` | effects | 1 | 自發光遮罩縮放移 UV 著色器 | 自译(词表) |
| ✗版本 | `emissive_mult.fxgraph` | effects | 1 | 自發光相乘著色器 | 自译(词表) |
| ✗版本 | `emissive_mult_byanimdata_prelight.fxgraph` | effects | 1 | 自發光相乘依 anim 數據前置光照著色器 | 自译·含未译词元 |
| ✗版本 | `emissive_mult_bytime_prelight.fxgraph` | effects | 1 | 自發光相乘隨時間前置光照著色器 | 自译(词表) |
| ✗版本 | `emissive_mult_bytime_tex.fxgraph` | effects | 1 | 自發光相乘隨時間紋理著色器 | 自译(词表) |
| ✅ | `emissive_mult_bytimelinefloat_prelight.fxgraph` | effects | 1 | 自發光相乘隨時間線浮點前置光照著色器 | 自译(词表) |
| ✅ | `emissive_mult_bytimelinefloat_prelightfinal.fxgraph` | effects | 2 | 自發光相乘隨時間線浮點前置光照最終著色器 | 自译(词表) |
| ✅ | `emissive_mult_bytimelinefloat_prelightfinal_glow.fxgraph` | effects | 1 | 自發光相乘隨時間線浮點前置光照最終發光著色器 | 自译(词表) |
| ✅ | `emissive_mult_bytimelinefloat_tex.fxgraph` | effects | 2 | 自發光相乘隨時間線浮點紋理著色器 | 自译(词表) |
| ✗版本 | `emissive_mult_prelight.fxgraph` | effects | 1 | 自發光相乘前置光照著色器 | 自译(词表) |
| ✗版本 | `emissive_multi_tex.fxgraph` | effects | 1 | 自發光多重紋理著色器 | 自译(词表) |
| ✗版本 | `emissive_multi_tex_blue.fxgraph` | effects | 1 | 自發光多重紋理藍著色器 | 自译(词表) |
| ✗经济 | `emissive_prelight_tlf.fxgraph` | effects | 1 | 自發光前置光照軌跡生命著色器 | 自译(词表) |
| ✗版本 | `emissive_pulse.fxgraph` | effects | 4 | 自發光脈衝著色器 | 自译(词表) |
| ✗版本 | `emissive_pulse2.fxgraph` | effects | 1 | 自發光脈衝 2 著色器 | 自译(词表) |
| ✗版本 | `emissive_pulse_mask.fxgraph` | effects | 1 | 自發光脈衝遮罩著色器 | 自译(词表) |
| ✗版本 | `emissive_pulse_masked.fxgraph` | effects | 1 | 自發光脈衝遮罩著色器 | 自译(词表) |
| ✗版本 | `emissive_pulse_muddle_color.fxgraph` | effects | 1 | 自發光脈衝泥地 dle 色著色器 | 自译·含未译词元 |
| ✅ | `emissive_pulse_notex.fxgraph` | effects | 1 | 自發光脈衝不紋理著色器 | 自译(词表) |
| ✗版本 | `emissive_pulse_notex_jav.fxgraph` | effects | 1 | 自發光脈衝不紋理 jav 著色器 | 自译·含未译词元 |
| ✗版本 | `emissive_radialmulti.fxgraph` | effects | 2 | 自發光輻射多重著色器 | 自译(词表) |
| ✗版本 | `emissive_remaphue.fxgraph` | effects | 1 | 自發光重映射色調著色器 | 自译(词表) |
| ✗版本 | `emissive_rgb_mult.fxgraph` | effects | 1 | 自發光 RGB 相乘著色器 | 自译(词表) |
| ✗版本 | `emissive_rgb_mult_prelight.fxgraph` | effects | 1 | 自發光 RGB 相乘前置光照著色器 | 自译(词表) |
| ✗P0 | `emissive_scales.fxgraph` | effects | 1 | 自發光鱗片著色器 | 自译(词表) |
| ✗版本 | `emissive_smoothstep.fxgraph` | effects | 1 | 自發光平滑階著色器 | 自译(词表) |
| ✗版本 | `emissive_smoothstep_prelight_final.fxgraph` | effects | 1 | 自發光平滑階前置光照最終著色器 | 自译(词表) |
| ✗经济 | `emissive_timeline.fxgraph` | effects | 1 | 自發光時間軸著色器 | 自译(词表) |
| ✗版本 | `emissive_tweak_prelit.fxgraph` | effects | 1 | 自發光 tweak 前置光照著色器 | 自译·含未译词元 |
| ◐1/2 | `emissiveadd_tex.fxgraph` | effects | 2 | 自發光疊加紋理著色器 | 自译(词表) |
| ✅ | `emissiveadd_tex_prelighting_final.fxgraph` | effects | 1 | 自發光疊加紋理前置光照最終著色器 | 自译(词表) |
| ✗P0 | `emissiveadd_tex_vertcolourfix.fxgraph` | effects | 1 | 自發光疊加紋理 vert 色修正著色器 | 自译·含未译词元 |
| ✗版本 | `emissivebirth.fxgraph` | effects | 1 | 自發光 birth 著色器 | 自译·含未译词元 |
| ✗P0 | `emissiveflicker_texturing.fxgraph` | effects | 1 | 自發光 flicker 紋理著色器 | 自译·含未译词元 |
| ✗版本 | `emissivehueshift_byalpha.fxgraph` | effects | 1 | 自發光色調偏移按透明著色器 | 自译(词表) |
| ✗版本 | `emissivehueshift_byalpha_prelight.fxgraph` | effects | 1 | 自發光色調偏移按透明前置光照著色器 | 自译(词表) |
| ✗版本 | `emissivehueshift_byfresnel_prelight.fxgraph` | effects | 1 | 自發光色調偏移依菲涅爾前置光照著色器 | 自译(词表) |
| ✗版本 | `emissivehueshift_fromalpha.fxgraph` | effects | 1 | 自發光色調偏移由透明著色器 | 自译(词表) |
| ✗版本 | `emissivehueshift_fromalpha_prelight.fxgraph` | effects | 1 | 自發光色調偏移由透明前置光照著色器 | 自译(词表) |
| ✗版本 | `emissiveinoutmuddlemask.fxgraph` | effects | 1 | 自發光內外泥地 dle 遮罩著色器 | 自译·含未译词元 |
| ✗版本 | `emissivemaskedalphatex.fxgraph` | effects | 1 | 自發光遮罩透明紋理著色器 | 自译(词表) |
| ✗版本 | `emissivemulti_byalpha_prelight.fxgraph` | effects | 1 | 自發光多重按透明前置光照著色器 | 自译(词表) |
| ✅ | `emissivemulti_byplayerproximity.fxgraph` | effects | 2 | 自發光多重依 playerproximity 著色器 | 自译·含未译词元 |
| ✗版本 | `emissivemulti_byvtxr.fxgraph` | effects | 1 | 自發光多重依頂點 r 著色器 | 自译·含未译词元 |
| ✗版本 | `emissivemulti_fromalpha.fxgraph` | effects | 1 | 自發光多重由透明著色器 | 自译(词表) |
| ✗版本 | `emissivemulti_fromalpha_prelight.fxgraph` | effects | 1 | 自發光多重由透明前置光照著色器 | 自译(词表) |
| ✗版本 | `emissivemulti_height.fxgraph` | effects | 1 | 自發光多重高度著色器 | 自译(词表) |
| ✗版本 | `emissivemulti_height_obj_prelight.fxgraph` | effects | 1 | 自發光多重高度 obj 前置光照著色器 | 自译·含未译词元 |
| ✗版本 | `emissivemulti_height_prelightfinal.fxgraph` | effects | 1 | 自發光多重高度前置光照最終著色器 | 自译(词表) |
| ✗P0 | `emissivemulti_height_tex.fxgraph` | effects | 1 | 自發光多重高度紋理著色器 | 自译(词表) |
| ✅ | `emissivemulti_tex.fxgraph` | effects | 1 | 自發光多重紋理著色器 | 自译(词表) |
| ✗P0 | `emissivemulti_velocity.fxgraph` | effects | 1 | 自發光多重速度著色器 | 自译(词表) |
| ✗版本 | `emissivemultiplier_byalpha.fxgraph` | effects | 2 | 自發光多重 plier 按透明著色器 | 自译·含未译词元 |
| ✗版本 | `emissiveproj.fxgraph` | effects | 1 | 自發光 proj 著色器 | 自译·含未译词元 |
| ✗版本 | `emissivesaturation_byalpha.fxgraph` | effects | 1 | 自發光飽和度按透明著色器 | 自译(词表) |
| ✗版本 | `emissivesss_radialmulti.fxgraph` | effects | 1 | 自發光次表面散射輻射多重著色器 | 自译(词表) |
| ✗版本 | `emissivetransition_byalpha.fxgraph` | effects | 1 | 自發光過渡按透明著色器 | 自译(词表) |
| ✗版本 | `emit.fxgraph` | effects | 1 | 發射著色器 | 自译(词表) |
| ✗P0 | `emit_follow.fxgraph` | effects | 1 | 發射 fol 低著色器 | 自译·含未译词元 |
| ✗P0 | `emitboxexplosion.fxgraph` | effects | 1 | 發射盒爆炸著色器 | 自译(词表) |
| ✗P0 | `emitbyscale.fxgraph` | effects | 1 | 發射依縮放著色器 | 自译(词表) |
| ✗P0 | `emitchragescale.fxgraph` | effects | 1 | 發射 chrage 縮放著色器 | 自译·含未译词元 |
| ✗版本 | `emitcolour.fxgraph` | effects | 1 | 發射色著色器 | 自译(词表) |
| ✗P0 | `emitconsecrate.fxgraph` | effects | 1 | 發射 consecrate 著色器 | 自译·含未译词元 |
| ✗P0 | `emitcustomlockremapxyz.fxgraph` | effects | 1 | 發射自訂鎖定重映射 xyz 著色器 | 自译·含未译词元 |
| ✗版本 | `emitcustomlocktoscale.fxgraph` | effects | 1 | 發射自訂鎖定至縮放著色器 | 自译(词表) |
| ✗版本 | `emitcustomlocktoscalexyz.fxgraph` | effects | 1 | 發射自訂鎖定至縮放 xyz 著色器 | 自译·含未译词元 |
| ✗版本 | `emitdensitysize.fxgraph` | effects | 1 | 發射 densitysize 著色器 | 自译·含未译词元 |
| ✗版本 | `emitdirectionalexplosionlocal.fxgraph` | effects | 1 | 發射方向爆炸局部著色器 | 自译(词表) |
| ✗P0 | `emitdirectiontarget_local.fxgraph` | effects | 1 | 發射方向 target 局部著色器 | 自译·含未译词元 |
| ✗P0 | `emitdistributionalong.fxgraph` | effects | 1 | 發射 distribution 沿著色器 | 自译·含未译词元 |
| ✗P0 | `emitdistributionalong_overlife.fxgraph` | effects | 1 | 發射 distribution 沿隨生命著色器 | 自译·含未译词元 |
| ✗P0 | `emitdistributionbetweenbones.fxgraph` | effects | 1 | 發射 distribution 之間骨 s 著色器 | 自译·含未译词元 |
| ✗P0 | `emitdistributionxyz_local.fxgraph` | effects | 1 | 發射 distributionxyz 局部著色器 | 自译·含未译词元 |
| ✗P0 | `emitdistributionxyz_world.fxgraph` | effects | 2 | 發射 distributionxyz 世界著色器 | 自译·含未译词元 |
| ✗版本 | `emitgroundblocking.fxgraph` | effects | 1 | 發射地面 b 鎖定內 g 著色器 | 自译·含未译词元 |
| ✗版本 | `emitgroundimpactvelocityalong.fxgraph` | effects | 1 | 發射地面 impact 速度沿著色器 | 自译·含未译词元 |
| ✗版本 | `emitimpulsealong.fxgraph` | effects | 1 | 發射 im 脈衝沿著色器 | 自译·含未译词元 |
| ✗版本 | `emitimpulseexplosion.fxgraph` | effects | 1 | 發射 im 脈衝爆炸著色器 | 自译·含未译词元 |
| ✗版本 | `emitimpulselocalxyz.fxgraph` | effects | 1 | 發射 im 脈衝局部 xyz 著色器 | 自译·含未译词元 |
| ✗版本 | `emitimpulselocalxyzoversettime.fxgraph` | effects | 1 | 發射 im 脈衝局部 xyz 上方 set 時間著色器 | 自译·含未译词元 |
| ✗版本 | `emitimpulseworldxyz.fxgraph` | effects | 1 | 發射 im 脈衝世界 xyz 著色器 | 自译·含未译词元 |
| ✗P0 | `emitinertia.fxgraph` | effects | 1 | 發射內 ertia 著色器 | 自译·含未译词元 |
| ✗P0 | `emitlightningcoilintensity.fxgraph` | effects | 1 | 發射閃電 c 油內 tensity 著色器 | 自译·含未译词元 |
| ✗版本 | `emitmassmultiplier.fxgraph` | effects | 1 | 發射 mass 多重 plier 著色器 | 自译·含未译词元 |
| ✗版本 | `emitmasssize.fxgraph` | effects | 1 | 發射 ma 次表面散射 ize 著色器 | 自译·含未译词元 |
| ✗版本 | `emitorientationvelocity.fxgraph` | effects | 1 | 發射 orientation 速度著色器 | 自译·含未译词元 |
| ✗P0 | `emitoverridealongdirection.fxgraph` | effects | 1 | 發射覆寫沿方向著色器 | 自译(词表) |
| ✗P0 | `emitoverridespawnposition_localpoint.fxgraph` | effects | 1 | 發射覆寫 spawn 位置局部 po 內 t 著色器 | 自译·含未译词元 |
| ✗版本 | `emitrotatealong.fxgraph` | effects | 1 | 發射旋轉沿著色器 | 自译(词表) |
| ✗版本 | `emitrotaterandom.fxgraph` | effects | 1 | 發射旋轉隨機著色器 | 自译(词表) |
| ✗版本 | `emitrotationspeedalong.fxgraph` | effects | 1 | 發射旋轉 speed 沿著色器 | 自译·含未译词元 |
| ✗版本 | `emitrotationspeedrandom.fxgraph` | effects | 1 | 發射旋轉 speed 隨機著色器 | 自译·含未译词元 |
| ✗P0 | `emitscale.fxgraph` | effects | 1 | 發射縮放著色器 | 自译(词表) |
| ✗版本 | `emitscale_compensategaps.fxgraph` | effects | 1 | 發射縮放 compensategaps 著色器 | 自译·含未译词元 |
| ✗版本 | `emitscale_emittervelocity.fxgraph` | effects | 1 | 發射縮放發射器速度著色器 | 自译(词表) |
| ✗版本 | `emitscale_terraindistance.fxgraph` | effects | 1 | 發射縮放 ter 降雨距離著色器 | 自译·含未译词元 |
| ✗版本 | `emitscalexyz.fxgraph` | effects | 1 | 發射縮放 xyz 著色器 | 自译·含未译词元 |
| ✗P0 | `emitscenecolliderslineofsight.fxgraph` | effects | 1 | 發射 scene 色 liders 線 ofsight 著色器 | 自译·含未译词元 |
| ✗版本 | `emitspeedscale.fxgraph` | effects | 1 | 發射 speed 縮放著色器 | 自译·含未译词元 |
| ✗版本 | `emitspeedthreshold.fxgraph` | effects | 1 | 發射 speedthreshold 著色器 | 自译·含未译词元 |
| ✗版本 | `emitsphereexplosion.fxgraph` | effects | 1 | 發射球體爆炸著色器 | 自译(词表) |
| ✗版本 | `emitter_crumblepositionfade.fxgraph` | effects | 1 | 發射器 crumble 位置淡出著色器 | 自译·含未译词元 |
| ✗版本 | `emitter_volcanomouthoffset.fxgraph` | effects | 1 | 發射器 volca 不 m 外 h 偏移著色器 | 自译·含未译词元 |
| ✗P0 | `emittergroundblocking.fxgraph` | effects | 1 | 發射器地面 b 鎖定內 g 著色器 | 自译·含未译词元 |
| ✗版本 | `emittermaxvelocity.fxgraph` | effects | 1 | 發射器最大速度著色器 | 自译(词表) |
| ✗版本 | `emitterminvelocity.fxgraph` | effects | 1 | 發射器最小速度著色器 | 自译(词表) |
| ✗P0 | `emittermove_totargetbone.fxgraph` | effects | 1 | 發射器移動至 target 骨著色器 | 自译·含未译词元 |
| ✗P0 | `emitteroffsetalong.fxgraph` | effects | 1 | 發射器偏移沿著色器 | 自译(词表) |
| ✗P0 | `emitteroffsetgameplay.fxgraph` | effects | 1 | 發射器偏移 gameplay 著色器 | 自译·含未译词元 |
| ✗P0 | `emitteroffsetlocal.fxgraph` | effects | 2 | 發射器偏移局部著色器 | 自译(词表) |
| ✗P0 | `emitteroffsetlocal_synced.fxgraph` | effects | 1 | 發射器偏移局部 synced 著色器 | 自译·含未译词元 |
| ✗版本 | `emitteroffsetlocalovertime.fxgraph` | effects | 1 | 發射器偏移局部上方時間著色器 | 自译(词表) |
| ✗P0 | `emitteroffsettobone.fxgraph` | effects | 1 | 發射器偏移至骨著色器 | 自译(词表) |
| ✗版本 | `emitteroffsetworld.fxgraph` | effects | 1 | 發射器偏移世界著色器 | 自译(词表) |
| ✗版本 | `emittertriggeroncondition.fxgraph` | effects | 1 | 發射器 triggeron 條件著色器 | 自译·含未译词元 |
| ✗版本 | `emitteruvs_scale.fxgraph` | effects | 1 | 發射器 UV 縮放著色器 | 自译(词表) |
| ✗P0 | `emitthreshold.fxgraph` | effects | 1 | 發射 threshold 著色器 | 自译·含未译词元 |
| ✗版本 | `emitvelocityalong.fxgraph` | effects | 1 | 發射速度沿著色器 | 自译(词表) |
| ✗版本 | `emitvelocitycameraspace.fxgraph` | effects | 1 | 發射速度相機空間著色器 | 自译(词表) |
| ✗版本 | `emitvelocitylocal.fxgraph` | effects | 1 | 發射速度局部著色器 | 自译(词表) |
| ✗版本 | `emitvelocitylocalxyz.fxgraph` | effects | 1 | 發射速度局部 xyz 著色器 | 自译·含未译词元 |
| ✗版本 | `emitvelocitymultiplier.fxgraph` | effects | 1 | 發射速度多重 plier 著色器 | 自译·含未译词元 |
| ✗版本 | `emitvelocityrandom.fxgraph` | effects | 1 | 發射速度隨機著色器 | 自译(词表) |
| ✗P0 | `emitvelocitytarget_local.fxgraph` | effects | 1 | 發射速度 target 局部著色器 | 自译·含未译词元 |
| ✗版本 | `emitvelocityworld.fxgraph` | effects | 1 | 發射速度世界著色器 | 自译(词表) |
| ✗版本 | `emitvelocityworldxyz.fxgraph` | effects | 4 | 發射速度世界 xyz 著色器 | 自译·含未译词元 |
| ✗P0 | `endgamemap_oceanwater.fxgraph` | environment | 1 | 結束 game 貼圖 ocean 水著色器 | 自译·含未译词元 |
| ✗版本 | `energyshield_hit.fxgraph` | effects | 1 | energyshield 擊中著色器 | 自译·含未译词元 |
| ✗版本 | `entityfade_ctrls.fxgraph` | effects | 1 | entity 淡出控制著色器 | 自译·含未译词元 |
| ✗版本 | `envdebrisemitter.fxgraph` | effects | 1 | 環境 debris 發射器著色器 | 自译·含未译词元 |
| ✗版本 | `envfx_emittercircle.fxgraph` | effects | 1 | 環境特效發射器圓著色器 | 自译(词表) |
| ✗版本 | `envfx_emitterline.fxgraph` | effects | 1 | 環境特效發射器線著色器 | 自译(词表) |
| ✗版本 | `environmentcolor_multi.fxgraph` | effects | 1 | 環境鐵 ment 色多重著色器 | 自译·含未译词元 |
| ✗经济 | `environmentcolor_multi_tex.fxgraph` | effects | 1 | 環境鐵 ment 色多重紋理著色器 | 自译·含未译词元 |
| ✗版本 | `environmentcolor_override.fxgraph` | effects | 1 | 環境鐵 ment 色覆寫著色器 | 自译·含未译词元 |
| ✅ | `environmentcolor_overrideemissive.fxgraph` | effects | 1 | 環境鐵 ment 色覆寫自發光著色器 | 自译·含未译词元 |
| ✗版本 | `environmentcolor_overridesss.fxgraph` | effects | 1 | 環境鐵 ment 色覆寫次表面散射著色器 | 自译·含未译词元 |
| ✗版本 | `environmentcompensation.fxgraph` | effects | 1 | 環境鐵 mentcompensation 著色器 | 自译·含未译词元 |
| ◐3/4 | `environmentdarkening.fxgraph` | effects | 4 | 環境鐵 ment 變暗內 g 著色器 | 自译·含未译词元 |
| ✗P0 | `environmentwind.fxgraph` | effects | 1 | 環境鐵 ment 風著色器 | 自译·含未译词元 |
| ✗版本 | `envrainemitter.fxgraph` | effects | 1 | 環境降雨發射器著色器 | 自译(词表) |
| ✗版本 | `eoc_iridescence.fxgraph` | environment | 1 | eociridescence 著色器 | 自译·含未译词元 |
| ✗P0 | `epk_direction_world.fxgraph` | effects | 1 | EPK 方向世界著色器 | 自译(词表) |
| ✗P0 | `epk_normalcracks.fxgraph` | effects | 1 | EPK 正常裂紋著色器 | 自译(词表) |
| ✗P0 | `epk_offset_world.fxgraph` | effects | 1 | EPK 偏移世界著色器 | 自译(词表) |
| ✗P0 | `epk_position_local.fxgraph` | effects | 2 | EPK 位置局部著色器 | 自译(词表) |
| ✗P0 | `epk_position_world.fxgraph` | effects | 1 | EPK 位置世界著色器 | 自译(词表) |
| ✗P0 | `epkfloat_toscale.fxgraph` | effects | 1 | EPK 浮點至縮放著色器 | 自译(词表) |
| ✗P0 | `epkscalarchannel.fxgraph` | effects | 1 | EPKscalar 通道著色器 | 自译·含未译词元 |
| ✗版本 | `erodealpha.fxgraph` | effects | 4 | erode 透明著色器 | 自译·含未译词元 |
| ✗P0 | `essencedecay.fxgraph` | effects | 2 | essencedecay 著色器 | 自译·含未译词元 |
| ✗版本 | `expand.fxgraph` | effects | 1 | 擴展著色器 | 自译(词表) |
| ✗版本 | `expand2.fxgraph` | effects | 1 | 擴展 2 著色器 | 自译(词表) |
| ✗版本 | `expand_bytime.fxgraph` | effects | 1 | 擴展隨時間著色器 | 自译(词表) |
| ✗版本 | `expand_bytime_tex.fxgraph` | effects | 1 | 擴展隨時間紋理著色器 | 自译(词表) |
| ✗版本 | `expand_mask.fxgraph` | effects | 1 | 擴展遮罩著色器 | 自译(词表) |
| ✗版本 | `expand_tex.fxgraph` | effects | 1 | 擴展紋理著色器 | 自译(词表) |
| ✗版本 | `expand_tex_ms.fxgraph` | effects | 1 | 擴展紋理 ms 著色器 | 自译·含未译词元 |
| ✗版本 | `expand_tex_nosine_mask.fxgraph` | effects | 1 | 擴展紋理不 s 內 e 遮罩著色器 | 自译·含未译词元 |
| ✗版本 | `explosion_grd_collision.fxgraph` | effects | 1 | 爆炸地面色 lision 著色器 | 自译·含未译词元 |
| ✗版本 | `explosion_influence.fxgraph` | effects | 2 | 爆炸內 fluence 著色器 | 自译·含未译词元 |
| ✗版本 | `explosion_normalaoheat.fxgraph` | effects+leagues | 3 | 爆炸正常環境光遮蔽 heat 著色器 | 自译·含未译词元 |
| ✗经济 | `explosion_streamers.fxgraph` | effects | 1 | 爆炸 streamers 著色器 | 自译·含未译词元 |
| ✗版本 | `explosionindicator.fxgraph` | effects | 1 | 爆炸內 dica 至 r 著色器 | 自译·含未译词元 |
| ✗P0 | `exponentialfade.fxgraph` | effects | 1 | exp 單 ntial 淡出著色器 | 自译·含未译词元 |
| ✗版本 | `extraglow.fxgraph` | effects | 1 | 額外發光著色器 | 自译(词表) |
| ✗P0 | `extranormal_local.fxgraph` | effects | 1 | 額外正常局部著色器 | 自译(词表) |
| ✗P0 | `extranormal_world.fxgraph` | effects | 1 | 額外正常世界著色器 | 自译(词表) |
| ✗P0 | `extraquads.fxgraph` | effects | 1 | 額外四 s 著色器 | 自译·含未译词元 |
| ✗版本 | `extraspec.fxgraph` | effects | 1 | 額外高光著色器 | 自译(词表) |
| ✅ | `eye_movement.fxgraph` | effects | 1 | eye 移動 ment 著色器 | 自译·含未译词元 |
| ✗P0/版本 | `eyeball_randseed.fxgraph` | effects | 5 | eyeb 全隨機種子著色器 | 自译·含未译词元 |
| ✗版本 | `eyeball_vtxcol.fxgraph` | effects | 1 | eyeb 全頂點色著色器 | 自译·含未译词元 |
| ✗P0 | `eyeclose_cull.fxgraph` | effects | 1 | eyeclosecull 著色器 | 自译·含未译词元 |
| ✅ | `eyemove.fxgraph` | effects | 1 | eye 移動著色器 | 自译·含未译词元 |
| ✗版本 | `eyes_glow_prelit.fxgraph` | effects | 1 | eyes 發光前置光照著色器 | 自译·含未译词元 |
| ✗版本 | `eyes_off.fxgraph` | effects | 1 | eyesoff 著色器 | 自译·含未译词元 |
| ✗版本 | `ezomyteglow.fxgraph` | effects | 1 | ezomyte 發光著色器 | 自译·含未译词元 |
| ✗版本 | `face_emissive.fxgraph` | effects | 1 | face 自發光著色器 | 自译·含未译词元 |
| ✗版本 | `facecamera.fxgraph` | effects | 1 | face 相機著色器 | 自译·含未译词元 |
| ✗版本 | `faceemitter.fxgraph` | effects | 1 | face 發射器著色器 | 自译·含未译词元 |
| ✗P0 | `faceemittertocamera.fxgraph` | effects | 1 | face 發射器至相機著色器 | 自译·含未译词元 |
| ✗版本/P0 | `fade.fxgraph` | effects | 2 | 淡出著色器 | 自译(词表) |
| ✗版本 | `fade_alone_bytime.fxgraph` | effects | 1 | 淡出 al 單隨時間著色器 | 自译·含未译词元 |
| ✅ | `fade_bed_ashes.fxgraph` | effects | 1 | 淡出 bed 灰燼 es 著色器 | 自译·含未译词元 |
| ✗版本 | `fade_bias.fxgraph` | effects | 1 | 淡出偏置著色器 | 自译(词表) |
| ✗版本 | `fade_by_time_cba.fxgraph` | effects | 1 | 淡出依時間 cba 著色器 | 自译·含未译词元 |
| ✗版本 | `fade_byalpha.fxgraph` | effects | 1 | 淡出按透明著色器 | 自译(词表) |
| ✗经济 | `fade_bytex.fxgraph` | effects | 1 | 淡出依紋理著色器 | 自译(词表) |
| ◐1/5 | `fade_direction.fxgraph` | effects | 5 | 淡出方向著色器 | 自译(词表) |
| ✗版本 | `fade_fizzle.fxgraph` | effects | 1 | 淡出 fizzle 著色器 | 自译·含未译词元 |
| ✗版本 | `fade_fizzle_mask_orionport.fxgraph` | effects | 1 | 淡出 fizzle 遮罩 orionport 著色器 | 自译·含未译词元 |
| ✗版本 | `fade_fizzle_mask_polarismergedport.fxgraph` | effects | 1 | 淡出 fizzle 遮罩 polarismergedport 著色器 | 自译·含未译词元 |
| ✗版本 | `fade_ground_surface.fxgraph` | effects | 1 | 淡出地面面著色器 | 自译(词表) |
| ✅ | `fade_skin.fxgraph` | effects | 1 | 淡出皮膚著色器 | 自译(词表) |
| ✗版本 | `fade_time_tex_projectiveuv.fxgraph` | effects | 1 | 淡出時間紋理投射 iveUV 著色器 | 自译·含未译词元 |
| ✗版本 | `fadealpha_noisetex.fxgraph` | effects | 1 | 淡出透明噪聲紋理著色器 | 自译(词表) |
| ✗版本 | `fadealpha_noisetex_texfinal.fxgraph` | effects | 1 | 淡出透明噪聲紋理最終紋理著色器 | 自译(词表) |
| ◐2/3 | `fadealpha_noisetex_timeline.fxgraph` | effects | 3 | 淡出透明噪聲紋理時間軸著色器 | 自译(词表) |
| ✅ | `fadealpha_noisetex_timeline_02.fxgraph` | effects | 1 | 淡出透明噪聲紋理時間軸 02 著色器 | 自译(词表) |
| ✗版本 | `fadealphabytime_texcalc.fxgraph` | effects | 1 | 淡出透明隨時間紋理計算著色器 | 自译(词表) |
| ✗版本 | `fadealphaedges.fxgraph` | effects | 1 | 淡出透明邊緣著色器 | 自译(词表) |
| ✗版本 | `fadealphafromvertalpha_texfinal.fxgraph` | effects | 1 | 淡出透明自 vert 透明最終紋理著色器 | 自译·含未译词元 |
| ✗版本 | `fadebyalblum.fxgraph` | effects | 1 | 淡出依 alblum 著色器 | 自译·含未译词元 |
| ◐1/2 | `fadebytime.fxgraph` | effects | 2 | 隨時間淡出著色器 | 自译(词表) |
| ✗经济 | `fadebytime_alpha.fxgraph` | effects | 1 | 隨時間淡出透明著色器 | 自译(词表) |
| ✅ | `fadebytime_alpha2.fxgraph` | effects | 1 | 隨時間淡出透明 2 著色器 | 自译(词表) |
| ✗版本 | `fadebytime_in.fxgraph` | effects | 1 | 隨時間淡出內著色器 | 自译(词表) |
| ✗版本 | `fadebytime_in_dither.fxgraph` | effects | 1 | 隨時間淡出內 dither 著色器 | 自译·含未译词元 |
| ✗版本 | `fadebytime_nooverride.fxgraph` | effects | 2 | 隨時間淡出不覆寫著色器 | 自译(词表) |
| ✗版本 | `fadebytime_nooverride_uv_ctrls.fxgraph` | effects | 1 | 隨時間淡出不覆寫 UV 控制著色器 | 自译(词表) |
| ✗版本 | `fadebytime_out.fxgraph` | effects | 1 | 隨時間淡出外著色器 | 自译(词表) |
| ✗版本 | `fadebytime_out_dither.fxgraph` | effects | 1 | 隨時間淡出外 dither 著色器 | 自译·含未译词元 |
| ✅ | `fadebytimeline_portal.fxgraph` | effects | 1 | 隨時間淡出線傳送門著色器 | 自译(词表) |
| ✅ | `fadebytimeline_portalactive.fxgraph` | effects | 1 | 隨時間淡出線傳送門 active 著色器 | 自译·含未译词元 |
| ✅ | `fadebytimeline_portalburnout.fxgraph` | effects | 1 | 隨時間淡出線傳送門 bur 不 ut 著色器 | 自译·含未译词元 |
| ✅ | `fadebytimeline_runes.fxgraph` | effects | 1 | 隨時間淡出線符文 s 著色器 | 自译·含未译词元 |
| ✅ | `fadebytimeline_runesburnout.fxgraph` | effects | 1 | 隨時間淡出線符文 sbur 不 ut 著色器 | 自译·含未译词元 |
| ✗版本 | `fadebytimelinefloat_prelight.fxgraph` | effects | 1 | 隨時間淡出線浮點前置光照著色器 | 自译(词表) |
| ◐1/3 | `fadebytimelinefloat_prelightfinal.fxgraph` | effects | 3 | 隨時間淡出線浮點前置光照最終著色器 | 自译(词表) |
| ✅ | `fadebytimelinefloat_tex.fxgraph` | effects | 1 | 隨時間淡出線浮點紋理著色器 | 自译(词表) |
| ✗版本 | `fadebytimelinefloat_texsmoothstep_prelight.fxgraph` | effects | 1 | 隨時間淡出線浮點紋理平滑階前置光照著色器 | 自译(词表) |
| ✗版本 | `fadebytimeold.fxgraph` | effects | 1 | 隨時間淡出 old 著色器 | 自译·含未译词元 |
| ✗版本 | `fadecenter.fxgraph` | effects | 1 | 淡出中心著色器 | 自译(词表) |
| ✗版本 | `fadecenter_byalpha.fxgraph` | effects | 1 | 淡出中心按透明著色器 | 自译(词表) |
| ✗版本 | `faded_glow.fxgraph` | effects | 2 | 淡出 d 發光著色器 | 自译·含未译词元 |
| ✗版本 | `fadeedges.fxgraph` | effects | 1 | 淡出邊緣著色器 | 自译(词表) |
| ✗版本 | `fadeedges_byalpha.fxgraph` | effects | 1 | 淡出邊緣按透明著色器 | 自译(词表) |
| ✗版本 | `fadeedgesinv.fxgraph` | effects | 1 | 淡出邊緣內 v 著色器 | 自译·含未译词元 |
| ✗版本 | `fadeedgestopdown.fxgraph` | effects | 1 | 淡出邊緣頂 down 著色器 | 自译·含未译词元 |
| ✗版本 | `fadeemissive.fxgraph` | effects | 1 | 淡出自發光著色器 | 自译(词表) |
| ✗版本 | `fadeemissivebytime.fxgraph` | effects | 1 | 淡出自發光隨時間著色器 | 自译(词表) |
| ✗版本 | `fadefromlocalpoint.fxgraph` | effects | 2 | 淡出自局部 po 內 t 著色器 | 自译·含未译词元 |
| ✗版本 | `fadein.fxgraph` | effects | 1 | 淡出內著色器 | 自译(词表) |
| ✗P0 | `fadein_mask.fxgraph` | effects | 1 | 淡出內遮罩著色器 | 自译(词表) |
| ✗版本 | `fademask.fxgraph` | effects | 1 | 淡出遮罩著色器 | 自译(词表) |
| ✗版本/P0 | `fadeout.fxgraph` | effects | 4 | 淡出外著色器 | 自译(词表) |
| ✗版本 | `fadeoutwisp.fxgraph` | effects | 1 | 淡出外飄絲著色器 | 自译(词表) |
| ✅ | `fadetexbytimelinefloat_prelightfinal.fxgraph` | effects | 1 | 淡出紋理隨時間線浮點前置光照最終著色器 | 自译(词表) |
| ✗版本 | `fake_dispersion.fxgraph` | effects | 1 | fakedis 每 sion 著色器 | 自译·含未译词元 |
| ✗版本 | `fakelighting_fade.fxgraph` | effects | 1 | fake 光內 g 淡出著色器 | 自译·含未译词元 |
| ✗版本 | `fakelighting_glow.fxgraph` | effects | 1 | fake 光內 g 發光著色器 | 自译·含未译词元 |
| ✗版本 | `fallingstate.fxgraph` | effects | 1 | f 全內 gstate 著色器 | 自译·含未译词元 |
| ✗P0 | `feather_follow.fxgraph` | effects | 1 | 羽毛 fol 低著色器 | 自译·含未译词元 |
| ✗P0 | `field_bloodmoat.fxgraph` | effects | 1 | 場血液 moat 著色器 | 自译·含未译词元 |
| ✗P0 | `field_bloodtypes.fxgraph` | effects | 1 | 場血液 types 著色器 | 自译·含未译词元 |
| ✗P0 | `field_groundbloodrune_radial.fxgraph` | effects | 3 | 場地面血液符文輻射著色器 | 自译(词表) |
| ✗P0 | `field_groundsplat_directional.fxgraph` | effects | 3 | 場地面貼花方向著色器 | 自译(词表) |
| ✗P0 | `field_groundsplat_directional_groups.fxgraph` | effects | 3 | 場地面貼花方向群組 s 著色器 | 自译·含未译词元 |
| ✗P0 | `field_groundsplat_radial.fxgraph` | effects | 2 | 場地面貼花輻射著色器 | 自译(词表) |
| ✗P0 | `field_groundsplat_ripples.fxgraph` | effects | 6 | 場地面貼花漣漪著色器 | 自译(词表) |
| ✗P0 | `field_liquid_init.fxgraph` | effects | 2 | 場液體初始著色器 | 自译(词表) |
| ✗P0 | `field_liquid_particlesinit.fxgraph` | effects | 3 | 場液體粒子初始著色器 | 自译(词表) |
| ✗P0 | `field_liquid_particlesinit_nodrop.fxgraph` | effects | 1 | 場液體粒子初始不 drop 著色器 | 自译·含未译词元 |
| ✗P0 | `field_liquid_trailsinit.fxgraph` | effects | 1 | 場液體軌跡初始著色器 | 自译(词表) |
| ✗P0 | `field_liquidtypes.fxgraph` | effects | 6 | 場液體 types 著色器 | 自译·含未译词元 |
| ✗P0 | `field_objectaxismask.fxgraph` | effects | 1 | 場物體軸遮罩著色器 | 自译(词表) |
| ✗P0 | `field_sand_init.fxgraph` | effects | 2 | 場沙初始著色器 | 自译(词表) |
| ✗P0 | `field_spheremask.fxgraph` | effects | 1 | 場球體遮罩著色器 | 自译(词表) |
| ✗P0 | `field_texturemask.fxgraph` | effects | 1 | 場紋理遮罩著色器 | 自译(词表) |
| ✗P0 | `field_uvsmask.fxgraph` | effects | 1 | 場 UV 遮罩著色器 | 自译(词表) |
| ✗P0 | `field_verisium_init.fxgraph` | leagues | 1 | 場 verisium 初始著色器 | 自译·含未译词元 |
| ✗P0 | `fieldcracks.fxgraph` | effects | 1 | 場裂紋著色器 | 自译(词表) |
| ✗P2 | `fielddrip_timeline.fxgraph` | effects | 1 | 場 drip 時間軸著色器 | 自译·含未译词元 |
| ✗P2 | `fieldsblood.fxgraph` | effects | 1 | 場血液著色器 | 自译(词表) |
| ✗P2 | `fieldsoil.fxgraph` | effects | 1 | 場油著色器 | 自译(词表) |
| ✗版本 | `fieldsplash.fxgraph` | effects | 1 | 場 pl 灰燼著色器 | 自译·含未译词元 |
| ✗版本 | `fire.fxgraph` | effects | 2 | 火焰著色器 | 自译(词表) |
| ✗版本 | `fire_core.fxgraph` | effects | 1 | 火焰核心著色器 | 自译(词表) |
| ✅ | `fireexposure.fxgraph` | effects | 1 | 火焰 exposure 著色器 | 自译·含未译词元 |
| ✗经济 | `firemask.fxgraph` | effects | 1 | 火焰遮罩著色器 | 自译(词表) |
| ✗版本 | `firewave.fxgraph` | effects | 1 | 火焰波著色器 | 自译(词表) |
| ✗P0 | `fish_swim.fxgraph` | effects | 1 | fishswim 著色器 | 自译·含未译词元 |
| ✗版本 | `fistofwar_fade.fxgraph` | effects | 1 | fis 至 fwar 淡出著色器 | 自译·含未译词元 |
| ✗P0 | `fixzprepassprecision.fxgraph` | effects | 1 | 修正 zpre 遍 precision 著色器 | 自译·含未译词元 |
| ✗版本 | `fizzle_angelicport.fxgraph` | effects | 1 | fizzleangelicport 著色器 | 自译·含未译词元 |
| ✗版本 | `fizzle_x2_portal.fxgraph` | effects | 1 | fizzlex2 傳送門著色器 | 自译·含未译词元 |
| ✗P0 | `flag_locking.fxgraph` | effects | 1 | 旗幟鎖定內 g 著色器 | 自译·含未译词元 |
| ✗P0/版本 | `flagconstraint.fxgraph` | effects | 2 | 旗幟 const 降雨 t 著色器 | 自译·含未译词元 |
| ✗P1 | `flame.fxgraph` | effects | 1 | 火焰著色器 | 自译(词表) |
| ✗版本 | `flameblast_chargeintensity.fxgraph` | effects | 2 | 火焰 b 末 charge 內 tensity 著色器 | 自译·含未译词元 |
| ✅ | `flamesalphacontrol_tlp.fxgraph` | effects | 1 | 火焰透明 controltlp 著色器 | 自译·含未译词元 |
| ✗版本 | `flamewall_fade.fxgraph` | effects | 1 | 火焰牆淡出著色器 | 自译(词表) |
| ✗P0 | `flammablefoliage.fxgraph` | environment | 1 | 易燃樹葉著色器 | 既有对照 |
| ✗版本 | `flap.fxgraph` | effects | 1 | flap 著色器 | 自译·含未译词元 |
| ✗版本 | `flapping_wings_aristo.fxgraph` | effects | 1 | flapp 內 g 翼 aris 至著色器 | 自译·含未译词元 |
| ✗版本 | `flapping_wings_carnage.fxgraph` | effects | 1 | flapp 內 g 翼 carnage 著色器 | 自译·含未译词元 |
| ✗版本 | `flashbeep.fxgraph` | effects | 1 | 閃光 beep 著色器 | 自译·含未译词元 |
| ✗P0 | `flashcloud.fxgraph` | effects | 1 | 閃光雲著色器 | 自译(词表) |
| ✗版本/P0 | `flashreflected.fxgraph` | effects | 2 | 閃光 reflected 著色器 | 自译·含未译词元 |
| ✗版本 | `flaskliquid.fxgraph` | effects | 1 | flask 液體著色器 | 自译·含未译词元 |
| ✗P0 | `flatten_down_byboundingbox.fxgraph` | effects | 2 | flattendown 依 bound 內 g 盒著色器 | 自译·含未译词元 |
| ✗P0 | `fleshfadeout.fxgraph` | effects | 1 | flesh 淡出外著色器 | 自译·含未译词元 |
| ✗版本 | `fleshmaterial.fxgraph` | effects | 1 | flesh 材質著色器 | 自译·含未译词元 |
| ✗版本/P0 | `fleshoverride.fxgraph` | effects | 2 | flesh 覆寫著色器 | 自译·含未译词元 |
| ✗P0 | `fleshtendrils.fxgraph` | effects | 4 | flesht 結束 rils 著色器 | 自译·含未译词元 |
| ✗P0 | `fleshtendrilsbase.fxgraph` | effects | 1 | flesht 結束 rils 基礎著色器 | 自译·含未译词元 |
| ✗P0 | `fleshveins.fxgraph` | effects | 1 | fleshve 內 s 著色器 | 自译·含未译词元 |
| ✗版本 | `flickerstrike_beam.fxgraph` | effects | 1 | flickerstrike 光束著色器 | 自译·含未译词元 |
| ✗版本 | `flip.fxgraph` | effects | 1 | flip 著色器 | 自译·含未译词元 |
| ✗版本 | `flip_normals.fxgraph` | effects | 1 | flip 正常 s 著色器 | 自译·含未译词元 |
| ✗版本 | `flipbook_tex.fxgraph` | effects | 1 | 翻書動畫紋理著色器 | 自译(词表) |
| ✗版本 | `flipbookfromalpha.fxgraph` | effects | 1 | 翻書動畫由透明著色器 | 自译(词表) |
| ✗P1 | `flipbookold.fxgraph` | effects | 1 | 翻書動畫 old 著色器 | 自译·含未译词元 |
| ✗版本 | `flipbookrandompick_basic.fxgraph` | effects | 1 | 翻書動畫隨機 pick 基礎著色器 | 自译·含未译词元 |
| ✗版本 | `flipbookrandompick_dielectricspecglossbn.fxgraph` | effects | 1 | 翻書動畫隨機 pick 電介質高光光澤 bn 著色器 | 自译·含未译词元 |
| ✗版本 | `flipbookrandompick_dielectricspecglossbn_ssrefrac.fxgraph` | effects | 1 | 翻書動畫隨機 pick 電介質高光光澤 bnSSRefrac 著色器 | 自译·含未译词元 |
| ✗版本 | `flipbookrandompick_luminancealphasmoothstep2.fxgraph` | effects | 1 | 翻書動畫隨機 picklu 最小 ance 透明平滑階 2 著色器 | 自译·含未译词元 |
| ✗经济 | `flipbookrandompick_rune.fxgraph` | effects | 1 | 翻書動畫隨機 pick 符文著色器 | 自译·含未译词元 |
| ✗版本 | `fliprotate.fxgraph` | effects | 1 | flip 旋轉著色器 | 自译·含未译词元 |
| ✗版本 | `floodwave.fxgraph` | effects | 1 | 泛濫波著色器 | 自译(词表) |
| ✗版本 | `floodwavefootstepsplashtrigger.fxgraph` | effects | 1 | 泛濫波 foot 階 pl 灰燼 trigger 著色器 | 自译·含未译词元 |
| ✗版本 | `floodwaveoffset.fxgraph` | effects | 1 | 泛濫波偏移著色器 | 自译(词表) |
| ✗版本 | `floodwavestriggercondition.fxgraph` | effects | 1 | 泛濫波 trigger 條件著色器 | 自译·含未译词元 |
| ✗P0/版本 | `floodwavewetness.fxgraph` | effects | 2 | 泛濫波濕潤著色器 | 自译(词表) |
| ✗P0 | `floodwetness_mask.fxgraph` | effects | 1 | 泛濫濕潤遮罩著色器 | 自译(词表) |
| ✗版本 | `flow3.fxgraph` | effects | 1 | 流動 3 著色器 | 自译(词表) |
| ✗P0 | `flow3_demon_portal.fxgraph` | effects | 2 | 流動 3 demon 傳送門著色器 | 自译·含未译词元 |
| ✅ | `flow3_demonic.fxgraph` | effects | 1 | 流動 3 demonic 著色器 | 自译·含未译词元 |
| ✗经济 | `flow_atlantis_portal.fxgraph` | effects | 1 | 流動 atlantis 傳送門著色器 | 自译·含未译词元 |
| ✗版本 | `flow_basic_example.fxgraph` | effects | 1 | 流動基礎 example 著色器 | 自译·含未译词元 |
| ✗P0 | `flow_crescent_portal.fxgraph` | effects | 1 | 流動 crescent 傳送門著色器 | 自译·含未译词元 |
| ✗P0 | `flow_miseryportal.fxgraph` | effects | 1 | 流動 misery 傳送門著色器 | 自译·含未译词元 |
| ✗版本 | `flow_moon.fxgraph` | effects | 1 | 流動月著色器 | 自译(词表) |
| ✅ | `flow_nightfall_portal.fxgraph` | effects | 1 | 流動 nightf 全傳送門著色器 | 自译·含未译词元 |
| ✗版本 | `flow_sampleflowtexture2.fxgraph` | effects | 1 | 流動採樣流動紋理 2 著色器 | 自译(词表) |
| ✗版本 | `flow_scavenger_portal.fxgraph` | effects | 1 | 流動 scavenger 傳送門著色器 | 自译·含未译词元 |
| ✗经济 | `flowerctrls.fxgraph` | effects | 1 | 流動 er 控制著色器 | 自译·含未译词元 |
| ✗P0 | `flowingwater.fxgraph` | effects | 1 | 流動內 g 水著色器 | 自译·含未译词元 |
| ✅ | `flowingwater_texturebased.fxgraph` | environment | 1 | 流動內 g 水紋理基礎 d 著色器 | 自译·含未译词元 |
| ✅ | `flowmapmaterial.fxgraph` | effects | 1 | 流動貼圖材質著色器 | 自译(词表) |
| ✗版本 | `fogcard.fxgraph` | effects | 1 | 霧 card 著色器 | 自译·含未译词元 |
| ✗P0 | `foliate_ctrls.fxgraph` | effects | 1 | foliate 控制著色器 | 自译·含未译词元 |
| ✗版本 | `followpath_lifetime.fxgraph` | effects | 1 | fol 低 path 生命期著色器 | 自译·含未译词元 |
| ✗版本 | `forceaddablend.fxgraph` | effects | 1 | 力疊加 a 混合著色器 | 自译·含未译词元 |
| ✗版本 | `forceadditive.fxgraph` | effects | 1 | 力疊加著色器 | 自译(词表) |
| ✗版本 | `forcealpha.fxgraph` | effects | 1 | 力透明著色器 | 自译(词表) |
| ✗版本 | `forcealphablendnogi.fxgraph` | effects | 1 | 力透明混合不 gi 著色器 | 自译·含未译词元 |
| ✗版本 | `forcealphatest.fxgraph` | effects | 1 | 力透明測試著色器 | 自译(词表) |
| ✗版本 | `forcealphatestnogi.fxgraph` | effects | 1 | 力透明測試不 gi 著色器 | 自译·含未译词元 |
| ✗版本 | `forcealphatestshadowonly.fxgraph` | effects | 1 | 力透明測試陰影僅著色器 | 自译(词表) |
| ✗版本 | `forcealphatestwithshadow.fxgraph` | effects | 1 | 力透明測試帶陰影著色器 | 自译(词表) |
| ✗版本 | `forcealphatestwithshadowonly.fxgraph` | effects | 1 | 力透明測試帶陰影僅著色器 | 自译(词表) |
| ✗版本 | `forcebackgbuffersurfaces.fxgraph` | effects | 1 | 力後 g 增益 er 面 s 著色器 | 自译·含未译词元 |
| ✗版本 | `forcecorrectlighting.fxgraph` | effects | 1 | 力 cor 矩形光內 g 著色器 | 自译·含未译词元 |
| ✗版本 | `forcedownscaledaddablend.fxgraph` | effects | 1 | 力 down 縮放 d 疊加 a 混合著色器 | 自译·含未译词元 |
| ✗版本 | `forcedownscaledalphablend.fxgraph` | effects | 1 | 力 down 縮放 d 透明混合著色器 | 自译·含未译词元 |
| ✗P0 | `forceemissionpos.fxgraph` | effects | 1 | 力 emissionpos 著色器 | 自译·含未译词元 |
| ✗P0 | `forceemitonground.fxgraph` | effects | 2 | 力發射 on 地面著色器 | 自译·含未译词元 |
| ✗P0 | `forceemitonground_conditional.fxgraph` | effects | 1 | 力發射 on 地面條件 al 著色器 | 自译·含未译词元 |
| ✗P0 | `forceemitteronground.fxgraph` | effects | 1 | 力發射器 on 地面著色器 | 自译·含未译词元 |
| ✗版本 | `forceforegroundalphablend.fxgraph` | effects | 1 | 力 fore 地面透明混合著色器 | 自译·含未译词元 |
| ✗版本 | `forcegbuffersurfaces.fxgraph` | effects | 1 | 力 g 增益 er 面 s 著色器 | 自译·含未译词元 |
| ✗版本 | `forcelit.fxgraph` | effects | 1 | 力 lit 著色器 | 自译·含未译词元 |
| ✗版本 | `forcemultiply.fxgraph` | effects | 1 | 力相乘著色器 | 自译(词表) |
| ✗P0 | `forcenoconnectionpixel.fxgraph` | effects | 1 | 力不 connection 像素著色器 | 自译·含未译词元 |
| ✗版本 | `forcenozwritealphablend.fxgraph` | effects | 1 | 力不 zwri 鴨綠 pha 混合著色器 | 自译·含未译词元 |
| ✗版本 | `forceopaque.fxgraph` | effects | 1 | 力不透明著色器 | 自译(词表) |
| ✗版本 | `forceopaquenoshadow.fxgraph` | effects | 1 | 力不透明不陰影著色器 | 自译(词表) |
| ✗版本 | `forceopaqueshadowonly.fxgraph` | effects | 1 | 力不透明陰影僅著色器 | 自译(词表) |
| ✗版本 | `forcepremulalphablend.fxgraph` | effects | 1 | 力 premul 透明混合著色器 | 自译·含未译词元 |
| ✗版本 | `forceshadowonly.fxgraph` | effects | 1 | 力陰影僅著色器 | 自译(词表) |
| ✗版本 | `forcesubtractive.fxgraph` | effects | 1 | 力子 tractive 著色器 | 自译·含未译词元 |
| ✗版本 | `forshadowonly.fxgraph` | effects | 1 | for 陰影僅著色器 | 自译·含未译词元 |
| ✗版本 | `fractured_souls.fxgraph` | effects | 1 | fractu 紅靈魂 s 著色器 | 自译·含未译词元 |
| ✗P0 | `fractureddiscipletentacle.fxgraph` | effects | 1 | fractu 紅 discipletentacle 著色器 | 自译·含未译词元 |
| ✗P0 | `fragmentfade.fxgraph` | effects | 1 | fragment 淡出著色器 | 自译·含未译词元 |
| ✗版本 | `freezinghit.fxgraph` | effects | 1 | freez 內 g 擊中著色器 | 自译·含未译词元 |
| ✗版本 | `fresnel_albedo_multi.fxgraph` | effects | 1 | 菲涅爾反照率多重著色器 | 自译(词表) |
| ✗版本 | `fresnel_emissive_multi.fxgraph` | effects | 1 | 菲涅爾自發光多重著色器 | 自译(词表) |
| ✗版本 | `fresnel_from_albedo.fxgraph` | effects | 1 | 菲涅爾自反照率著色器 | 自译(词表) |
| ✗版本 | `fresnel_from_albedo2.fxgraph` | effects | 1 | 菲涅爾自反照率 2 著色器 | 自译(词表) |
| ✗版本 | `fresnel_spec_multi.fxgraph` | effects | 1 | 菲涅爾高光多重著色器 | 自译(词表) |
| ✗版本 | `fresneladdtex.fxgraph` | effects | 6 | 菲涅爾疊加紋理著色器 | 自译(词表) |
| ✗版本 | `fresneladdtex2.fxgraph` | effects | 1 | 菲涅爾疊加紋理 2 著色器 | 自译(词表) |
| ✗版本 | `fresneladdtex_fadein.fxgraph` | effects | 1 | 菲涅爾疊加紋理淡出內著色器 | 自译(词表) |
| ✗版本 | `fresneladdtex_fadeout.fxgraph` | effects | 1 | 菲涅爾疊加紋理淡出外著色器 | 自译(词表) |
| ✗版本 | `fresnelalpha_flash.fxgraph` | effects | 1 | 菲涅爾透明閃光著色器 | 自译(词表) |
| ✗版本 | `fresnelambient.fxgraph` | effects | 1 | 菲涅爾 ambient 著色器 | 自译·含未译词元 |
| ✗版本 | `fresnelcol_multi.fxgraph` | effects | 1 | 菲涅爾色多重著色器 | 自译(词表) |
| ✗版本 | `fresnelcolorboost.fxgraph` | effects | 1 | 菲涅爾色 boost 著色器 | 自译·含未译词元 |
| ✗版本 | `fresnelfade.fxgraph` | effects | 1 | 菲涅爾淡出著色器 | 自译(词表) |
| ✗版本 | `fresnelfade_byalpha.fxgraph` | effects | 1 | 菲涅爾淡出按透明著色器 | 自译(词表) |
| ✗版本 | `fresnelfadecenter.fxgraph` | effects | 1 | 菲涅爾淡出中心著色器 | 自译(词表) |
| ✗版本 | `fresnelfadecolour.fxgraph` | effects | 1 | 菲涅爾淡出色著色器 | 自译(词表) |
| ◐1/4 | `fresnelglow_flash.fxgraph` | effects | 4 | 菲涅爾發光閃光著色器 | 自译(词表) |
| ✗版本 | `fresnelglow_flash_by_alb.fxgraph` | effects | 1 | 菲涅爾發光閃光依 alb 著色器 | 自译·含未译词元 |
| ✗版本 | `fresnelglow_flash_bytimelinefloat.fxgraph` | effects | 1 | 菲涅爾發光閃光隨時間線浮點著色器 | 自译(词表) |
| ✗版本 | `fresnelglow_flashcontinous.fxgraph` | effects | 1 | 菲涅爾發光閃光 cont 內 ous 著色器 | 自译·含未译词元 |
| ✗版本 | `fresnelglow_flashtex.fxgraph` | effects | 2 | 菲涅爾發光閃光紋理著色器 | 自译(词表) |
| ✗版本 | `frog_body_mud.fxgraph` | effects | 1 | frogbody 泥地著色器 | 自译·含未译词元 |
| ✗版本 | `fromvertcolour_texinit.fxgraph` | effects | 1 | 自 vert 色紋理初始著色器 | 自译·含未译词元 |
| ✗版本 | `fromvertexcolouralphadata.fxgraph` | effects | 1 | 自頂點色透明數據著色器 | 自译(词表) |
| ✗P0 | `frostwall_conditions.fxgraph` | effects | 1 | 霜牆條件 s 著色器 | 自译·含未译词元 |
| ✗P0 | `frostwall_hitglow.fxgraph` | effects | 2 | 霜牆擊中發光著色器 | 自译(词表) |
| ✗P0/版本 | `frostwall_lengthparameters.fxgraph` | effects | 3 | 霜牆長度 parameters 著色器 | 自译·含未译词元 |
| ✗P0 | `frostwall_vtxid_growth.fxgraph` | effects | 1 | 霜牆頂點 id 生長著色器 | 自译·含未译词元 |
| ✗版本 | `frozen.fxgraph` | effects | 1 | frozen 著色器 | 自译·含未译词元 |
| ✗版本 | `frozen_crystalskin.fxgraph` | effects | 1 | frozen 冰晶 k 內著色器 | 自译·含未译词元 |
| ✗版本 | `frozen_fresnelglow_flash.fxgraph` | effects | 1 | frozen 菲涅爾發光閃光著色器 | 自译·含未译词元 |
| ✗版本 | `frustumedgeemitter.fxgraph` | effects | 1 | frustum 邊緣發射器著色器 | 自译·含未译词元 |
| ✗版本 | `frustumemitter.fxgraph` | effects | 1 | frustum 發射器著色器 | 自译·含未译词元 |
| ✗版本 | `fungal_growth.fxgraph` | effects | 1 | fungal 生長著色器 | 自译·含未译词元 |
| ✗版本 | `fungal_growth_01.fxgraph` | effects | 1 | fungal 生長 01 著色器 | 自译·含未译词元 |
| ✅ | `fungal_growth_alpha.fxgraph` | effects | 1 | fungal 生長透明著色器 | 自译·含未译词元 |
| ✗版本 | `fungalscroll.fxgraph` | effects | 1 | fungal 捲動著色器 | 自译·含未译词元 |
| ✗版本 | `fungusfade.fxgraph` | environment | 1 | 菌類淡出著色器 | 既有对照 |
| ✗版本 | `fungusprojection.fxgraph` | environment | 1 | 菌類投影著色器 | 既有对照 |
| ✗版本 | `fungusworld.fxgraph` | environment | 1 | 菌類世界著色器 | 既有对照 |
| ✗版本 | `furfirstpass.fxgraph` | effects | 1 | fur 首遍著色器 | 自译·含未译词元 |
| ✗版本 | `fursecondpass.fxgraph` | effects | 1 | fur 第二遍著色器 | 自译·含未译词元 |
| ✗版本 | `furv2.fxgraph` | effects | 1 | furv2 著色器 | 自译·含未译词元 |
| ✗版本 | `furv3.fxgraph` | effects | 1 | furv3 著色器 | 自译·含未译词元 |
| ✗版本 | `fx_conewave.fxgraph` | effects | 1 | 特效錐波著色器 | 自译(词表) |
| ✗版本 | `fx_cyl_ctrls.fxgraph` | effects | 1 | 特效 cyl 控制著色器 | 自译·含未译词元 |
| ✅ | `fx_glowalpha_divergence_enfx.fxgraph` | effects | 1 | 特效發光透明 divergenceen 特效著色器 | 自译·含未译词元 |
| ✗版本 | `fx_impact_ctrls.fxgraph` | effects | 1 | 特效 impact 控制著色器 | 自译·含未译词元 |
| ✗版本 | `fx_ring_ctrls.fxgraph` | effects | 1 | 特效環控制著色器 | 自译(词表) |
| ✗P0 | `fx_subuv_divergence_enfx.fxgraph` | effects | 1 | 特效子 UVdivergenceen 特效著色器 | 自译·含未译词元 |
| ✗P0 | `fx_timer_ctrl.fxgraph` | effects | 2 | 特效時間 r 控制著色器 | 自译·含未译词元 |
| ✗版本 | `fx_torus_ctrls.fxgraph` | effects | 1 | 特效至 rus 控制著色器 | 自译·含未译词元 |
| ✅ | `fx_vignette.fxgraph` | effects | 1 | 特效 vignette 著色器 | 自译·含未译词元 |
| ✗版本 | `fx_windroad_ctrls.fxgraph` | effects | 1 | 特效風 road 控制著色器 | 自译·含未译词元 |
| ✗版本 | `fx_windroad_grd_ctrls.fxgraph` | effects | 1 | 特效風 road 地面控制著色器 | 自译·含未译词元 |
| ✗版本 | `fx_zana_rune_bg.fxgraph` | effects | 1 | 特效 zana 符文 bg 著色器 | 自译·含未译词元 |
| ✗版本 | `fx_zana_rune_fg.fxgraph` | effects | 1 | 特效 zana 符文 fg 著色器 | 自译·含未译词元 |
| ✗版本 | `fx_zana_symbols.fxgraph` | effects | 1 | 特效 zanasymbols 著色器 | 自译·含未译词元 |
| ✗P0 | `fxlit_init.fxgraph` | effects | 1 | 特效 lit 初始著色器 | 自译·含未译词元 |
| ✗版本 | `gameplayconeemitter.fxgraph` | effects | 1 | gameplay 錐發射器著色器 | 自译·含未译词元 |
| ✅ | `gem_timelineglowctrl.fxgraph` | effects | 1 | 寶石時間軸發光控制著色器 | 自译(词表) |
| ✗版本 | `gems_multi.fxgraph` | effects | 1 | 寶石 s 多重著色器 | 自译·含未译词元 |
| ✗版本 | `gems_multi_off.fxgraph` | effects | 1 | 寶石 s 多重 off 著色器 | 自译·含未译词元 |
| ✗P0 | `geometryanglemesh.fxgraph` | effects | 1 | geometryangle 網格著色器 | 自译·含未译词元 |
| ✗版本 | `ghost_mastergraph.fxgraph` | effects | 1 | 幽靈主控圖著色器 | 自译(词表) |
| ✅ | `ghostflamemask.fxgraph` | effects | 1 | 幽靈火焰遮罩著色器 | 自译(词表) |
| ✗版本 | `ghostly.fxgraph` | effects | 1 | 幽靈 ly 著色器 | 自译·含未译词元 |
| ✗P0 | `ghostspectre_pxl.fxgraph` | effects | 1 | 幽靈高光 tre 像素著色器 | 自译·含未译词元 |
| ✗P0 | `ghostspectre_vtx.fxgraph` | effects | 1 | 幽靈高光 tre 頂點著色器 | 自译·含未译词元 |
| ✗版本 | `gibs_bloodtypes.fxgraph` | effects | 1 | gibs 血液 types 著色器 | 自译·含未译词元 |
| ◐1/2 | `glass_cube3.fxgraph` | effects | 2 | 玻璃立方 3 著色器 | 自译(词表) |
| ✗版本 | `glass_cube3_prtcl.fxgraph` | effects | 1 | 玻璃立方 3 prtcl 著色器 | 自译·含未译词元 |
| ✗P0 | `glass_wobble.fxgraph` | effects | 1 | 玻璃 wobble 著色器 | 自译·含未译词元 |
| ✗版本 | `glint.fxgraph` | effects | 1 | gl 內 t 著色器 | 自译·含未译词元 |
| ✗版本 | `global_ilumination_multi.fxgraph` | effects | 1 | globalilu 最小 ation 多重著色器 | 自译·含未译词元 |
| ✗版本 | `globallit_surface.fxgraph` | effects | 1 | glob 全 it 面著色器 | 自译·含未译词元 |
| ✗版本 | `gloss_radialmulti.fxgraph` | effects | 1 | 光澤輻射多重著色器 | 自译(词表) |
| ✗版本 | `glossinessmultinotex.fxgraph` | effects | 1 | 光澤內 ess 多重不紋理著色器 | 自译·含未译词元 |
| ✗版本 | `glossinessmultitex.fxgraph` | effects | 1 | 光澤內 ess 多重紋理著色器 | 自译·含未译词元 |
| ✗版本 | `glossinesstex.fxgraph` | effects | 1 | 光澤內 ess 紋理著色器 | 自译·含未译词元 |
| ✗版本 | `glossyspecular.fxgraph` | effects | 1 | 光澤 y 高光著色器 | 自译·含未译词元 |
| ✗版本 | `glossyspecularnotex.fxgraph` | effects | 1 | 光澤 y 高光不紋理著色器 | 自译·含未译词元 |
| ✗版本 | `glow.fxgraph` | effects | 3 | 發光著色器 | 自译(词表) |
| ✗版本 | `glow_addtex.fxgraph` | effects | 1 | 發光疊加紋理著色器 | 自译(词表) |
| ✗版本 | `glow_boost_dynamic.fxgraph` | effects | 1 | 發光 boost 動態著色器 | 自译·含未译词元 |
| ✗版本 | `glow_by_on_hit_tracking.fxgraph` | effects | 1 | 發光依 on 擊中 track 內 g 著色器 | 自译·含未译词元 |
| ✗版本 | `glow_clockwork_dynamic.fxgraph` | effects | 1 | 發光 c 鎖定 work 動態著色器 | 自译·含未译词元 |
| ✗版本 | `glow_dynamic.fxgraph` | effects | 1 | 發光動態著色器 | 自译(词表) |
| ✗版本 | `glow_project.fxgraph` | effects | 1 | 發光投射著色器 | 自译(词表) |
| ✗版本 | `glow_scroll.fxgraph` | effects | 1 | 發光捲動著色器 | 自译(词表) |
| ✗P0 | `glow_skin.fxgraph` | effects | 1 | 發光皮膚著色器 | 自译(词表) |
| ✗版本 | `glow_sphere.fxgraph` | effects | 1 | 發光球體著色器 | 自译(词表) |
| ✗P0 | `glow_sphere_1pt_tex_byanim.fxgraph` | effects | 1 | 發光球體 1 點紋理依 anim 著色器 | 自译·含未译词元 |
| ✗P0 | `glow_sphere_1pt_texfinal.fxgraph` | effects | 1 | 發光球體 1 點最終紋理著色器 | 自译(词表) |
| ✗P0/版本 | `glow_sphere_1pt_texfinal_byanim.fxgraph` | effects | 2 | 發光球體 1 點最終紋理依 anim 著色器 | 自译·含未译词元 |
| ✗P0 | `glow_sphere_2pt_tex_byanim.fxgraph` | effects | 1 | 發光球體 2 點紋理依 anim 著色器 | 自译·含未译词元 |
| ✗P0 | `glow_sphere_2pt_texfinal.fxgraph` | effects | 1 | 發光球體 2 點最終紋理著色器 | 自译(词表) |
| ✗P0 | `glow_sphere_2pt_texfinal_byanim.fxgraph` | effects | 1 | 發光球體 2 點最終紋理依 anim 著色器 | 自译·含未译词元 |
| ✗版本 | `glow_sphere_texturingfinal.fxgraph` | effects | 2 | 發光球體紋理最終著色器 | 自译(词表) |
| ✗版本 | `glow_sss_add_pulse.fxgraph` | effects | 2 | 發光 SSS 疊加脈衝著色器 | 自译(词表) |
| ✗版本 | `glowadd.fxgraph` | effects | 2 | 發光疊加著色器 | 自译(词表) |
| ✗经济 | `glowadd_prelight.fxgraph` | effects | 1 | 發光疊加前置光照著色器 | 自译(词表) |
| ✗版本 | `glowadd_uv_prelight.fxgraph` | effects | 1 | 發光疊加 UV 前置光照著色器 | 自译(词表) |
| ✗版本 | `glowalpha.fxgraph` | effects | 4 | 發光透明著色器 | 自译(词表) |
| ✗版本 | `glowalpha2.fxgraph` | effects | 1 | 發光透明 2 著色器 | 自译(词表) |
| ✗版本 | `glowalpha_albedo.fxgraph` | effects | 1 | 發光透明反照率著色器 | 自译(词表) |
| ✗版本 | `glowalpha_fadebytime.fxgraph` | effects | 1 | 發光透明隨時間淡出著色器 | 自译(词表) |
| ✗版本 | `glowalpha_fadebyvertalpha.fxgraph` | effects | 1 | 發光透明淡出依 vert 透明著色器 | 自译·含未译词元 |
| ✗版本 | `glowalpha_sss.fxgraph` | effects | 1 | 發光透明 SSS 著色器 | 自译(词表) |
| ✗版本 | `glowalpha_sss_mask.fxgraph` | effects | 1 | 發光透明 SSS 遮罩著色器 | 自译(词表) |
| ✗版本 | `glowalphamasked.fxgraph` | effects | 1 | 發光透明遮罩著色器 | 自译(词表) |
| ✗版本 | `glowalphatex.fxgraph` | effects | 1 | 發光透明紋理著色器 | 自译(词表) |
| ✗版本 | `glowandscroll.fxgraph` | effects | 1 | 發光與捲動著色器 | 自译(词表) |
| ✗版本 | `glowburst.fxgraph` | effects | 1 | 發光 burst 著色器 | 自译·含未译词元 |
| ✗版本 | `glowcenter.fxgraph` | effects | 2 | 發光中心著色器 | 自译(词表) |
| ✗版本 | `glowedge.fxgraph` | effects | 2 | 發光邊緣著色器 | 自译(词表) |
| ✗版本 | `glowedge_albedo.fxgraph` | effects | 1 | 發光邊緣反照率著色器 | 自译(词表) |
| ✗P0 | `glowedge_albedo_projective_scrollmuddle.fxgraph` | effects | 1 | 發光邊緣反照率投射 ive 捲動泥地 dle 著色器 | 自译·含未译词元 |
| ✗版本 | `glowedge_alphaaccurate.fxgraph` | effects | 1 | 發光邊緣透明 accurate 著色器 | 自译·含未译词元 |
| ✗版本 | `glowedge_alphamult.fxgraph` | effects | 1 | 發光邊緣透明相乘著色器 | 自译(词表) |
| ✗版本 | `glowedge_fadein.fxgraph` | effects | 1 | 發光邊緣淡出內著色器 | 自译(词表) |
| ✗版本 | `glowedge_fadeout.fxgraph` | effects | 1 | 發光邊緣淡出外著色器 | 自译(词表) |
| ✗版本 | `glowedge_flicker.fxgraph` | effects | 1 | 發光邊緣 flicker 著色器 | 自译·含未译词元 |
| ✗版本 | `glowedge_objboundingbox_prelight.fxgraph` | effects | 1 | 發光邊緣 objbound 內 g 盒前置光照著色器 | 自译·含未译词元 |
| ✗经济 | `glowedge_scroll.fxgraph` | effects | 1 | 發光邊緣捲動著色器 | 自译(词表) |
| ✗经济 | `glowedge_scroll_bodyarmstats.fxgraph` | effects | 1 | 發光邊緣捲動 bodyarmstats 著色器 | 自译·含未译词元 |
| ✗版本 | `glowedgebytime.fxgraph` | effects | 1 | 發光邊緣隨時間著色器 | 自译(词表) |
| ✗版本 | `glowedgevertexalpha.fxgraph` | effects | 1 | 發光邊緣頂點透明著色器 | 自译(词表) |
| ✗版本 | `glowflash.fxgraph` | effects | 1 | 發光閃光著色器 | 自译(词表) |
| ✗版本 | `glowmaskrgb.fxgraph` | effects | 1 | 發光遮罩 RGB 著色器 | 自译(词表) |
| ✗版本 | `glowpack_add.fxgraph` | effects | 1 | 發光 pack 疊加著色器 | 自译·含未译词元 |
| ✗版本 | `glowpass.fxgraph` | effects | 1 | 發光遍著色器 | 自译(词表) |
| ✗版本 | `glowpush.fxgraph` | effects | 1 | 發光 push 著色器 | 自译·含未译词元 |
| ✅ | `glowrageshift.fxgraph` | effects | 1 | 發光 rageshift 著色器 | 自译·含未译词元 |
| ✗版本 | `glowswipe.fxgraph` | effects | 1 | 發光 swipe 著色器 | 自译·含未译词元 |
| ✅ | `gob_acidpools.fxgraph` | environment | 1 | gob 酸 pools 著色器 | 自译·含未译词元 |
| ✗版本 | `gob_cliffpainting.fxgraph` | environment | 1 | gobcliffpa 內 t 內 g 著色器 | 自译·含未译词元 |
| ✗版本 | `gob_sulphurbuildup.fxgraph` | environment | 1 | gobsulphurbuildup 著色器 | 自译·含未译词元 |
| ✗P0 | `goblinfade.fxgraph` | effects | 2 | gobl 內淡出著色器 | 自译·含未译词元 |
| ✗P0 | `goddessfade.fxgraph` | effects | 1 | goddess 淡出著色器 | 自译·含未译词元 |
| ✗P0 | `godlyoutlines.fxgraph` | effects | 1 | godly 外線著色器 | 自译·含未译词元 |
| ✗P0 | `godlywisps.fxgraph` | effects | 1 | godly 飄絲著色器 | 自译·含未译词元 |
| ✗版本 | `gold.fxgraph` | effects | 1 | 金著色器 | 自译(词表) |
| ✗版本 | `goldified.fxgraph` | effects | 2 | 金 ified 著色器 | 自译·含未译词元 |
| ✗版本 | `goldify.fxgraph` | effects | 1 | 金 ify 著色器 | 自译·含未译词元 |
| ✗版本 | `goldsheen.fxgraph` | effects | 1 | 金 sheen 著色器 | 自译·含未译词元 |
| ✗版本 | `goldwhiteportalcn.fxgraph` | effects | 1 | 金白傳送門 cn 著色器 | 自译·含未译词元 |
| ✗版本 | `gradient_maskheightcolourblend.fxgraph` | environment | 1 | 漸層遮罩高度色混合著色器 | 自译(词表) |
| ✗版本 | `grain_smoke.fxgraph` | effects | 1 | g 降雨煙著色器 | 自译·含未译词元 |
| ✗P0 | `graph_blood.fxgraph` | effects | 1 | 圖血液著色器 | 自译(词表) |
| ✅ | `graph_blood_mask.fxgraph` | effects | 1 | 圖血液遮罩著色器 | 自译(词表) |
| ✗版本 | `graph_ooze.fxgraph` | effects | 1 | 圖 ooze 著色器 | 自译·含未译词元 |
| ✗经济 | `grassmeshworld.fxgraph` | environment | 1 | 草皮網格世界著色器 | 既有对照 |
| ✗经济 | `grassworld.fxgraph` | environment | 1 | 草地世界著色器 | 既有对照 |
| ✗版本 | `gravewallerosion01.fxgraph` | environment | 1 | 墓牆侵蝕著色器一 | 既有对照 |
| ✗版本 | `gravewallerosion02.fxgraph` | environment | 1 | 墓牆侵蝕著色器二 | 既有对照 |
| ✗版本 | `gravity.fxgraph` | effects | 2 | gravity 著色器 | 自译·含未译词元 |
| ✗版本 | `gravitymultiplier.fxgraph` | effects | 1 | gravity 多重 plier 著色器 | 自译·含未译词元 |
| ✗P0 | `gravitymultiplier_overgroup.fxgraph` | effects | 1 | gravity 多重 plier 上方群組著色器 | 自译·含未译词元 |
| ✗版本 | `grayscale.fxgraph` | effects | 1 | 灰縮放著色器 | 自译(词表) |
| ✗版本 | `grayscale_byalpha.fxgraph` | effects | 1 | 灰縮放按透明著色器 | 自译(词表) |
| ✅ | `grayscalepostprocessing.fxgraph` | effects | 1 | 灰縮放 postprocess 內 g 著色器 | 自译·含未译词元 |
| ✗版本 | `grd_block.fxgraph` | effects | 1 | 地面 b 鎖定著色器 | 自译·含未译词元 |
| ✗版本 | `grd_cone_scratch.fxgraph` | effects | 1 | 地面錐 scratch 著色器 | 自译·含未译词元 |
| ✗版本 | `grd_crack.fxgraph` | effects | 2 | 地面裂紋著色器 | 自译(词表) |
| ✗版本 | `grd_droplets.fxgraph` | effects | 1 | 地面 droplets 著色器 | 自译·含未译词元 |
| ✗版本 | `grd_plexusc.fxgraph` | effects | 1 | 地面 plexusc 著色器 | 自译·含未译词元 |
| ✗版本 | `grd_portal_fade.fxgraph` | effects | 1 | 地面傳送門淡出著色器 | 自译(词表) |
| ✗经济 | `grdao_toalbedo.fxgraph` | effects | 1 | 地面環境光遮蔽至反照率著色器 | 自译(词表) |
| ✅ | `grdembers.fxgraph` | effects | 1 | 地面餘燼著色器 | 自译(词表) |
| ✗版本 | `grdfade.fxgraph` | effects | 1 | 地面淡出著色器 | 自译(词表) |
| ✗版本 | `grdzone_chilled.fxgraph` | effects | 1 | 地面區域冰緩著色器 | 自译(词表) |
| ✗P0 | `grdzone_chilled_obsidian.fxgraph` | effects | 1 | 地面區域冰緩 obsidian 著色器 | 自译·含未译词元 |
| ✗版本 | `grdzone_conversionmask.fxgraph` | effects | 1 | 地面區域 conversion 遮罩著色器 | 自译·含未译词元 |
| ✗P0 | `grdzone_conversionmask_tochannel.fxgraph` | effects | 1 | 地面區域 conversion 遮罩寫入通道著色器 | 自译·含未译词元 |
| ✅ | `grdzone_conversionvalue_tochannel.fxgraph` | effects | 1 | 地面區域 conversion 值寫入通道著色器 | 自译·含未译词元 |
| ✗P0 | `grdzone_conversionvalue_toscale.fxgraph` | effects | 1 | 地面區域 conversion 值至縮放著色器 | 自译·含未译词元 |
| ✗版本 | `grdzone_emitter.fxgraph` | effects | 1 | 地面區域發射器著色器 | 自译(词表) |
| ✗P0 | `grdzone_fire.fxgraph` | effects | 2 | 地面區域火焰著色器 | 自译(词表) |
| ✗版本 | `grdzone_hidebehavior.fxgraph` | effects | 1 | 地面區域隱藏 behavior 著色器 | 自译·含未译词元 |
| ✗P0 | `grdzone_holy.fxgraph` | effects | 1 | 地面區域 holy 著色器 | 自译·含未译词元 |
| ✗P0 | `grdzone_jagged.fxgraph` | effects | 1 | 地面區域 jagged 著色器 | 自译·含未译词元 |
| ✗P0 | `grdzone_mask.fxgraph` | effects | 1 | 地面區域遮罩著色器 | 自译(词表) |
| ✗P0 | `grdzone_scale.fxgraph` | effects | 1 | 地面區域縮放著色器 | 自译(词表) |
| ✗P0 | `grdzone_shock.fxgraph` | effects | 2 | 地面區域 shock 著色器 | 自译·含未译词元 |
| ✗P0 | `grdzone_transitionemitter.fxgraph` | effects | 1 | 地面區域過渡發射器著色器 | 自译(词表) |
| ✗P0 | `grdzonectrls_tochannel.fxgraph` | effects | 1 | 地面區域控制寫入通道著色器 | 自译(词表) |
| ✅ | `grdzonefade_tochannel.fxgraph` | effects | 1 | 地面區域淡出寫入通道著色器 | 自译(词表) |
| ✗P0 | `grdzonefade_toscale.fxgraph` | effects | 1 | 地面區域淡出至縮放著色器 | 自译(词表) |
| ✗版本 | `grenade_heatfade.fxgraph` | effects | 1 | grenadeheat 淡出著色器 | 自译·含未译词元 |
| ✗版本 | `ground_blocking.fxgraph` | effects | 2 | 地面 b 鎖定內 g 著色器 | 自译·含未译词元 |
| ✗P0 | `ground_ctrls.fxgraph` | effects | 1 | 地面控制著色器 | 自译(词表) |
| ✗P0 | `ground_ctrls_abyssal.fxgraph` | effects | 1 | 地面控制深淵 al 著色器 | 自译·含未译词元 |
| ✗P0 | `ground_ctrls_divine.fxgraph` | effects | 1 | 地面控制神聖著色器 | 自译(词表) |
| ✗版本 | `ground_tbn.fxgraph` | effects | 1 | 地面 tbn 著色器 | 自译·含未译词元 |
| ✗P0 | `groundblender.fxgraph` | effects | 2 | 地面混合 er 著色器 | 自译·含未译词元 |
| ✗P0 | `groundbreak_direction.fxgraph` | effects | 2 | 地面碎裂方向著色器 | 自译(词表) |
| ✗P0 | `groundbreak_direction_trail.fxgraph` | effects | 1 | 地面碎裂方向軌跡著色器 | 自译(词表) |
| ✗P0 | `groundbreak_radial.fxgraph` | effects | 4 | 地面碎裂輻射著色器 | 自译(词表) |
| ✗P0 | `groundbreak_radial_reduced.fxgraph` | effects | 1 | 地面碎裂輻射紅 uced 著色器 | 自译·含未译词元 |
| ✗P0 | `groundbreak_timelinefloats.fxgraph` | effects | 1 | 地面碎裂時間軸浮點 s 著色器 | 自译·含未译词元 |
| ✗版本 | `groundbrightnessmultiply.fxgraph` | effects | 1 | 地面明亮 ness 相乘著色器 | 自译·含未译词元 |
| ✗P0 | `groundcollisiondetection.fxgraph` | effects | 1 | 地面色 lisiondetection 著色器 | 自译·含未译词元 |
| ✗版本 | `groundenergy.fxgraph` | effects | 1 | 地面 energy 著色器 | 自译·含未译词元 |
| ✅ | `groundpuddles.fxgraph` | environment | 1 | 地面 puddles 著色器 | 自译·含未译词元 |
| ✗P0 | `groundraise_direction.fxgraph` | effects | 3 | 地面 raise 方向著色器 | 自译·含未译词元 |
| ✗P0 | `groundraise_radial.fxgraph` | effects | 1 | 地面 raise 輻射著色器 | 自译·含未译词元 |
| ✗P0 | `groundrend.fxgraph` | effects | 1 | 地面 r 結束著色器 | 自译·含未译词元 |
| ✗版本 | `groundscroll_uvs.fxgraph` | effects | 1 | 地面捲動 UV 著色器 | 自译(词表) |
| ✗版本/P0 | `groundtexture.fxgraph` | effects | 3 | 地面紋理著色器 | 自译(词表) |
| ✗P0 | `groundtexture_onmeshparticles.fxgraph` | effects | 1 | 地面紋理 on 網格粒子著色器 | 自译·含未译词元 |
| ✗P0 | `groundthreshold.fxgraph` | effects | 1 | 地面 threshold 著色器 | 自译·含未译词元 |
| ✗版本 | `groupseed.fxgraph` | effects | 1 | 群組種子著色器 | 自译(词表) |
| ✗P0 | `groupsoftlock.fxgraph` | effects | 1 | 群組柔和鎖定著色器 | 自译(词表) |
| ✗P0 | `groupvines.fxgraph` | effects | 1 | 群組 v 內 es 著色器 | 自译·含未译词元 |
| ✗P0 | `guidingfogflat.fxgraph` | effects | 1 | guid 內 g 霧 flat 著色器 | 自译·含未译词元 |
| ✗P0 | `guidingfogflatrelative.fxgraph` | effects | 1 | guid 內 g 霧 flatrelative 著色器 | 自译·含未译词元 |
| ✗P0 | `guidingfogheightmap.fxgraph` | effects | 1 | guid 內 g 霧高度貼圖著色器 | 自译·含未译词元 |
| ✗版本 | `hair.fxgraph` | effects | 1 | hair 著色器 | 自译·含未译词元 |
| ✗P2 | `hair_skinmesh_mask.fxgraph` | effects | 1 | hair 皮膚網格遮罩著色器 | 自译·含未译词元 |
| ✗版本 | `halfhalf_glow.fxgraph` | effects | 1 | 半半發光著色器 | 自译(词表) |
| ✗版本 | `halofire.fxgraph` | effects | 1 | halo 火焰著色器 | 自译·含未译词元 |
| ✅ | `hammerhead_emissivemult.fxgraph` | effects | 1 | hammerhead 自發光相乘著色器 | 自译·含未译词元 |
| ✗P0 | `hammershatteredcustommaterial.fxgraph` | effects | 2 | hammer 碎裂 ed 自訂材質著色器 | 自译·含未译词元 |
| ✗版本 | `handglow.fxgraph` | effects | 2 | h 與發光著色器 | 自译·含未译词元 |
| ✗P0 | `handglow_tlf.fxgraph` | effects | 1 | h 與發光軌跡生命著色器 | 自译·含未译词元 |
| ✗版本 | `handsmaster.fxgraph` | effects | 1 | h 與 s 主控著色器 | 自译·含未译词元 |
| ✗版本 | `handspheremask_localposition.fxgraph` | effects | 1 | h 與球體遮罩局部位置著色器 | 自译·含未译词元 |
| ✗版本 | `harvestchairfade.fxgraph` | effects | 1 | harvestchair 淡出著色器 | 自译·含未译词元 |
| ✗版本 | `hdr.fxgraph` | effects | 1 | HDR 著色器 | 自译(词表) |
| ✗版本 | `headvolume.fxgraph` | effects | 1 | headvolume 著色器 | 自译·含未译词元 |
| ✗P0 | `heartbeat_death.fxgraph` | effects | 1 | heartbeatdeath 著色器 | 自译·含未译词元 |
| ✗P0 | `heartpulseglow.fxgraph` | effects | 1 | heart 脈衝發光著色器 | 自译·含未译词元 |
| ✗P0 | `heatemissionctrl.fxgraph` | effects | 1 | heatemission 控制著色器 | 自译·含未译词元 |
| ✅ | `heightaffected.fxgraph` | effects | 1 | 高度 affected 著色器 | 自译·含未译词元 |
| ✅ | `heightcontactfade.fxgraph` | effects | 1 | 高度接觸淡出著色器 | 自译(词表) |
| ✗版本 | `heightdarkengradient.fxgraph` | environment | 1 | 高度變暗漸層著色器 | 既有对照 |
| ✗版本 | `heightfade.fxgraph` | effects | 2 | 高度淡出著色器 | 自译(词表) |
| ✗版本 | `heightfade2.fxgraph` | effects | 1 | 高度淡出 2 著色器 | 自译(词表) |
| ✗版本 | `heightfade_bytime_texint.fxgraph` | effects | 2 | 高度淡出隨時間紋理內 t 著色器 | 自译·含未译词元 |
| ◐1/2 | `heightfade_emissive.fxgraph` | effects | 2 | 高度淡出自發光著色器 | 自译(词表) |
| ✗版本 | `heightfade_emissive_bytime.fxgraph` | effects | 1 | 高度淡出自發光隨時間著色器 | 自译(词表) |
| ✗版本 | `heightfadeglow.fxgraph` | effects | 1 | 高度淡出發光著色器 | 自译(词表) |
| ✗版本 | `heightfadeobjboundingbox_prelight.fxgraph` | effects | 2 | 高度淡出 objbound 內 g 盒前置光照著色器 | 自译·含未译词元 |
| ✗版本 | `heightfadews.fxgraph` | effects | 1 | 高度淡出 ws 著色器 | 自译·含未译词元 |
| ✗版本 | `heightfadews2.fxgraph` | effects | 2 | 高度淡出 ws2 著色器 | 自译·含未译词元 |
| ✗版本 | `heightgradient_albedoglossmult.fxgraph` | environment | 1 | 高度漸層光澤相乘著色器 | 既有对照 |
| ✗版本 | `heightgradientalphaws.fxgraph` | environment | 1 | 高度漸層透明著色器 | 既有对照 |
| ✗P0 | `heightgradientdarkenls.fxgraph` | environment | 1 | 高度漸層變暗著色器 | 既有对照 |
| ✗版本 | `heightgradientdarkenws.fxgraph` | environment | 1 | 高度漸層變暗著色器 | 既有对照 |
| ✗版本 | `heightgraph.fxgraph` | effects | 1 | 高度圖著色器 | 自译(词表) |
| ✗版本 | `heightmapproject.fxgraph` | effects | 1 | 高度貼圖投射著色器 | 自译(词表) |
| ✗P0 | `heightterrainproject.fxgraph` | effects | 1 | 高度 ter 降雨投射著色器 | 自译·含未译词元 |
| ✗P0 | `heightterrainproject_keepoffset.fxgraph` | effects | 1 | 高度 ter 降雨投射 keep 偏移著色器 | 自译·含未译词元 |
| ✗版本 | `heightterrainproject_ongrdcollision.fxgraph` | effects | 1 | 高度 ter 降雨投射 on 地面色 lision 著色器 | 自译·含未译词元 |
| ✗版本 | `heightterrainproject_retainmesh.fxgraph` | effects | 1 | 高度 ter 降雨投射 reta 內網格著色器 | 自译·含未译词元 |
| ✗版本 | `heightterrainproject_wtcalc.fxgraph` | effects | 1 | 高度 ter 降雨投射 wt 計算著色器 | 自译·含未译词元 |
| ✗版本 | `heighttest.fxgraph` | effects | 1 | 高度測試著色器 | 自译(词表) |
| ✗版本 | `helmet_glowadd.fxgraph` | effects | 1 | helmet 發光疊加著色器 | 自译·含未译词元 |
| ✗P0 | `hideeffects.fxgraph` | effects | 1 | 隱藏 effects 著色器 | 自译·含未译词元 |
| ✗版本 | `hidelantern.fxgraph` | effects | 1 | 隱藏 lantern 著色器 | 自译·含未译词元 |
| ✗版本 | `hideme.fxgraph` | effects | 1 | 隱藏 me 著色器 | 自译·含未译词元 |
| ✗P0 | `hideoutgoldenglow.fxgraph` | effects | 1 | 隱藏外金 en 發光著色器 | 自译·含未译词元 |
| ✗P0 | `hidesword.fxgraph` | effects | 1 | 隱藏 sword 著色器 | 自译·含未译词元 |
| ✅ | `hidesword_tochannel.fxgraph` | effects | 1 | 隱藏 sword 寫入通道著色器 | 自译·含未译词元 |
| ✗P0 | `hidetotem.fxgraph` | effects | 1 | 隱藏圖騰著色器 | 自译(词表) |
| ✗版本 | `highlightedges.fxgraph` | effects | 2 | 高光邊緣著色器 | 自译(词表) |
| ✗版本 | `highlightedgescolor.fxgraph` | effects | 1 | 高光邊緣色著色器 | 自译(词表) |
| ✗版本 | `highlightedgestd.fxgraph` | effects | 1 | 高光邊緣 td 著色器 | 自译·含未译词元 |
| ✗版本 | `highlightedgestwocolors.fxgraph` | effects | 1 | 高光邊緣雙色 s 著色器 | 自译·含未译词元 |
| ✗版本 | `hit_skin.fxgraph` | effects | 1 | 擊中皮膚著色器 | 自译(词表) |
| ✗P2 | `hitfx_blood.fxgraph` | effects | 1 | 擊中特效血液著色器 | 自译(词表) |
| ✗版本 | `hitfx_blood_env.fxgraph` | effects | 1 | 擊中特效血液環境著色器 | 自译(词表) |
| ✗版本 | `hitfx_blood_envdry.fxgraph` | effects | 1 | 擊中特效血液環境 dry 著色器 | 自译·含未译词元 |
| ✗版本 | `hitfx_blood_gushing.fxgraph` | effects | 1 | 擊中特效血液 gush 內 g 著色器 | 自译·含未译词元 |
| ✗版本 | `hitfx_blood_state.fxgraph` | effects | 1 | 擊中特效血液 state 著色器 | 自译·含未译词元 |
| ✗版本 | `hitfx_ectoplasm.fxgraph` | effects | 1 | 擊中特效 ec 頂 lasm 著色器 | 自译·含未译词元 |
| ✗P0 | `hitfx_emitter.fxgraph` | effects | 1 | 擊中特效發射器著色器 | 自译(词表) |
| ✗版本 | `hitfx_lava.fxgraph` | effects | 1 | 擊中特效熔岩著色器 | 自译(词表) |
| ✗版本 | `hitfx_mud.fxgraph` | effects | 1 | 擊中特效泥地著色器 | 自译(词表) |
| ✗版本 | `hitfx_oil.fxgraph` | effects | 1 | 擊中特效油著色器 | 自译(词表) |
| ✗版本 | `hitfx_pus.fxgraph` | effects | 1 | 擊中特效 pus 著色器 | 自译·含未译词元 |
| ✗P2 | `hitfx_verisium.fxgraph` | effects | 1 | 擊中特效 verisium 著色器 | 自译·含未译词元 |
| ✗版本 | `hitfx_water.fxgraph` | effects | 1 | 擊中特效水著色器 | 自译(词表) |
| ✗P0 | `hitglow.fxgraph` | effects | 1 | 擊中發光著色器 | 自译(词表) |
| ✗版本 | `hod_crystaldepth.fxgraph` | environment | 1 | hod 晶體深度著色器 | 自译·含未译词元 |
| ✗版本 | `hologram_precolor.fxgraph` | effects | 1 | hologrampre 色著色器 | 自译·含未译词元 |
| ✗版本 | `holy_dissolve.fxgraph` | effects | 1 | holy 消散著色器 | 自译·含未译词元 |
| ✗版本 | `holy_skin.fxgraph` | effects | 1 | holy 皮膚著色器 | 自译·含未译词元 |
| ✗版本 | `holy_skin_death.fxgraph` | effects | 1 | holy 皮膚 death 著色器 | 自译·含未译词元 |
| ✗版本 | `holy_skin_fade.fxgraph` | effects | 1 | holy 皮膚淡出著色器 | 自译·含未译词元 |
| ✗版本 | `hourglass_timer.fxgraph` | effects | 1 | hour 玻璃時間 r 著色器 | 自译·含未译词元 |
| ✗版本 | `hueshift.fxgraph` | effects | 1 | 色調偏移著色器 | 自译(词表) |
| ✗版本 | `hueshift_master.fxgraph` | effects | 1 | 色調偏移主控著色器 | 自译(词表) |
| ✗版本 | `hueshift_master_tex.fxgraph` | effects | 1 | 色調偏移主控紋理著色器 | 自译(词表) |
| ✗版本 | `hueshift_radial.fxgraph` | effects | 1 | 色調偏移輻射著色器 | 自译(词表) |
| ✗版本 | `ice_crystals.fxgraph` | effects | 1 | 冰冰晶著色器 | 自译(词表) |
| ✗版本 | `ice_sss_add.fxgraph` | effects | 1 | 冰 SSS 疊加著色器 | 自译(词表) |
| ✗版本 | `ice_tile_colour.fxgraph` | effects | 1 | 冰平鋪色著色器 | 自译(词表) |
| ✗版本 | `icearrow.fxgraph` | effects | 1 | 冰 arrow 著色器 | 自译·含未译词元 |
| ✗版本 | `iceshard.fxgraph` | effects | 1 | 冰 s 硬著色器 | 自译·含未译词元 |
| ✗版本 | `icespike.fxgraph` | effects | 1 | 冰尖刺著色器 | 自译(词表) |
| ✗版本 | `icestatue.fxgraph` | effects | 1 | 冰 statue 著色器 | 自译·含未译词元 |
| ✗版本 | `icestatue_shards.fxgraph` | effects | 1 | 冰 statues 硬 s 著色器 | 自译·含未译词元 |
| ✗版本 | `icestatuecrumbling.fxgraph` | effects | 1 | 冰 statuecrumbl 內 g 著色器 | 自译·含未译词元 |
| ✗版本 | `iciclegrddecal.fxgraph` | effects | 1 | icicle 地面貼花著色器 | 自译·含未译词元 |
| ✗版本 | `iciclesdeformation.fxgraph` | effects | 1 | iciclesdeformation 著色器 | 自译·含未译词元 |
| ✗版本 | `id_map.fxgraph` | effects | 1 | id 貼圖著色器 | 自译·含未译词元 |
| ✗经济 | `idle_glow_mult.fxgraph` | effects | 1 | idle 發光相乘著色器 | 自译·含未译词元 |
| ✗版本 | `ignited.fxgraph` | effects | 1 | ignited 著色器 | 自译·含未译词元 |
| ✗版本 | `ignited_black.fxgraph` | effects | 1 | ignited 黑著色器 | 自译·含未译词元 |
| ✗版本 | `ignited_malachai.fxgraph` | effects | 1 | ignitedmalachai 著色器 | 自译·含未译词元 |
| ✗版本 | `ignition.fxgraph` | effects | 1 | ignition 著色器 | 自译·含未译词元 |
| ✗P0 | `illusionblur.fxgraph` | effects | 1 | illusion 模糊著色器 | 自译·含未译词元 |
| ✗版本 | `imaginationeye.fxgraph` | effects | 1 | imag 內 ati 單 ye 著色器 | 自译·含未译词元 |
| ✗版本 | `incineratorwp_skin.fxgraph` | effects | 1 | 內 c 內 era 至 r 世界位置皮膚著色器 | 自译·含未译词元 |
| ✗版本 | `indicatorrefraction.fxgraph` | effects | 1 | 內 dica 至 r 折射著色器 | 自译·含未译词元 |
| ✗P0 | `indirectlight_multiplier.fxgraph` | effects | 1 | 內 di 矩形光多重 plier 著色器 | 自译·含未译词元 |
| ✗版本 | `indirectlightmult.fxgraph` | effects | 1 | 內 di 矩形光相乘著色器 | 自译·含未译词元 |
| ✗版本 | `inertiafirstframefix.fxgraph` | effects | 1 | 內 ertia 首幀修正著色器 | 自译·含未译词元 |
| ✗P0 | `inertiaoncondition.fxgraph` | effects | 1 | 內 erti 環境光遮蔽 n 條件著色器 | 自译·含未译词元 |
| ✅ | `infernallegion_colorswitch.fxgraph` | effects | 1 | 內 fern 全 egion 色 switch 著色器 | 自译·含未译词元 |
| ✗P0 | `infiniteparticles.fxgraph` | effects | 1 | 內 f 初始 e 粒子著色器 | 自译·含未译词元 |
| ✗P0 | `infiniteparticles_stages.fxgraph` | effects | 1 | 內 f 初始 e 粒子 stages 著色器 | 自译·含未译词元 |
| ✗版本 | `influence_w.fxgraph` | effects | 1 | 內 fluencew 著色器 | 自译·含未译词元 |
| ✗版本 | `inherit_albedo.fxgraph` | effects | 1 | 繼承反照率著色器 | 自译(词表) |
| ✗版本 | `inherit_groundalbedo_texcalc.fxgraph` | effects | 2 | 繼承地面反照率紋理計算著色器 | 自译(词表) |
| ✗版本 | `inherit_groundnormal_texcalc.fxgraph` | effects | 2 | 繼承地面正常紋理計算著色器 | 自译(词表) |
| ✗版本 | `inherit_samplealbedo_tex.fxgraph` | effects | 1 | 繼承採樣反照率紋理著色器 | 自译(词表) |
| ✗版本 | `inherit_samplealbedo_texcalc.fxgraph` | effects | 1 | 繼承採樣反照率紋理計算著色器 | 自译(词表) |
| ✗版本 | `inherit_samplealbedoalpha_prelightfinal.fxgraph` | effects | 1 | 繼承採樣反照率透明前置光照最終著色器 | 自译(词表) |
| ✗版本 | `inherit_samplenormal_hairfix.fxgraph` | effects | 1 | 繼承採樣正常 hair 修正著色器 | 自译·含未译词元 |
| ✗版本 | `inherit_samplenormal_texcalc.fxgraph` | effects | 1 | 繼承採樣正常紋理計算著色器 | 自译(词表) |
| ✗版本 | `inherit_samplenormal_texturing.fxgraph` | effects | 1 | 繼承採樣正常紋理著色器 | 自译(词表) |
| ✗版本 | `inheritmaterial.fxgraph` | effects | 1 | 繼承材質著色器 | 自译(词表) |
| ✗版本 | `inner.fxgraph` | effects | 1 | 內部著色器 | 自译(词表) |
| ✗P0 | `inner_glow.fxgraph` | effects | 1 | 內部發光著色器 | 自译(词表) |
| ✗版本 | `inner_light_imortalc.fxgraph` | effects | 1 | 內部光 imortalc 著色器 | 自译·含未译词元 |
| ✗版本 | `innerglowflash.fxgraph` | effects | 1 | 內部發光閃光著色器 | 自译(词表) |
| ✗P0 | `innermaterial_albedo_colour.fxgraph` | effects | 1 | 內部材質反照率色著色器 | 自译(词表) |
| ✗P0 | `innermaterial_glow.fxgraph` | effects | 1 | 內部材質發光著色器 | 自译(词表) |
| ✗P0 | `innermaterial_local.fxgraph` | effects | 1 | 內部材質局部著色器 | 自译(词表) |
| ✗P0 | `innermaterial_rgbmultiplier.fxgraph` | effects | 1 | 內部材質 RGB 多重 plier 著色器 | 自译·含未译词元 |
| ✗P0 | `innermaterial_tileground.fxgraph` | effects | 2 | 內部材質平鋪地面著色器 | 自译(词表) |
| ✗P0 | `innermaterial_tochannel.fxgraph` | effects | 2 | 內部材質寫入通道著色器 | 自译(词表) |
| ✗P0 | `innermaterial_tochannel_blended.fxgraph` | effects | 1 | 內部材質寫入通道混合 ed 著色器 | 自译·含未译词元 |
| ✗P0 | `innermaterial_world.fxgraph` | effects | 1 | 內部材質世界著色器 | 自译(词表) |
| ✗P0 | `innermaterial_world_blended.fxgraph` | effects | 1 | 內部材質世界混合 ed 著色器 | 自译·含未译词元 |
| ✗版本 | `innocencestainedglass.fxgraph` | environment | 1 | 純善彩繪玻璃著色器 | 既有对照 |
| ◐1/6 | `insideuvs.fxgraph` | effects | 6 | 內 UV 著色器 | 自译(词表) |
| ✗版本 | `instashimmer.fxgraph` | effects | 1 | 內 st 灰燼 immer 著色器 | 自译·含未译词元 |
| ✗P0 | `integratedvelocity.fxgraph` | effects | 1 | 內 tegrated 速度著色器 | 自译·含未译词元 |
| ✗P0 | `interactible_glowedge_add_scroll.fxgraph` | effects | 1 | 內 teractible 發光邊緣疊加捲動著色器 | 自译·含未译词元 |
| ✗版本 | `interruptemission.fxgraph` | effects | 1 | 內 terru 點 emission 著色器 | 自译·含未译词元 |
| ✗P0 | `interupt_r.fxgraph` | effects | 1 | 內 teru 點 r 著色器 | 自译·含未译词元 |
| ✗P0 | `interupt_u.fxgraph` | effects | 1 | 內 teru 點 u 著色器 | 自译·含未译词元 |
| ✗版本 | `intimidatingweapon.fxgraph` | effects | 2 | 內 timidat 內 g 武器著色器 | 自译·含未译词元 |
| ✗版本 | `intimidation.fxgraph` | effects | 1 | 內 timidation 著色器 | 自译·含未译词元 |
| ✗版本 | `intimidation_celestial.fxgraph` | effects | 1 | 內 timidation 天體著色器 | 自译·含未译词元 |
| ✗版本 | `inverselum.fxgraph` | effects | 1 | 內 verselum 著色器 | 自译·含未译词元 |
| ✗版本 | `inversetensorctrl.fxgraph` | effects | 1 | 內 versetensor 控制著色器 | 自译·含未译词元 |
| ✗版本 | `invert_albedo.fxgraph` | effects | 1 | 內 vert 反照率著色器 | 自译·含未译词元 |
| ✗版本 | `invisible.fxgraph` | effects | 1 | 內 visible 著色器 | 自译·含未译词元 |
| ✗版本 | `iridescentreflectionmask.fxgraph` | effects | 2 | irides 中心 flection 遮罩著色器 | 自译·含未译词元 |
| ✗版本 | `ironblank.fxgraph` | effects | 1 | 鐵 blank 著色器 | 自译·含未译词元 |
| ✗版本 | `isconsole_particle_count.fxgraph` | effects | 1 | isconsole 粒子 count 著色器 | 自译·含未译词元 |
| ✗经济 | `jade.fxgraph` | effects | 1 | jade 著色器 | 自译·含未译词元 |
| ✗P0 | `jade_fadeglow.fxgraph` | effects | 1 | jade 淡出發光著色器 | 自译·含未译词元 |
| ✗P0 | `jade_vtx.fxgraph` | effects | 1 | jade 頂點著色器 | 自译·含未译词元 |
| ✗版本 | `jadeprison_init.fxgraph` | effects | 1 | jadeprison 初始著色器 | 自译·含未译词元 |
| ✗经济 | `jelly_glow.fxgraph` | effects | 1 | jelly 發光著色器 | 自译·含未译词元 |
| ✗P0 | `jelly_verticalfadeemiss.fxgraph` | effects | 1 | jelly 垂直淡出 emiss 著色器 | 自译·含未译词元 |
| ✗版本 | `ketharchitecture_dryruinsbn.fxgraph` | environment | 1 | 凱斯 arc 擊中 ecturedryru 內 sbn 著色器 | 自译·含未译词元 |
| ✗版本 | `ketharchitecture_spiresbn.fxgraph` | environment | 1 | 凱斯 arc 擊中 ecturespiresbn 著色器 | 自译·含未译词元 |
| ✗版本 | `ketharchitecturebn.fxgraph` | environment | 1 | 凱斯 arc 擊中 ecturebn 著色器 | 自译·含未译词元 |
| ✗版本 | `ketherosion01.fxgraph` | environment | 1 | 凱斯侵蝕著色器 | 既有对照 |
| ✅ | `kethredgradient.fxgraph` | environment | 1 | 凱斯紅漸層著色器 | 自译(词表) |
| ✗版本 | `kethvalley.fxgraph` | environment | 1 | 凱斯山谷著色器 | 既有对照 |
| ✗版本 | `kethvariant_thegates.fxgraph` | environment | 1 | 凱斯 variantthegates 著色器 | 自译·含未译词元 |
| ✗版本 | `kethvariant_thegatesbn.fxgraph` | environment | 1 | 凱斯 variantthegatesbn 著色器 | 自译·含未译词元 |
| ✅ | `kgb_rocks.fxgraph` | environment | 1 | kgb 岩石 s 著色器 | 自译·含未译词元 |
| ✗版本 | `kgb_shipwreckblend.fxgraph` | environment | 1 | kgbshipwreck 混合著色器 | 自译·含未译词元 |
| ✗版本 | `killoncollision.fxgraph` | effects | 1 | killon 色 lision 著色器 | 自译·含未译词元 |
| ✗版本 | `killoncondition.fxgraph` | effects | 1 | killon 條件著色器 | 自译·含未译词元 |
| ✗版本 | `killonteleport.fxgraph` | effects | 1 | killon 瞬移著色器 | 自译·含未译词元 |
| ✗P0 | `killontimelineevent.fxgraph` | effects | 1 | killon 時間軸 event 著色器 | 自译·含未译词元 |
| ✗P0 | `killringing.fxgraph` | effects | 2 | kill 環內 g 著色器 | 自译·含未译词元 |
| ✗P0 | `kinematicvelocitymultiplier.fxgraph` | effects | 1 | k 內 ematic 速度多重 plier 著色器 | 自译·含未译词元 |
| ✗版本 | `laser_decay.fxgraph` | effects | 1 | 雷射 decay 著色器 | 自译·含未译词元 |
| ✗版本 | `laserfx_overlay.fxgraph` | effects | 1 | 雷射特效疊加著色器 | 自译(词表) |
| ✗版本 | `lava_flow_embers.fxgraph` | effects | 1 | 熔岩流動餘燼著色器 | 自译(词表) |
| ✗版本 | `lava_glow.fxgraph` | effects | 1 | 熔岩發光著色器 | 自译(词表) |
| ✗版本 | `lava_pool.fxgraph` | effects | 1 | 熔岩 pool 著色器 | 自译·含未译词元 |
| ✗版本 | `lava_stain.fxgraph` | effects | 1 | 熔岩 sta 內著色器 | 自译·含未译词元 |
| ✗版本 | `lavadrops.fxgraph` | effects | 1 | 熔岩 drops 著色器 | 自译·含未译词元 |
| ✗版本 | `lavamask_glow.fxgraph` | effects | 1 | 熔岩遮罩發光著色器 | 自译(词表) |
| ✅ | `lavaskin_ctrl.fxgraph` | effects | 1 | 熔岩皮膚控制著色器 | 自译(词表) |
| ✗版本 | `leaf_intensity.fxgraph` | effects | 1 | leaf 內 tensity 著色器 | 自译·含未译词元 |
| ✗版本 | `lifedetection.fxgraph` | effects | 1 | lifedetection 著色器 | 自译·含未译词元 |
| ✗P0 | `lifetimedata_to_vertexcolor.fxgraph` | effects | 1 | 生命期數據至頂點色著色器 | 自译(词表) |
| ✗P0 | `lifetimedata_tochannel.fxgraph` | effects | 1 | 生命期數據寫入通道著色器 | 自译(词表) |
| ✗版本 | `lifetimeframecompensation.fxgraph` | effects | 1 | 生命期幀 compensation 著色器 | 自译·含未译词元 |
| ✗版本 | `lifetimetimelinemultiplier.fxgraph` | effects | 1 | 生命期時間軸多重 plier 著色器 | 自译·含未译词元 |
| ✗P0 | `lighray_edgemulti.fxgraph` | effects | 1 | lighray 邊緣多重著色器 | 自译·含未译词元 |
| ✗版本 | `light_line_add.fxgraph` | effects | 1 | 光線疊加著色器 | 自译(词表) |
| ✗版本 | `light_ray_01c.fxgraph` | effects | 1 | 光 ray01 c 著色器 | 自译·含未译词元 |
| ✗版本 | `lightdepth.fxgraph` | effects | 1 | 光深度著色器 | 自译(词表) |
| ✗版本 | `lightfog.fxgraph` | environment | 1 | 薄霧著色器 | 既有对照 |
| ✗版本 | `lightning.fxgraph` | effects | 1 | 閃電著色器 | 自译(词表) |
| ✗版本 | `lightning_flicker.fxgraph` | effects | 1 | 閃電 flicker 著色器 | 自译·含未译词元 |
| ✗P0/版本 | `lightning_main.fxgraph` | effects | 2 | 閃電主著色器 | 自译(词表) |
| ✗版本 | `lightningarrow.fxgraph` | effects | 2 | 閃電 arrow 著色器 | 自译·含未译词元 |
| ✗版本 | `lightningbolt.fxgraph` | effects | 2 | 閃電光彈著色器 | 自译(词表) |
| ✗版本 | `lightningbolt_color.fxgraph` | effects | 3 | 閃電光彈色著色器 | 自译(词表) |
| ✗P0 | `lightningbolt_intensity_tlp.fxgraph` | effects | 1 | 閃電光彈內 tensitytlp 著色器 | 自译·含未译词元 |
| ✗版本 | `lightningbolt_vtx.fxgraph` | effects | 1 | 閃電光彈頂點著色器 | 自译(词表) |
| ✗经济 | `lightningcoilhitintensity.fxgraph` | effects | 1 | 閃電 c 油擊中內 tensity 著色器 | 自译·含未译词元 |
| ✗版本 | `lightninghit.fxgraph` | effects | 4 | 閃電擊中著色器 | 自译(词表) |
| ✗版本 | `lightningstatic.fxgraph` | effects | 1 | 閃電靜態著色器 | 自译(词表) |
| ✗P0 | `lightraysshader.fxgraph` | effects | 1 | 光 rays 著色器 | 自译·含未译词元 |
| ✗版本 | `lineattraction.fxgraph` | effects | 1 | 線 attraction 著色器 | 自译·含未译词元 |
| ✗P0 | `lineofants_firebody.fxgraph` | effects | 1 | 線 ofants 火焰 body 著色器 | 自译·含未译词元 |
| ✗版本 | `linkcolors.fxgraph` | effects | 1 | l 內 k 色 s 著色器 | 自译·含未译词元 |
| ✗版本 | `links.fxgraph` | effects | 1 | l 內 ks 著色器 | 自译·含未译词元 |
| ✗P0 | `liquid_drip.fxgraph` | effects | 1 | 液體 drip 著色器 | 自译·含未译词元 |
| ✗P0 | `liquid_splash.fxgraph` | effects | 1 | 液體 spl 灰燼著色器 | 自译·含未译词元 |
| ✗P0 | `liquid_velocity.fxgraph` | effects | 1 | 液體速度著色器 | 自译(词表) |
| ✗版本 | `liquidemissive.fxgraph` | effects | 1 | 液體自發光著色器 | 自译(词表) |
| ✅ | `liquidnormalerode.fxgraph` | effects | 1 | 液體正常 erode 著色器 | 自译·含未译词元 |
| ✗版本 | `lockgroupshape.fxgraph` | effects | 1 | 鎖定群組 shape 著色器 | 自译·含未译词元 |
| ✗P0 | `lockingfix.fxgraph` | effects | 2 | 鎖定內 g 修正著色器 | 自译·含未译词元 |
| ✗P0/版本 | `lockleadposition.fxgraph` | effects | 3 | 鎖定 lead 位置著色器 | 自译·含未译词元 |
| ✗版本 | `lockleadrotation.fxgraph` | effects | 1 | 鎖定 lead 旋轉著色器 | 自译·含未译词元 |
| ✗P0 | `locktoshape.fxgraph` | effects | 1 | 鎖定至 shape 著色器 | 自译·含未译词元 |
| ✗版本 | `lookat.fxgraph` | effects | 1 | lookat 著色器 | 自译·含未译词元 |
| ✗版本 | `lookup_alb_emis.fxgraph` | effects | 1 | 查詢 albemis 著色器 | 自译·含未译词元 |
| ✅ | `lookup_pulse.fxgraph` | effects | 1 | 查詢脈衝著色器 | 自译(词表) |
| ✗版本 | `lookuptexture.fxgraph` | effects | 1 | 查詢紋理著色器 | 自译(词表) |
| ✗版本 | `lookuptexture_remap.fxgraph` | effects | 1 | 查詢紋理重映射著色器 | 自译(词表) |
| ✗版本 | `lp_v_mask.fxgraph` | effects | 1 | lpv 遮罩著色器 | 自译·含未译词元 |
| ✗版本 | `luminance_balance.fxgraph` | effects | 1 | lu 最小 ancebalance 著色器 | 自译·含未译词元 |
| ✗版本 | `luminance_balance_prelight.fxgraph` | effects | 1 | lu 最小 ancebalance 前置光照著色器 | 自译·含未译词元 |
| ✗版本 | `luminancealpha.fxgraph` | effects | 1 | lu 最小 ance 透明著色器 | 自译·含未译词元 |
| ✗版本 | `luminancealphareverse.fxgraph` | effects | 1 | lu 最小 ance 透明 reverse 著色器 | 自译·含未译词元 |
| ✗版本 | `luminancealphasmoothstep.fxgraph` | effects | 1 | lu 最小 ance 透明平滑階著色器 | 自译·含未译词元 |
| ✗版本 | `luminancealphasmoothstep2.fxgraph` | effects | 1 | lu 最小 ance 透明平滑階 2 著色器 | 自译·含未译词元 |
| ✗版本 | `luminancealphasmoothstep2_border.fxgraph` | effects | 1 | lu 最小 ance 透明平滑階 2 邊界著色器 | 自译·含未译词元 |
| ✗版本 | `luminancealphasmoothstep_border.fxgraph` | effects | 1 | lu 最小 ance 透明平滑階邊界著色器 | 自译·含未译词元 |
| ✗版本 | `luminanceambiencefromalbedo.fxgraph` | effects | 1 | lu 最小 anceambience 自反照率著色器 | 自译·含未译词元 |
| ✗版本 | `luminanceambiencefromalpha.fxgraph` | effects | 1 | lu 最小 anceambience 由透明著色器 | 自译·含未译词元 |
| ✗版本 | `luminanceambiency.fxgraph` | effects | 1 | lu 最小 anceambiency 著色器 | 自译·含未译词元 |
| ✗版本 | `luminanceambiency_prelight.fxgraph` | effects | 1 | lu 最小 anceambiency 前置光照著色器 | 自译·含未译词元 |
| ✗版本 | `luminanceemissive.fxgraph` | effects | 1 | lu 最小 ance 自發光著色器 | 自译·含未译词元 |
| ✗版本 | `luminancefb_once_alphasmoothstep.fxgraph` | effects | 1 | lu 最小 ancefb 單次透明平滑階著色器 | 自译·含未译词元 |
| ✗版本 | `luminanceglow.fxgraph` | effects | 1 | lu 最小 ance 發光著色器 | 自译·含未译词元 |
| ✗版本 | `lut.fxgraph` | effects | 1 | 查找著色器 | 自译(词表) |
| ✗版本 | `lut_addfromvertcolor.fxgraph` | effects | 1 | 查找疊加自 vert 色著色器 | 自译·含未译词元 |
| ✗版本 | `lut_glow_alpha.fxgraph` | effects | 1 | 查找發光透明著色器 | 自译(词表) |
| ✗版本 | `lut_grayscaleinput.fxgraph` | effects | 3 | 查找灰縮放輸入著色器 | 自译(词表) |
| ✗版本 | `macedetails.fxgraph` | effects | 1 | mace 細節 s 著色器 | 自译·含未译词元 |
| ✗P0 | `macro_input.fxgraph` | environment | 1 | 巨輸入著色器 | 自译(词表) |
| ✗P0 | `macro_meshdetails.fxgraph` | environment | 1 | 巨網格細節 s 著色器 | 自译·含未译词元 |
| ✗P0 | `macro_rock.fxgraph` | environment | 1 | 巨岩石著色器 | 自译(词表) |
| ✅ | `macro_rock_meshdetails.fxgraph` | environment | 1 | 巨岩石網格細節 s 著色器 | 自译·含未译词元 |
| ✗P0 | `macro_tiling.fxgraph` | environment | 1 | 巨 til 內 g 著色器 | 自译·含未译词元 |
| ✗经济 | `maddness_skin_amount.fxgraph` | effects | 1 | m 疊加 ness 皮膚 amount 著色器 | 自译·含未译词元 |
| ✗P0 | `madness_shards_amount.fxgraph` | effects | 1 | madnesss 硬 samount 著色器 | 自译·含未译词元 |
| ✗P0 | `maggotwiggle.fxgraph` | effects | 1 | maggotwiggle 著色器 | 自译·含未译词元 |
| ✗版本 | `magma.fxgraph` | effects | 1 | magma 著色器 | 自译·含未译词元 |
| ✗版本 | `magnetism.fxgraph` | effects | 1 | magnetism 著色器 | 自译·含未译词元 |
| ✗P0 | `mainmask.fxgraph` | effects | 2 | 主遮罩著色器 | 自译(词表) |
| ✗P0 | `mainpassfade.fxgraph` | effects | 2 | 主遍淡出著色器 | 自译(词表) |
| ✗版本 | `mainproj_size.fxgraph` | effects | 1 | 主 projsize 著色器 | 自译·含未译词元 |
| ✗版本 | `mainrune.fxgraph` | effects | 1 | 主符文著色器 | 自译(词表) |
| ✗P0 | `managainburst.fxgraph` | effects | 1 | managa 內 burst 著色器 | 自译·含未译词元 |
| ✗版本 | `manticore_master.fxgraph` | effects | 1 | manti 核心主控著色器 | 自译·含未译词元 |
| ✗版本 | `manticore_secondary.fxgraph` | effects | 1 | manti 核心次著色器 | 自译·含未译词元 |
| ✗P0 | `map_desaturate.fxgraph` | effects | 1 | 貼圖 desaturate 著色器 | 自译·含未译词元 |
| ✗版本 | `marked.fxgraph` | effects | 1 | 印記 ed 著色器 | 自译·含未译词元 |
| ✗版本/P2 | `mask.fxgraph` | effects | 4 | 遮罩著色器 | 自译(词表) |
| ✗版本 | `mask_2.fxgraph` | effects | 1 | 遮罩 2 著色器 | 自译(词表) |
| ✗版本 | `mask_2_nomuddle.fxgraph` | effects | 1 | 遮罩 2 不泥地 dle 著色器 | 自译·含未译词元 |
| ✗版本 | `mask_3.fxgraph` | effects | 1 | 遮罩 3 著色器 | 自译(词表) |
| ✗版本 | `mask_albedoluminance.fxgraph` | effects | 1 | 遮罩反照率 lu 最小 ance 著色器 | 自译·含未译词元 |
| ✗版本 | `mask_albedoluminance_byalphafix.fxgraph` | effects | 1 | 遮罩反照率 lu 最小 ance 按透明修正著色器 | 自译·含未译词元 |
| ✗版本 | `mask_allchannels.fxgraph` | effects | 1 | 遮罩全通道著色器 | 自译(词表) |
| ✗版本 | `mask_alphaluminance.fxgraph` | effects | 1 | 遮罩透明 lu 最小 ance 著色器 | 自译·含未译词元 |
| ✗P0 | `mask_animated_particle.fxgraph` | effects | 3 | 遮罩動畫粒子著色器 | 自译(词表) |
| ✗版本 | `mask_animated_particle_colour.fxgraph` | effects | 1 | 遮罩動畫粒子色著色器 | 自译(词表) |
| ✗版本 | `mask_animated_sm.fxgraph` | effects | 2 | 遮罩動畫 sm 著色器 | 自译·含未译词元 |
| ✗版本 | `mask_arctan.fxgraph` | effects | 1 | 遮罩 arctan 著色器 | 自译·含未译词元 |
| ✗版本 | `mask_by_height_xyz.fxgraph` | effects | 1 | 遮罩依高度 XYZ 著色器 | 自译(词表) |
| ✗版本 | `mask_byalpha.fxgraph` | effects | 1 | 遮罩按透明著色器 | 自译(词表) |
| ✗版本 | `mask_bymesh.fxgraph` | effects | 1 | 遮罩依網格著色器 | 自译(词表) |
| ✅ | `mask_contactstatic.fxgraph` | effects | 1 | 遮罩接觸靜態著色器 | 自译(词表) |
| ✗版本 | `mask_depthbias.fxgraph` | effects | 1 | 遮罩深度偏置著色器 | 自译(词表) |
| ✗P0 | `mask_dispersedtexturestatic.fxgraph` | effects | 1 | 遮罩 dis 每 sed 靜態紋理著色器 | 自译·含未译词元 |
| ✗版本 | `mask_emissivescrollmuddle.fxgraph` | effects | 2 | 遮罩自發光捲動泥地 dle 著色器 | 自译·含未译词元 |
| ✗版本 | `mask_fresnel.fxgraph` | effects | 1 | 遮罩菲涅爾著色器 | 自译(词表) |
| ✗P0 | `mask_fresnelfactor.fxgraph` | effects | 1 | 遮罩菲涅爾 fac 至 r 著色器 | 自译·含未译词元 |
| ✅ | `mask_fresnelstatic.fxgraph` | effects | 1 | 靜態菲涅爾遮罩著色器 | 新译(本表) |
| ✗P0 | `mask_fresnelstatic_fadein.fxgraph` | effects | 1 | 遮罩靜態菲涅爾淡出內著色器 | 自译(词表) |
| ✗P0 | `mask_fresnelstatic_prelight.fxgraph` | effects | 1 | 遮罩靜態菲涅爾前置光照著色器 | 自译(词表) |
| ✗版本 | `mask_groundthreshold.fxgraph` | effects | 1 | 遮罩地面 threshold 著色器 | 自译·含未译词元 |
| ✗版本 | `mask_groundtypeconversion.fxgraph` | effects | 1 | 遮罩地面 typeconversion 著色器 | 自译·含未译词元 |
| ✗版本 | `mask_height.fxgraph` | effects | 1 | 遮罩高度著色器 | 自译(词表) |
| ✗版本 | `mask_hidehandle.fxgraph` | effects | 1 | 遮罩隱藏 h 與 le 著色器 | 自译·含未译词元 |
| ✗版本 | `mask_inputchannel.fxgraph` | effects | 1 | 遮罩輸入通道著色器 | 自译(词表) |
| ✗P0 | `mask_lerp.fxgraph` | effects | 1 | 遮罩 lerp 著色器 | 自译·含未译词元 |
| ✗版本 | `mask_lite.fxgraph` | effects | 1 | 遮罩精簡著色器 | 自译(词表) |
| ✗版本 | `mask_lite2.fxgraph` | effects | 1 | 遮罩精簡 2 著色器 | 自译(词表) |
| ✗版本 | `mask_lite2_lite.fxgraph` | effects | 1 | 遮罩精簡 2 精簡著色器 | 自译(词表) |
| ✗版本 | `mask_lite3.fxgraph` | effects | 1 | 遮罩精簡 3 著色器 | 自译(词表) |
| ✗版本 | `mask_lite4.fxgraph` | effects | 1 | 遮罩精簡 4 著色器 | 自译(词表) |
| ✗版本/P0 | `mask_localposition.fxgraph` | effects | 3 | 遮罩局部位置著色器 | 自译(词表) |
| ✗版本 | `mask_lumatex.fxgraph` | effects | 1 | 遮罩 luma 紋理著色器 | 自译·含未译词元 |
| ✗版本 | `mask_lumatex_uvshift.fxgraph` | effects | 1 | 遮罩 luma 紋理 UVhift 著色器 | 自译·含未译词元 |
| ✗版本 | `mask_lumatex_uvshift_nomuddle.fxgraph` | effects | 1 | 遮罩 luma 紋理 UVhift 不泥地 dle 著色器 | 自译·含未译词元 |
| ✗版本 | `mask_luminance.fxgraph` | effects | 1 | 遮罩 lu 最小 ance 著色器 | 自译·含未译词元 |
| ✗版本 | `mask_meshctrls.fxgraph` | effects | 1 | 遮罩網格控制著色器 | 自译(词表) |
| ✗版本 | `mask_mono.fxgraph` | effects | 1 | 遮罩 mo 不著色器 | 自译·含未译词元 |
| ✗版本 | `mask_multichannel.fxgraph` | effects | 1 | 遮罩多重通道著色器 | 自译(词表) |
| ✗版本 | `mask_planarstatic.fxgraph` | effects | 1 | 遮罩平面靜態著色器 | 自译(词表) |
| ✗P0 | `mask_planarstaticmesh.fxgraph` | effects | 2 | 遮罩平面靜態網格著色器 | 自译(词表) |
| ✗P0 | `mask_planarstaticmesh_notbn.fxgraph` | effects | 1 | 遮罩平面靜態網格不 tbn 著色器 | 自译·含未译词元 |
| ✗版本 | `mask_projectivecracks.fxgraph` | effects | 1 | 遮罩投射 ive 裂紋著色器 | 自译·含未译词元 |
| ✗版本 | `mask_projectiveuv.fxgraph` | effects | 1 | 遮罩投射 iveUV 著色器 | 自译·含未译词元 |
| ✗版本 | `mask_radial.fxgraph` | effects | 1 | 遮罩輻射著色器 | 自译(词表) |
| ✗版本 | `mask_scalemove.fxgraph` | effects | 1 | 遮罩縮放移動著色器 | 自译(词表) |
| ✗版本 | `mask_scalescrollmuddle.fxgraph` | effects | 3 | 遮罩鱗片 croll 泥地 dle 著色器 | 自译·含未译词元 |
| ✅ | `mask_screenspace_static.fxgraph` | effects | 2 | 遮罩螢幕空間靜態著色器 | 自译(词表) |
| ✗经济 | `mask_sheildrunes.fxgraph` | effects | 1 | 遮罩 sheild 符文 s 著色器 | 自译·含未译词元 |
| ✗版本 | `mask_sphere.fxgraph` | effects | 3 | 遮罩球體著色器 | 自译(词表) |
| ✗P0 | `mask_sphere_meshspace_glow.fxgraph` | effects | 1 | 遮罩球體網格空間發光著色器 | 自译(词表) |
| ✗P0 | `mask_spherical_emittershapespace_static.fxgraph` | effects | 1 | 遮罩球形發射器 shape 空間靜態著色器 | 自译·含未译词元 |
| ✗P0 | `mask_spherical_meshspace_glovepulse.fxgraph` | effects | 1 | 遮罩球形網格空間 glove 脈衝著色器 | 自译·含未译词元 |
| ✗P0 | `mask_spherical_meshspace_pulse.fxgraph` | effects | 2 | 遮罩球形網格空間脈衝著色器 | 自译(词表) |
| ✗P0 | `mask_spherical_meshspace_static.fxgraph` | effects | 1 | 遮罩球形網格空間靜態著色器 | 自译(词表) |
| ✗版本 | `mask_spherical_meshspace_static_timeline.fxgraph` | effects | 1 | 遮罩球形網格空間靜態時間軸著色器 | 自译(词表) |
| ◐1/3 | `mask_spherical_objectspace_pulse.fxgraph` | effects | 3 | 遮罩球形物體空間脈衝著色器 | 自译(词表) |
| ✅ | `mask_spherical_objectspace_static.fxgraph` | effects | 1 | 遮罩球形物體空間靜態著色器 | 自译(词表) |
| ✗P0 | `mask_spherical_objectspace_static_blended.fxgraph` | effects | 1 | 遮罩球形物體空間靜態混合 ed 著色器 | 自译·含未译词元 |
| ✗版本 | `mask_spherical_objectspace_static_prelight.fxgraph` | effects | 1 | 遮罩球形物體空間靜態前置光照著色器 | 自译(词表) |
| ✗P0 | `mask_texture.fxgraph` | effects | 1 | 遮罩紋理著色器 | 自译(词表) |
| ✗P0 | `mask_texture_animated.fxgraph` | effects | 1 | 遮罩紋理動畫著色器 | 自译(词表) |
| ✅ | `mask_texturestatic.fxgraph` | effects | 2 | 靜態紋理遮罩著色器 | 新译(本表) |
| ✅ | `mask_texturestatic_atlas.fxgraph` | effects | 2 | 遮罩靜態紋理圖集著色器 | 自译(词表) |
| ✅ | `mask_texturestatic_prelight.fxgraph` | effects | 1 | 遮罩靜態紋理前置光照著色器 | 自译(词表) |
| ✗版本 | `mask_texturestatic_prelightcalc.fxgraph` | effects | 1 | 遮罩靜態紋理前置光照計算著色器 | 自译(词表) |
| ✗版本 | `mask_texturestatic_uvfinaluvs.fxgraph` | effects | 1 | 遮罩靜態紋理 UV 最終 UV 著色器 | 自译(词表) |
| ✅ | `mask_texturestatic_worldspaceorientationlock.fxgraph` | effects | 1 | 遮罩靜態紋理世界空間 orientation 鎖定著色器 | 自译·含未译词元 |
| ✅ | `mask_uvs_static.fxgraph` | effects | 1 | 遮罩 UV 靜態著色器 | 自译(词表) |
| ✗P0 | `mask_uvs_static_blended.fxgraph` | effects | 1 | 遮罩 UV 靜態混合 ed 著色器 | 自译·含未译词元 |
| ✗版本 | `mask_uvscroll.fxgraph` | effects | 1 | 遮罩 UVcroll 著色器 | 自译·含未译词元 |
| ✗P0 | `mask_vertexstatic.fxgraph` | effects | 1 | 遮罩頂點靜態著色器 | 自译(词表) |
| ✗版本 | `mask_weaponmask.fxgraph` | effects | 1 | 遮罩武器遮罩著色器 | 自译(词表) |
| ✗版本 | `mask_weaponmask_animated.fxgraph` | effects | 1 | 遮罩武器遮罩動畫著色器 | 自译(词表) |
| ✗P2 | `mask_world+local.fxgraph` | effects | 1 | 遮罩世界局部著色器 | 自译(词表) |
| ✗版本 | `mask_world.fxgraph` | effects | 1 | 遮罩世界著色器 | 自译(词表) |
| ✗版本 | `mask_x2.fxgraph` | effects | 2 | 遮罩 x2 著色器 | 自译·含未译词元 |
| ✗版本 | `mask_x2_2.fxgraph` | effects | 1 | 遮罩 x2 2 著色器 | 自译·含未译词元 |
| ✗版本/P0 | `mask_zbias.fxgraph` | effects | 2 | 遮罩 z 偏置著色器 | 自译·含未译词元 |
| ✗版本 | `masked_scroll.fxgraph` | effects | 1 | 遮罩捲動著色器 | 自译(词表) |
| ✗版本 | `maskedaddtex.fxgraph` | effects | 2 | 遮罩疊加紋理著色器 | 自译(词表) |
| ✗版本 | `maskedaddtex_texinit.fxgraph` | effects | 1 | 遮罩疊加紋理紋理初始著色器 | 自译(词表) |
| ✗版本 | `maskedaddtexat.fxgraph` | effects | 2 | 遮罩疊加紋理 at 著色器 | 自译·含未译词元 |
| ✗版本 | `maskedaddtexatemissive.fxgraph` | effects | 2 | 遮罩疊加紋理 at 自發光著色器 | 自译·含未译词元 |
| ✗版本 | `maskedaddtexemissive.fxgraph` | effects | 1 | 遮罩疊加紋理自發光著色器 | 自译(词表) |
| ✗版本 | `maskedaddtexemissive_prelight.fxgraph` | effects | 1 | 遮罩疊加紋理自發光前置光照著色器 | 自译(词表) |
| ✗版本 | `maskedaddtexemissive_ws.fxgraph` | effects | 1 | 遮罩疊加紋理自發光 ws 著色器 | 自译·含未译词元 |
| ✗版本 | `maskedaddtexemissivepulse.fxgraph` | effects | 1 | 遮罩疊加紋理自發光脈衝著色器 | 自译(词表) |
| ✗版本 | `maskedaddtexemissivepulseless.fxgraph` | effects | 1 | 遮罩疊加紋理自發光脈衝少著色器 | 自译(词表) |
| ✗版本 | `maskedaddtexmuddle.fxgraph` | effects | 1 | 遮罩疊加紋理泥地 dle 著色器 | 自译·含未译词元 |
| ✗版本 | `maskedblendtex.fxgraph` | effects | 2 | 遮罩混合紋理著色器 | 自译(词表) |
| ✗版本 | `maskedblendtexemissive.fxgraph` | effects | 1 | 遮罩混合紋理自發光著色器 | 自译(词表) |
| ✗版本 | `maskedcontactfade.fxgraph` | effects | 1 | 遮罩接觸淡出著色器 | 自译(词表) |
| ✗版本 | `maskedglowedge.fxgraph` | effects | 5 | 遮罩發光邊緣著色器 | 自译(词表) |
| ✗版本 | `maskedmult_atob_albedopulse.fxgraph` | effects | 1 | 遮罩相乘 a 至 b 反照率脈衝著色器 | 自译·含未译词元 |
| ✗版本 | `maskednormaltex.fxgraph` | effects | 1 | 遮罩正常紋理著色器 | 自译(词表) |
| ✗P0 | `maskedworldspacecolourvariance.fxgraph` | environment | 1 | 遮罩世界空間色差著色器 | 既有对照 |
| ✗P0 | `maskedworldspacecolourvariancebytime.fxgraph` | environment | 1 | 隨時間遮罩世界色差著色器 | 既有对照 |
| ✗P0 | `maskedworldspacecolourvarianceprelighting.fxgraph` | environment | 1 | 前置光照遮罩世界色差著色器 | 既有对照 |
| ✗P0 | `maskedworldspacecolourvariancevertexcolour.fxgraph` | environment | 1 | 頂點色遮罩世界色差著色器 | 既有对照 |
| ✗P0 | `maskingspawnposition.fxgraph` | effects | 1 | 遮罩內 gspawn 位置著色器 | 自译·含未译词元 |
| ✗版本 | `masquerade_wpfx.fxgraph` | effects | 1 | masquerade 世界位置特效著色器 | 自译·含未译词元 |
| ✗版本 | `mastodon_dissolve.fxgraph` | effects | 1 | mas 至 don 消散著色器 | 自译·含未译词元 |
| ✗P0 | `material_bloodtypes.fxgraph` | effects | 1 | 材質血液 types 著色器 | 自译·含未译词元 |
| ✗P0 | `material_custommaterial.fxgraph` | effects | 2 | 材質自訂材質著色器 | 自译(词表) |
| ✗P0 | `material_diffusiverefraction.fxgraph` | effects | 1 | 材質 diffusive 折射著色器 | 自译·含未译词元 |
| ✗经济 | `material_glossiness.fxgraph` | effects | 1 | 材質光澤內 ess 著色器 | 自译·含未译词元 |
| ✗P0 | `material_oil.fxgraph` | effects | 1 | 材質油著色器 | 自译(词表) |
| ✗经济 | `material_specular.fxgraph` | effects | 1 | 材質高光著色器 | 自译(词表) |
| ✗P0 | `material_ssglow.fxgraph` | effects | 1 | 材質 ss 發光著色器 | 自译·含未译词元 |
| ✗P0 | `material_ssrefraction.fxgraph` | effects | 1 | 材質 SSRefraction 著色器 | 自译·含未译词元 |
| ✗P0 | `material_ssrefraction_groundcolor.fxgraph` | effects | 1 | 材質 SSRefraction 地面色著色器 | 自译·含未译词元 |
| ✗版本 | `materialblend.fxgraph` | environment | 1 | 材質混合著色器 | 既有对照 |
| ✗P0 | `materialblend_2ndmaterialuv.fxgraph` | environment | 1 | 材質混合 2 nd 材質 UV 著色器 | 自译·含未译词元 |
| ✗P0 | `materialblend_gradienttriplanar.fxgraph` | environment | 1 | 材質混合漸層三面著色器 | 自译(词表) |
| ✗P0 | `materialblend_gradientuv.fxgraph` | environment | 1 | 材質混合漸層 UV 著色器 | 自译(词表) |
| ✅ | `materialblend_masktriplanar.fxgraph` | environment | 1 | 材質混合遮罩三面著色器 | 自译(词表) |
| ✗版本 | `materialblend_normal.fxgraph` | environment | 1 | 材質正常混合著色器 | 既有对照 |
| ✗P0 | `materialblend_occlusiontriplanar.fxgraph` | environment | 1 | 材質混合 occlusion 三面著色器 | 自译·含未译词元 |
| ✅ | `materialblend_paintmask.fxgraph` | environment | 1 | 材質混合 pa 內 t 遮罩著色器 | 自译·含未译词元 |
| ✗版本 | `materialblend_solid.fxgraph` | environment | 1 | 材質實體混合著色器 | 既有对照 |
| ✗P0 | `materialblend_wetnessgradient.fxgraph` | environment | 1 | 材質混合濕潤漸層著色器 | 自译(词表) |
| ✗P0 | `materialblend_zprojecttriplanar.fxgraph` | environment | 1 | 材質混合 z 投射三面著色器 | 自译·含未译词元 |
| ✗P0 | `materialblend_zprojectuv.fxgraph` | environment | 1 | 材質混合 z 投射 UV 著色器 | 自译·含未译词元 |
| ✗版本 | `materialblendlocalposition.fxgraph` | environment | 1 | 局部位置材質混合著色器 | 既有对照 |
| ✗版本 | `materialblendwetness.fxgraph` | environment | 1 | 濕潤材質混合著色器 | 既有对照 |
| ✗版本 | `materialblendwetnessgradient.fxgraph` | environment | 1 | 濕潤漸層材質混合著色器 | 既有对照 |
| ✗版本 | `materialblendworldposition.fxgraph` | environment | 1 | 世界位置材質混合著色器 | 既有对照 |
| ✗版本 | `mdb_dirtwallgradient.fxgraph` | environment | 1 | mdbdirt 牆漸層著色器 | 自译·含未译词元 |
| ✗经济 | `mercury_coat.fxgraph` | effects | 1 | mercurycoat 著色器 | 自译·含未译词元 |
| ✗版本 | `mercury_coat_pass2.fxgraph` | effects | 1 | mercurycoat 遍 2 著色器 | 自译·含未译词元 |
| ✗版本 | `mesh_reshaper.fxgraph` | effects | 2 | 網格 resha 每著色器 | 自译·含未译词元 |
| ✗版本 | `meshparticle_randomorientation.fxgraph` | effects | 1 | 網格粒子隨機 orientation 著色器 | 自译·含未译词元 |
| ✗版本 | `meshparticle_randomscale.fxgraph` | effects | 1 | 網格粒子隨機縮放著色器 | 自译(词表) |
| ✗版本 | `meshparticle_randomtranslation.fxgraph` | effects | 1 | 網格粒子隨機 translation 著色器 | 自译·含未译词元 |
| ✗版本 | `meshsuck.fxgraph` | effects | 1 | 網格吸入著色器 | 自译(词表) |
| ✗版本 | `meshsuck_nofade.fxgraph` | effects | 1 | 網格吸入不淡出著色器 | 自译(词表) |
| ✗版本 | `metal_trail_colour.fxgraph` | effects | 1 | 金屬軌跡色著色器 | 自译(词表) |
| ✗版本 | `metallic_reflection.fxgraph` | effects | 1 | 金屬 licreflection 著色器 | 自译·含未译词元 |
| ✗P0 | `meteor.fxgraph` | effects | 2 | meteor 著色器 | 自译·含未译词元 |
| ✗版本/P0 | `mirror.fxgraph` | effects | 2 | 鏡像著色器 | 自译(词表) |
| ✗P0 | `mirror_particle_x.fxgraph` | effects | 1 | 鏡像粒子 x 著色器 | 自译·含未译词元 |
| ✗P0 | `mirrorfademasked.fxgraph` | effects | 1 | 鏡像淡出遮罩著色器 | 自译(词表) |
| ✗版本/P0 | `mirrornormals.fxgraph` | effects | 2 | 鏡像正常 s 著色器 | 自译·含未译词元 |
| ✗版本 | `modulateedges.fxgraph` | effects | 1 | modulate 邊緣著色器 | 自译·含未译词元 |
| ✗版本 | `molten.fxgraph` | effects | 1 | molten 著色器 | 自译·含未译词元 |
| ✅ | `moltenmagma_static.fxgraph` | environment | 1 | moltenmagma 靜態著色器 | 自译·含未译词元 |
| ✗版本 | `moltentoslag.fxgraph` | effects | 1 | molten 至 slag 著色器 | 自译·含未译词元 |
| ✅ | `moon_shift.fxgraph` | effects | 1 | 月 shift 著色器 | 自译·含未译词元 |
| ✗版本 | `moon_shift_lunar.fxgraph` | effects | 1 | 月 shiftlunar 著色器 | 自译·含未译词元 |
| ✗版本 | `morph_weapon.fxgraph` | effects | 1 | morph 武器著色器 | 自译·含未译词元 |
| ✗P0 | `moth_skin.fxgraph` | effects | 1 | moth 皮膚著色器 | 自译·含未译词元 |
| ✗P0 | `moth_velocity_stabilisation.fxgraph` | effects | 1 | moth 速度 stabilisation 著色器 | 自译·含未译词元 |
| ✗P0 | `motionblur.fxgraph` | effects | 1 | motion 模糊著色器 | 自译·含未译词元 |
| ✗P0 | `move.fxgraph` | effects | 1 | 移動著色器 | 自译(词表) |
| ✗版本 | `movetoback.fxgraph` | effects | 1 | 移動至後著色器 | 自译(词表) |
| ✗版本 | `moveuv_byalpha.fxgraph` | effects | 1 | 移 UV 按透明著色器 | 自译(词表) |
| ✅ | `moving_alpha.fxgraph` | effects | 1 | mov 內 g 透明著色器 | 自译·含未译词元 |
| ✗版本 | `mudburrowblend.fxgraph` | environment | 1 | 泥地洞穴混合著色器 | 既有对照 |
| ✗版本 | `mudburrowheightgradient.fxgraph` | environment | 1 | 泥地洞穴高度漸層著色器 | 既有对照 |
| ✗版本 | `muddle.fxgraph` | effects | 1 | 泥地 dle 著色器 | 自译·含未译词元 |
| ✗版本 | `muddle2.fxgraph` | effects | 1 | 泥地 dle2 著色器 | 自译·含未译词元 |
| ✗版本 | `muddle_glowadd.fxgraph` | effects | 1 | 泥地 dle 發光疊加著色器 | 自译·含未译词元 |
| ✗版本 | `muddle_scientist.fxgraph` | effects | 1 | 泥地 dlescientist 著色器 | 自译·含未译词元 |
| ✗版本 | `muddlealpha.fxgraph` | effects | 1 | 泥地 dle 透明著色器 | 自译·含未译词元 |
| ✗版本 | `muddledistortion_byalpha.fxgraph` | effects | 1 | 泥地 dle 扭曲按透明著色器 | 自译·含未译词元 |
| ✗版本 | `muddlepos.fxgraph` | effects | 2 | 泥地 dlepos 著色器 | 自译·含未译词元 |
| ✗版本 | `muddlepos_byalpha.fxgraph` | effects | 1 | 泥地 dlepos 按透明著色器 | 自译·含未译词元 |
| ✗版本 | `muddlepos_bymask.fxgraph` | effects | 1 | 泥地 dlepos 依遮罩著色器 | 自译·含未译词元 |
| ✗版本 | `muddlepos_masked.fxgraph` | effects | 1 | 泥地 dlepos 遮罩著色器 | 自译·含未译词元 |
| ✗版本 | `muddlepos_sine.fxgraph` | effects | 1 | 泥地 dleposs 內 e 著色器 | 自译·含未译词元 |
| ✗版本 | `muddlepos_sphereinfluence.fxgraph` | effects | 1 | 泥地 dlepos 球體內 fluence 著色器 | 自译·含未译词元 |
| ✗版本 | `muddlepos_tex.fxgraph` | effects | 1 | 泥地 dlepos 紋理著色器 | 自译·含未译词元 |
| ✗版本 | `muddlepos_tex_uv.fxgraph` | effects | 1 | 泥地 dlepos 紋理 UV 著色器 | 自译·含未译词元 |
| ✗版本 | `muddlepos_wp.fxgraph` | effects | 1 | 泥地 dlepos 世界位置著色器 | 自译·含未译词元 |
| ✗版本 | `muddleposbytex.fxgraph` | effects | 1 | 泥地 dlepos 依紋理著色器 | 自译·含未译词元 |
| ✗版本 | `muddlepospulse.fxgraph` | effects | 1 | 泥地 dlepos 脈衝著色器 | 自译·含未译词元 |
| ✗版本 | `muddletex.fxgraph` | effects | 1 | 混合紋理著色器 | 自译(词表) |
| ✗版本 | `muddletex2.fxgraph` | effects | 3 | 混合紋理 2 著色器 | 自译(词表) |
| ✗版本 | `muddletex_byalpha.fxgraph` | effects | 2 | 混合紋理按透明著色器 | 自译(词表) |
| ✗版本 | `muddletex_bylifetime.fxgraph` | effects | 1 | 混合紋理依生命期著色器 | 自译(词表) |
| ✗版本 | `muddletex_byuvmask.fxgraph` | effects | 1 | 混合紋理依 UV 遮罩著色器 | 自译(词表) |
| ✗版本 | `muddletex_extra.fxgraph` | effects | 1 | 混合紋理額外著色器 | 自译(词表) |
| ✅ | `muddletex_flow.fxgraph` | effects | 1 | 混合紋理流動著色器 | 自译(词表) |
| ✗版本 | `muddletex_flowbyalpha.fxgraph` | effects | 1 | 混合紋理流動按透明著色器 | 自译(词表) |
| ✗版本 | `muddletex_flowbytime.fxgraph` | effects | 1 | 混合紋理流動隨時間著色器 | 自译(词表) |
| ✗版本 | `muddletex_randomseed.fxgraph` | effects | 2 | 混合紋理隨機種子著色器 | 自译(词表) |
| ✅ | `muddletex_screenspace.fxgraph` | effects | 1 | 混合紋理螢幕空間著色器 | 自译(词表) |
| ✗版本 | `muddletex_ws.fxgraph` | effects | 1 | 混合紋理 ws 著色器 | 自译·含未译词元 |
| ✗版本 | `muddletexflipbook.fxgraph` | effects | 1 | 混合紋理翻書動畫著色器 | 自译(词表) |
| ✗版本 | `muddletexvariance.fxgraph` | effects | 1 | 混合紋理差著色器 | 自译(词表) |
| ✗P0 | `mudflow.fxgraph` | effects | 1 | 泥地流動著色器 | 自译(词表) |
| ✅ | `mudflowmap.fxgraph` | effects | 1 | 泥地流動貼圖著色器 | 自译(词表) |
| ✗版本 | `mudlevelraise.fxgraph` | effects | 1 | 泥地位 raise 著色器 | 自译·含未译词元 |
| ✗版本 | `mudmeshadvection.fxgraph` | effects | 1 | 泥地網格 advection 著色器 | 自译·含未译词元 |
| ✗版本 | `mudparticleadvection.fxgraph` | effects | 1 | 泥地粒子 advection 著色器 | 自译·含未译词元 |
| ✗版本 | `mudpool.fxgraph` | effects | 1 | 泥地 pool 著色器 | 自译·含未译词元 |
| ✗版本 | `mul_lite.fxgraph` | effects | 1 | mul 精簡著色器 | 自译·含未译词元 |
| ✗版本 | `multiply_alpha.fxgraph` | effects | 1 | 相乘透明著色器 | 自译(词表) |
| ✗版本 | `multiply_alpha_prelight.fxgraph` | effects | 1 | 相乘透明前置光照著色器 | 自译(词表) |
| ✗版本 | `multiplycolor.fxgraph` | effects | 1 | 相乘色著色器 | 自译(词表) |
| ✗版本 | `multiplytattoo.fxgraph` | effects | 1 | 相乘 tat 至 o 著色器 | 自译·含未译词元 |
| ✗版本 | `multiplytexalpha.fxgraph` | effects | 2 | 相乘紋理透明著色器 | 自译(词表) |
| ✗版本 | `multiplytexalphamuddle.fxgraph` | effects | 1 | 相乘紋理透明泥地 dle 著色器 | 自译·含未译词元 |
| ✗版本 | `multiplytexalphamuddle_clamp.fxgraph` | effects | 1 | 相乘紋理透明泥地 dle 鉗制著色器 | 自译·含未译词元 |
| ✗版本 | `multiplytexalphamuddlescalemoveuv.fxgraph` | effects | 1 | 相乘紋理透明泥地 dle 縮放移 UV 著色器 | 自译·含未译词元 |
| ✗版本 | `multiplytexalphascalemoveuv.fxgraph` | effects | 1 | 相乘紋理透明縮放移 UV 著色器 | 自译(词表) |
| ✗版本 | `multiplytexalphascalex_byalpha.fxgraph` | effects | 1 | 相乘紋理透明縮放 x 按透明著色器 | 自译·含未译词元 |
| ✗版本 | `multiplytexalphascaley_byalpha.fxgraph` | effects | 1 | 相乘紋理透明縮放 y 按透明著色器 | 自译·含未译词元 |
| ✗版本 | `multiplytexheight.fxgraph` | effects | 1 | 相乘紋理高度著色器 | 自译(词表) |
| ✗版本 | `multiplytexture.fxgraph` | effects | 1 | 相乘紋理著色器 | 自译(词表) |
| ✗P0 | `multiuv_detailblend.fxgraph` | environment | 1 | 多重 UV 細節混合著色器 | 自译(词表) |
| ✗版本 | `mushroom_end.fxgraph` | effects | 1 | mushroom 結束著色器 | 自译·含未译词元 |
| ✗版本 | `mushroom_glow.fxgraph` | effects | 1 | mushroom 發光著色器 | 自译·含未译词元 |
| ✗版本 | `mystic_glow.fxgraph` | effects | 1 | mystic 發光著色器 | 自译·含未译词元 |
| ✗版本 | `nano_mask_anim.fxgraph` | effects | 1 | na 不遮罩 anim 著色器 | 自译·含未译词元 |
| ✗经济 | `necromantle_reveal.fxgraph` | effects | 1 | necromantle 顯現著色器 | 自译·含未译词元 |
| ✗P0 | `needle_clock_direction_tlf.fxgraph` | effects | 1 | needlec 鎖定方向軌跡生命著色器 | 自译·含未译词元 |
| ✅ | `needle_fade.fxgraph` | effects | 1 | needle 淡出著色器 | 自译·含未译词元 |
| ✗版本 | `neuron_cloud.fxgraph` | effects | 1 | neuron 雲著色器 | 自译·含未译词元 |
| ✗版本 | `neuron_streamc.fxgraph` | effects | 1 | neuronstreamc 著色器 | 自译·含未译词元 |
| ✗版本 | `no_emissive.fxgraph` | effects | 1 | 不自發光著色器 | 自译(词表) |
| ✗版本 | `no_emissive_fade.fxgraph` | effects | 1 | 不自發光淡出著色器 | 自译(词表) |
| ✗版本 | `noisebasedemissive.fxgraph` | effects | 1 | 噪聲基礎 d 自發光著色器 | 自译·含未译词元 |
| ✗版本 | `nolighting.fxgraph` | effects | 1 | 不光內 g 著色器 | 自译·含未译词元 |
| ✗版本 | `nomipmaps.fxgraph` | effects | 1 | 不 MIP 貼圖 s 著色器 | 自译·含未译词元 |
| ✗版本 | `nooutline.fxgraph` | effects | 1 | 不外線著色器 | 自译(词表) |
| ✗版本 | `noplayerlightshadow.fxgraph` | effects | 1 | 不 player 光 hadow 著色器 | 自译·含未译词元 |
| ✗版本 | `normal_2ndpass.fxgraph` | effects | 2 | 正常 2 nd 遍著色器 | 自译·含未译词元 |
| ✗版本 | `normal_add.fxgraph` | effects | 1 | 正常疊加著色器 | 自译(词表) |
| ✗版本 | `normal_flip.fxgraph` | effects | 1 | 正常 flip 著色器 | 自译·含未译词元 |
| ✗版本 | `normal_mask.fxgraph` | effects | 1 | 正常遮罩著色器 | 自译(词表) |
| ✗P0 | `normal_sample_tex.fxgraph` | effects+leagues | 13 | 正常採樣紋理著色器 | 自译(词表) |
| ✅ | `normal_texturestatic.fxgraph` | effects | 1 | 正常靜態紋理著色器 | 自译(词表) |
| ✗P0 | `normaldetail_blooddrying.fxgraph` | effects | 1 | 正常細節血液 dry 內 g 著色器 | 自译·含未译词元 |
| ✗P0 | `normaldetail_blooddrying_noshatter.fxgraph` | effects | 1 | 正常細節血液 dry 內 g 不碎裂著色器 | 自译·含未译词元 |
| ✗P0 | `normaldetail_blooddrying_timeline.fxgraph` | effects | 1 | 正常細節血液 dry 內 g 時間軸著色器 | 自译·含未译词元 |
| ✗版本 | `normaldetail_tex.fxgraph` | effects | 2 | 正常細節紋理著色器 | 自译(词表) |
| ✗版本 | `normaldetail_tex_alpha.fxgraph` | effects | 1 | 正常細節紋理透明著色器 | 自译(词表) |
| ✗经济 | `normaldetail_tex_prelight.fxgraph` | effects | 1 | 正常細節紋理前置光照著色器 | 自译(词表) |
| ✗版本 | `normalglossspec.fxgraph` | effects | 1 | 正常光澤高光著色器 | 自译(词表) |
| ✗版本 | `normalmap.fxgraph` | effects | 1 | 正常貼圖著色器 | 自译(词表) |
| ✗版本 | `normalonly.fxgraph` | effects | 2 | 正常僅著色器 | 自译(词表) |
| ✗版本 | `normalonly_2ndpass.fxgraph` | effects | 1 | 正常僅 2 nd 遍著色器 | 自译·含未译词元 |
| ✗版本 | `normalscale.fxgraph` | effects | 1 | 正常縮放著色器 | 自译(词表) |
| ✗版本 | `normalscale_byalpha.fxgraph` | effects | 1 | 正常縮放按透明著色器 | 自译(词表) |
| ✗版本 | `normaltex.fxgraph` | effects | 1 | 正常紋理著色器 | 自译(词表) |
| ✗版本 | `normalvariancetoroughness.fxgraph` | effects | 1 | 正常差至粗糙 ness 著色器 | 自译·含未译词元 |
| ✗版本 | `noterraineffects.fxgraph` | effects | 1 | 不 ter 降雨 effects 著色器 | 自译·含未译词元 |
| ✗版本 | `numberofsoulsctrls.fxgraph` | effects | 1 | numberof 靈魂 s 控制著色器 | 自译·含未译词元 |
| ✗版本 | `object_mask.fxgraph` | effects | 1 | 物體遮罩著色器 | 自译(词表) |
| ✗版本 | `objectpreset.fxgraph` | effects | 1 | 物體 preset 著色器 | 自译·含未译词元 |
| ✅ | `objectscale_tochannel.fxgraph` | effects | 1 | 物體縮放寫入通道著色器 | 自译(词表) |
| ✗P0 | `offsetalong.fxgraph` | effects | 1 | 偏移沿著色器 | 自译(词表) |
| ✗P0/版本 | `offsetlocal.fxgraph` | effects | 5 | 偏移局部著色器 | 自译(词表) |
| ✗P0 | `offsetlocal_animated.fxgraph` | effects | 1 | 偏移局部動畫著色器 | 自译(词表) |
| ✗P0 | `offsetlocal_flip_detection.fxgraph` | effects | 1 | 偏移局部 flipdetection 著色器 | 自译·含未译词元 |
| ✗P0 | `offsetlocal_reversebone.fxgraph` | effects | 1 | 偏移局部 reverse 骨著色器 | 自译·含未译词元 |
| ✗P0 | `offsetparticlephasebygroupid.fxgraph` | effects | 2 | 偏移粒子 phase 依群組 id 著色器 | 自译·含未译词元 |
| ✗P0 | `offsetsphere.fxgraph` | effects | 1 | 偏移球體著色器 | 自译(词表) |
| ✗版本 | `offsetuvtilebyposition.fxgraph` | environment | 1 | 依位置偏移 UV 著色器 | 既有对照 |
| ✗版本 | `offsetworld.fxgraph` | effects | 1 | 偏移世界著色器 | 自译(词表) |
| ✗版本 | `oil_coat.fxgraph` | effects | 1 | 油 coat 著色器 | 自译·含未译词元 |
| ✗版本 | `oil_ground.fxgraph` | effects | 1 | 油地面著色器 | 自译(词表) |
| ✗版本 | `oilground.fxgraph` | effects | 1 | 油地面著色器 | 自译(词表) |
| ✗P2 | `oilground_abyssal.fxgraph` | effects | 1 | 油地面深淵 al 著色器 | 自译·含未译词元 |
| ✗P2 | `oilground_divine.fxgraph` | effects | 1 | 油地面神聖著色器 | 自译(词表) |
| ✗P2 | `oilground_verisium.fxgraph` | effects | 1 | 油地面 verisium 著色器 | 自译·含未译词元 |
| ✗版本 | `oilskin.fxgraph` | effects | 1 | 油皮膚著色器 | 自译(词表) |
| ✗版本 | `oilsparks.fxgraph` | effects | 1 | 油火花著色器 | 自译(词表) |
| ✗版本 | `omnilight.fxgraph` | effects | 1 | omni 光著色器 | 自译·含未译词元 |
| ✗版本 | `onlycullsome.fxgraph` | effects | 1 | 僅 cullsome 著色器 | 自译·含未译词元 |
| ✗P0 | `opaquecrystal.fxgraph` | effects | 1 | 不透明晶體著色器 | 自译(词表) |
| ✗版本 | `openoceanwaves.fxgraph` | effects | 1 | ope 不 cean 波著色器 | 自译·含未译词元 |
| ✗P0 | `openwound.fxgraph` | effects | 1 | openwound 著色器 | 自译·含未译词元 |
| ✗P0 | `optical_emission.fxgraph` | effects | 1 | o 點 icalemission 著色器 | 自译·含未译词元 |
| ✗版本 | `orb_crack.fxgraph` | effects | 1 | orb 裂紋著色器 | 自译·含未译词元 |
| ✗P0 | `orb_rotate.fxgraph` | effects | 1 | orb 旋轉著色器 | 自译·含未译词元 |
| ✗版本 | `oreal.fxgraph` | effects | 2 | oreal 著色器 | 自译·含未译词元 |
| ✗版本 | `oriathpet_emissive.fxgraph` | effects | 1 | oriathpet 自發光著色器 | 自译·含未译词元 |
| ✗P2 | `orientedflowtex.fxgraph` | environment | 1 | oriented 流動紋理著色器 | 自译·含未译词元 |
| ✗P0 | `orienttovelocity.fxgraph` | effects | 2 | orient 至速度著色器 | 自译·含未译词元 |
| ✗P0 | `oshabiboss_tree_phaseshift.fxgraph` | effects | 1 | oshabiboss 樹木 phaseshift 著色器 | 自译·含未译词元 |
| ✗版本 | `overlay.fxgraph` | effects | 1 | 疊加著色器 | 自译(词表) |
| ✗版本 | `override_pass2_albedo_only.fxgraph` | effects | 1 | 覆寫遍 2 反照率僅著色器 | 自译(词表) |
| ✗版本 | `override_pass2_normal_only.fxgraph` | effects | 1 | 覆寫遍 2 正常僅著色器 | 自译(词表) |
| ✅ | `parallax_vampiric_eye.fxgraph` | effects | 1 | 視差 vampiriceye 著色器 | 自译·含未译词元 |
| ✗版本 | `parallaxdecal.fxgraph` | effects | 1 | 視差貼花著色器 | 自译(词表) |
| ✗版本 | `parallaxdecal_scaleable.fxgraph` | effects | 1 | 視差貼花縮放 able 著色器 | 自译·含未译词元 |
| ✗版本 | `parallaxdecalfade.fxgraph` | effects | 1 | 視差貼花淡出著色器 | 自译(词表) |
| ✗经济/版本 | `parallaxuvspace.fxgraph` | effects | 3 | 視差 UVpace 著色器 | 自译·含未译词元 |
| ✗版本/P0 | `parallaxuvspacecontactfade.fxgraph` | effects | 2 | 視差 UVpace 接觸淡出著色器 | 自译·含未译词元 |
| ✗版本 | `parasite_infested_secondpass.fxgraph` | effects | 1 | parasite 內 fested 第二遍著色器 | 自译·含未译词元 |
| ✗P0 | `particle_connectionemissionpoint.fxgraph` | effects | 2 | 粒子 connecti 單 missionpo 內 t 著色器 | 自译·含未译词元 |
| ✗P0 | `particle_connectionemissionpoint_clamped.fxgraph` | effects | 1 | 粒子 connecti 單 missionpo 內 t 鉗制 ed 著色器 | 自译·含未译词元 |
| ✗版本 | `particle_connectionline.fxgraph` | effects | 1 | 粒子 connection 線著色器 | 自译·含未译词元 |
| ✗P0 | `particle_connectionmesh.fxgraph` | effects | 1 | 粒子 connection 網格著色器 | 自译·含未译词元 |
| ✗P0/版本 | `particle_connectionpoint.fxgraph` | effects | 2 | 粒子 connectionpo 內 t 著色器 | 自译·含未译词元 |
| ◐1/2 | `particle_fadectrl.fxgraph` | effects | 2 | 粒子淡出控制著色器 | 自译(词表) |
| ✗版本 | `particle_opacitycorrection.fxgraph` | effects | 1 | 粒子不透明 cor 矩形 ion 著色器 | 自译·含未译词元 |
| ✗P0 | `particle_windctrl .fxgraph` | effects | 2 | 粒子風控制著色器 | 自译(词表) |
| ✅ | `particlefadeout_ctrl.fxgraph` | effects | 1 | 粒子淡出外控制著色器 | 自译(词表) |
| ✗版本 | `particlegroudcollision.fxgraph` | effects | 1 | 粒子 groud 色 lision 著色器 | 自译·含未译词元 |
| ✗版本 | `particleorientfix.fxgraph` | effects | 1 | 粒子 orient 修正著色器 | 自译·含未译词元 |
| ✗版本 | `particlerandomorientation.fxgraph` | effects | 1 | 粒子隨機 orientation 著色器 | 自译·含未译词元 |
| ✗版本 | `particlescamerafade.fxgraph` | effects | 1 | 粒子相機淡出著色器 | 自译(词表) |
| ✗P0 | `particlesemissionctrl.fxgraph` | effects | 1 | 粒子 emission 控制著色器 | 自译·含未译词元 |
| ✗版本 | `pb_poisonous_lvl.fxgraph` | effects | 1 | pb 毒 ouslvl 著色器 | 自译·含未译词元 |
| ✗版本 | `pbr_normalaogloss.fxgraph` | effects | 1 | PBR 正常環境光遮蔽光澤著色器 | 自译(词表) |
| ✗版本 | `pbrspeccolouraogloss_maskedblend.fxgraph` | effects | 1 | PBR 高光色環境光遮蔽光澤遮罩混合著色器 | 自译(词表) |
| ✗版本 | `pbrspeccolouraoglossalpha.fxgraph` | effects | 1 | PBR 高光色環境光遮蔽光澤透明著色器 | 自译(词表) |
| ✗版本 | `pbrspeccolouraoglossspecderivedalpha.fxgraph` | effects | 1 | PBR 高光色環境光遮蔽光澤高光 derived 透明著色器 | 自译·含未译词元 |
| ✗版本 | `pce_digsiteedge.fxgraph` | environment | 1 | pcedigsite 邊緣著色器 | 自译·含未译词元 |
| ✗P0 | `pce_sedimentgradient.fxgraph` | environment | 1 | pcese 昏暗 ent 漸層著色器 | 自译·含未译词元 |
| ✗经济 | `pcr_speculariridescence.fxgraph` | environment | 1 | pcr 高光 iridescence 著色器 | 自译·含未译词元 |
| ✅ | `peremission_emissivehueshift.fxgraph` | effects | 1 | 每 emission 自發光色調偏移著色器 | 自译·含未译词元 |
| ✗版本 | `perparticle_albedo2colors.fxgraph` | effects | 1 | 每粒子反照率 2 色 s 著色器 | 自译·含未译词元 |
| ✗经济 | `perparticle_albedo2colors_tex.fxgraph` | effects | 1 | 每粒子反照率 2 色 s 紋理著色器 | 自译·含未译词元 |
| ✗版本 | `perparticle_albedohueshift.fxgraph` | effects | 2 | 每粒子反照率色調偏移著色器 | 自译(词表) |
| ✗版本 | `perparticle_albedomulti.fxgraph` | effects | 1 | 每粒子反照率多重著色器 | 自译(词表) |
| ✅ | `perparticle_albedomulti_tex.fxgraph` | effects | 1 | 每粒子反照率多重紋理著色器 | 自译(词表) |
| ✗版本 | `perparticle_albedosaturation.fxgraph` | effects | 2 | 每粒子反照率飽和度著色器 | 自译(词表) |
| ✗版本 | `perparticle_albedosaturation_prelightfinal.fxgraph` | effects | 1 | 每粒子反照率飽和度前置光照最終著色器 | 自译(词表) |
| ✗版本 | `perparticle_albedosinebrightness.fxgraph` | effects | 1 | 每粒子反照率 s 內 e 明亮 ness 著色器 | 自译·含未译词元 |
| ✗版本 | `perparticle_alphamulti.fxgraph` | effects | 1 | 每粒子透明多重著色器 | 自译(词表) |
| ✅ | `perparticle_alphamulti_tex.fxgraph` | effects | 1 | 每粒子透明多重紋理著色器 | 自译(词表) |
| ✗版本 | `perparticle_emissivehueshift.fxgraph` | effects | 1 | 每粒子自發光色調偏移著色器 | 自译(词表) |
| ✗版本 | `perparticle_emissivehueshift_prelight.fxgraph` | effects | 1 | 每粒子自發光色調偏移前置光照著色器 | 自译(词表) |
| ✗版本 | `perparticle_emissivemulti.fxgraph` | effects | 1 | 每粒子自發光多重著色器 | 自译(词表) |
| ✗版本 | `perparticle_emissivemulti_prelight.fxgraph` | effects | 1 | 每粒子自發光多重前置光照著色器 | 自译(词表) |
| ✅ | `perparticle_emissivemulti_tex.fxgraph` | effects | 1 | 每粒子自發光多重紋理著色器 | 自译(词表) |
| ✗版本 | `perparticle_emissivesaturation.fxgraph` | effects | 1 | 每粒子自發光飽和度著色器 | 自译(词表) |
| ✗版本 | `perparticle_emissivesaturation_prelight.fxgraph` | effects | 1 | 每粒子自發光飽和度前置光照著色器 | 自译(词表) |
| ✗版本 | `perparticle_emissivesolidcolor.fxgraph` | effects | 1 | 每粒子自發光實體色著色器 | 自译(词表) |
| ✗版本 | `perparticle_specularhueshift.fxgraph` | effects | 1 | 每粒子高光色調偏移著色器 | 自译(词表) |
| ✗版本 | `perparticle_specularhueshift_prelight.fxgraph` | effects | 1 | 每粒子高光色調偏移前置光照著色器 | 自译(词表) |
| ✗版本 | `perparticle_ssshueshift.fxgraph` | effects | 1 | 每粒子次表面散射色調偏移著色器 | 自译(词表) |
| ✗版本 | `perparticle_sssmulti.fxgraph` | effects | 1 | 每粒子次表面散射相乘著色器 | 自译(词表) |
| ✗版本 | `perparticle_ssssaturation.fxgraph` | effects | 1 | 每粒子次表面散射飽和度著色器 | 自译(词表) |
| ✗版本 | `perparticle_stepangle.fxgraph` | effects | 1 | 每粒子階 angle 著色器 | 自译·含未译词元 |
| ✗版本 | `perparticle_umove.fxgraph` | effects | 1 | 每粒子 u 移動著色器 | 自译·含未译词元 |
| ✗版本 | `perparticle_uscale.fxgraph` | effects | 1 | 每粒子 u 縮放著色器 | 自译·含未译词元 |
| ✗版本 | `perparticle_uvrotate.fxgraph` | effects | 1 | 每粒子 UV 旋轉著色器 | 自译(词表) |
| ✗版本 | `perparticle_vmove.fxgraph` | effects | 1 | 每粒子 v 移動著色器 | 自译·含未译词元 |
| ✗版本 | `perparticle_vscale.fxgraph` | effects | 1 | 每粒子 v 縮放著色器 | 自译·含未译词元 |
| ✗版本 | `petrfied_firstpass.fxgraph` | effects | 1 | petrfied 首遍著色器 | 自译·含未译词元 |
| ✗版本 | `phase.fxgraph` | effects | 1 | phase 著色器 | 自译·含未译词元 |
| ✗版本 | `physics_lifetime_mass.fxgraph` | effects | 1 | physics 生命期 mass 著色器 | 自译·含未译词元 |
| ✗P0 | `pin_highlight.fxgraph` | effects | 1 | p 內高光著色器 | 自译·含未译词元 |
| ✗版本 | `pipeliquid.fxgraph` | effects | 1 | pipe 液體著色器 | 自译·含未译词元 |
| ✗版本 | `pivottex.fxgraph` | effects | 1 | 軸心紋理著色器 | 自译(词表) |
| ✗版本 | `pivottex_midnightpact.fxgraph` | effects | 1 | 軸心紋理 midnightpact 著色器 | 自译·含未译词元 |
| ✗版本 | `planetparallax.fxgraph` | effects | 1 | 面 t 視差著色器 | 自译·含未译词元 |
| ✗版本 | `planetransition.fxgraph` | effects | 1 | 面過渡著色器 | 自译(词表) |
| ✗版本 | `planetransition_fade.fxgraph` | effects | 1 | 面過渡淡出著色器 | 自译(词表) |
| ✗版本 | `planetransition_fade2_prelight.fxgraph` | effects | 1 | 面過渡淡出 2 前置光照著色器 | 自译(词表) |
| ✗版本 | `planetransition_fade_prelight.fxgraph` | effects | 1 | 面過渡淡出前置光照著色器 | 自译(词表) |
| ✗P0 | `planetransition_npc.fxgraph` | effects | 1 | 面過渡 npc 著色器 | 自译·含未译词元 |
| ✗P0 | `planetransition_specificobj_prelight.fxgraph` | effects | 1 | 面過渡高光 ificobj 前置光照著色器 | 自译·含未译词元 |
| ✗版本 | `planetransition_warp.fxgraph` | effects | 1 | 面過渡扭曲著色器 | 自译(词表) |
| ✗版本 | `platonicemissive.fxgraph` | effects | 1 | pla 至 n 冰 missive 著色器 | 自译·含未译词元 |
| ✗版本 | `playerpositionglow.fxgraph` | effects | 1 | player 位置發光著色器 | 自译·含未译词元 |
| ✗P0 | `playerproximityblend.fxgraph` | effects | 1 | playerproximity 混合著色器 | 自译·含未译词元 |
| ✗版本/P0 | `plexus.fxgraph` | effects | 2 | plexus 著色器 | 自译·含未译词元 |
| ✗版本 | `plexus_touch_grd.fxgraph` | effects | 1 | plexus 至 uch 地面著色器 | 自译·含未译词元 |
| ✗版本 | `plexusx3.fxgraph` | effects | 2 | plexusx3 著色器 | 自译·含未译词元 |
| ✗版本 | `pluse.fxgraph` | effects | 1 | pluse 著色器 | 自译·含未译词元 |
| ✗P0 | `pointattraction_lifetime.fxgraph` | effects | 1 | po 內 tattraction 生命期著色器 | 自译·含未译词元 |
| ✗P0 | `pointemitter.fxgraph` | effects | 1 | 點發射器著色器 | 自译(词表) |
| ✗P0 | `pointon_animatedmesh.fxgraph` | effects | 1 | po 入 n 動畫網格著色器 | 自译·含未译词元 |
| ✗P0 | `pointon_boneindex.fxgraph` | effects | 1 | po 入 n 骨內 dex 著色器 | 自译·含未译词元 |
| ✗P0 | `pointon_circle.fxgraph` | effects | 1 | po 入 n 圓著色器 | 自译·含未译词元 |
| ✗P0 | `pointon_sphere.fxgraph` | effects | 1 | po 入 n 球體著色器 | 自译·含未译词元 |
| ✗P0 | `pointon_tube.fxgraph` | effects | 1 | po 入 ntube 著色器 | 自译·含未译词元 |
| ✗版本 | `poisonarrow.fxgraph` | effects | 1 | 毒 arrow 著色器 | 自译·含未译词元 |
| ✗版本 | `poisoned_secondpass.fxgraph` | effects | 1 | 毒 ed 第二遍著色器 | 自译·含未译词元 |
| ✗P0 | `poisonliquid.fxgraph` | effects | 3 | 毒液體著色器 | 自译(词表) |
| ✗P0 | `portal.fxgraph` | effects | 1 | 傳送門著色器 | 自译(词表) |
| ✗版本 | `portal_bgc.fxgraph` | effects | 1 | 傳送門 bgc 著色器 | 自译·含未译词元 |
| ✗版本 | `portal_core.fxgraph` | effects | 1 | 傳送門核心著色器 | 自译(词表) |
| ✗版本 | `portal_edge.fxgraph` | effects | 1 | 傳送門邊緣著色器 | 自译(词表) |
| ✗版本/P0 | `portal_fade.fxgraph` | effects | 2 | 傳送門淡出著色器 | 自译(词表) |
| ✗P0 | `portal_fadeout_timeline.fxgraph` | effects | 1 | 傳送門淡出外時間軸著色器 | 自译(词表) |
| ✗版本 | `portal_frame.fxgraph` | effects | 1 | 傳送門幀著色器 | 自译(词表) |
| ✗版本 | `portal_glowbase.fxgraph` | effects | 1 | 傳送門發光基礎著色器 | 自译(词表) |
| ✗版本 | `portal_glowrunes.fxgraph` | effects | 1 | 傳送門發光符文 s 著色器 | 自译·含未译词元 |
| ✗版本 | `portal_onoff.fxgraph` | effects | 1 | 傳送門 o 不 ff 著色器 | 自译·含未译词元 |
| ✗P0 | `portal_particlelock.fxgraph` | effects | 1 | 傳送門粒子鎖定著色器 | 自译(词表) |
| ✗P1 | `portal_pbr_inneruv.fxgraph` | effects | 1 | 傳送門 PBR 內部 UV 著色器 | 自译(词表) |
| ✗版本 | `portal_ringc.fxgraph` | effects | 1 | 傳送門環 c 著色器 | 自译·含未译词元 |
| ✗P0 | `portalchaintentacle.fxgraph` | effects | 1 | 傳送門連鎖 tentacle 著色器 | 自译·含未译词元 |
| ✅ | `portalcore.fxgraph` | effects | 1 | 傳送門核心著色器 | 自译(词表) |
| ✗P0 | `portalfade.fxgraph` | effects | 1 | 傳送門淡出著色器 | 自译(词表) |
| ✗P0 | `portalmetalfade.fxgraph` | effects | 1 | 傳送門金屬淡出著色器 | 自译(词表) |
| ✗P0 | `portalopen.fxgraph` | effects | 1 | 傳送門 open 著色器 | 自译·含未译词元 |
| ✗P0 | `positionlock.fxgraph` | effects | 1 | 位置鎖定著色器 | 自译(词表) |
| ✗P0 | `positionlock_toobject.fxgraph` | effects | 1 | 位置鎖定至物體著色器 | 自译(词表) |
| ✗版本 | `possessed.fxgraph` | effects | 1 | possessed 著色器 | 自译·含未译词元 |
| ✗版本 | `postfx_emitblur.fxgraph` | effects | 1 | post 特效發射模糊著色器 | 自译·含未译词元 |
| ✗P0 | `postfx_trailphase_blur.fxgraph` | effects | 1 | post 特效軌跡相位模糊著色器 | 自译·含未译词元 |
| ✗版本 | `powerfade.fxgraph` | effects | 1 | power 淡出著色器 | 自译·含未译词元 |
| ✗版本 | `previewtrail.fxgraph` | effects | 1 | pre 視角軌跡著色器 | 自译·含未译词元 |
| ✗P0 | `pri_sunkengradient.fxgraph` | environment | 1 | pri 日 ken 漸層著色器 | 自译·含未译词元 |
| ✗版本 | `pri_surfacedust.fxgraph` | environment | 1 | pri 面塵土著色器 | 自译·含未译词元 |
| ✗P0 | `pri_wastegradient.fxgraph` | environment | 1 | priwaste 漸層著色器 | 自译·含未译词元 |
| ✗P0 | `primarydot.fxgraph` | effects | 1 | primary 點著色器 | 自译·含未译词元 |
| ✅ | `projectile_velocity_scroll.fxgraph` | effects | 1 | 投射 ile 速度捲動著色器 | 自译·含未译词元 |
| ✗版本 | `projectivecracks.fxgraph` | effects | 1 | 投射 ive 裂紋著色器 | 自译·含未译词元 |
| ✗版本 | `projectivecracks_glow.fxgraph` | effects | 1 | 投射 ive 裂紋發光著色器 | 自译·含未译词元 |
| ✗版本 | `projectiveflipbook.fxgraph` | effects | 1 | 投射 ive 翻書動畫著色器 | 自译·含未译词元 |
| ✗版本 | `projectiveuv_accurate.fxgraph` | effects | 1 | 投射 iveUVaccurate 著色器 | 自译·含未译词元 |
| ✗版本 | `projectiveuvs.fxgraph` | effects | 1 | 投射 iveUV 著色器 | 自译·含未译词元 |
| ✗版本 | `projectiveuvs_scroll.fxgraph` | effects | 1 | 投射 iveUV 捲動著色器 | 自译·含未译词元 |
| ✗版本 | `projectiveuvs_wtfinal.fxgraph` | effects | 1 | 投射 iveUVwt 最終著色器 | 自译·含未译词元 |
| ✗版本 | `projectivevertical.fxgraph` | effects | 1 | 投射 ive 垂直著色器 | 自译·含未译词元 |
| ✗版本 | `projectuv_multiplytexalpha.fxgraph` | effects | 2 | 投射 UV 相乘紋理透明著色器 | 自译(词表) |
| ✗版本 | `projectuv_multiplytexalpha_muddle.fxgraph` | effects | 1 | 投射 UV 相乘紋理透明泥地 dle 著色器 | 自译·含未译词元 |
| ✗版本 | `projectuv_multiplytexalphaws.fxgraph` | effects | 1 | 投射 UV 相乘紋理透明著色器 | 自译(词表) |
| ✗P0 | `proximityblend.fxgraph` | effects | 1 | proximity 混合著色器 | 自译·含未译词元 |
| ✗P0 | `proximityemissivemulti.fxgraph` | effects | 1 | proximity 自發光多重著色器 | 自译·含未译词元 |
| ✗版本 | `prtcl_pbr_alpha.fxgraph` | effects | 1 | prtclPBR 透明著色器 | 自译·含未译词元 |
| ✗版本 | `prtcl_pbrspeccolouraoglossalpha.fxgraph` | effects | 1 | prtclPBR 高光色環境光遮蔽光澤透明著色器 | 自译·含未译词元 |
| ✅ | `puddles_blendground.fxgraph` | environment | 1 | puddles 混合地面著色器 | 自译·含未译词元 |
| ✗版本 | `pulseglow.fxgraph` | effects | 1 | 脈衝發光著色器 | 自译(词表) |
| ✗版本 | `pulsingfrenelglowlinear.fxgraph` | effects | 1 | puls 內 gfrenel 發光線 ar 著色器 | 自译·含未译词元 |
| ✗版本 | `pulsingfresnelglow.fxgraph` | effects | 1 | puls 內 g 菲涅爾發光著色器 | 自译·含未译词元 |
| ✗版本 | `pulsingglow.fxgraph` | effects | 2 | puls 內 g 發光著色器 | 自译·含未译词元 |
| ✗P0 | `pxl_mask_fresnel.fxgraph` | effects | 1 | 像素遮罩菲涅爾著色器 | 自译(词表) |
| ✗P0 | `pxl_mask_normalaxis.fxgraph` | effects | 2 | 像素遮罩正常 axis 著色器 | 自译·含未译词元 |
| ✗P0 | `pxl_mask_objectaxis.fxgraph` | effects | 1 | 像素遮罩物體軸著色器 | 自译(词表) |
| ✗P0 | `pxl_mask_objectaxis_move.fxgraph` | effects | 1 | 像素遮罩物體軸移動著色器 | 自译(词表) |
| ✗P0 | `pxl_mask_sphere.fxgraph` | effects | 2 | 像素遮罩球體著色器 | 自译(词表) |
| ✗P0 | `pxl_mask_sphere_custom.fxgraph` | effects | 1 | 像素遮罩球體自訂著色器 | 自译(词表) |
| ✗P0 | `pxl_mask_sphere_texfinal.fxgraph` | effects | 1 | 像素遮罩球體最終紋理著色器 | 自译(词表) |
| ✅ | `pxl_mask_texture.fxgraph` | effects | 3 | 像素遮罩紋理著色器 | 自译(词表) |
| ✗P0 | `pxl_mask_triplanartex.fxgraph` | effects | 3 | 像素遮罩三面紋理著色器 | 自译(词表) |
| ✗P0 | `pxl_mask_weapons.fxgraph` | effects | 1 | 像素遮罩武器 s 著色器 | 自译·含未译词元 |
| ✗P0 | `qitem_animation_timeline.fxgraph` | effects | 1 | qitem 動畫時間軸著色器 | 自译·含未译词元 |
| ✅ | `qitem_emissive_mult_tlf.fxgraph` | effects | 1 | qitem 自發光相乘軌跡生命著色器 | 自译·含未译词元 |
| ✗版本 | `qry_copperoxide.fxgraph` | environment | 1 | qrycop 每 oxide 著色器 | 自译·含未译词元 |
| ✗P1 | `qry_copperveinsblend.fxgraph` | environment | 1 | qrycop 每 ve 內 s 混合著色器 | 自译·含未译词元 |
| ✗版本 | `radial_alpha.fxgraph` | effects | 1 | 輻射透明著色器 | 自译(词表) |
| ✅ | `radial_planar_projection.fxgraph` | effects | 1 | 輻射平面投影著色器 | 自译(词表) |
| ✗版本 | `radial_playermask.fxgraph` | effects | 1 | 輻射 player 遮罩著色器 | 自译·含未译词元 |
| ✗P0/版本 | `radial_ring_sheen_texfinal.fxgraph` | effects+leagues | 3 | 輻射環 sheen 最終紋理著色器 | 自译·含未译词元 |
| ✗P0 | `radial_ring_sheen_texfinal_bytimelinefloat.fxgraph` | effects | 1 | 輻射環 sheen 最終紋理隨時間線浮點著色器 | 自译·含未译词元 |
| ✗版本 | `radialfactor.fxgraph` | effects | 1 | 輻射 fac 至 r 著色器 | 自译·含未译词元 |
| ✗版本 | `radialfade.fxgraph` | effects | 1 | 輻射淡出著色器 | 自译(词表) |
| ✗版本 | `radialfade_byluminance.fxgraph` | effects | 1 | 輻射淡出依 lu 最小 ance 著色器 | 自译·含未译词元 |
| ✗版本 | `radialglowmask.fxgraph` | effects | 1 | 輻射發光遮罩著色器 | 自译(词表) |
| ✗版本 | `radialmasknoise.fxgraph` | effects | 1 | 輻射遮罩噪聲著色器 | 自译(词表) |
| ✗版本 | `radialmudpos.fxgraph` | effects | 1 | 輻射泥地 pos 著色器 | 自译·含未译词元 |
| ✗P0 | `radialrays.fxgraph` | effects | 1 | 輻射 rays 著色器 | 自译·含未译词元 |
| ✗P0 | `radialrays_alpha_lifetime.fxgraph` | effects | 1 | 輻射 rays 透明生命期著色器 | 自译·含未译词元 |
| ✗版本 | `radialripplemuddle.fxgraph` | effects | 1 | 輻射漣漪泥地 dle 著色器 | 自译·含未译词元 |
| ✅ | `ragingspiritfade.fxgraph` | effects | 1 | rag 內 g 靈魂淡出著色器 | 自译·含未译词元 |
| ✗P0 | `rain_cascade.fxgraph` | environment | 1 | 降雨 cascade 著色器 | 自译·含未译词元 |
| ✗P0 | `rain_droplets.fxgraph` | environment | 1 | 降雨 droplets 著色器 | 自译·含未译词元 |
| ✅ | `rain_flow.fxgraph` | environment | 1 | 降雨流動著色器 | 自译(词表) |
| ✗经济 | `rain_wetness.fxgraph` | environment | 1 | 降雨濕潤著色器 | 自译(词表) |
| ✗版本 | `rainadd_ground.fxgraph` | environment | 1 | 降雨疊加地面著色器 | 既有对照 |
| ✗版本 | `rainadd_worldmask.fxgraph` | environment | 1 | 降雨疊加世界遮罩著色器 | 既有对照 |
| ✗版本 | `rainbowfresnelglow_flash.fxgraph` | effects | 1 | 降雨 bow 菲涅爾發光閃光著色器 | 自译·含未译词元 |
| ✅ | `rainpower_tochannel.fxgraph` | effects | 1 | 降雨 power 寫入通道著色器 | 自译·含未译词元 |
| ✗版本 | `rainshader.fxgraph` | environment | 1 | 降雨著色器 | 既有对照 |
| ✗版本 | `raise_tile.fxgraph` | effects | 1 | raise 平鋪著色器 | 自译·含未译词元 |
| ✗P0 | `random_hide_alpha_vtxgrp.fxgraph` | effects | 1 | 隨機隱藏透明頂點 grp 著色器 | 自译·含未译词元 |
| ✗P0 | `randommeshselection.fxgraph` | effects | 2 | 隨機網格 selection 著色器 | 自译·含未译词元 |
| ✗版本 | `randseed_projectiveuvs.fxgraph` | effects | 1 | 隨機種子投射 iveUV 著色器 | 自译·含未译词元 |
| ✗P0 | `raven_amount.fxgraph` | effects | 1 | ravenamount 著色器 | 自译·含未译词元 |
| ✗版本 | `rechargefresnel.fxgraph` | effects | 1 | recharge 菲涅爾著色器 | 自译·含未译词元 |
| ✗版本 | `redgem_custom.fxgraph` | effects | 1 | 紅寶石自訂著色器 | 自译(词表) |
| ✗版本 | `redgem_off.fxgraph` | effects | 1 | 紅寶石 off 著色器 | 自译·含未译词元 |
| ✗版本 | `redvale_blend.fxgraph` | environment | 1 | 紅谷混合著色器 | 既有对照 |
| ✗版本 | `reflective_water.fxgraph` | effects | 1 | reflective 水著色器 | 自译·含未译词元 |
| ✗版本 | `refraction.fxgraph` | effects | 1 | 折射著色器 | 自译(词表) |
| ✗版本 | `refractionalpha.fxgraph` | effects | 1 | 折射透明著色器 | 自译(词表) |
| ✗P0/版本 | `refractioncustom.fxgraph` | effects | 2 | 折射自訂著色器 | 自译(词表) |
| ✗版本 | `refractionglow.fxgraph` | effects | 1 | 折射發光著色器 | 自译(词表) |
| ✗版本 | `refractionglow_add.fxgraph` | effects | 1 | 折射發光疊加著色器 | 自译(词表) |
| ✗版本 | `refractionglow_addemissive.fxgraph` | effects | 2 | 折射發光疊加自發光著色器 | 自译(词表) |
| ✗版本 | `refractionglow_mask.fxgraph` | effects | 1 | 折射發光遮罩著色器 | 自译(词表) |
| ✗版本 | `refractionglow_masked.fxgraph` | effects | 2 | 折射發光遮罩著色器 | 自译(词表) |
| ✗版本 | `refractionglow_screenuv.fxgraph` | effects | 1 | 折射發光螢幕 UV 著色器 | 自译(词表) |
| ✗版本 | `refractionglow_screenuv_masked.fxgraph` | effects | 1 | 折射發光螢幕 UV 遮罩著色器 | 自译(词表) |
| ✗版本 | `refractionglow_tip.fxgraph` | effects | 1 | 折射發光端點著色器 | 自译(词表) |
| ✗经济/版本 | `refractionglowmask.fxgraph` | effects | 6 | 折射發光遮罩著色器 | 自译(词表) |
| ✗版本 | `refractionglowmask_bydp.fxgraph` | effects | 1 | 折射發光遮罩依 dp 著色器 | 自译·含未译词元 |
| ✗版本 | `refractionglowmaskscalemoveuv.fxgraph` | effects | 1 | 折射發光遮罩縮放移 UV 著色器 | 自译(词表) |
| ✗经济 | `refractionglowmaskuvproj.fxgraph` | effects | 1 | 折射發光遮罩 UVproj 著色器 | 自译·含未译词元 |
| ✗版本 | `refractionglownooverride.fxgraph` | effects | 1 | 折射發光不覆寫著色器 | 自译(词表) |
| ✗版本 | `refractionv2.fxgraph` | effects | 1 | 折射 v2 著色器 | 自译·含未译词元 |
| ✗版本 | `remap_white.fxgraph` | effects | 1 | 重映射白著色器 | 自译(词表) |
| ✗版本 | `remapcolor_hdr.fxgraph` | effects | 1 | 重映射色 HDR 著色器 | 自译(词表) |
| ✗版本 | `remapcolor_hdr_prelight.fxgraph` | effects | 1 | 重映射色 HDR 前置光照著色器 | 自译(词表) |
| ✗版本 | `remaphue.fxgraph` | effects | 1 | 重映射色調著色器 | 自译(词表) |
| ✗版本 | `remaphue_bytime.fxgraph` | effects | 1 | 重映射色調隨時間著色器 | 自译(词表) |
| ✗版本 | `remaphue_emissive.fxgraph` | effects | 1 | 重映射色調自發光著色器 | 自译(词表) |
| ✗版本 | `remaphue_prelightcalc.fxgraph` | effects | 1 | 重映射色調前置光照計算著色器 | 自译(词表) |
| ✗版本 | `remaphue_variance.fxgraph` | effects | 1 | 重映射色調差著色器 | 自译(词表) |
| ✗版本 | `remaphuebyalpha.fxgraph` | effects | 1 | 重映射色調按透明著色器 | 自译(词表) |
| ✗版本 | `remaphueglow.fxgraph` | effects | 1 | 重映射色調發光著色器 | 自译(词表) |
| ✗版本 | `render_emberssize.fxgraph` | effects | 1 | r 結束 er 餘燼 size 著色器 | 自译·含未译词元 |
| ✗版本 | `render_lavaamount.fxgraph` | effects | 1 | r 結束 er 熔岩 amount 著色器 | 自译·含未译词元 |
| ✗版本 | `renderontopeffect.fxgraph` | effects | 1 | r 結束 er 上 peffect 著色器 | 自译·含未译词元 |
| ✗版本 | `renderorder05.fxgraph` | effects | 1 | r 結束 erorder05 著色器 | 自译·含未译词元 |
| ✗版本 | `renderorder06.fxgraph` | effects | 1 | r 結束 erorder06 著色器 | 自译·含未译词元 |
| ✗版本 | `renderorder_01.fxgraph` | effects | 2 | r 結束 erorder01 著色器 | 自译·含未译词元 |
| ✗版本 | `renderorder_02.fxgraph` | effects | 2 | r 結束 erorder02 著色器 | 自译·含未译词元 |
| ✗版本 | `renderorder_03.fxgraph` | effects | 2 | r 結束 erorder03 著色器 | 自译·含未译词元 |
| ✗版本 | `renderorder_04.fxgraph` | effects | 2 | r 結束 erorder04 著色器 | 自译·含未译词元 |
| ✗P0 | `renderpassduration.fxgraph` | effects | 1 | r 結束 er 遍 duration 著色器 | 自译·含未译词元 |
| ✗版本 | `replacemat.fxgraph` | effects | 1 | replacemat 著色器 | 自译·含未译词元 |
| ✗版本 | `reset_state.fxgraph` | effects | 1 | resetstate 著色器 | 自译·含未译词元 |
| ✗版本 | `resetfacelock.fxgraph` | effects | 1 | resetface 鎖定著色器 | 自译·含未译词元 |
| ✗版本 | `reveal_space.fxgraph` | effects | 1 | 顯現空間著色器 | 自译(词表) |
| ✗P0 | `revealparticles.fxgraph` | effects | 1 | 顯現粒子著色器 | 自译(词表) |
| ✗版本 | `revealparticles_byaoscale.fxgraph` | effects | 1 | 顯現粒子依環境光遮蔽縮放著色器 | 自译(词表) |
| ✗版本 | `revealparticles_bypoisonlevel.fxgraph` | effects | 1 | 顯現粒子依毒位著色器 | 自译(词表) |
| ✗版本 | `revealparticles_grounddistance.fxgraph` | effects | 1 | 顯現粒子地面距離著色器 | 自译(词表) |
| ✗P0 | `revealparticles_grounddistance_emitcalc.fxgraph` | effects | 1 | 顯現粒子地面距離發射計算著色器 | 自译(词表) |
| ✗版本 | `revealparticles_perobjectscale.fxgraph` | effects | 3 | 顯現粒子每物體縮放著色器 | 自译(词表) |
| ✗版本 | `revengespear.fxgraph` | effects | 1 | revengespear 著色器 | 自译·含未译词元 |
| ✗P0 | `reversalctrl.fxgraph` | effects | 1 | reversal 控制著色器 | 自译·含未译词元 |
| ✅ | `reviveglow.fxgraph` | effects | 1 | revive 發光著色器 | 自译·含未译词元 |
| ✗版本 | `rgb_dynamic.fxgraph` | effects | 1 | RGB 動態著色器 | 自译(词表) |
| ✗版本 | `rgbmult_albedo_hdr.fxgraph` | effects | 1 | RGB 相乘反照率 HDR 著色器 | 自译(词表) |
| ✗版本 | `rgbmult_albedo_hdr_prelight.fxgraph` | effects | 1 | RGB 相乘反照率 HDR 前置光照著色器 | 自译(词表) |
| ✗版本 | `rgbmult_emissive_hdr.fxgraph` | effects | 1 | RGB 相乘自發光 HDR 著色器 | 自译(词表) |
| ✗版本 | `rgbmult_emissive_hdr_prelight.fxgraph` | effects | 1 | RGB 相乘自發光 HDR 前置光照著色器 | 自译(词表) |
| ✗版本 | `rgbmult_specular.fxgraph` | effects | 1 | RGB 相乘高光著色器 | 自译(词表) |
| ✗版本 | `rgbmult_specular_prelight.fxgraph` | effects | 1 | RGB 相乘高光前置光照著色器 | 自译(词表) |
| ✗版本 | `rgbmult_subsurface_hdr.fxgraph` | effects | 1 | RGB 相乘子面 HDR 著色器 | 自译(词表) |
| ✗版本 | `rgbmult_subsurface_hdr_prelight.fxgraph` | effects | 1 | RGB 相乘子面 HDR 前置光照著色器 | 自译(词表) |
| ✗P0 | `ribbon_uvdata.fxgraph` | effects | 1 | 緞帶 UV 數據著色器 | 自译(词表) |
| ✗版本 | `rigidbody.fxgraph` | effects | 1 | rigidbody 著色器 | 自译·含未译词元 |
| ✗版本 | `ring_color.fxgraph` | effects | 1 | 環色著色器 | 自译(词表) |
| ✗版本 | `ringalpha.fxgraph` | effects | 1 | 環透明著色器 | 自译(词表) |
| ✗版本 | `ripple.fxgraph` | effects | 1 | 漣漪著色器 | 自译(词表) |
| ✗版本 | `ripple_firstpass.fxgraph` | effects | 1 | 漣漪首遍著色器 | 自译(词表) |
| ✗版本 | `ripplemuddlepos.fxgraph` | effects | 1 | 漣漪泥地 dlepos 著色器 | 自译·含未译词元 |
| ✅ | `ripples_animated.fxgraph` | effects | 1 | 漣漪動畫著色器 | 自译(词表) |
| ✗版本 | `ritual_fade.fxgraph` | effects | 1 | ritual 淡出著色器 | 自译·含未译词元 |
| ✗版本 | `ritual_stage_01.fxgraph` | effects | 1 | ritualstage01 著色器 | 自译·含未译词元 |
| ✗版本 | `rockbobbing.fxgraph` | effects | 1 | 岩石 bobb 內 g 著色器 | 自译·含未译词元 |
| ✗版本/P0 | `rockglow.fxgraph` | effects | 5 | 岩石發光著色器 | 自译(词表) |
| ✗版本 | `rolling_smoke_01_spsh.fxgraph` | effects | 1 | roll 內 g 煙 01 spsh 著色器 | 自译·含未译词元 |
| ✗P0 | `rooffade.fxgraph` | effects | 1 | 屋頂淡出著色器 | 自译(词表) |
| ✗P0 | `root_rune_glow.fxgraph` | leagues | 1 | root 符文發光著色器 | 自译·含未译词元 |
| ✗版本 | `rootfade.fxgraph` | effects | 1 | root 淡出著色器 | 自译·含未译词元 |
| ✗版本 | `roots_adjustments.fxgraph` | effects | 1 | rootsadjustments 著色器 | 自译·含未译词元 |
| ✗版本 | `rose_blossom.fxgraph` | effects | 1 | roseblossom 著色器 | 自译·含未译词元 |
| ✗版本 | `rose_displacement_field.fxgraph` | effects | 1 | rose 位移場著色器 | 自译·含未译词元 |
| ✗P0 | `rotate_group_local.fxgraph` | effects | 1 | 旋轉群組局部著色器 | 自译(词表) |
| ✗P0 | `rotate_group_local_overlife.fxgraph` | effects | 1 | 旋轉群組局部隨生命著色器 | 自译(词表) |
| ✗P0 | `rotate_group_local_xyz.fxgraph` | effects | 1 | 旋轉群組局部 XYZ 著色器 | 自译(词表) |
| ✗P0 | `rotate_group_local_xyz_overlife.fxgraph` | effects | 1 | 旋轉群組局部 XYZ 隨生命著色器 | 自译(词表) |
| ✗P0 | `rotate_local.fxgraph` | effects | 2 | 旋轉局部著色器 | 自译(词表) |
| ✗P0 | `rotate_local_overlife.fxgraph` | effects | 1 | 旋轉局部隨生命著色器 | 自译(词表) |
| ✗版本 | `rotate_mesh.fxgraph` | effects | 1 | 旋轉網格著色器 | 自译(词表) |
| ✗版本 | `rotate_mesh_byalpha.fxgraph` | effects | 1 | 旋轉網格按透明著色器 | 自译(词表) |
| ✗P0/版本 | `rotate_mesh_bytime.fxgraph` | effects | 2 | 旋轉網格隨時間著色器 | 自译(词表) |
| ✗P0 | `rotate_world.fxgraph` | effects | 1 | 旋轉世界著色器 | 自译(词表) |
| ✗P0 | `rotate_world_overlife.fxgraph` | effects | 1 | 旋轉世界隨生命著色器 | 自译(词表) |
| ✗P0 | `rotateshape.fxgraph` | effects | 1 | 旋轉 shape 著色器 | 自译·含未译词元 |
| ✗版本 | `rotateuv.fxgraph` | effects | 1 | 旋轉 UV 著色器 | 自译(词表) |
| ✗版本 | `rotateuvold.fxgraph` | effects | 1 | 旋轉 UVold 著色器 | 自译·含未译词元 |
| ✗版本 | `rotatewindmesh.fxgraph` | effects | 1 | 旋轉風網格著色器 | 自译(词表) |
| ✗P0 | `rotation_locking.fxgraph` | effects | 2 | 旋轉鎖定內 g 著色器 | 自译·含未译词元 |
| ✗P0 | `rotation_locking_along.fxgraph` | effects | 1 | 旋轉鎖定內 g 沿著色器 | 自译·含未译词元 |
| ✗P0 | `rotationaroundcenter.fxgraph` | effects | 2 | 繞軸旋轉中心著色器 | 自译(词表) |
| ✗P0 | `rotationaroundcenter_bystages.fxgraph` | effects | 1 | 繞軸旋轉中心依 stages 著色器 | 自译·含未译词元 |
| ✗P0 | `rotationaroundportal.fxgraph` | effects | 2 | 繞軸旋轉傳送門著色器 | 自译(词表) |
| ✗P0 | `rotationaroundportal_assemble.fxgraph` | effects | 1 | 繞軸旋轉傳送門 assemble 著色器 | 自译·含未译词元 |
| ✗版本 | `rotationlocal.fxgraph` | effects | 1 | 旋轉局部著色器 | 自译(词表) |
| ✗版本 | `rotationovertime_override.fxgraph` | effects | 1 | 旋轉上方時間覆寫著色器 | 自译(词表) |
| ✗版本 | `rotationspeedalong.fxgraph` | effects | 1 | 旋轉 speed 沿著色器 | 自译·含未译词元 |
| ✗P0/版本 | `rotationspeedlocal.fxgraph` | effects | 2 | 旋轉 speed 局部著色器 | 自译·含未译词元 |
| ✗版本 | `rotationspeedworld.fxgraph` | effects | 1 | 旋轉 speed 世界著色器 | 自译·含未译词元 |
| ✗版本 | `rotbylife.fxgraph` | effects | 1 | rot 依 life 著色器 | 自译·含未译词元 |
| ✗版本 | `rotflip.fxgraph` | effects | 2 | rotflip 著色器 | 自译·含未译词元 |
| ✗版本 | `rune_base.fxgraph` | effects | 1 | 符文基礎著色器 | 自译(词表) |
| ✗P2 | `rune_demonfireskin.fxgraph` | effects | 1 | 符文 demon 火焰皮膚著色器 | 自译·含未译词元 |
| ✗P0 | `rune_engrave.fxgraph` | effects | 6 | 符文 en 墓著色器 | 自译·含未译词元 |
| ✗版本 | `rune_fade.fxgraph` | effects | 1 | 符文淡出著色器 | 自译(词表) |
| ✗经济 | `rune_rarity.fxgraph` | leagues | 1 | 符文 rarity 著色器 | 自译·含未译词元 |
| ✗版本 | `rune_reveal.fxgraph` | effects | 2 | 符文顯現著色器 | 自译(词表) |
| ✗版本 | `rune_rotate.fxgraph` | effects | 1 | 符文旋轉著色器 | 自译(词表) |
| ✗P0 | `rune_solarorb.fxgraph` | effects | 1 | 符文 solarorb 著色器 | 自译·含未译词元 |
| ✗P0 | `rune_worldspace.fxgraph` | effects | 1 | 符文世界空間著色器 | 自译(词表) |
| ✗P0 | `rune_worldspacewarped.fxgraph` | effects | 1 | 符文世界空間扭曲 ed 著色器 | 自译·含未译词元 |
| ✗版本 | `runeadd.fxgraph` | effects | 1 | 符文疊加著色器 | 自译(词表) |
| ✗版本 | `runeadd_symbols.fxgraph` | effects | 1 | 符文疊加 symbols 著色器 | 自译·含未译词元 |
| ✗P2 | `runedraw.fxgraph` | effects | 1 | 符文繪製著色器 | 自译(词表) |
| ✗版本 | `runedraw_darkedges.fxgraph` | effects | 1 | 符文繪製暗邊緣著色器 | 自译(词表) |
| ✗P2 | `runedraw_hdr.fxgraph` | effects | 2 | 符文繪製 HDR 著色器 | 自译(词表) |
| ✗版本 | `runedraw_leadfade.fxgraph` | effects | 1 | 符文繪製 lead 淡出著色器 | 自译·含未译词元 |
| ✗P2 | `runedraw_radial_hdr.fxgraph` | effects | 1 | 符文繪製輻射 HDR 著色器 | 自译(词表) |
| ✗版本 | `runedraw_rgb_mask.fxgraph` | effects | 1 | 符文繪製 RGB 遮罩著色器 | 自译(词表) |
| ✗版本 | `runedraw_rgb_mask_emissive.fxgraph` | effects | 1 | 符文繪製 RGB 遮罩自發光著色器 | 自译(词表) |
| ✗版本 | `runemask_add.fxgraph` | effects | 1 | 符文遮罩疊加著色器 | 自译(词表) |
| ✗版本 | `runematerial.fxgraph` | effects | 1 | 符文材質著色器 | 自译(词表) |
| ✗版本 | `runerotate.fxgraph` | effects | 1 | 符文旋轉著色器 | 自译(词表) |
| ✗P0 | `runeselect.fxgraph` | leagues | 1 | 符文 select 著色器 | 自译·含未译词元 |
| ✗版本 | `rupture_stage_02.fxgraph` | effects | 1 | ru 點 urestage02 著色器 | 自译·含未译词元 |
| ✗版本 | `sa_radial_ring_sheen_texfinal.fxgraph` | effects | 1 | sa 輻射環 sheen 最終紋理著色器 | 自译·含未译词元 |
| ✗版本 | `sanctum_localgradient.fxgraph` | environment | 1 | sanctum 局部漸層著色器 | 自译·含未译词元 |
| ✗版本 | `sand_pile.fxgraph` | effects | 1 | 沙 pile 著色器 | 自译·含未译词元 |
| ✗版本 | `sand_smoke.fxgraph` | effects | 1 | 沙煙著色器 | 自译(词表) |
| ✗版本/P0 | `sand_timer.fxgraph` | effects | 2 | 沙時間 r 著色器 | 自译·含未译词元 |
| ✅ | `sand_wind.fxgraph` | effects | 1 | 沙風著色器 | 自译(词表) |
| ✗P0 | `sandbasinctrl.fxgraph` | effects | 1 | 沙 bas 內控制著色器 | 自译·含未译词元 |
| ✗经济 | `sandflow.fxgraph` | effects | 1 | 沙流動著色器 | 自译(词表) |
| ✗P0 | `sandnormalfix.fxgraph` | effects | 1 | 沙正常修正著色器 | 自译(词表) |
| ✗P0 | `sandparticlectrl.fxgraph` | effects | 1 | 沙粒子控制著色器 | 自译(词表) |
| ✗版本 | `sandpile.fxgraph` | effects | 1 | 沙 pile 著色器 | 自译·含未译词元 |
| ✗P0 | `sandshiftfade.fxgraph` | effects | 1 | 沙 shift 淡出著色器 | 自译·含未译词元 |
| ✅ | `sandstormblockage.fxgraph` | effects | 1 | 沙暴 b 鎖定 age 著色器 | 自译·含未译词元 |
| ✗P0 | `sandtimer.fxgraph` | effects | 1 | 沙時間 r 著色器 | 自译·含未译词元 |
| ✗版本 | `saturate_emissive.fxgraph` | effects | 1 | saturate 自發光著色器 | 自译·含未译词元 |
| ✗P0/版本 | `scale.fxgraph` | effects | 3 | 縮放著色器 | 自译(词表) |
| ✗P0 | `scale_emitteruvs.fxgraph` | effects | 1 | 縮放發射器 UV 著色器 | 自译(词表) |
| ✗P0 | `scale_group.fxgraph` | effects | 1 | 縮放群組著色器 | 自译(词表) |
| ✗P0 | `scale_group_overlife.fxgraph` | effects | 1 | 縮放群組隨生命著色器 | 自译(词表) |
| ✗P0 | `scale_group_xyz.fxgraph` | effects | 1 | 縮放群組 XYZ 著色器 | 自译(词表) |
| ✗P0 | `scale_group_xyz_overlife.fxgraph` | effects | 1 | 縮放群組 XYZ 隨生命著色器 | 自译(词表) |
| ✗版本 | `scale_mesh_byalpha.fxgraph` | effects | 1 | 縮放網格按透明著色器 | 自译(词表) |
| ✗P0 | `scale_overlife.fxgraph` | effects | 1 | 縮放隨生命著色器 | 自译(词表) |
| ✗P0 | `scale_param.fxgraph` | effects | 1 | 縮放 param 著色器 | 自译·含未译词元 |
| ✗P0 | `scale_shake_overlife.fxgraph` | effects | 1 | 縮放 shake 隨生命著色器 | 自译·含未译词元 |
| ✗P0 | `scale_timeline.fxgraph` | effects | 1 | 縮放時間軸著色器 | 自译(词表) |
| ✗P0 | `scale_xyz.fxgraph` | effects | 1 | 縮放 XYZ 著色器 | 自译(词表) |
| ✗P0 | `scale_xyz_meshuvs.fxgraph` | effects | 1 | 縮放 XYZ 網格 UV 著色器 | 自译(词表) |
| ✗P0 | `scale_xyz_overlife.fxgraph` | effects | 1 | 縮放 XYZ 隨生命著色器 | 自译(词表) |
| ✗P0 | `scale_xyz_quad.fxgraph` | effects | 1 | 縮放 XYZ 四著色器 | 自译(词表) |
| ✗版本 | `scalebyanimation.fxgraph` | effects | 1 | 縮放依動畫著色器 | 自译(词表) |
| ✗P0 | `scalebybonelength.fxgraph` | effects | 1 | 縮放依骨長度著色器 | 自译(词表) |
| ✗版本 | `scalemoveuv.fxgraph` | effects | 3 | 縮放移 UV 著色器 | 自译(词表) |
| ✗P0 | `scaleparticles_byplayerproximity.fxgraph` | effects | 2 | 縮放粒子依 playerproximity 著色器 | 自译·含未译词元 |
| ✗P0 | `scaletoboundingbox.fxgraph` | effects | 1 | 縮放至 bound 內 g 盒著色器 | 自译·含未译词元 |
| ✗版本/P0 | `scaletoground.fxgraph` | effects | 3 | 縮放至地面著色器 | 自译(词表) |
| ✗版本 | `scalex_byalpha.fxgraph` | effects | 1 | 縮放 x 按透明著色器 | 自译·含未译词元 |
| ✗版本 | `scalextimeline_float.fxgraph` | effects | 1 | 縮放 x 時間軸浮點著色器 | 自译·含未译词元 |
| ✗版本 | `scalexyztimeline_float.fxgraph` | effects | 1 | 縮放 xyz 時間軸浮點著色器 | 自译·含未译词元 |
| ✗版本 | `scaley_byalpha.fxgraph` | effects | 1 | 縮放 y 按透明著色器 | 自译·含未译词元 |
| ✗P0 | `scenecolliderslos_fade.fxgraph` | effects | 1 | scene 色 liderslos 淡出著色器 | 自译·含未译词元 |
| ✗版本 | `screenspace_tbn.fxgraph` | effects | 1 | 螢幕空間 tbn 著色器 | 自译·含未译词元 |
| ✗版本 | `screenspacefog.fxgraph` | environment | 1 | 螢幕空間霧著色器 | 既有对照 |
| ✗版本 | `screenspacefog_cutout.fxgraph` | environment | 1 | 螢幕空間霧挖空著色器 | 既有对照 |
| ✗版本 | `screenspacefogenv.fxgraph` | environment | 1 | 環境螢幕空間霧著色器 | 既有对照 |
| ✗P0 | `screenspacefogflat.fxgraph` | effects | 1 | 螢幕空間霧 flat 著色器 | 自译·含未译词元 |
| ✗P0 | `screenspacefogflat_alphablend.fxgraph` | effects | 1 | 螢幕空間霧 flat 透明混合著色器 | 自译·含未译词元 |
| ✗P0 | `screenspacefoggroup.fxgraph` | effects | 1 | 螢幕空間霧群組著色器 | 自译(词表) |
| ✗版本 | `screenspacefogmild.fxgraph` | environment | 1 | 柔和螢幕空間霧著色器 | 既有对照 |
| ✗版本 | `screenspacefogoverwater.fxgraph` | environment | 1 | 水面螢幕空間霧著色器 | 既有对照 |
| ✗版本/P0 | `screenspacequad.fxgraph` | effects | 2 | 螢幕空間四著色器 | 自译(词表) |
| ✗P0 | `screenspacerain.fxgraph` | environment | 1 | 螢幕空間降雨著色器 | 既有对照 |
| ✗P0 | `screenspaceraingroup.fxgraph` | effects | 1 | 螢幕空間降雨群組著色器 | 自译(词表) |
| ✗版本 | `screenspacereflections.fxgraph` | effects | 1 | 螢幕空間 reflections 著色器 | 自译·含未译词元 |
| ✗版本 | `screentex.fxgraph` | effects | 1 | 螢幕紋理著色器 | 自译(词表) |
| ✗版本 | `scroll_uvs.fxgraph` | effects | 1 | 捲動 UV 著色器 | 自译(词表) |
| ✗版本 | `scrolling_graph.fxgraph` | effects | 1 | 捲動內 g 圖著色器 | 自译·含未译词元 |
| ✗版本 | `scrollingglow.fxgraph` | effects | 1 | 捲動內 g 發光著色器 | 自译·含未译词元 |
| ✗版本 | `scrolltexture.fxgraph` | effects | 1 | 捲動紋理著色器 | 自译(词表) |
| ✗版本 | `scythefadebyalpha.fxgraph` | effects | 1 | scythe 淡出按透明著色器 | 自译·含未译词元 |
| ✗P0 | `seal_burn.fxgraph` | effects | 1 | sealburn 著色器 | 自译·含未译词元 |
| ✗P0 | `seal_rune_glow.fxgraph` | effects | 1 | seal 符文發光著色器 | 自译·含未译词元 |
| ✅ | `seal_rune_glow_body.fxgraph` | effects | 1 | seal 符文發光 body 著色器 | 自译·含未译词元 |
| ✗版本 | `seethroughfade.fxgraph` | effects | 1 | seeth 粗糙淡出著色器 | 自译·含未译词元 |
| ✗版本 | `seismicweapon.fxgraph` | effects | 2 | seismic 武器著色器 | 自译·含未译词元 |
| ✗版本 | `selector_byalpha.fxgraph` | effects | 1 | selec 至 r 按透明著色器 | 自译·含未译词元 |
| ✗版本 | `selector_fixed.fxgraph` | effects | 1 | selec 至 r 修正 ed 著色器 | 自译·含未译词元 |
| ✗版本 | `selector_particlerandomseed.fxgraph` | effects | 1 | selec 至 r 粒子隨機種子著色器 | 自译·含未译词元 |
| ✗版本 | `selector_time.fxgraph` | effects | 1 | selec 至 r 時間著色器 | 自译·含未译词元 |
| ✗版本 | `sentineleye.fxgraph` | effects | 1 | sent 內 eleye 著色器 | 自译·含未译词元 |
| ✗版本 | `seraphportal.fxgraph` | effects | 1 | seraph 傳送門著色器 | 自译·含未译词元 |
| ✗版本 | `seraphwings_master.fxgraph` | effects | 1 | seraph 翼主控著色器 | 自译·含未译词元 |
| ✗P0 | `serpentfade.fxgraph` | effects | 2 | serpent 淡出著色器 | 自译·含未译词元 |
| ✗版本 | `shader_wp_misery.fxgraph` | effects | 1 | 著色器世界位置 misery 著色器 | 自译·含未译词元 |
| ✗P0 | `shader_wp_misery_glowscroll.fxgraph` | effects | 1 | 著色器世界位置 misery 發光捲動著色器 | 自译·含未译词元 |
| ✗版本 | `shadow_clone.fxgraph` | effects | 1 | 陰影 cl 單著色器 | 自译·含未译词元 |
| ✗版本 | `shadowbase.fxgraph` | effects | 1 | 陰影基礎著色器 | 自译(词表) |
| ✗P0 | `shape_meleeshape.fxgraph` | effects | 1 | shapemeleeshape 著色器 | 自译·含未译词元 |
| ✗版本 | `shape_thickness.fxgraph` | effects | 1 | shape 粗 ness 著色器 | 自译·含未译词元 |
| ✗P0 | `shapeshifting_overlay.fxgraph` | effects | 1 | shapeshift 內 g 疊加著色器 | 自译·含未译词元 |
| ✗P0 | `shard_aoe.fxgraph` | effects | 2 | s 硬環境光遮蔽 e 著色器 | 自译·含未译词元 |
| ✗P0 | `shard_crown.fxgraph` | effects | 1 | s 硬 crown 著色器 | 自译·含未译词元 |
| ✗P0 | `shard_indicatorraise.fxgraph` | effects | 1 | s 硬內 dica 至 rraise 著色器 | 自译·含未译词元 |
| ✗P0 | `shard_volcanoraise.fxgraph` | effects | 1 | s 硬 volca 不 raise 著色器 | 自译·含未译词元 |
| ✗P0 | `shard_wings.fxgraph` | effects | 1 | s 硬翼著色器 | 自译·含未译词元 |
| ✗版本 | `shardprojectiles.fxgraph` | effects | 1 | s 硬投射 iles 著色器 | 自译·含未译词元 |
| ✗版本 | `shardreload.fxgraph` | effects | 1 | s 硬 reload 著色器 | 自译·含未译词元 |
| ✗P0/版本 | `shardslifetimevisibility.fxgraph` | effects | 2 | s 硬 s 生命期 visibility 著色器 | 自译·含未译词元 |
| ✗版本 | `shardstransitionfade.fxgraph` | effects | 1 | s 硬 s 過渡淡出著色器 | 自译·含未译词元 |
| ✗P0 | `sharktornado_offset_vtxcol.fxgraph` | effects | 1 | shark 龍捲風偏移頂點色著色器 | 自译·含未译词元 |
| ✗版本 | `sharktornado_swim.fxgraph` | effects | 1 | shark 龍捲風 swim 著色器 | 自译·含未译词元 |
| ✗版本 | `sharktornado_uv_mask.fxgraph` | effects | 1 | shark 龍捲風 UV 遮罩著色器 | 自译·含未译词元 |
| ✗P0 | `shatterchunks_emitter.fxgraph` | effects | 1 | 碎裂 chunks 發射器著色器 | 自译·含未译词元 |
| ✗版本 | `shatterchunks_visual.fxgraph` | effects | 1 | 碎裂 chunksvisual 著色器 | 自译·含未译词元 |
| ✗P0 | `shatterexplosiondirection.fxgraph` | effects | 1 | 碎裂爆炸方向著色器 | 自译(词表) |
| ✗版本 | `shattering.fxgraph` | effects | 1 | 碎裂內 g 著色器 | 自译·含未译词元 |
| ✗P0/版本 | `shatteringbombchillskin.fxgraph` | effects | 2 | 碎裂內 gbombchill 皮膚著色器 | 自译·含未译词元 |
| ✗版本 | `shatteringbomblifedrivenglow.fxgraph` | effects | 1 | 碎裂內 gbomblifedriven 發光著色器 | 自译·含未译词元 |
| ✗版本 | `shatteringbombparameters.fxgraph` | effects | 1 | 碎裂內 gbombparameters 著色器 | 自译·含未译词元 |
| ✗版本 | `shatteringbombrandomrotation.fxgraph` | effects | 1 | 碎裂內 gbomb 隨機旋轉著色器 | 自译·含未译词元 |
| ✗版本 | `shatteringbombrelativescale.fxgraph` | effects | 1 | 碎裂內 gbombrelative 縮放著色器 | 自译·含未译词元 |
| ✗版本 | `shatteringbombsurfacedamage.fxgraph` | effects | 1 | 碎裂內 gbomb 面 damage 著色器 | 自译·含未译词元 |
| ✗P0 | `shatterspikematerial.fxgraph` | effects | 1 | 碎裂尖刺材質著色器 | 自译(词表) |
| ✗版本 | `shatterwindexplosion.fxgraph` | effects | 1 | 碎裂風爆炸著色器 | 自译(词表) |
| ✗版本 | `shield.fxgraph` | effects | 1 | shield 著色器 | 自译·含未译词元 |
| ✗版本 | `shield_fade.fxgraph` | effects | 1 | shield 淡出著色器 | 自译·含未译词元 |
| ✗版本 | `shieldstroke.fxgraph` | effects | 1 | shieldstroke 著色器 | 自译·含未译词元 |
| ✅ | `shiftbatfade.fxgraph` | effects | 1 | shiftbat 淡出著色器 | 自译·含未译词元 |
| ✅ | `shiftghostfade.fxgraph` | effects | 4 | shift 幽靈淡出著色器 | 自译·含未译词元 |
| ✅ | `shiftwaterfade.fxgraph` | effects | 2 | shift 水淡出著色器 | 自译·含未译词元 |
| ✗版本 | `shimmer.fxgraph` | effects | 1 | 閃動著色器 | 自译(词表) |
| ✗P0 | `shimmer_centerobject.fxgraph` | effects | 1 | 閃動中心物體著色器 | 自译(词表) |
| ✗P0 | `shimmer_centerparticle.fxgraph` | effects | 1 | 閃動中心粒子著色器 | 自译(词表) |
| ✗P0 | `shimmer_ribbonparticles.fxgraph` | effects | 1 | 閃動緞帶粒子著色器 | 自译(词表) |
| ✗版本 | `shimmeraccurate.fxgraph` | effects | 1 | 閃動 accurate 著色器 | 自译·含未译词元 |
| ✗版本 | `shimmerburst.fxgraph` | effects | 1 | 閃動 burst 著色器 | 自译·含未译词元 |
| ✗版本 | `shimmermulti.fxgraph` | effects | 1 | 閃動多重著色器 | 自译(词表) |
| ✗版本 | `shimmernormal.fxgraph` | effects | 1 | 閃動正常著色器 | 自译(词表) |
| ✗版本 | `shine.fxgraph` | effects | 2 | sh 內 e 著色器 | 自译·含未译词元 |
| ✗版本 | `shipdeckraindrops.fxgraph` | environment | 1 | 甲板雨滴著色器 | 既有对照 |
| ✗版本 | `shipdeckwetness.fxgraph` | environment | 1 | 甲板濕潤著色器 | 既有对照 |
| ✗版本 | `shocked.fxgraph` | effects | 1 | 感電著色器 | 自译(词表) |
| ✗版本 | `shocked_01.fxgraph` | effects | 1 | 感電 01 著色器 | 自译(词表) |
| ✗版本 | `shorefoam.fxgraph` | effects | 1 | shorefoam 著色器 | 自译·含未译词元 |
| ✗版本 | `shorefoam02.fxgraph` | effects | 1 | shorefoam02 著色器 | 自译·含未译词元 |
| ✗版本 | `shrapnelparticles.fxgraph` | effects | 1 | shrapnel 粒子著色器 | 自译·含未译词元 |
| ✗版本 | `shroud_secondpass.fxgraph` | effects | 1 | shroud 第二遍著色器 | 自译·含未译词元 |
| ✗版本 | `sigils.fxgraph` | effects | 1 | 印記 s 著色器 | 自译·含未译词元 |
| ✗版本 | `silverism.fxgraph` | effects | 1 | 銀 ism 著色器 | 自译·含未译词元 |
| ✗版本 | `sim_emissivefromdensity.fxgraph` | effects | 1 | 模擬自發光自 density 著色器 | 自译·含未译词元 |
| ✗版本 | `sim_fade.fxgraph` | effects | 1 | 模擬淡出著色器 | 自译(词表) |
| ✗版本 | `sim_fire.fxgraph` | effects | 1 | 模擬火焰著色器 | 自译(词表) |
| ✗P0 | `sim_fire_loop_texinit.fxgraph` | effects | 1 | 模擬火焰循環紋理初始著色器 | 自译(词表) |
| ✗P0 | `sim_fire_texinit.fxgraph` | effects | 2 | 模擬火焰紋理初始著色器 | 自译(词表) |
| ✗版本 | `sim_smoke.fxgraph` | effects | 1 | 模擬煙著色器 | 自译(词表) |
| ✗版本/经济 | `sim_smoke2.fxgraph` | effects | 2 | 模擬煙 2 著色器 | 自译(词表) |
| ✗版本 | `sim_smoke_add.fxgraph` | effects | 1 | 模擬煙疊加著色器 | 自译(词表) |
| ✗版本 | `sim_smoke_samplegroundalbedo.fxgraph` | effects | 1 | 模擬煙採樣地面反照率著色器 | 自译(词表) |
| ✗版本 | `sim_smokecontactfade.fxgraph` | effects | 1 | 模擬煙接觸淡出著色器 | 自译(词表) |
| ✗版本 | `sin.fxgraph` | effects | 1 | s 內著色器 | 自译·含未译词元 |
| ✗版本 | `sin_albedo.fxgraph` | effects | 1 | s 內反照率著色器 | 自译·含未译词元 |
| ✗P0 | `sinetimecolour.fxgraph` | effects | 1 | s 內 e 時間色著色器 | 自译·含未译词元 |
| ✅ | `skeletonglow.fxgraph` | effects | 1 | skele 至 n 發光著色器 | 自译·含未译词元 |
| ✗版本 | `skeletonshieldglow.fxgraph` | effects | 1 | skele 至 nshield 發光著色器 | 自译·含未译词元 |
| ✗P0 | `skillvisual_culling.fxgraph` | effects | 1 | skillvisualcull 內 g 著色器 | 自译·含未译词元 |
| ✗P0 | `skillvisual_hueshift.fxgraph` | effects | 1 | skillvisual 色調偏移著色器 | 自译·含未译词元 |
| ✅ | `skin_dreadspire_wp.fxgraph` | effects | 1 | 皮膚 dreadspire 世界位置著色器 | 自译·含未译词元 |
| ✗版本 | `skull_attract_to_player.fxgraph` | effects | 1 | 骷髏 attract 至 player 著色器 | 自译·含未译词元 |
| ✗P0 | `skulleyes_ctrls.fxgraph` | effects | 1 | 骷髏 eyes 控制著色器 | 自译·含未译词元 |
| ✗版本 | `skyboxprojection.fxgraph` | environment | 1 | 天穹盒投影著色器 | 既有对照 |
| ✅ | `slm_wastegradient.fxgraph` | environment | 1 | slmwaste 漸層著色器 | 自译·含未译词元 |
| ✗P0 | `slope_glow_fade.fxgraph` | effects | 1 | slope 發光淡出著色器 | 自译·含未译词元 |
| ✗版本 | `smallbell_ctrls.fxgraph` | effects | 1 | 小鐘形控制著色器 | 自译(词表) |
| ✗版本 | `smoke.fxgraph` | effects | 2 | 煙著色器 | 自译(词表) |
| ✗经济/版本 | `smoke_shockwave.fxgraph` | effects | 4 | 煙 shock 波著色器 | 自译·含未译词元 |
| ✗经济 | `smoke_shockwave_broken.fxgraph` | effects | 1 | 煙 shock 波 broken 著色器 | 自译·含未译词元 |
| ✗版本 | `smoke_trail.fxgraph` | effects | 1 | 煙軌跡著色器 | 自译(词表) |
| ✗版本 | `smoothstepfade.fxgraph` | effects | 1 | 平滑階淡出著色器 | 自译(词表) |
| ✗版本 | `snake.fxgraph` | effects | 2 | snake 著色器 | 自译·含未译词元 |
| ✗版本 | `snapshotlifetime.fxgraph` | effects | 1 | snapshot 生命期著色器 | 自译·含未译词元 |
| ✗版本 | `snowlayer.fxgraph` | effects | 1 | 積雪 layer 著色器 | 自译·含未译词元 |
| ✗版本 | `snowshader.fxgraph` | environment | 1 | 積雪著色器 | 既有对照 |
| ✗版本 | `snp_architecturegradient.fxgraph` | environment | 1 | snparc 擊中 ecture 漸層著色器 | 自译·含未译词元 |
| ✗版本 | `snp_dirtleaks.fxgraph` | environment | 1 | snpdirtleaks 著色器 | 自译·含未译词元 |
| ✅ | `softalphanobias.fxgraph` | effects | 1 | 柔和透明不偏置著色器 | 自译(词表) |
| ✗P0 | `softalphaparticle.fxgraph` | effects | 1 | 柔和透明粒子著色器 | 自译(词表) |
| ✗版本 | `softalphaparticle_color.fxgraph` | effects | 1 | 柔和透明粒子色著色器 | 自译(词表) |
| ✗版本 | `softalphaparticle_emissivealpha.fxgraph` | effects | 1 | 柔和透明粒子自發光透明著色器 | 自译(词表) |
| ✗版本 | `softalphaparticle_prelight.fxgraph` | effects | 1 | 柔和透明粒子前置光照著色器 | 自译(词表) |
| ✗版本 | `softalphaparticle_tex.fxgraph` | effects | 1 | 柔和透明粒子紋理著色器 | 自译(词表) |
| ✗版本 | `softcolorparticle.fxgraph` | effects | 1 | 柔和色粒子著色器 | 自译(词表) |
| ✗经济 | `solarorb.fxgraph` | effects | 2 | solarorb 著色器 | 自译·含未译词元 |
| ✗版本 | `solid.fxgraph` | effects | 1 | 實體著色器 | 自译(词表) |
| ✗版本 | `solidcolor.fxgraph` | effects | 1 | 實體色著色器 | 自译(词表) |
| ✗版本 | `soul_leaving.fxgraph` | effects | 1 | 靈魂 leav 內 g 著色器 | 自译·含未译词元 |
| ✗版本 | `soul_vertdisplacement_glow_suckin.fxgraph` | effects | 1 | 靈魂 vert 位移發光吸入內著色器 | 自译·含未译词元 |
| ✗经济 | `soulcore_alpha_tlf.fxgraph` | effects | 1 | 靈魂核心透明軌跡生命著色器 | 自译(词表) |
| ✅ | `soulcore_crackglow.fxgraph` | effects | 1 | 靈魂核心裂紋發光著色器 | 自译(词表) |
| ✗版本 | `soullinkmaterial.fxgraph` | effects | 1 | 靈魂 l 內 k 材質著色器 | 自译·含未译词元 |
| ✗版本 | `space_cloud.fxgraph` | effects | 1 | 空間雲著色器 | 自译(词表) |
| ✗版本 | `spawnassembled.fxgraph` | effects | 1 | spawnassembled 著色器 | 自译·含未译词元 |
| ✗P0 | `spawnassembled_synced.fxgraph` | effects | 1 | spawnassembledsynced 著色器 | 自译·含未译词元 |
| ✗P0 | `spawnassembled_unearth.fxgraph` | effects | 1 | spawnassembledunearth 著色器 | 自译·含未译词元 |
| ✗P0 | `spawnpos_tovtxc.fxgraph` | effects | 1 | spawnpos 至頂點 c 著色器 | 自译·含未译词元 |
| ✗版本 | `spawnwithnocollision.fxgraph` | effects | 1 | spawn 帶不色 lision 著色器 | 自译·含未译词元 |
| ✗P0 | `spear_pxl_mask_sphere.fxgraph` | effects | 1 | spear 像素遮罩球體著色器 | 自译·含未译词元 |
| ✗P0 | `spearcharge.fxgraph` | effects | 2 | spearcharge 著色器 | 自译·含未译词元 |
| ✗版本 | `spearoffset.fxgraph` | effects | 1 | spear 偏移著色器 | 自译·含未译词元 |
| ✗版本 | `spearshatter.fxgraph` | effects | 1 | spear 碎裂著色器 | 自译·含未译词元 |
| ✗版本 | `spec_add.fxgraph` | effects | 1 | 高光疊加著色器 | 自译(词表) |
| ✗版本 | `spec_add2.fxgraph` | effects | 1 | 高光疊加 2 著色器 | 自译(词表) |
| ✗版本 | `spec_add_fresnel.fxgraph` | effects | 1 | 高光疊加菲涅爾著色器 | 自译(词表) |
| ✗版本 | `spec_auto.fxgraph` | effects | 1 | 高光 au 至著色器 | 自译·含未译词元 |
| ✗版本 | `spec_goldify.fxgraph` | effects | 1 | 高光金 ify 著色器 | 自译·含未译词元 |
| ✗版本 | `spec_mask.fxgraph` | effects | 1 | 高光遮罩著色器 | 自译(词表) |
| ✗版本 | `spec_rgb_mult.fxgraph` | effects | 1 | 高光 RGB 相乘著色器 | 自译(词表) |
| ✗版本 | `spec_spec&gloss.fxgraph` | effects | 1 | 高光高光光澤著色器 | 自译(词表) |
| ✗版本 | `spec_spin.fxgraph` | effects | 1 | 高光 sp 內著色器 | 自译·含未译词元 |
| ✗版本 | `speccolornotex.fxgraph` | effects | 1 | 高光色不紋理著色器 | 自译(词表) |
| ✗版本 | `speccolortex.fxgraph` | effects | 1 | 高光色紋理著色器 | 自译(词表) |
| ✗版本 | `specgloss2.fxgraph` | effects | 2 | 高光光澤 2 著色器 | 自译(词表) |
| ✗版本 | `specgloss3.fxgraph` | effects | 2 | 高光光澤 3 著色器 | 自译(词表) |
| ✗版本 | `specglossspecmask.fxgraph` | effects | 1 | 高光光澤高光遮罩著色器 | 自译(词表) |
| ✗版本 | `specglossspecmaskopaquebn.fxgraph` | effects | 1 | 高光光澤高光遮罩不透明 bn 著色器 | 自译·含未译词元 |
| ✗版本 | `specgrayscale.fxgraph` | effects | 1 | 高光灰縮放著色器 | 自译(词表) |
| ✗版本 | `specialfade.fxgraph` | effects | 1 | 高光 ial 淡出著色器 | 自译·含未译词元 |
| ✗版本 | `specialrend.fxgraph` | effects | 1 | 高光 ialr 結束著色器 | 自译·含未译词元 |
| ✗P0 | `spectral.fxgraph` | effects | 1 | 高光 tral 著色器 | 自译·含未译词元 |
| ✗版本 | `spectral_hammer_base.fxgraph` | effects | 1 | 高光 tralhammer 基礎著色器 | 自译·含未译词元 |
| ✗P0 | `spectreskin.fxgraph` | effects | 1 | 高光 tre 皮膚著色器 | 自译·含未译词元 |
| ✗版本 | `specular_add.fxgraph` | effects | 2 | 高光疊加著色器 | 自译(词表) |
| ✗版本 | `specular_coloroverride.fxgraph` | effects | 1 | 高光色覆寫著色器 | 自译(词表) |
| ✗版本 | `specularaddtex.fxgraph` | effects | 1 | 高光疊加紋理著色器 | 自译(词表) |
| ✗版本 | `specularcolor.fxgraph` | effects | 1 | 高光色著色器 | 自译(词表) |
| ✗版本 | `specularmulti_fromalpha.fxgraph` | effects | 1 | 高光多重由透明著色器 | 自译(词表) |
| ✗版本 | `specularpbr.fxgraph` | effects | 1 | 高光 PBR 著色器 | 自译(词表) |
| ✗版本 | `specularrgbmult.fxgraph` | effects | 1 | 高光 RGB 相乘著色器 | 自译(词表) |
| ✅ | `spelldamagebuff.fxgraph` | effects | 1 | spelldamage 增益著色器 | 自译·含未译词元 |
| ✗版本 | `sphere_emissiverimmask.fxgraph` | effects | 1 | 球體自發光 rim 遮罩著色器 | 自译·含未译词元 |
| ✗版本 | `sphere_mask.fxgraph` | effects | 2 | 球體遮罩著色器 | 自译(词表) |
| ✗版本 | `sphere_mask2.fxgraph` | effects | 3 | 球體遮罩 2 著色器 | 自译(词表) |
| ✗版本 | `sphere_mask_byalpha_texfinal.fxgraph` | effects | 1 | 球體遮罩按透明最終紋理著色器 | 自译(词表) |
| ✗版本 | `sphere_rotate.fxgraph` | effects | 1 | 球體旋轉著色器 | 自译(词表) |
| ✗版本 | `sphere_tile_addc.fxgraph` | effects | 1 | 球體平鋪疊加 c 著色器 | 自译·含未译词元 |
| ✗P0 | `sphereemitter.fxgraph` | effects | 1 | 球體發射器著色器 | 自译(词表) |
| ✗版本 | `spheremask_wp_origin.fxgraph` | effects | 1 | 球體遮罩世界位置原點著色器 | 自译(词表) |
| ✗版本 | `spheretransition.fxgraph` | effects | 1 | 球體過渡著色器 | 自译(词表) |
| ✗P0 | `spherical.fxgraph` | effects | 1 | 球形著色器 | 自译(词表) |
| ✗版本 | `spherical_albedohueshift.fxgraph` | effects | 1 | 球形反照率色調偏移著色器 | 自译(词表) |
| ✗版本 | `spherical_albedohueshift_prelightfinal.fxgraph` | effects | 1 | 球形反照率色調偏移前置光照最終著色器 | 自译(词表) |
| ✗版本 | `spherical_albedomultiplier.fxgraph` | effects | 1 | 球形反照率多重 plier 著色器 | 自译·含未译词元 |
| ✗版本 | `spherical_alphamask.fxgraph` | effects | 1 | 球形透明遮罩著色器 | 自译(词表) |
| ✗版本 | `spherical_alphamask_texinit.fxgraph` | effects | 1 | 球形透明遮罩紋理初始著色器 | 自译(词表) |
| ✗版本 | `spherical_emissivemultiplier.fxgraph` | effects | 1 | 球形自發光多重 plier 著色器 | 自译·含未译词元 |
| ✗版本 | `spherical_emissivemultiplier_prelight.fxgraph` | effects | 2 | 球形自發光多重 plier 前置光照著色器 | 自译·含未译词元 |
| ✅ | `spherical_fade.fxgraph` | effects | 1 | 球形淡出著色器 | 自译(词表) |
| ✗版本 | `spherical_suck.fxgraph` | effects | 1 | 球形吸入著色器 | 自译(词表) |
| ✗P2 | `spider_flipbookloop.fxgraph` | effects | 1 | spider 翻書動畫循環著色器 | 自译·含未译词元 |
| ✗P0 | `spikeanimation_ctrls.fxgraph` | effects | 1 | 尖刺動畫控制著色器 | 自译(词表) |
| ✗版本 | `spikecurve.fxgraph` | effects | 1 | 尖刺曲線著色器 | 自译(词表) |
| ✗版本 | `spikeretract.fxgraph` | effects | 1 | 尖刺 retract 著色器 | 自译·含未译词元 |
| ✗版本 | `spiral.fxgraph` | effects | 1 | spiral 著色器 | 自译·含未译词元 |
| ✗版本 | `spireswall01_bn.fxgraph` | environment | 1 | spires 牆 01 bn 著色器 | 自译·含未译词元 |
| ✗P0 | `spiritualenergy.fxgraph` | effects | 1 | 靈魂 ualenergy 著色器 | 自译·含未译词元 |
| ✗版本 | `splitcolours.fxgraph` | effects | 1 | split 色 s 著色器 | 自译·含未译词元 |
| ✗P0 | `spring.fxgraph` | effects | 1 | sp 環著色器 | 自译·含未译词元 |
| ✗版本 | `srn_cavewallgradient.fxgraph` | environment | 1 | srncave 牆漸層著色器 | 自译·含未译词元 |
| ✗版本 | `ss_base_soul_7.fxgraph` | effects | 1 | ss 基礎靈魂 7 著色器 | 自译·含未译词元 |
| ✅ | `ss_mirror.fxgraph` | effects | 1 | ss 鏡像著色器 | 自译·含未译词元 |
| ✗版本 | `ssj2.fxgraph` | effects | 1 | ssj2 著色器 | 自译·含未译词元 |
| ✗版本 | `ssr_scalemovemuddle.fxgraph` | effects | 1 | SSR 縮放移動泥地 dle 著色器 | 自译·含未译词元 |
| ✗版本 | `sss_add_lite.fxgraph` | effects | 1 | SSS 疊加精簡著色器 | 自译(词表) |
| ✗版本 | `sss_byalbedo.fxgraph` | effects | 1 | SSS 依反照率著色器 | 自译(词表) |
| ✗版本 | `sss_coloroverride.fxgraph` | effects | 1 | SSS 色覆寫著色器 | 自译(词表) |
| ✗版本 | `sss_mask_fresnel.fxgraph` | effects | 1 | SSS 遮罩菲涅爾著色器 | 自译(词表) |
| ✗版本 | `sss_remaphue.fxgraph` | effects | 1 | SSS 重映射色調著色器 | 自译(词表) |
| ✗版本 | `sss_translucencyctrls.fxgraph` | effects | 1 | SSS translucency 控制著色器 | 自译·含未译词元 |
| ✗版本 | `sssmult.fxgraph` | effects | 1 | 次表面散射相乘著色器 | 自译(词表) |
| ✗版本 | `sssmult_byalpha.fxgraph` | effects | 1 | 次表面散射相乘按透明著色器 | 自译(词表) |
| ✗版本 | `sssmult_prelight.fxgraph` | effects | 1 | 次表面散射相乘前置光照著色器 | 自译(词表) |
| ✗版本 | `sssmulti_byalpha.fxgraph` | effects | 1 | 次表面散射相乘按透明著色器 | 自译(词表) |
| ✗版本 | `sssmulti_byalphaprelight.fxgraph` | effects | 1 | 次表面散射相乘按透明前置光照著色器 | 自译(词表) |
| ✗版本 | `sssmulti_byfresnel.fxgraph` | effects | 1 | 次表面散射相乘依菲涅爾著色器 | 自译(词表) |
| ✗版本 | `sssmulti_fromalpha.fxgraph` | effects | 1 | 次表面散射相乘由透明著色器 | 自译(词表) |
| ✗版本 | `sssmulti_fromalpha_prelightcal.fxgraph` | effects | 1 | 次表面散射相乘由透明前置光照 cal 著色器 | 自译·含未译词元 |
| ✗版本 | `sssmulti_height.fxgraph` | effects | 1 | 次表面散射相乘高度著色器 | 自译(词表) |
| ✗版本 | `sssmulti_height_prelightfinal.fxgraph` | effects | 1 | 次表面散射相乘高度前置光照最終著色器 | 自译(词表) |
| ✗版本 | `ssssaturation_byalpha.fxgraph` | effects | 1 | 次表面散射飽和度按透明著色器 | 自译(词表) |
| ✗P0 | `stackcount_hide.fxgraph` | effects | 4 | stackcount 隱藏著色器 | 自译·含未译词元 |
| ✅ | `stag_furfx.fxgraph` | effects | 2 | stagfur 特效著色器 | 自译·含未译词元 |
| ✗P0 | `stage_ctrl.fxgraph` | effects | 1 | stage 控制著色器 | 自译·含未译词元 |
| ✗P0 | `stagfx.fxgraph` | effects | 1 | stag 特效著色器 | 自译·含未译词元 |
| ✗P0 | `stainedglass_cloudshadows.fxgraph` | environment | 1 | 彩繪玻璃雲 hadows 著色器 | 自译·含未译词元 |
| ✗版本 | `standalone_init.fxgraph` | effects | 1 | st 與 al 單初始著色器 | 自译·含未译词元 |
| ✗版本 | `stars.fxgraph` | effects | 1 | 星星著色器 | 自译(词表) |
| ✗版本 | `static_alpha_mask.fxgraph` | effects | 1 | 靜態透明遮罩著色器 | 自译(词表) |
| ✗版本 | `statuemovefade.fxgraph` | effects | 1 | statue 移動淡出著色器 | 自译·含未译词元 |
| ✗版本 | `stillwater.fxgraph` | effects | 1 | still 水著色器 | 自译·含未译词元 |
| ✗版本 | `stillwaterfootstepsplashtrigger.fxgraph` | effects | 1 | still 水 foot 階 pl 灰燼 trigger 著色器 | 自译·含未译词元 |
| ✗P0/经济 | `storm_cloud.fxgraph` | effects | 2 | 風暴雲著色器 | 自译(词表) |
| ✅ | `storm_cloud_prtcl.fxgraph` | effects | 1 | 風暴雲 prtcl 著色器 | 自译·含未译词元 |
| ✗版本 | `stromatoliteledge_blend.fxgraph` | environment | 1 | 疊石岩緣混合著色器 | 既有对照 |
| ✗版本 | `stromatolites_blend.fxgraph` | environment | 1 | 疊石混合著色器 | 既有对照 |
| ✗版本 | `stuck.fxgraph` | effects | 1 | stuck 著色器 | 自译·含未译词元 |
| ✗版本 | `stunnedsoul.fxgraph` | effects | 2 | stunned 靈魂著色器 | 自译·含未译词元 |
| ✗经济 | `subsurfacehsvshift.fxgraph` | effects | 1 | 子面 hsvshift 著色器 | 自译·含未译词元 |
| ◐1/6 | `subsurfacerefraction.fxgraph` | effects | 6 | 子面折射著色器 | 自译(词表) |
| ✗P2 | `subsurfacerefraction_custom.fxgraph` | effects | 1 | 子面折射自訂著色器 | 自译(词表) |
| ✗版本 | `subsurfacerefraction_mask.fxgraph` | effects | 1 | 子面折射遮罩著色器 | 自译(词表) |
| ✗P0 | `subsurfacerefraction_trl.fxgraph` | effects | 2 | 子面折射 trl 著色器 | 自译·含未译词元 |
| ✗版本 | `subsurfacerefractionmasked.fxgraph` | effects | 1 | 子面折射遮罩著色器 | 自译(词表) |
| ✗P0 | `subsurfacerefractivewater.fxgraph` | effects | 1 | 子面 refractive 水著色器 | 自译·含未译词元 |
| ✗版本 | `subsurfacescattering.fxgraph` | effects | 1 | 子面 scatte 環著色器 | 自译·含未译词元 |
| ✗版本 | `subsurfacescatteringnotex.fxgraph` | effects | 1 | 子面 scatte 環不紋理著色器 | 自译·含未译词元 |
| ✗版本 | `subsurfaceshadows.fxgraph` | effects | 1 | 子面陰影 s 著色器 | 自译·含未译词元 |
| ✗版本 | `subsurfaceuv_3layer.fxgraph` | effects | 1 | 子面 UV3 layer 著色器 | 自译·含未译词元 |
| ✗版本 | `subsurfaceuv_harmonyportal.fxgraph` | effects | 1 | 子面 UVharmony 傳送門著色器 | 自译·含未译词元 |
| ✗版本 | `subtractvertexalpha.fxgraph` | effects | 1 | 子 tract 頂點透明著色器 | 自译·含未译词元 |
| ✗版本 | `suck.fxgraph` | effects | 1 | 吸入著色器 | 自译(词表) |
| ✗版本 | `suck_in_cba.fxgraph` | effects | 1 | 吸入內 cba 著色器 | 自译·含未译词元 |
| ✗版本 | `suckin.fxgraph` | effects | 2 | 吸入內著色器 | 自译(词表) |
| ✗版本 | `suffer_weapon.fxgraph` | effects | 1 | suffer 武器著色器 | 自译·含未译词元 |
| ✗版本 | `suffering_glowtip.fxgraph` | effects | 1 | suffe 環發光端點著色器 | 自译·含未译词元 |
| ✗版本 | `suffering_wp_shader.fxgraph` | effects | 1 | suffe 環世界位置著色器 | 自译·含未译词元 |
| ✗版本 | `summonfade.fxgraph` | effects | 1 | 召喚淡出著色器 | 自译(词表) |
| ✗经济 | `sun5.fxgraph` | effects | 1 | 日 5 著色器 | 自译(词表) |
| ✗P0 | `sun_radial_rays.fxgraph` | effects | 1 | 日輻射 rays 著色器 | 自译·含未译词元 |
| ✗版本 | `surface_edgewear.fxgraph` | effects | 1 | 面邊緣 wear 著色器 | 自译·含未译词元 |
| ✗版本/P0 | `surface_init.fxgraph` | effects | 2 | 面初始著色器 | 自译(词表) |
| ✗版本 | `surfacetensioncollision.fxgraph` | effects | 1 | 面 tension 色 lision 著色器 | 自译·含未译词元 |
| ✗版本 | `surge_arm.fxgraph` | effects | 1 | 湧浪 arm 著色器 | 自译·含未译词元 |
| ✗版本 | `surge_armmask.fxgraph` | effects | 1 | 湧浪 arm 遮罩著色器 | 自译·含未译词元 |
| ✗版本 | `surge_texture.fxgraph` | effects | 1 | 湧浪紋理著色器 | 自译(词表) |
| ✗版本 | `surge_timehue.fxgraph` | effects | 1 | 湧浪時間色調著色器 | 自译(词表) |
| ✗P0 | `surge_tochannel.fxgraph` | effects | 1 | 湧浪寫入通道著色器 | 自译(词表) |
| ✗版本 | `surge_vibrance.fxgraph` | effects | 1 | 湧浪飽和度增強著色器 | 自译(词表) |
| ✗版本 | `surgetime_customdata.fxgraph` | effects | 1 | 湧浪時間自訂數據著色器 | 自译(词表) |
| ✗版本 | `sway.fxgraph` | effects | 1 | sway 著色器 | 自译·含未译词元 |
| ✗版本 | `swelling_explosion.fxgraph` | effects | 1 | swell 內 g 爆炸著色器 | 自译·含未译词元 |
| ✗版本 | `swim.fxgraph` | effects | 1 | swim 著色器 | 自译·含未译词元 |
| ✗版本 | `symmetrybase.fxgraph` | effects | 1 | symmetry 基礎著色器 | 自译·含未译词元 |
| ✗版本 | `syncedspawn.fxgraph` | effects | 1 | syncedspawn 著色器 | 自译·含未译词元 |
| ✗版本 | `syncedspawnposition.fxgraph` | effects | 1 | syncedspawn 位置著色器 | 自译·含未译词元 |
| ✗版本 | `syncedspawnposition_postintegrate.fxgraph` | effects | 1 | syncedspawn 位置 pos 色調 egrate 著色器 | 自译·含未译词元 |
| ✗版本 | `tar_posion.fxgraph` | effects | 1 | tarposion 著色器 | 自译·含未译词元 |
| ✗经济 | `tbnnormalvariancetoroughness.fxgraph` | effects | 1 | tbn 正常差至粗糙 ness 著色器 | 自译·含未译词元 |
| ✗P0 | `techengraving.fxgraph` | effects | 1 | techengrav 內 g 著色器 | 自译·含未译词元 |
| ✗版本 | `template_color.fxgraph` | effects | 1 | template 色著色器 | 自译·含未译词元 |
| ✗版本 | `template_groundeffect.fxgraph` | effects | 1 | template 地面 effect 著色器 | 自译·含未译词元 |
| ✗版本 | `template_impactcircle.fxgraph` | effects | 1 | templateimpact 圓著色器 | 自译·含未译词元 |
| ✗版本 | `template_waverectangle.fxgraph` | effects | 1 | template 波矩形 angle 著色器 | 自译·含未译词元 |
| ✗版本 | `template_wavering.fxgraph` | effects | 1 | template 波環著色器 | 自译·含未译词元 |
| ✗P0 | `tendrils.fxgraph` | effects | 1 | t 結束 rils 著色器 | 自译·含未译词元 |
| ✗版本 | `tentacle.fxgraph` | effects | 1 | tentacle 著色器 | 自译·含未译词元 |
| ✗版本 | `tentacle_grd.fxgraph` | effects | 2 | tentacle 地面著色器 | 自译·含未译词元 |
| ✗版本 | `tentacle_main_vtxcol.fxgraph` | effects | 1 | tentacle 主頂點色著色器 | 自译·含未译词元 |
| ✗版本 | `tentacles.fxgraph` | effects | 1 | tentacles 著色器 | 自译·含未译词元 |
| ✗版本 | `terraincontactglow.fxgraph` | effects | 1 | ter 降雨接觸發光著色器 | 自译·含未译词元 |
| ✗版本 | `test.fxgraph` | effects | 1 | 測試著色器 | 自译(词表) |
| ✗P0 | `texturefrac.fxgraph` | effects | 2 | 紋理 frac 著色器 | 自译·含未译词元 |
| ✗版本 | `the_sandening.fxgraph` | effects | 1 | the 沙 en 內 g 著色器 | 自译·含未译词元 |
| ✗P0 | `theancientorder_tattoos.fxgraph` | effects | 1 | theancien 至 rdertat 至 os 著色器 | 自译·含未译词元 |
| ✗版本 | `thinfilmiridescence.fxgraph` | effects | 1 | 細 filmiridescence 著色器 | 自译·含未译词元 |
| ✗版本 | `thunderswirlcloud.fxgraph` | effects | 1 | th 下方 swirl 雲著色器 | 自译·含未译词元 |
| ✗版本 | `tileground_tospawnemitteruvs.fxgraph` | effects | 1 | 平鋪地面至 spawn 發射器 UV 著色器 | 自译·含未译词元 |
| ✗版本/P0 | `time_ctrls.fxgraph` | effects | 3 | 時間控制著色器 | 自译(词表) |
| ✅ | `time_tochannel.fxgraph` | effects | 1 | 時間寫入通道著色器 | 自译(词表) |
| ✅ | `timeline_fxdisplay.fxgraph` | effects | 1 | 時間軸特效 display 著色器 | 自译·含未译词元 |
| ✗P0 | `timeline_mask_animated_particle.fxgraph` | effects | 1 | 時間軸遮罩動畫粒子著色器 | 自译(词表) |
| ✗P0 | `timelinecondition.fxgraph` | effects | 2 | 時間軸條件著色器 | 自译(词表) |
| ✗P0 | `timelineemissionctrl.fxgraph` | effects | 1 | 時間軸 emission 控制著色器 | 自译·含未译词元 |
| ✅ | `timelinefade.fxgraph` | effects | 1 | 時間軸淡出著色器 | 自译(词表) |
| ✗P0 | `timelinefloat_tocustomdata.fxgraph` | effects | 1 | 時間軸浮點至自訂數據著色器 | 自译(词表) |
| ✗P0 | `timelinefloat_tolifetime.fxgraph` | effects | 1 | 時間軸浮點至生命期著色器 | 自译(词表) |
| ✗P0 | `timelinetocustomdata.fxgraph` | effects | 1 | 時間軸至自訂數據著色器 | 自译(词表) |
| ✗版本 | `tmp_to_condition.fxgraph` | effects | 1 | tmp 至條件著色器 | 自译·含未译词元 |
| ✗版本 | `toc_woodwearblend.fxgraph` | environment | 1 | 至 c 木 wear 混合著色器 | 自译·含未译词元 |
| ✗版本 | `tornado_camerafade.fxgraph` | effects | 1 | 龍捲風相機淡出著色器 | 自译(词表) |
| ✗版本 | `tornado_dustcolour.fxgraph` | effects | 1 | 龍捲風塵土色著色器 | 自译(词表) |
| ✗版本 | `tornado_vertexdisplacement.fxgraph` | effects | 1 | 龍捲風頂點位移著色器 | 自译(词表) |
| ✗版本 | `tornadocapfix.fxgraph` | effects | 1 | 龍捲風 cap 修正著色器 | 自译·含未译词元 |
| ✗版本 | `tornadocolorsss.fxgraph` | effects | 1 | 龍捲風色次表面散射著色器 | 自译(词表) |
| ✗版本 | `tornadocolorsss_chaos.fxgraph` | effects | 1 | 龍捲風色次表面散射混沌著色器 | 自译(词表) |
| ✗版本 | `tornadocolorsss_cold.fxgraph` | effects | 1 | 龍捲風色次表面散射冰冷著色器 | 自译(词表) |
| ✗版本 | `tornadocolorsss_fire.fxgraph` | effects | 1 | 龍捲風色次表面散射火焰著色器 | 自译(词表) |
| ✗版本 | `tornadocolorsss_light.fxgraph` | effects | 1 | 龍捲風色次表面散射光著色器 | 自译(词表) |
| ✗版本 | `tornadomaterial.fxgraph` | effects | 1 | 龍捲風材質著色器 | 自译(词表) |
| ✗P0 | `tornadomesh.fxgraph` | effects | 2 | 龍捲風網格著色器 | 自译(词表) |
| ✗版本 | `tornadoshade&mask.fxgraph` | effects | 1 | 龍捲風 shade 遮罩著色器 | 自译·含未译词元 |
| ✗版本 | `tornadowind.fxgraph` | effects | 1 | 龍捲風風著色器 | 自译(词表) |
| ✗P0 | `totemglowctrl.fxgraph` | effects | 1 | 圖騰發光控制著色器 | 自译(词表) |
| ✗P0 | `toxicground.fxgraph` | effects | 1 | 至 xic 地面著色器 | 自译·含未译词元 |
| ✗版本 | `tpl_triplanarnoisewatervariant.fxgraph` | environment | 1 | tpl 三面噪聲水 variant 著色器 | 自译·含未译词元 |
| ✗版本 | `tpl_wateredgemask.fxgraph` | environment | 1 | tpl 水邊緣遮罩著色器 | 自译·含未译词元 |
| ✗版本 | `trail_axis_lock.fxgraph` | effects | 1 | 軌跡 axis 鎖定著色器 | 自译·含未译词元 |
| ✗版本 | `trail_lines.fxgraph` | effects | 1 | 軌跡線著色器 | 自译(词表) |
| ✗版本 | `trail_mask.fxgraph` | effects | 1 | 軌跡遮罩著色器 | 自译(词表) |
| ✗版本 | `trail_sampler.fxgraph` | effects | 1 | 軌跡採樣 r 著色器 | 自译·含未译词元 |
| ✗版本 | `trail_samplerpbr.fxgraph` | effects | 1 | 軌跡採樣 rPBR 著色器 | 自译·含未译词元 |
| ✗经济/P0 | `trail_uvs_tip.fxgraph` | effects | 3 | 軌跡 UV 端點著色器 | 自译(词表) |
| ✗版本 | `trail_uvselect.fxgraph` | effects | 1 | 軌跡 UVelect 著色器 | 自译·含未译词元 |
| ✗版本 | `trail_vertexuvselect.fxgraph` | effects | 1 | 軌跡頂點 UVelect 著色器 | 自译·含未译词元 |
| ✗P0 | `traildata_tochannel.fxgraph` | effects | 1 | 軌跡數據寫入通道著色器 | 自译(词表) |
| ✗P0 | `translate_along.fxgraph` | effects | 1 | 平移沿著色器 | 自译(词表) |
| ✗P0 | `translate_along_overlife.fxgraph` | effects | 1 | 平移沿隨生命著色器 | 自译(词表) |
| ✗P0 | `translate_local.fxgraph` | effects | 1 | 平移局部著色器 | 自译(词表) |
| ✗P0 | `translate_local_meshuvs.fxgraph` | effects | 1 | 平移局部網格 UV 著色器 | 自译(词表) |
| ✗P0 | `translate_local_overlife.fxgraph` | effects | 2 | 平移局部隨生命著色器 | 自译(词表) |
| ✗P0 | `translate_local_tlf.fxgraph` | effects | 1 | 平移局部軌跡生命著色器 | 自译(词表) |
| ✗版本 | `translate_mesh_byalpha.fxgraph` | effects | 1 | 平移網格按透明著色器 | 自译(词表) |
| ✗P0 | `translate_world.fxgraph` | effects | 1 | 平移世界著色器 | 自译(词表) |
| ✗P0 | `translate_world_bystages.fxgraph` | effects | 1 | 平移世界依 stages 著色器 | 自译·含未译词元 |
| ✗P0 | `translate_world_overlife.fxgraph` | effects | 1 | 平移世界隨生命著色器 | 自译(词表) |
| ✗P0 | `translate_world_overuv.fxgraph` | leagues | 1 | 平移世界上方 UV 著色器 | 自译(词表) |
| ✗版本 | `translucencytex.fxgraph` | effects | 1 | translucency 紋理著色器 | 自译·含未译词元 |
| ✗版本 | `tree01.fxgraph` | environment | 1 | 樹木著色器 | 既有对照 |
| ✅ | `treefade.fxgraph` | effects | 1 | 樹木淡出著色器 | 自译(词表) |
| ✗版本 | `trieleball.fxgraph` | effects | 1 | trieleb 全著色器 | 自译·含未译词元 |
| ✗版本 | `trielement_mask.fxgraph` | effects | 1 | trielement 遮罩著色器 | 自译·含未译词元 |
| ✗P0 | `triggerangularvelocity.fxgraph` | effects | 2 | triggerangular 速度著色器 | 自译·含未译词元 |
| ✗P0 | `triggereveryframe.fxgraph` | effects | 1 | triggere 極幀著色器 | 自译·含未译词元 |
| ✗P0 | `triggerforcexyz.fxgraph` | effects | 3 | trigger 力 xyz 著色器 | 自译·含未译词元 |
| ✗P0 | `triggerinertia.fxgraph` | effects | 1 | trigger 內 ertia 著色器 | 自译·含未译词元 |
| ✗P0 | `triggeronaggression.fxgraph` | effects | 1 | triggeronaggression 著色器 | 自译·含未译词元 |
| ✗版本 | `triggeroncondition.fxgraph` | effects | 1 | triggeron 條件著色器 | 自译·含未译词元 |
| ✗版本 | `triplanarnoiseopacityoverlay.fxgraph` | environment | 1 | 三面噪聲不透明疊加著色器 | 既有对照 |
| ✗版本 | `tro_mossblend.fxgraph` | environment | 1 | tromoss 混合著色器 | 自译·含未译词元 |
| ✗P0 | `trv_maskeddetailmapping.fxgraph` | environment | 1 | trv 遮罩細節貼圖 p 內 g 著色器 | 自译·含未译词元 |
| ✗P0 | `tweak_gloss.fxgraph` | effects | 1 | tweak 光澤著色器 | 自译·含未译词元 |
| ✗版本 | `tweak_gloss_mask.fxgraph` | effects | 1 | tweak 光澤遮罩著色器 | 自译·含未译词元 |
| ✗版本 | `tweak_spec_mask.fxgraph` | effects | 1 | tweak 高光遮罩著色器 | 自译·含未译词元 |
| ✗P0 | `tweak_speccolour.fxgraph` | effects | 1 | tweak 高光色著色器 | 自译·含未译词元 |
| ✗版本 | `two_noise_multiplied_mask.fxgraph` | effects | 1 | 雙噪聲多重 plied 遮罩著色器 | 自译·含未译词元 |
| ✗版本 | `twomaterialsmasked_withparallax.fxgraph` | environment | 1 | 雙材質視差遮罩著色器 | 既有对照 |
| ✗版本 | `twomaterialvertexblend.fxgraph` | environment | 1 | 雙材質頂點混合著色器 | 既有对照 |
| ✗版本 | `twomaterialvertexblend_withparallax.fxgraph` | environment | 1 | 雙材質頂點視差混合著色器 | 既有对照 |
| ✗版本 | `u_mask_scale_byalpha.fxgraph` | effects | 1 | u 遮罩縮放按透明著色器 | 自译·含未译词元 |
| ✗版本 | `u_scale_byalpha.fxgraph` | effects | 1 | u 縮放按透明著色器 | 自译·含未译词元 |
| ✗版本 | `undertakerbodyspecularc.fxgraph` | effects | 1 | 下方 takerbody 高光 c 著色器 | 自译·含未译词元 |
| ✗版本 | `undertakerwingsspecularc.fxgraph` | effects | 1 | 下方 taker 翼高光 c 著色器 | 自译·含未译词元 |
| ◐1/4 | `unique_claw_glow.fxgraph` | effects | 4 | unique 爪發光著色器 | 自译·含未译词元 |
| ✗P0 | `update_bonestakectrls.fxgraph` | effects | 1 | 更新骨 stake 控制著色器 | 自译·含未译词元 |
| ✗版本 | `update_groundtexture.fxgraph` | effects | 2 | 更新地面紋理著色器 | 自译(词表) |
| ✗版本 | `update_windvelocitymulti.fxgraph` | effects | 1 | 更新風速度多重著色器 | 自译(词表) |
| ✗P0 | `updatescaleondeath.fxgraph` | effects | 1 | 更新縮放 ondeath 著色器 | 自译·含未译词元 |
| ✗版本 | `updatespeed.fxgraph` | effects | 1 | 更新 speed 著色器 | 自译·含未译词元 |
| ✗P0 | `updatespeed_emitteruvs.fxgraph` | effects | 1 | 更新 speed 發射器 UV 著色器 | 自译·含未译词元 |
| ✗版本 | `updatespeedondeath.fxgraph` | effects | 1 | 更新 speedondeath 著色器 | 自译·含未译词元 |
| ✗P0 | `updatespeedonglobalaggression.fxgraph` | effects | 1 | 更新 speedonglobalaggression 著色器 | 自译·含未译词元 |
| ✗P0 | `updatespeedonlocalaggression.fxgraph` | effects | 1 | 更新 speedon 局部 aggression 著色器 | 自译·含未译词元 |
| ✗P0 | `updatespeedscale.fxgraph` | effects | 1 | 更新 speed 縮放著色器 | 自译·含未译词元 |
| ✗版本 | `uploadtotaltraveldistance.fxgraph` | effects | 1 | upload 至 taltravel 距離著色器 | 自译·含未译词元 |
| ✗版本 | `utility_beamlengthfactor.fxgraph` | effects | 1 | 實用光束長度 fac 至 r 著色器 | 自译·含未译词元 |
| ✗版本 | `utility_beamuvfix.fxgraph` | effects | 1 | 實用光束 UV 修正著色器 | 自译(词表) |
| ✅ | `utility_muddleenoise21.fxgraph` | effects | 1 | 實用泥地 dlee 噪聲 21 著色器 | 自译·含未译词元 |
| ✅ | `utility_muddleflowtex.fxgraph` | effects | 1 | 實用泥地 dle 流動紋理著色器 | 自译·含未译词元 |
| ✅ | `utility_muddlepnoise31.fxgraph` | effects | 1 | 實用泥地 dlep 噪聲 31 著色器 | 自译·含未译词元 |
| ✅ | `utility_muddletexture.fxgraph` | effects | 1 | 實用混合紋理 ture 著色器 | 自译·含未译词元 |
| ✗版本 | `utility_verticalmask.fxgraph` | effects | 1 | 實用垂直遮罩著色器 | 自译(词表) |
| ✗版本 | `uv+.fxgraph` | effects | 1 | UV 著色器 | 自译(词表) |
| ✗版本 | `uv.fxgraph` | effects | 1 | UV 著色器 | 自译(词表) |
| ✅ | `uv_animatedtextureflow.fxgraph` | effects | 1 | UV 動畫紋理流動著色器 | 自译(词表) |
| ✗版本 | `uv_byaosize.fxgraph` | effects | 1 | UV 依環境光遮蔽 size 著色器 | 自译·含未译词元 |
| ✗版本 | `uv_byobjectsize.fxgraph` | effects | 1 | UV 依物體 size 著色器 | 自译·含未译词元 |
| ✗版本 | `uv_ctrls.fxgraph` | effects | 1 | UV 控制著色器 | 自译(词表) |
| ✗版本 | `uv_flipbook.fxgraph` | effects | 1 | UV 翻書動畫著色器 | 自译(词表) |
| ◐1/3 | `uv_polarcoordinates.fxgraph` | effects | 3 | UV polarcoord 內 ates 著色器 | 自译·含未译词元 |
| ✗版本 | `uv_randomflipu.fxgraph` | effects | 1 | UV 隨機 flipu 著色器 | 自译·含未译词元 |
| ✗版本 | `uv_randomflipv.fxgraph` | effects | 1 | UV 隨機 flipv 著色器 | 自译·含未译词元 |
| ✅ | `uv_randomoffset.fxgraph` | effects | 1 | UV 隨機偏移著色器 | 自译(词表) |
| ✗版本 | `uv_randomverticaloffset.fxgraph` | effects | 1 | UV 隨機垂直偏移著色器 | 自译(词表) |
| ✗版本 | `uv_randomverticalscale.fxgraph` | effects | 1 | UV 隨機垂直縮放著色器 | 自译(词表) |
| ✗版本 | `uv_randomverticalscale_tile.fxgraph` | effects | 1 | UV 隨機垂直縮放平鋪著色器 | 自译(词表) |
| ✗版本 | `uv_rotate.fxgraph` | effects | 1 | UV 旋轉著色器 | 自译(词表) |
| ✗版本 | `uv_scale_byalpha.fxgraph` | effects | 1 | UV 縮放按透明著色器 | 自译(词表) |
| ✗版本 | `uv_scale_byalpha2.fxgraph` | effects | 1 | UV 縮放按透明 2 著色器 | 自译(词表) |
| ✗版本 | `uv_stretch.fxgraph` | effects | 1 | UV 拉伸著色器 | 自译(词表) |
| ✗版本 | `uv_stretch_byalpha.fxgraph` | effects | 1 | UV 拉伸按透明著色器 | 自译(词表) |
| ✗P0 | `uv_swirl.fxgraph` | effects | 1 | UV swirl 著色器 | 自译·含未译词元 |
| ✗版本 | `uv_tweaks.fxgraph` | effects | 1 | UV tweaks 著色器 | 自译·含未译词元 |
| ✗版本 | `uv_verticalscrolling.fxgraph` | effects | 1 | UV 垂直捲動內 g 著色器 | 自译·含未译词元 |
| ✅ | `uv_waterfall_warp.fxgraph` | effects | 2 | UV 水 f 全扭曲著色器 | 自译·含未译词元 |
| ✗版本 | `uvgrow.fxgraph` | effects | 1 | UVgrow 著色器 | 自译·含未译词元 |
| ✗版本 | `uvoffset.fxgraph` | effects | 1 | UV 偏移著色器 | 自译(词表) |
| ✗P0 | `uvoffset_random.fxgraph` | effects | 1 | UV 偏移隨機著色器 | 自译(词表) |
| ✗版本 | `uvwater.fxgraph` | effects | 1 | UV 水著色器 | 自译(词表) |
| ✗版本 | `uvworldflow_beehive.fxgraph` | effects | 1 | UV 世界流動 beehive 著色器 | 自译·含未译词元 |
| ✗版本 | `uvworldflow_bloodlord_wp.fxgraph` | effects | 1 | UV 世界流動血液 lord 世界位置著色器 | 自译·含未译词元 |
| ✗版本 | `v_mask_scale_byalpha.fxgraph` | effects | 1 | v 遮罩縮放按透明著色器 | 自译·含未译词元 |
| ✗版本 | `v_scale_byalpha.fxgraph` | effects | 1 | v 縮放按透明著色器 | 自译·含未译词元 |
| ✗版本 | `vaal_sub.fxgraph` | effects | 1 | vaal 子著色器 | 自译·含未译词元 |
| ✗版本 | `veinscroll.fxgraph` | effects | 1 | ve 內捲動著色器 | 自译·含未译词元 |
| ✗版本 | `velocity.fxgraph` | effects | 1 | 速度著色器 | 自译(词表) |
| ✗P0 | `velocity_tochannel.fxgraph` | effects | 1 | 速度寫入通道著色器 | 自译(词表) |
| ✗P0 | `velocityalong.fxgraph` | effects | 1 | 速度沿著色器 | 自译(词表) |
| ✗版本 | `velocitylocal.fxgraph` | effects | 1 | 速度局部著色器 | 自译(词表) |
| ✗版本 | `velocityrandom.fxgraph` | effects | 1 | 速度隨機著色器 | 自译(词表) |
| ✗版本 | `velocityrandomoverride.fxgraph` | effects | 2 | 速度隨機覆寫著色器 | 自译(词表) |
| ✗P0 | `velocityscale_xyz.fxgraph` | effects | 1 | 速度縮放 XYZ 著色器 | 自译(词表) |
| ✗版本 | `velocityworld.fxgraph` | effects | 1 | 速度世界著色器 | 自译(词表) |
| ✗版本 | `vert_tear.fxgraph` | effects | 1 | verttear 著色器 | 自译·含未译词元 |
| ✗P0 | `vertex_ground_cracks.fxgraph` | effects | 1 | 頂點地面裂紋著色器 | 自译(词表) |
| ✗版本 | `vertexcoloroutput.fxgraph` | effects | 1 | 頂點色輸出著色器 | 自译(词表) |
| ✗P0 | `vertexcolour.fxgraph` | effects | 1 | 頂點色著色器 | 自译(词表) |
| ✅ | `vertexcolour_heightblendground.fxgraph` | environment | 1 | 頂點色高度混合地面著色器 | 自译(词表) |
| ✗P0 | `vertexcolour_hueadjustment_mask.fxgraph` | environment | 1 | 頂點色色調 adjustment 遮罩著色器 | 自译·含未译词元 |
| ✅ | `vertexcolour_materialblend.fxgraph` | environment | 1 | 頂點色材質混合著色器 | 自译(词表) |
| ✅ | `vertexcolour_tochannel.fxgraph` | effects | 1 | 頂點色寫入通道著色器 | 自译(词表) |
| ✗版本 | `vertexcolouropacity.fxgraph` | environment | 1 | 頂點色不透明著色器 | 既有对照 |
| ✅ | `vertexcolouropacitymask.fxgraph` | environment | 1 | 頂點色不透明遮罩著色器 | 既有对照 |
| ✗版本 | `vertexdisplace_byfresnelfactor.fxgraph` | effects | 1 | 頂點 displace 依菲涅爾 fac 至 r 著色器 | 自译·含未译词元 |
| ✗版本 | `vertexdisplacement.fxgraph` | effects | 1 | 頂點位移著色器 | 自译(词表) |
| ✗版本 | `vertexexplosion.fxgraph` | effects | 1 | 頂點爆炸著色器 | 自译(词表) |
| ✗P0 | `vertexoffset_heightposition.fxgraph` | environment | 1 | 頂點偏移高度位置著色器 | 自译(词表) |
| ✗版本 | `vertextremble.fxgraph` | effects | 2 | 頂點 tremble 著色器 | 自译·含未译词元 |
| ✗版本/P0 | `verticalfade.fxgraph` | effects | 2 | 垂直淡出著色器 | 自译(词表) |
| ✗版本 | `verticalfade_add.fxgraph` | effects | 1 | 垂直淡出疊加著色器 | 自译(词表) |
| ✗版本 | `verticalfade_emissive.fxgraph` | effects | 1 | 垂直淡出自發光著色器 | 自译(词表) |
| ✗版本 | `verttransform.fxgraph` | effects | 1 | verttransform 著色器 | 自译·含未译词元 |
| ✗经济/版本 | `vibrance_albedo.fxgraph` | effects | 2 | 飽和度增強反照率著色器 | 自译(词表) |
| ✗版本 | `vibrance_albedo_prelight.fxgraph` | effects | 1 | 飽和度增強反照率前置光照著色器 | 自译(词表) |
| ✗版本 | `vibrance_albedo_prelightfinal.fxgraph` | effects | 1 | 飽和度增強反照率前置光照最終著色器 | 自译(词表) |
| ✗版本 | `vibrance_emissive_prelight.fxgraph` | effects | 1 | 飽和度增強自發光前置光照著色器 | 自译(词表) |
| ✗版本 | `vibrance_emissive_texfinal.fxgraph` | effects | 1 | 飽和度增強自發光最終紋理著色器 | 自译(词表) |
| ✗P0 | `vibrance_masked_albedo.fxgraph` | effects | 1 | 飽和度增強遮罩反照率著色器 | 自译(词表) |
| ✅ | `vignette.fxgraph` | effects | 2 | vignette 著色器 | 自译·含未译词元 |
| ✗版本 | `vine_fade.fxgraph` | effects | 1 | v 內 e 淡出著色器 | 自译·含未译词元 |
| ✗版本 | `vine_pumping.fxgraph` | effects | 1 | v 內 epump 內 g 著色器 | 自译·含未译词元 |
| ✗版本 | `vlr_corncropcolourvariation.fxgraph` | environment | 1 | vlrcorncrop 色 variation 著色器 | 自译·含未译词元 |
| ✗版本 | `vlr_cropcircleopacity.fxgraph` | environment | 1 | vlrcrop 圓不透明著色器 | 自译·含未译词元 |
| ✅ | `void_addstar.fxgraph` | effects | 1 | void 疊加星著色器 | 自译·含未译词元 |
| ✗版本 | `void_rim.fxgraph` | effects | 1 | voidrim 著色器 | 自译·含未译词元 |
| ✗版本 | `void_skin.fxgraph` | effects | 1 | void 皮膚著色器 | 自译·含未译词元 |
| ✗版本 | `voiddeath.fxgraph` | effects | 1 | voiddeath 著色器 | 自译·含未译词元 |
| ✗版本 | `volcanocrumbleparameters.fxgraph` | effects | 1 | volca 不 crumbleparameters 著色器 | 自译·含未译词元 |
| ✅ | `volcanoflareup.fxgraph` | effects | 1 | volca 不耀斑 up 著色器 | 自译·含未译词元 |
| ✗版本 | `volcanogrowthsizeparameter.fxgraph` | effects | 1 | volca 不生長 sizeparameter 著色器 | 自译·含未译词元 |
| ✗P0 | `volcanomaterial.fxgraph` | effects | 1 | volca 不材質著色器 | 自译·含未译词元 |
| ✗版本 | `volcanomaterial_crumble.fxgraph` | effects | 1 | volca 不材質 crumble 著色器 | 自译·含未译词元 |
| ✗P0 | `volcanoparameters.fxgraph` | effects | 1 | volca 不 parameters 著色器 | 自译·含未译词元 |
| ✗P2 | `volcanoshape.fxgraph` | effects | 1 | volca 不 shape 著色器 | 自译·含未译词元 |
| ✗版本 | `volcanoshape_crumble.fxgraph` | effects | 1 | volca 不 shapecrumble 著色器 | 自译·含未译词元 |
| ✗版本 | `volumetricground.fxgraph` | effects | 3 | volumetric 地面著色器 | 自译·含未译词元 |
| ✗版本 | `volumetricground_emissivedetails.fxgraph` | effects | 1 | volumetric 地面自發光細節 s 著色器 | 自译·含未译词元 |
| ✗版本 | `volumetricprojection.fxgraph` | effects | 3 | volumetric 投影著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_beamlengthexpand.fxgraph` | effects | 1 | 頂點光束長度擴展著色器 | 自译(词表) |
| ✗P0 | `vtx_boltdisplacement.fxgraph` | effects | 2 | 頂點光彈位移著色器 | 自译(词表) |
| ✗P0 | `vtx_camerafacinglock.fxgraph` | effects | 1 | 頂點相機 fac 內 g 鎖定著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_cleaves.fxgraph` | effects | 1 | 頂點 cleaves 著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_cleaves_shapeonly.fxgraph` | effects | 1 | 頂點 cleavesshape 僅著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_contactglow.fxgraph` | effects | 3 | 頂點接觸發光著色器 | 自译(词表) |
| ✗版本 | `vtx_curlnoise.fxgraph` | effects | 3 | 頂點捲曲噪聲著色器 | 自译(词表) |
| ✗版本 | `vtx_curlnoise_displacement.fxgraph` | effects | 1 | 頂點捲曲噪聲位移著色器 | 自译(词表) |
| ✗版本 | `vtx_debrisreshaper.fxgraph` | effects | 1 | 頂點 debrisresha 每著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_displacementfield.fxgraph` | effects | 4 | 頂點位移場著色器 | 自译(词表) |
| ✗版本 | `vtx_displacementfield_norandomness.fxgraph` | effects | 1 | 頂點位移場不隨機 ness 著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_doubletrail_twirl.fxgraph` | effects | 1 | 頂點雙軌跡 twirl 著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_emitcurlnoise.fxgraph` | effects | 1 | 頂點發射捲曲噪聲著色器 | 自译(词表) |
| ✗版本 | `vtx_emitscale.fxgraph` | effects | 1 | 頂點發射縮放著色器 | 自译(词表) |
| ✗P0 | `vtx_expand.fxgraph` | effects | 3 | 頂點擴展著色器 | 自译(词表) |
| ✗P0 | `vtx_expand_mirrored.fxgraph` | effects | 1 | 頂點擴展鏡像 ed 著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_fresnelfade.fxgraph` | effects | 1 | 頂點菲涅爾淡出著色器 | 自译(词表) |
| ✗版本 | `vtx_fresnelglow.fxgraph` | effects | 2 | 頂點菲涅爾發光著色器 | 自译(词表) |
| ✗版本 | `vtx_grdprojectedtrail.fxgraph` | effects | 1 | 頂點地面投射 ed 軌跡著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_ground_cracks.fxgraph` | effects | 1 | 頂點地面裂紋著色器 | 自译(词表) |
| ✗版本 | `vtx_ground_cracks_byalpha.fxgraph` | effects | 1 | 頂點地面裂紋按透明著色器 | 自译(词表) |
| ✗版本 | `vtx_groundblocking.fxgraph` | effects | 1 | 頂點地面 b 鎖定內 g 著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_groundtouch.fxgraph` | effects | 2 | 頂點地面至 uch 著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_groundtouchglow.fxgraph` | effects | 1 | 頂點地面至 uch 發光著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_heightglow.fxgraph` | effects | 1 | 頂點高度發光著色器 | 自译(词表) |
| ✗版本 | `vtx_jacobsladder.fxgraph` | effects | 1 | 頂點 jacobsl 疊加 er 著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_jacobsladder_local.fxgraph` | effects | 1 | 頂點 jacobsl 疊加 er 局部著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_laserbeam.fxgraph` | effects | 1 | 頂點雷射光束著色器 | 自译(词表) |
| ✗版本 | `vtx_laserbeam_decayglow.fxgraph` | effects | 1 | 頂點雷射光束 decay 發光著色器 | 自译·含未译词元 |
| ✗P0 | `vtx_laserbeam_edgemulti.fxgraph` | effects | 1 | 頂點雷射光束邊緣多重著色器 | 自译(词表) |
| ✗P0 | `vtx_laserbeam_edgemulti_lit.fxgraph` | effects | 1 | 頂點雷射光束邊緣多重 lit 著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_laserbeam_shapeonly.fxgraph` | effects | 1 | 頂點雷射光束 shape 僅著色器 | 自译·含未译词元 |
| ✗P0 | `vtx_lifetime_cameradepthbias.fxgraph` | effects | 1 | 頂點生命期相機深度偏置著色器 | 自译(词表) |
| ✗版本 | `vtx_lightning.fxgraph` | effects | 1 | 頂點閃電著色器 | 自译(词表) |
| ✗P0 | `vtx_lightning_length_mask.fxgraph` | effects | 1 | 頂點閃電長度遮罩著色器 | 自译(词表) |
| ✗P0 | `vtx_lightning_projection.fxgraph` | effects | 1 | 頂點閃電投影著色器 | 自译(词表) |
| ✗版本 | `vtx_lightning_taper.fxgraph` | effects | 1 | 頂點閃電 ta 每著色器 | 自译·含未译词元 |
| ✗P0 | `vtx_mask_fresnel.fxgraph` | effects | 1 | 頂點遮罩菲涅爾著色器 | 自译(词表) |
| ✗P0 | `vtx_mask_liquidflow_texture.fxgraph` | effects | 1 | 頂點遮罩液體流動紋理著色器 | 自译(词表) |
| ✗P0 | `vtx_mask_multi_normalaxis.fxgraph` | effects | 1 | 頂點遮罩多重正常 axis 著色器 | 自译·含未译词元 |
| ✗P0 | `vtx_mask_normalaxis.fxgraph` | effects | 2 | 頂點遮罩正常 axis 著色器 | 自译·含未译词元 |
| ✗P0 | `vtx_mask_objectaxis.fxgraph` | effects | 1 | 頂點遮罩物體軸著色器 | 自译(词表) |
| ✗P0 | `vtx_mask_sphere.fxgraph` | effects | 3 | 頂點遮罩球體著色器 | 自译(词表) |
| ✗P0 | `vtx_mask_sphere_multi.fxgraph` | effects | 1 | 頂點遮罩球體多重著色器 | 自译(词表) |
| ✗P0 | `vtx_mask_texture.fxgraph` | effects | 2 | 頂點遮罩紋理著色器 | 自译(词表) |
| ✗P0 | `vtx_mask_texture_multi.fxgraph` | effects | 1 | 頂點遮罩紋理多重著色器 | 自译(词表) |
| ✗P0 | `vtx_mask_triplanartex.fxgraph` | effects | 1 | 頂點遮罩三面紋理著色器 | 自译(词表) |
| ✗版本 | `vtx_meshparticlegrdcollision.fxgraph` | effects | 1 | 頂點網格粒子地面色 lision 著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_meshparticlegrdcollision_gravityonly.fxgraph` | effects | 1 | 頂點網格粒子地面色 lisiongravity 僅著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_meshparticlerampscale.fxgraph` | effects | 1 | 頂點網格粒子 ramp 縮放著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_meshparticlerampscalespline.fxgraph` | effects | 1 | 頂點網格粒子 ramp 鱗片 p 線著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_meshskew.fxgraph` | effects | 2 | 頂點網格 skew 著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_moltendisplace.fxgraph` | effects | 1 | 頂點 molt 結束 isplace 著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_offset.fxgraph` | effects | 1 | 頂點偏移著色器 | 自译(词表) |
| ✗版本 | `vtx_pertrail_scale.fxgraph` | effects | 1 | 頂點每軌跡縮放著色器 | 自译(词表) |
| ✗版本 | `vtx_posrotoffset.fxgraph` | effects | 1 | 頂點 posro 至 ffset 著色器 | 自译·含未译词元 |
| ✗P0 | `vtx_ravenflap.fxgraph` | effects | 1 | 頂點 ravenflap 著色器 | 自译·含未译词元 |
| ✗P0 | `vtx_root_growth.fxgraph` | effects | 3 | 頂點 root 生長著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_rotate.fxgraph` | effects | 1 | 頂點旋轉著色器 | 自译(词表) |
| ✗版本 | `vtx_rowmask_reshape.fxgraph` | effects | 1 | 頂點 row 遮罩 reshape 著色器 | 自译·含未译词元 |
| ✗P0/版本 | `vtx_scale.fxgraph` | effects | 11 | 頂點縮放著色器 | 自译(词表) |
| ✗P0 | `vtx_scale_z.fxgraph` | leagues | 1 | 頂點縮放 z 著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_scalemove.fxgraph` | effects | 1 | 頂點縮放移動著色器 | 自译(词表) |
| ✗版本 | `vtx_sphericaldisplacement.fxgraph` | effects | 1 | 頂點球形位移著色器 | 自译(词表) |
| ✗版本 | `vtx_terrainglow.fxgraph` | effects | 1 | 頂點 ter 降雨發光著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_terrainmask.fxgraph` | effects | 1 | 頂點 ter 降雨遮罩著色器 | 自译·含未译词元 |
| ✗P0 | `vtx_trailcyllinder.fxgraph` | effects | 1 | 頂點軌跡 cyll 內 der 著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_traildistance_scale.fxgraph` | effects | 1 | 頂點軌跡距離縮放著色器 | 自译(词表) |
| ✗版本 | `vtx_trailphase_displacement.fxgraph` | effects | 1 | 頂點軌跡相位位移著色器 | 自译(词表) |
| ✗版本 | `vtx_trailphase_scale.fxgraph` | effects | 1 | 頂點軌跡相位縮放著色器 | 自译(词表) |
| ✗版本 | `vtx_trailphase_scale_noclamp.fxgraph` | effects | 1 | 頂點軌跡相位縮放不鉗制著色器 | 自译(词表) |
| ✗版本 | `vtx_trailphase_variancescale.fxgraph` | effects | 1 | 頂點軌跡相位差縮放著色器 | 自译(词表) |
| ✗版本 | `vtx_transform_byaoscale.fxgraph` | effects | 1 | 頂點 transform 依環境光遮蔽縮放著色器 | 自译·含未译词元 |
| ✗P0 | `vtx_translate.fxgraph` | effects | 1 | 頂點平移著色器 | 自译(词表) |
| ✗P0 | `vtx_translate_hover.fxgraph` | effects | 1 | 頂點平移 h 上方著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_tremble.fxgraph` | effects | 1 | 頂點 tremble 著色器 | 自译·含未译词元 |
| ✗P0 | `vtx_tremble_tlf.fxgraph` | effects | 1 | 頂點 tremble 軌跡生命著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_turbulence.fxgraph` | effects | 1 | 頂點 turbulence 著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_u_mask.fxgraph` | effects | 2 | 頂點 u 遮罩著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_u_mask_albedomulti.fxgraph` | effects | 1 | 頂點 u 遮罩反照率多重著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_u_mask_emissivemulti.fxgraph` | effects | 1 | 頂點 u 遮罩自發光多重著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_u_mask_emissivemulti_prelight.fxgraph` | effects | 1 | 頂點 u 遮罩自發光多重前置光照著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_uv_mask.fxgraph` | effects | 2 | 頂點 UV 遮罩著色器 | 自译(词表) |
| ✗版本 | `vtx_v_mask.fxgraph` | effects | 2 | 頂點 v 遮罩著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_v_mask_albedomulti.fxgraph` | effects | 1 | 頂點 v 遮罩反照率多重著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_v_mask_albedomulti_prelight.fxgraph` | effects | 1 | 頂點 v 遮罩反照率多重前置光照著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_v_mask_emissivehueshift.fxgraph` | effects | 1 | 頂點 v 遮罩自發光色調偏移著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_v_mask_emissivemulti.fxgraph` | effects | 1 | 頂點 v 遮罩自發光多重著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_v_mask_emissivemulti_prelight.fxgraph` | effects | 1 | 頂點 v 遮罩自發光多重前置光照著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_vertexpointout.fxgraph` | effects | 1 | 頂點頂點 po 入 ut 著色器 | 自译·含未译词元 |
| ✗版本/P0 | `vtx_vertexsuck.fxgraph` | effects | 3 | 頂點頂點吸入著色器 | 自译(词表) |
| ✗版本 | `vtx_vertexsuck_objpos.fxgraph` | effects | 1 | 頂點頂點吸入 objpos 著色器 | 自译·含未译词元 |
| ✗P0 | `vtx_vertexsuck_specificobj_prelight.fxgraph` | effects | 1 | 頂點頂點吸入高光 ificobj 前置光照著色器 | 自译·含未译词元 |
| ✗版本 | `vtx_vertexsuckmodel.fxgraph` | effects | 1 | 頂點頂點吸入 model 著色器 | 自译·含未译词元 |
| ✗P0 | `vtxc_lock.fxgraph` | effects | 1 | 頂點 c 鎖定著色器 | 自译·含未译词元 |
| ✗版本 | `vtxid_growth.fxgraph` | effects | 1 | 頂點 id 生長著色器 | 自译·含未译词元 |
| ✗版本 | `w_colortweaks.fxgraph` | effects | 1 | w 色 tweaks 著色器 | 自译·含未译词元 |
| ✗版本 | `w_glow_scroll.fxgraph` | effects | 1 | w 發光捲動著色器 | 自译·含未译词元 |
| ✗P0 | `wall_rendering.fxgraph` | effects | 1 | 牆 r 結束 e 環著色器 | 自译·含未译词元 |
| ✗版本 | `wandcast.fxgraph` | effects | 1 | w 與 cast 著色器 | 自译·含未译词元 |
| ✗P0 | `ward_ctrl.fxgraph` | effects | 1 | ward 控制著色器 | 自译·含未译词元 |
| ✗P0 | `warpblur.fxgraph` | effects | 2 | 扭曲模糊著色器 | 自译(词表) |
| ✗P0 | `warpphase.fxgraph` | effects | 1 | 扭曲 phase 著色器 | 自译·含未译词元 |
| ✗P0 | `warpphase_vtx.fxgraph` | effects | 2 | 扭曲 phase 頂點著色器 | 自译·含未译词元 |
| ✗经济 | `watercutout.fxgraph` | effects | 1 | 水挖空著色器 | 自译(词表) |
| ✗版本 | `waterdroplets.fxgraph` | effects | 1 | 水 droplets 著色器 | 自译·含未译词元 |
| ✗版本 | `wateredgemask.fxgraph` | environment | 1 | 水邊緣遮罩著色器 | 自译(词表) |
| ✗版本 | `waterelemental.fxgraph` | effects | 3 | 水 elemental 著色器 | 自译·含未译词元 |
| ✗版本 | `waterenvheightoffset.fxgraph` | effects | 1 | 水環境高度偏移著色器 | 自译(词表) |
| ✗P0 | `waterenvworldheight.fxgraph` | effects | 1 | 水環境世界高度著色器 | 自译(词表) |
| ✗版本 | `waterfoam.fxgraph` | effects | 1 | 水 foam 著色器 | 自译·含未译词元 |
| ✗版本 | `waterskirt.fxgraph` | effects | 1 | 水 skirt 著色器 | 自译·含未译词元 |
| ✗版本/P0 | `watersphere.fxgraph` | effects | 4 | 水球體著色器 | 自译(词表) |
| ✗版本 | `waterwaysdrying.fxgraph` | effects | 1 | 水 waysdry 內 g 著色器 | 自译·含未译词元 |
| ✗P2 | `waterwayswater.fxgraph` | effects | 1 | 水 ways 水著色器 | 自译·含未译词元 |
| ✗版本 | `waterwayswetness.fxgraph` | effects | 1 | 水 ways 濕潤著色器 | 自译·含未译词元 |
| ✗版本 | `weapon_firstpass.fxgraph` | effects | 1 | 武器首遍著色器 | 自译(词表) |
| ✗版本 | `weapon_glow.fxgraph` | effects | 5 | 武器發光著色器 | 自译(词表) |
| ✗版本 | `weapon_glow_tip.fxgraph` | effects | 1 | 武器發光端點著色器 | 自译(词表) |
| ✗版本 | `weapon_glowedge_add_scroll.fxgraph` | effects | 1 | 武器發光邊緣疊加捲動著色器 | 自译(词表) |
| ✗版本 | `weaponclaw_glow_horizontalfade.fxgraph` | effects | 1 | 武器爪發光 horizontal 淡出著色器 | 自译·含未译词元 |
| ◐1/2 | `weaponfade.fxgraph` | effects | 2 | 武器淡出著色器 | 自译(词表) |
| ✗版本 | `weaponghost.fxgraph` | effects | 1 | 武器幽靈著色器 | 自译(词表) |
| ✗P1/版本 | `weaponglow_tips.fxgraph` | effects | 2 | 武器發光端點 s 著色器 | 自译·含未译词元 |
| ✗版本 | `weaponglow_verticalfade.fxgraph` | effects | 1 | 武器發光垂直淡出著色器 | 自译(词表) |
| ✅ | `weaponheat.fxgraph` | effects | 1 | 武器 heat 著色器 | 自译·含未译词元 |
| ✗版本 | `wep_glow.fxgraph` | effects | 1 | wep 發光著色器 | 自译·含未译词元 |
| ✗版本 | `wetness.fxgraph` | effects | 1 | 濕潤著色器 | 自译(词表) |
| ✅ | `wetness_blend.fxgraph` | environment | 1 | 濕潤混合著色器 | 自译(词表) |
| ✗P0 | `wetness_blendgradient.fxgraph` | environment | 1 | 濕潤混合漸層著色器 | 自译(词表) |
| ✅ | `wetness_blendground.fxgraph` | environment | 1 | 濕潤混合地面著色器 | 自译(词表) |
| ✅ | `wetness_blendvertexcolour.fxgraph` | environment | 1 | 濕潤混合頂點色著色器 | 自译(词表) |
| ✗版本 | `wetness_graph.fxgraph` | effects | 1 | 濕潤圖著色器 | 自译(词表) |
| ✗版本 | `wetnesswithnoise.fxgraph` | effects | 1 | 濕潤帶噪聲著色器 | 自译(词表) |
| ✗版本 | `whiteignited_secondpass.fxgraph` | effects | 1 | 白 ignited 第二遍著色器 | 自译·含未译词元 |
| ✗版本 | `whl_edgeblood.fxgraph` | environment | 1 | whl 邊緣血液著色器 | 自译·含未译词元 |
| ✗版本 | `wiggley.fxgraph` | effects | 1 | wiggley 著色器 | 自译·含未译词元 |
| ✗P0 | `windvelocity_beamlengthmultiplier.fxgraph` | effects | 1 | 風速度光束長度多重 plier 著色器 | 自译·含未译词元 |
| ✗P0 | `windvelocitymultiplier.fxgraph` | effects | 1 | 風速度多重 plier 著色器 | 自译·含未译词元 |
| ✗P0 | `windvelocityrandomnegate.fxgraph` | effects | 1 | 風速度隨機 negate 著色器 | 自译·含未译词元 |
| ✗版本 | `wing_glow.fxgraph` | effects | 2 | w 內 g 發光著色器 | 自译·含未译词元 |
| ✗版本 | `wingsmask+maskedmuddle.fxgraph` | effects | 1 | 翼遮罩遮罩泥地 dle 著色器 | 自译·含未译词元 |
| ✗版本 | `wiring_spiral.fxgraph` | effects | 1 | wi 環 spiral 著色器 | 自译·含未译词元 |
| ✅ | `wisp_colour.fxgraph` | effects | 1 | 飄絲色著色器 | 自译(词表) |
| ✗P0 | `wisps_embers.fxgraph` | effects | 1 | 飄絲餘燼著色器 | 自译(词表) |
| ✗P0 | `wisps_primal.fxgraph` | effects | 1 | 飄絲 primal 著色器 | 自译·含未译词元 |
| ✗P0 | `wisps_sacred.fxgraph` | effects | 2 | 飄絲 sac 紅著色器 | 自译·含未译词元 |
| ✗P0 | `wisps_vivid.fxgraph` | effects | 1 | 飄絲 vivid 著色器 | 自译·含未译词元 |
| ✗P0 | `wisps_wild.fxgraph` | effects | 1 | 飄絲 wild 著色器 | 自译·含未译词元 |
| ✗P0 | `wobbleshape.fxgraph` | effects | 1 | wobbleshape 著色器 | 自译·含未译词元 |
| ✗P0 | `wolffade.fxgraph` | effects | 1 | wolf 淡出著色器 | 自译·含未译词元 |
| ✅ | `worldmap_baseshading.fxgraph` | environment | 1 | 世界地圖基礎 shad 內 g 著色器 | 自译·含未译词元 |
| ✗P1 | `worldmap_blendalbedo.fxgraph` | environment | 1 | 世界地圖混合反照率著色器 | 自译(词表) |
| ✗P1 | `worldmap_blenddielectric.fxgraph` | environment | 1 | 世界地圖混合電介質著色器 | 自译(词表) |
| ✗P0 | `worldmap_blendmetallic.fxgraph` | environment | 1 | 世界地圖混合金屬 lic 著色器 | 自译·含未译词元 |
| ✗P0 | `worldmap_flowingwater.fxgraph` | environment | 1 | 世界地圖流動內 g 水著色器 | 自译·含未译词元 |
| ✅ | `worldmap_fogofwar.fxgraph` | environment | 1 | 世界地圖霧 ofwar 著色器 | 自译·含未译词元 |
| ✅ | `worldmap_groundsectors.fxgraph` | environment | 1 | 世界地圖地面 sec 至 rs 著色器 | 自译·含未译词元 |
| ✗经济 | `worldmap_lineart.fxgraph` | environment | 1 | 世界地圖線 art 著色器 | 自译·含未译词元 |
| ✗P0 | `worldmap_maskedworldspacecolourvariance.fxgraph` | environment | 1 | 世界地圖遮罩世界空間色差著色器 | 自译(词表) |
| ✗P0 | `worldmap_pathripple_abyss.fxgraph` | environment | 1 | 世界地圖 path 漣漪深淵著色器 | 自译·含未译词元 |
| ✗P0 | `worldmap_pathripple_breach.fxgraph` | environment | 1 | 世界地圖 path 漣漪 breach 著色器 | 自译·含未译词元 |
| ✗P0 | `worldmap_pathripple_expedition.fxgraph` | environment | 1 | 世界地圖 path 漣漪 expedition 著色器 | 自译·含未译词元 |
| ✗P0 | `worldmap_pathripple_original.fxgraph` | environment | 1 | 世界地圖 path 漣漪原點 al 著色器 | 自译·含未译词元 |
| ✗P0 | `worldmap_pathripple_questblue.fxgraph` | environment | 1 | 世界地圖 path 漣漪 quest 藍著色器 | 自译·含未译词元 |
| ✗P0 | `worldmap_pathripple_questyellow.fxgraph` | environment | 1 | 世界地圖 path 漣漪 quest 黃著色器 | 自译·含未译词元 |
| ✗P0 | `worldmap_pathripple_ritual.fxgraph` | environment | 1 | 世界地圖 path 漣漪 ritual 著色器 | 自译·含未译词元 |
| ✗残缺 | `worldmap_stencil.fxgraph` | environment | 1 | 世界地圖 stencil 著色器 | 自译·含未译词元 |
| ✗P0 | `worldmap_vertexcolouropacity.fxgraph` | environment | 1 | 世界地圖頂點色不透明著色器 | 自译(词表) |
| ✗版本 | `worldmapfirstpass.fxgraph` | effects | 1 | 世界地圖首遍著色器 | 自译(词表) |
| ✗版本 | `worldmapsecondpass.fxgraph` | effects | 1 | 世界地圖第二遍著色器 | 自译(词表) |
| ✗版本 | `worldprojectuvs.fxgraph` | environment | 1 | 世界投射 UV 著色器 | 既有对照 |
| ✗版本 | `worldspace_muddletex.fxgraph` | effects | 1 | 世界空間混合紋理著色器 | 自译(词表) |
| ✗版本 | `worldspace_muddletexlod.fxgraph` | effects | 1 | 世界空間混合紋理 LOD 著色器 | 自译(词表) |
| ✗经济 | `worldspaceuv.fxgraph` | effects | 1 | 世界空間 UV 著色器 | 自译(词表) |
| ✗版本 | `worldwind_vc.fxgraph` | environment | 1 | 世界風頂點著色器 | 既有对照 |
| ✗版本 | `wp_glow_jingwei_.fxgraph` | effects | 1 | 世界位置發光 j 內 gwei 著色器 | 自译·含未译词元 |
| ✗P0 | `wp_glowtip_abyss_jav.fxgraph` | effects | 1 | 世界位置發光端點深淵 jav 著色器 | 自译·含未译词元 |
| ✗P0 | `wp_glowtip_nightfowl_jav.fxgraph` | effects | 1 | 世界位置發光端點 nightfowljav 著色器 | 自译·含未译词元 |
| ✗版本 | `wp_glowtip_sss_darkshard.fxgraph` | effects | 1 | 世界位置發光端點 SSS 暗 s 硬著色器 | 自译·含未译词元 |
| ✗版本 | `wp_glowtip_sss_dragontreasure.fxgraph` | effects | 1 | 世界位置發光端點 SSS dragontreasure 著色器 | 自译·含未译词元 |
| ✗P0 | `wp_harvest_glowtip.fxgraph` | effects | 1 | 世界位置 harvest 發光端點著色器 | 自译·含未译词元 |
| ✗版本 | `wp_nightfall_tip.fxgraph` | effects | 3 | 世界位置 nightf 全端點著色器 | 自译·含未译词元 |
| ✗版本 | `wp_renegate.fxgraph` | effects | 1 | 世界位置 renegate 著色器 | 自译·含未译词元 |
| ✗版本 | `wp_shader_abyss_jav.fxgraph` | effects | 1 | 世界位置著色器深淵 jav 著色器 | 自译·含未译词元 |
| ✗版本 | `wp_shader_atlas.fxgraph` | effects | 1 | 世界位置著色器圖集著色器 | 自译(词表) |
| ✗P0 | `wp_shader_darkmatrix.fxgraph` | effects | 1 | 世界位置著色器暗 matrix 著色器 | 自译·含未译词元 |
| ✗版本 | `wp_shader_darkshard.fxgraph` | effects | 1 | 世界位置著色器暗 s 硬著色器 | 自译·含未译词元 |
| ✗版本 | `wp_shader_delve.fxgraph` | effects | 1 | 世界位置著色器 delve 著色器 | 自译·含未译词元 |
| ✗版本 | `wp_shader_dragontreasure.fxgraph` | effects | 1 | 世界位置著色器 dragontreasure 著色器 | 自译·含未译词元 |
| ✗版本 | `wp_shader_eldritch.fxgraph` | effects | 1 | 世界位置著色器 eldritch 著色器 | 自译·含未译词元 |
| ✗版本 | `wp_shader_harvest.fxgraph` | effects | 1 | 世界位置著色器 harvest 著色器 | 自译·含未译词元 |
| ✗版本 | `wp_shader_jingwei.fxgraph` | effects | 1 | 世界位置著色器 j 內 gwei 著色器 | 自译·含未译词元 |
| ✗版本 | `wp_shader_lightbringer.fxgraph` | effects | 1 | 世界位置著色器光 b 環 er 著色器 | 自译·含未译词元 |
| ✗版本 | `wp_shader_nightfall.fxgraph` | effects | 1 | 世界位置著色器 nightf 全著色器 | 自译·含未译词元 |
| ✗版本 | `wp_shader_nightfowl_jav.fxgraph` | effects | 1 | 世界位置著色器 nightfowljav 著色器 | 自译·含未译词元 |
| ✗版本 | `wp_shader_phantom.fxgraph` | effects | 1 | 世界位置著色器 phan 至 m 著色器 | 自译·含未译词元 |
| ✗P0 | `wp_shader_scavenger.fxgraph` | effects | 1 | 世界位置著色器 scavenger 著色器 | 自译·含未译词元 |
| ✗版本 | `ws_brickpaintblend.fxgraph` | environment | 1 | wsbrickpa 內 t 混合著色器 | 自译·含未译词元 |
| ✗P0/版本 | `ws_uvs.fxgraph` | effects | 2 | wsUV 著色器 | 自译·含未译词元 |
| ✗P0 | `wyvernbuff.fxgraph` | effects | 1 | wyvern 增益著色器 | 自译·含未译词元 |
| ✗版本 | `xenozak_projectuv.fxgraph` | effects | 1 | xe 不 zak 投射 UV 著色器 | 自译·含未译词元 |
| ✗版本 | `zbias.fxgraph` | effects | 1 | z 偏置著色器 | 自译·含未译词元 |
| ✗版本 | `zge_grungestaining.fxgraph` | environment | 1 | zge 污漬染色著色器 | 自译·含未译词元 |
| ✗版本 | `ziggurat_architecturegradient.fxgraph` | environment | 1 | zigguratarc 擊中 ecture 漸層著色器 | 自译·含未译词元 |
| ✗版本 | `ziggurat_scorched.fxgraph` | environment | 1 | zigguratscorched 著色器 | 自译·含未译词元 |
| ✗P0 | `ziggurat_scorchedash.fxgraph` | environment | 1 | zigguratscorched 灰燼著色器 | 自译·含未译词元 |
| ✗P0 | `ziggurat_scorchedsoot.fxgraph` | environment | 1 | zigguratscorchedsoot 著色器 | 自译·含未译词元 |
| ✗版本 | `ziggurat_sunmask.fxgraph` | environment | 1 | ziggurat 日遮罩著色器 | 自译·含未译词元 |
| ✅ | `zombiepowercharged.fxgraph` | effects | 1 | zombiepowercharged 著色器 | 自译·含未译词元 |
| ✗P0 | `zprojected_scorched.fxgraph` | effects | 1 | z 投射 edscorched 著色器 | 自译·含未译词元 |

## 4. 保护条款与明确推迟

- **保护条款(不变)**:`monster` 玩法保护、IgnoreList、`.pet` 永不触碰、双重门控(fx 档 **且** 开关)、默认全关、
  还原不受影响(谓词只改写入内容选择,备份/还原链路零改动)。
- **运动保护换了实现方式**:旧版靠「只放两个审过的文件名」;现在靠 **P0 输出寄存器安全集**——配对到
  粒子模拟(`ParticlesUpdate::*`/`ParticlesRender::*`)或顶点几何(`VertexPosition` 等)寄存器的图整图拒。
  普查证实形状合格不代表安全:2,715 个形状候选里 2,166 个正是这类图,放进来会冻结粒子运动、破坏 billboard。
  **不要**改回「按被删数学类型黑名单」——已验证基线自己就删 `Time`/`Spline`/`Rotate` 数学,黑名单会自相矛盾;
  淡入/脉动变常量属预期(风险讨论与实机 A/B 清单见 `docs/experimental-risk-tiers.md` §7.3 第 4 条)。
- **明确推迟(每项各一句话)**:v3 旧版解析器(三根内 3,198 个读不了的图,需先逆向 v3 schema)·
  F1 stage 感知配对(P1 拒掉的 B′ 类,离线可证则一行改动)· UTF-8 重写(再省约一半体积,加载器接受未验证)·
  temp 寄存器扩集(`PixelTmp1`/`ConnectionPixel` 等,安全集的一行可审计增补,须实机 A/B)。
- **扩充直通安全集 = 改 `PassThroughRegisters` 一处常量 + 重跑 realcheck-v2 + 补谓词测试 + 实机 A/B**,
  不存在「把文件名加进表里」这条路——状态列是结果,不是输入。

## 5. 再生成本表

```bash
# 1) 全客户端只读普查(工具在工作区外 /tmp/shadercensus,不入库;语义与 FxGraphSimplify 对齐)
dotnet run -c Release --project /tmp/shadercensus/analyzer        # -> fxgraphs.jsonl
# 2) 真实代码全量核验(读三根内 6,733 个,跑真 TrySimplify,产 realcheck2.jsonl + 断言)
dotnet run -c Release --project /tmp/shadercensus/realcheck-v2
# 3) 用本表生成器合并状态列(保留繁体名列),人工核对 §2 基线 5/5 与总计数字后覆盖本页
python3 -I /tmp/fxprobe/gen_doc.py
# 4) 把 §3 表导出为 GUI 白名单用的嵌入词条表(名字/来源逐字取自本页,改名先改表再跑脚本)
python3 scripts/shader-names.py     # -> src/PsRules/Labels/shader-names.json
```

对译来源:`labels-zh-named.json`(既有词条,逐字照抄)+ `docs/zh-terms.md`(词表,重挖见 `docs/zh-labels.md`「重挖步骤」)。
表内未覆盖的新词元一律保留原文并标注来源,不自造「官方名」。
