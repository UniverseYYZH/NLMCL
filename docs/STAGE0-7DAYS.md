# 第 0 阶段：7 天任务表

> 状态：已采纳
> 日期：2026-10-31
> 适用：能指挥 AI 写代码、但还不敢独立判断改动的场景（零编程基础）
> 前置：无。能打开终端就行。
> 配套：第 5–7 天要用 `docs/READING-GUIDE.md`

---

## 0. 这七天不学什么

不学 C# 语法，不学 WPF，不学算法。

七天只练**三件保命的事**：

1. 改坏了能退回去（Git）
2. 不点鼠标也能构建和测试（命令行）
3. 看得懂报错和 diff（读）

理由：这三件事没学会，后面学的每一样都会被 AI 的一次错误改动清零。

**每天 45 分钟，不要加量。** 加量必断。

---

## 1. 总览

| 天 | 主题 | 交付物 | 时长 |
|---|---|---|---:|
| 1 | Git 存档点 | 两个待提交文档进库 | 45 min |
| 2 | Git 回退 | 敢在分支上乱改 | 45 min |
| 3 | 命令行构建 | 不用 IDE 跑通 build + test | 45 min |
| 4 | 读报错 | 一张自己填的错误码表 | 45 min |
| 5 | 读依赖图 | 手画 7 个程序集的依赖图 | 45 min |
| 6 | 审 diff | 跑通七个高危点搜索 | 45 min |
| 7 | 小闭环 | 一次完整的 改 → 验 → 提交 | 60 min |

---

## 2. 逐日任务

### Day 1 · Git 存档点

**目标**：理解「工作区 → 暂存区 → 提交」三级台阶。

**做什么**（在 `NLMCL/` 下）：

```powershell
git status
git diff docs/ARCHITECTURE.md      # 先看清改了什么，再决定提不提交
git add docs/ARCHITECTURE.md docs/READING-GUIDE.md docs/STAGE0-7DAYS.md
git status                          # 看那些绿色文件名，它们现在在暂存区
git commit -m "docs: 补代码阅读指南与第 0 阶段任务表"
git log --oneline -4
```

