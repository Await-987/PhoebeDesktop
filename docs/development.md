# 菲比桌宠 · 开发指南

[回到首页](../README.md)　·　[玩法指南](guide.md)　·　[版本记录](https://github.com/Await-987/PhoebeDesktop/tags)

## 在编辑器里运行

使用 Unity 2022.3.62f3c1 和 Windows Build Support（Mono）。仓库包含运行所需的图集和音效，不需要先安装 Node.js。克隆仓库后保持 Assets 中的文件和对应的 `.meta` 在一起。

```sh
git clone https://github.com/Await-987/PhoebeDesktop.git
cd PhoebeDesktop
```

在 Unity Hub 中添加包含 `Assets` 和 `ProjectSettings` 的工程目录，打开 `Assets/Scenes/Seaside.unity` 后按 Play。在 Game 视图里可以用两个模拟窗口调动作。建议使用 16∶10 预览。左键互动与桌面版相同，右键直接爬窗。按 B 开始或结束鼠标弹弹球。

| 按键 | 空格 | C | W | S | P | F | Q |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 动作 | 蹦跳 | 爬窗 | 挥手 | 小睡 | 暂停或恢复 | 叫她过来 | 开关主动邀请 |

编辑器内按 L 开关菲比手账，按 G 开关桌面小互动，用方向键 ← 和 → 分别向左、向右走。主键盘数字 1 到 8 依次对应飞吻、害羞捂脸、眼冒金星、伸懒腰、做鬼脸、读星星绘本、跳支舞、打喷嚏。

## 构建与检查

关闭正在运行的桌宠后，选择编辑器菜单 `Phoebe → Build Windows Pet`，先检查动作，再生成 `Build/Windows/Phoebe.exe`。也可以单独选择 `Phoebe → Check Motion` 运行模拟窗口测试。构建目标是 Windows x64、Mono、内置渲染管线。真实窗口交互只在 Windows 独立程序中启用。

也可以在工程根目录使用 Unity CLI 执行相同的检查和构建。构建前请先关闭打开该工程的 Unity 编辑器。

```sh
unity build . --target StandaloneWindows64 --execute-method Phoebe.Editor.PetBuild.BuildWindows
```

公开包从 Git 中的源码构建。打包时只收录运行目录及使用说明，排除名称含有 `DoNotShip` 的目录、符号文件和日志。本机可选的 `Assets/Resources/Voices/` 即使被 Git 忽略，Unity 仍会打包，发布时请从干净的检出目录构建。

## 代码与素材索引

以下未写路径的 C# 文件位于 `Assets/Runtime/`。

- `Assets/Runtime/PetMind.cs` 管理情绪、精力、亲密度、冷却时间和动作偏好。编辑器测试使用可复现的随机种子。
- `PetLife.cs` 管理工作、金币、库存、加餐、职阶和本地存档。`PetJournal.cs` 处理点击和通用绘制，`JournalPages.cs` 定义五页布局，`PetCottage.cs` 负责小屋预览和鼠标穿透窗口。`PetLifeProof.cs` 的养成测试已加入 Check Motion。编辑器的 `Phoebe → Preview Journal` 会检查点选、动作和换装，在 `Build/Market` 导出画面。之后运行 `node Tools/Journal.cjs` 可以重新生成首页的集市预览和工作动图。
- `PhoebeWork.cs` 控制念珠、捞网和鱼。`PhoebeHeadwear.cs` 分别切换帽子和发卡。`PhoebePastimes.cs` 切换点心与杯子。`Artwork` 里的 `Journal.svg`、`WorkProps.svg`、`Headwear.svg`、`TomatoClip.svg`、`MarketFood.svg`、`MarketPins.svg` 和 `Cottage.svg` 按标注尺寸用 sharp 导出至 `Assets/Resources` 下的同名 PNG。
- `PetSounds.cs` 加载 `Assets/Resources/FX` 下四段原创动作与交易音效，使用 Sound 生成并裁切为单声道。
- `PetVisits.cs` 处理接近指针、等待回应和离开。`PetBubble.cs` 绘制短句气泡。
- `PetMotor.cs` 控制选路、抓边、翻上窗台、跳跃和落地。
- `PointerTrace.cs` 识别鼠标手势。`PetReactions.cs` 处理触发条件、追逐、起跳、窗沿移动和扒边。`PhoebeReactions.cs` 负责正面动作，侧身扒边使用 `PhoebeProfiles.cs`。编辑器测试见 `PointerTraceProof.cs`。
- `PetVolley.cs` 控制发球、反弹、跳起接球与连击。`StarArt.cs` 绘制星星与跳板，`StarView.cs` 负责编辑器预览和 Windows 透明窗口。
- `Assets/Runtime/PhoebeRig.cs` 控制基础姿态和视线。`PhoebeProfiles.cs` 管理两个侧面和步幅，`PhoebeGestures.cs` 管理动作与道具，粒子效果在 `PetEmotes.cs`。
- `DesktopSurfaces.cs` 计算可见窗沿。 `WinPetWindow.cs` 用分层窗口显示角色，`DesktopPet.cs` 负责输入与 Unity 渲染。
- `Artwork/Phoebe.svg` 保存分层源稿。工程已包含生成好的图集。如需重新打包，在有 Node.js 20.9+ 和 sharp 的环境中运行 `node Tools/Pack.cjs`，再回 Unity 刷新资源。
- `PhoebeSpin.cs` 控制转身、起跳和回弹。运行 `node Tools/TurnAngles.cjs` 可以从原画生成斜侧面的 `TurnHeads.png`、`TurnHats.png` 和发卡定位表 `TurnPins.csv`。每侧从 18° 到 81°，每隔 9° 一张。`PhoebeRig.CheckTurn` 检查转向顺序、头部位置、中途换装和动作中断后的图层。
- `Artwork/PreviewDesk.svg` 是编辑器模拟桌面源稿。
- `PhoebeArms.cs` 用同一个肘点连接两段衣袖。抬手沿弧线运动，手套保持等比缩放。`PetReel.Capture` 会逐帧核对关节、手掌目标与动作中断后的图层。
- `Artwork/Pastimes.svg` 和 `Artwork/Extras.svg` 保存新道具和表情图层。`PetReel.Capture` 在有图形设备的编辑器内导出动作预览，`PetReel.CaptureVoices` 导出口型预览帧。`PetReel.CaptureReading` 导出拿书、翻页和收书的完整动作，检查两只手套的握点、朝向和比例，以及绘本出现时衣袖是否收好。
- `PetVoice.cs` 加载本地可选的 `Assets/Resources/Voices/`。本地包有 `hello.wav`、`curious.wav`、`shy.wav`、`sleepy.wav`。另预留得意、闹别扭、惊讶、撒娇四个整句录音位置，分别对应 `proud.wav`、`pout.wav`、`oops.wav`、`cuddle.wav`。建议 44.1 kHz 单声道 PCM。缺失的文件会静默跳过。只使用有权使用的录音。资源默认不进入 Git。

## 版本管理

`main` 保存最新源码。标签对应 Unity Player Settings 中的 `bundleVersion`。从 `v0.4.0` 到 `v0.4.3` 的四个版本由本地源码备份恢复。在单独目录查看本次发布的源码可运行以下命令。

```sh
git worktree add --detach ../PhoebeDesktop-0.7.0 v0.7.0
```

发布前同步更新 Player Settings、`Assets/Editor/PetBuild.cs` 和 README 中的版本号。先运行检查并验证 Windows 包，再给发布提交打附注标签，使用 `git push --follow-tags origin main` 同步分支与标签。

## 素材来源

菲比的角色造型参考图来自 [solar.wuwa.games/references](https://solar.wuwa.games/references)。手账、动画和桌面预览取自本项目。早期本地试听使用了 [zitiyingluo/phoebe-desktop-pet 的录音](https://github.com/zitiyingluo/phoebe-desktop-pet)，仓库和公开发行包均未收录这些录音。