**读什么**：[Pro Git 中文版](https://git-scm.com/book/zh/v2) 第 2 章「Git 基础」的 2.1–2.3 节（约 15 分钟）。不要往下读。

**过关题**：
- `git status` 输出里的「Changes to be committed」对应哪一级台阶？
- `git diff` 和 `git diff --staged` 看到的为什么不一样？
- 为什么提交前要先 `git diff` 一遍？（这题没有标准答案，用自己的话说）

**常见卡点**：不习惯 `add` 这一步，以为 `commit` 会提交全部改动。它不会。

> 本文件就是 Day 1 的练手材料——写完它、提交它，第一课就完成了。

---

### Day 2 · Git 回退

**目标**：敢在分支上乱改，因为知道怎么退。

**做什么**：

```powershell
git switch -c practice/git          # 开一个一次性分支
# 随便挑一个文件，改两行，保存
git diff                            # 看到自己的改动
git restore <那个文件>              # 撤销
git diff                            # 空了

# 再改一次，这回先 add
git add <那个文件>
git restore --staged <那个文件>     # 从暂存区退回来
git reset --hard HEAD               # 工作区也回到最后一次提交
```

练习结束后：`git switch main` 然后 `git branch -D practice/git`（分支内容已退回到干净状态，删掉没有损失）。

**读什么**：[Learn Git Branching](https://learngitbranching.js.org/?locale=zh_CN) 的「基础篇」+「高级篇」前两关（约 20 分钟，交互式，点着玩）。

**过关题**：
- `git restore <file>` 和 `git reset --hard` 各自能救回什么、不能救回什么？
- 为什么「没 commit 的改动」`reset --hard` 之后就没了？
- 这条结论对你的日常习惯意味着什么？

**⚠ 安全线**：`reset --hard` 只在 `practice/git` 分支上用。在 `main` 上用之前，先 `git status` 确认没有未提交改动。

---

### Day 3 · 命令行构建

**目标**：不点 IDE 按钮，也能知道代码有没有编译通过。

**做什么**：

```powershell
# 在 NLMCL/ 下
.\scripts\build.ps1
.\scripts\test.ps1
```

如果提示「禁止运行脚本」，改用：`powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1`

**读什么**：`scripts/build.ps1`（15 行）和 `scripts/test.ps1`（21 行）。这是你读的第一段真实代码，全读完也就 36 行。

**过关题**：
- `$PSScriptRoot` 是什么？为什么脚本要靠它算路径，而不是写死 `C:\...`？
- `build.ps1` 第 8–9 行在做什么？没有这个 fallback 会怎样？
- `test.ps1` 里 `if ($LASTEXITCODE -ne 0) { throw ... }` 起什么作用？如果删掉，构建失败会怎样？

**常见卡点**：以为「脚本能跑」就够了。不够——你要能说出它在干嘛，否则 AI 改动它时你无从判断。

---

### Day 4 · 读报错

**目标**：看到 `error CS1061` 之类，30 秒内知道去哪看。

**做什么**：拿 `src/NLMCL.Abstractions/Downloads.cs`（38 行，已提交，随便弄坏）当实验品，**故意制造 5 种错误**，每次记录报错原文和错误码：

| # | 怎么弄坏 | 报错码（自己填） | 报错第一句在说什么（自己填） |
|---|---|---|---|
| 1 | 删掉最上面某个 `using` | | |
| 2 | 把某个方法名拼错一个字母 | | |
| 3 | 删掉一个分号 | | |
| 4 | 把 `Task<string>` 改成 `string` | | |
| 5 | 把某个参数类型改成不存在的类型名 | | |

每次弄坏后跑 `.\scripts\build.ps1`，**先自己读 30 秒**，实在不懂再问 AI。弄完用 `git restore src/NLMCL.Abstractions/Downloads.cs` 复原。

**读什么**：不需要读文档。只学一条规则——**报错从下往上读：最后一行是「哪里错了」，前面的行是「为什么会错」**。

**过关题**：
- 报错格式 `文件(行,列): error CSxxxx: 消息` 里，哪一部分是你需要先点开的？
- 「找不到类型或命名空间」和「对象不包含某成员的定义」这两类错误，排查方向有什么不同？
- 为什么有时候修掉第一个错误，后面一堆错误自己就消失了？

---

### Day 5 · 读依赖图

**目标**：知道谁依赖谁，以及为什么依赖方向不能反。

**做什么**：

```powershell
Get-ChildItem src -Recurse -Filter *.csproj,*.vbproj |
  Select-String 'ProjectReference' |
  ForEach-Object { "$($_.Filename): $($_.Line.Trim())" }
```

然后**在纸上**（真的纸）画出 7 个程序集的依赖箭头。

**读什么**：`docs/READING-GUIDE.md` 的 §2 和 U0（约 15 分钟）。

**过关题**（就是 READING-GUIDE U0 的四道，照抄过来）：
- 为什么 `NLMCL.Abstractions` 用 `netstandard2.0`，其他用 `net48`？
- `NLMCL.Core` 引用 `NLMCL.Core.Pcl` 会怎样？为什么这是「好事」？
- `NLMCL.Core` 为什么可以依赖 `third_party/MeloongCore`，却不可以依赖 `NLMCL.Core.Pcl`？
- 如果明天要把 PCL 换成 `CmlLib.Core`，要改哪几个项目？哪一层一行都不用动？

**这一天的价值**：从全局开始，不从细节开始。画不出图就去读 U1，别硬编。

---

### Day 6 · 审 diff

**目标**：拿到一份 AI 的改动，知道先看哪里。

**做什么**：把 `docs/READING-GUIDE.md` §6「七个高危点」的 7 条搜索命令**逐条跑一遍**，确认结果都是 0。

```powershell
# 例：第 5 条，最容易被顺手优化破坏的那条
git status --short | Select-String 'Vendor/'
```

把每条命令的作用写在旁边（一句话即可）。这 7 条就是你以后审 diff 的第一道筛子。

**读什么**：`docs/READING-GUIDE.md` §6 全节。

**过关题**：
- 这七条里，哪一条最危险？为什么？
- 「`catch { }` 后继续」为什么比崩溃更糟？
- 如果搜索出了非 0 的结果，你先做什么——改代码，还是先问为什么？

---

### Day 7 · 小闭环

**目标**：走完一次 `改 → 验 → 提交`，拿到「我能安全地改东西」的确认感。

**做什么**：找一个**纯文字**的小改动（README 里一句过时的话、某段 XML 注释的错别字）。不要改代码逻辑。

```powershell
git switch -c docs/tiny-fix
# 改那句字
git diff                          # 确认只动了那一行
.\scripts\build.ps1               # 确认没弄坏
git commit -m "docs: 修正 xxx"
git switch main
git merge docs/tiny-fix
git log --oneline -2
```

**过关题**：
- 这次改动为什么不用跑 `test.ps1`？什么情况下必须跑？
- commit message 写「修正 xxx」和写「update」差在哪？
- 七天前你敢做这件事吗？现在为什么敢？

**这一天的意义不是改动本身，是那句「我敢改」**。

---

## 3. 七天词汇表（能用自己的话讲清楚才算过）

| 词 | 一句话（自己填） |
|---|---|
| 工作区 / 暂存区 / 提交 | |
| HEAD | |
| 分支 | |
| diff | |
| PATH | |
| 工作目录 | |
| 退出码 | |
| 编译期 / 运行时 | |
| 程序集 | |
| ProjectReference | |
| 依赖方向 | |
| 报错码（CSxxxx） | |

> 填不出来的，回去把那天的 45 分钟重做一次。**不要往下走。**

---

## 4. 七天之后

接着读 `docs/READING-GUIDE.md` 的 **U1（契约层 706 行）到 U3（扫描链路）**，一天一个单元。

那时候你会发现：读接口不再像看天书——因为 Day 5 画的依赖图已经给了你位置感。

到第 1 阶段再补 C# 概念（类型/接口/async/集合），**每个概念都锚定到 U1–U3 里的具体一行**。顺序反了会学成空中楼阁。

---

## 5. 如果只有三天

做 **Day 1 + Day 3 + Day 7**：提交 → 命令行 → 小闭环。

跳过的是「读」，留下的是「能安全动手」。等有整块时间再回来补 Day 2/4/5/6。

---

## 6. 每天结束前 3 分钟

写一行日记，格式固定：

```
今天我们学了 ______，我的理解是 ______。
```

写不出第二句，说明第一句也没学会。明天重做，别往前走。
