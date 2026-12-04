# 开发文档

本文面向需要自行构建、修改源码或适配新游戏版本的开发者。玩法说明见 [README](../README.md)，其他模组的接入方式见[接入文档](INTEGRATION.md)。

## 环境

- .NET 9 SDK
- 《杀戮尖塔2》`0.114.0` 自带的三个托管程序集：`sts2.dll`、`GodotSharp.dll`、`0Harmony.dll`。它们只用作编译引用，不会复制到模组目录。位置如下：

| 平台 | 目录 |
| --- | --- |
| Windows | 游戏目录下的 `data_sts2_windows_x86_64` 一类文件夹 |
| macOS | `SlayTheSpire2.app/Contents/Resources/data_sts2_macos_arm64`（Intel 机型为 `_x86_64`） |

## 构建

任意平台：

```bash
dotnet build src/ActSelector.csproj -c Release -p:GameDataDir="<托管程序集目录>" -o .build
```

产物为 `.build/ActSelector.dll`，与 `assets/ActSelector.json` 一同放入游戏的 `mods/ActSelector/` 即可。不传 `GameDataDir` 时，依次使用环境变量 `STS2_DATA_DIR` 和仓库里的 `refs/<目标版本>/`；都找不到 `sts2.dll` 时构建会直接报错并提示指定方法。

macOS 上可以用脚本一步完成构建与部署（部署前请先关闭游戏）：

```bash
./tools/build_and_deploy.sh
```

| 环境变量 | 说明 |
| --- | --- |
| `ACTSELECTOR_DEPLOY=0` | 只构建到 `dist/`，不部署 |
| `STS2_GAME_APP` | 游戏的 `SlayTheSpire2.app`，默认是 Steam 的默认安装位置 |
| `STS2_DATA_DIR` | 编译引用目录。未设置时先用仓库里的 `refs/<目标版本>/`，没有再用游戏自带的托管程序集目录 |

`refs/<目标版本>/` 是可选的、不入库的目录，放目标版本的三个程序集，用来固定编译引用：游戏自动更新后，仍按目标版本编译。

发布包只有 `ActSelector.json` 和 `ActSelector.dll`，不带 PCK：界面用到的箭头、勾选框、字体与战斗背景都在运行时读取游戏自带的资源。

## 目录结构

| 位置 | 内容 |
| --- | --- |
| `src/ModEntry.cs` | 入口：逐个补丁类应用并报告结果；把开关状态接到存盘、联机同步与存档位切换上 |
| `src/PatchGuard.cs` | 补丁的异常边界：记录完整异常日志后吞掉，不打断原版流程 |
| `src/CharacterSelectPatches.cs` | 选人界面的生命周期挂点：进入、有人进出大厅、离开、大厅清理 |
| `src/ReadyStatePatches.cs` | 出发 / 取消准备时锁定或恢复入口；挂的是私有方法，单独成类，失效时不波及其余功能 |
| `src/ActKeys.cs` | 记幕用的键（`ActModel.Id.Entry`），设置文件、联机消息、卡面缓存共用 |
| `src/ActSelectorApi.cs` | 给其他模组的公开接口，只用基本类型，便于反射调用 |
| `src/Catalog/` | 候选：`ActDeclaration` 解析一条声明，`ActDeclarations` 收集各模组文件夹里的 `act_selector.jsonc` 与接口登记的声明，`ActCatalog` 把随机池与声明合成每个阶段的候选（`ActCandidate`） |
| `src/Toggles/` | 开关：`ActToggles` 维护状态与规则，本机只记与默认值不同的（`ToggleOverrides`）；`ToggleStore` 按存档位读写；`HostSync` 与 `ActSelectorSettingsMessage` 负责联机同步；`ProfilePatches` 在存档位初始化、删除当前存档位后重新读入设置 |
| `src/Rolling/` | 开局定幕：`ActRoll` 是定幕规则，`RollPatches` 把它限定在选人界面大厅的开局里 |
| `src/Ui/` | 选幕菜单：`ActMenu` 只做编排（选中哪张、开没开、各部分显示什么、热键）；`ActCard`、`CardRow`、`TitleBlock`、`StatusPanel`、`HeroStage`、`ArrowTab`、`Toast` 各自负责外观与动画；补丁只通过 `CharacterSelectOverlay` 操作菜单 |
| `src/Ui/Art/` | 画面：`CombatBackdrop` 拼装战斗背景并在离屏视口中渲染，`CardArt` 排队渲染卡面并缓存，`CustomArt` 读取声明中指定的图片 |
| `src/Ui/Kit/` | 配色、文字样式与字体、文案、借用的原版资源与音效、节点工厂、补间写法；`TweenSlot`、`HotkeyScope`、`Waits` 见下文 |
| `src/Dev/` | 逻辑自检与截图巡检，只在设置了对应环境变量时运行 |
| `assets/ActSelector.json` | 模组清单 |
| `examples/` | 给模组作者的示例：声明文件，以及反射调用接口的桥接类（一起编译进本模组，自检会调用它） |
| `refs/<目标版本>/` | 可选、不入库：固定版本的编译引用 |
| `tools/build_and_deploy.sh` | macOS 构建与部署脚本 |

## 设计约定

- **补丁不拦截原方法**：全部是前缀 / 后缀 / Finalizer，不跳过原版逻辑；补丁体一律经 `PatchGuard.Run` 执行，出错只记日志。
- **补丁按功能分拆**：`ModEntry` 对每个补丁类单独调用 `CreateClassProcessor(...).Patch()`，一个类的目标失效时只影响这一项功能，并在日志中报告。
- **候选只有一份**：菜单、开关、定幕、公开接口都从 `ActCatalog` 取候选；它在第一次用到时才构建（此时模组都已加载完），声明变化时重建，模组加载期间不访问它。
- **开关记相对默认值**：每个候选都有默认值（随机池中的默认开启，登记进来的默认关闭，声明可以修改），本机只保存与默认值不同的项；联机时房主发送完整的开启名单，客机不依赖自己的默认值。菜单可能持有声明变化前的旧候选对象，开关时按键换成目录里最新的。
- **状态与副作用分离**：`ActToggles` 不碰磁盘和网络，只发出 `Changed`（任何变化）和 `LocalEdited`（本机编辑）两个事件；存盘与广播都在 `ModEntry` 中订阅这两个事件。
- **编排与显示分离**：`ActMenu` 决定显示什么，组件只负责绘制与动画。入场、收起动画由各组件自己持有，`ActMenu` 只控制底色淡入淡出与收尾。
- **一组属性一条补间**：`TweenSlot` 在启动新补间前终止旧补间，同一组属性同一时间只有一条补间在运行，鼠标快速进出时不会争抢属性。
- **沿用原版的热键机制**：`HotkeyScope` 把菜单登记为 `NHotkeyManager` 的阻挡屏幕（与原版补丁说明界面相同），展开期间只有菜单自己的绑定会触发；节点离开场景树时自动撤销。
- **离开即释放**：离开选人界面时整个菜单被移除并释放，下次进入重新构建；大图持有的背景场景在菜单收起时释放。
- **不碰原版缓存**：战斗背景场景在后台线程加载，不写入原版的预载缓存；卡面视口挂在场景树根节点上，开始渲染后一定会完成。

## 补丁清单

自检中保存了这份清单的快照（`src/Dev/SelfTest.cs` 中的 `ExpectedPatches`），补丁结构一变就会报错。修改补丁时请同步更新快照与下表：

| 目标 | 种类 | 用途 |
| --- | --- | --- |
| `StartRunLobby.BeginRunLocally` | 前缀、Finalizer | 只在选人界面大厅开局时准备过滤条件，结束时清除 |
| `ActModel.GetRandomList` | 后缀 | 按开启名单定幕：重抽被关闭的幕；开启了登记幕的阶段在开启的幕中重新均匀抽取 |
| `NCharacterSelectScreen.InitializeSingleplayer`、`InitializeMultiplayerAsHost`、`InitializeMultiplayerAsClient` | 后缀 | 接上联机同步、挂载菜单；客机向房主请求名单 |
| `NCharacterSelectScreen.PlayerConnected`、`RemotePlayerDisconnected` | 后缀 | 有人进出大厅时刷新「尚未解锁」提示 |
| `NCharacterSelectScreen.OnSubmenuClosed` | 前缀 | 离开选人界面前移除菜单 |
| `StartRunLobby.CleanUp` | 后缀 | 大厅清理（返回、掉线、出发开局、开局失败）时断开同步 |
| `NCharacterSelectScreen.OnEmbarkPressed`、`OnUnreadyPressed` | 后缀 | 出发后收起菜单并隐藏入口，取消准备后恢复 |
| `SaveManager.InitProfileId`、`DeleteProfile` | 后缀 | 存档位初始化后、删除当前存档位后重新读入设置 |

切换存档位使用原版的 `SaveManager.ProfileIdChanged` 事件，不打补丁。

## 定幕

1. `BeginRunLocally` 的前缀检查当前大厅是否属于选人界面（`LobbyListener is NCharacterSelectScreen`）。是的话取开启名单（单人与房主用本机设置，客机用房主发来的名单）；名单与原版随机池完全一致时不做任何处理，否则用开局种子准备一次性的过滤条件。
2. 原版在 `BeginRunLocally` 中调用 `GetRandomList` 抽幕；后缀取走过滤条件，交给 `ActRoll.Apply`。
3. `ActRoll` 按阶段顺序处理。每个阶段的候选是：随机池中已开启的幕（随机池顺序），加上已开启、`Index` 属于该阶段的登记幕（按键排序）。
   - 没有开启登记幕：原版抽中的幕若开启就保留；若被关闭，则在已开启且已解锁的幕中重抽一个。
   - 开启了登记幕：直接在已开启且已解锁的幕中均匀抽取一个。
   - 已开启的幕都未解锁时，保留原版结果。
   - 重抽前候选按键排序，重抽使用开局种子派生的独立随机数（流名 `act_selector`），原版的 `act_selection` 流不受影响。
4. Finalizer 无论成功与否都会清除过滤条件，不会泄漏到其他入口（自定义模式、每日挑战）。

重抽的结果只取决于开局种子与开启名单，不受各端模组加载顺序影响（随机池的顺序随加载顺序变化，所以重抽前要排序）；登记幕按键从已注册的幕中解析。原版自己的抽取依赖 `ModelDb.ActsByIndex` 的顺序，本模组不改变这一点。

## 联机同步

消息是 `ActSelectorSettingsMessage`：一个 `IsRequest` 标志，加上房主开启的幕的键列表（完整名单，最多 255 个）。

- 客机进入大厅后发送一次请求，房主收到后单独回复它。
- 房主编辑本机设置时，发送给所有客机。
- 有人入房的那一刻房主不主动发送：此时客机还在加入流程中、没有挂上处理器，消息会被原版丢弃并报错。
- 消息走可靠有序通道，房主之后发出的开局消息一定排在名单之后到达，客机定幕时已经持有房主的名单。万一没有收到，客机按各幕的默认值处理，并在日志中警告。
- 自己是房主还是客机，只看当前接上的联机服务类型；大厅清理时只断开自己接上的那个服务。

**不要修改 `ActSelectorSettingsMessage` 的类名。** 游戏按类名排序给联机消息编号，改名会让新旧版本的玩家无法互通。

## 自检与截图巡检

两者都只在设置了环境变量时运行，正常游玩时不会执行。

**逻辑自检**：启动游戏时设置 `ACTSELECTOR_SELFTEST=1`，可以无界面运行。macOS 示例：

```bash
ACTSELECTOR_SELFTEST=1 "SlayTheSpire2.app/Contents/MacOS/Slay the Spire 2" --headless --quit-after 1500
```

主菜单就绪后（约 300 帧）依次检查，结果写入游戏日志，行首为 `[ActSelector][SelfTest]`，最后一行是 `PASS` 或 `FAIL (<数量>)`：

| 检查 | 内容 |
| --- | --- |
| `patches` | 本模组的补丁与快照完全一致 |
| `slots` | 列出各阶段的候选：是否在随机池中、默认值、是否隐藏、名称、来源、声明出处、声明图片能否读取、首领 |
| `backgrounds` | 每一幕的战斗背景都能拼装出来 |
| `filter` | 每个有多个候选的阶段关闭一幕，300 个种子中不再出现它、其余大致均匀、同一种子结果一致；一个阶段全部关闭时保留原版结果 |
| `extras` | 假设某一幕不在随机池中：未开启时不出现，开启后与其余已开启的幕一起均匀抽取，只开启它时每次都是它 |
| `declarations` | 声明的三种写法都能解析，坏条目、空白 `id`、重复或空的语言表只影响自身；读不到的图片路径不抛异常；经 `examples/ActSelectorBridge.cs` 把一幕改为默认关闭并改名，核对候选、开关覆盖与接口查询；藏起另一幕后，菜单中最后一个列出的幕仍不能关闭；不存在的幕被忽略 |
| `settings` | 设置文件第 1 版、第 2 版都能读取 |
| `message` | 联机消息写出再读回，内容不变 |
| `overlay` | 在空节点上搭建一遍菜单：试开关（每阶段最后一个必须被拒绝）、展开时接管热键、收起后解除接管、移除后节点被清理 |

自检试开关时使用临时名单，结束后把原来的名单写回当前存档位的设置文件。为稳妥起见，建议在单独的游戏副本或单独的系统用户下运行。

**截图巡检**：以窗口模式启动游戏并设置 `ACTSELECTOR_SHOT=<目录>`。它会在主菜单上搭建一遍菜单，截下打开、切换、关闭、收起各个时刻和每一幕的卡面（有声明图片的幕会单独截一张），然后退出游戏。

## 发布

1. 同时修改 `src/ActSelector.csproj` 的 `Version` 和 `assets/ActSelector.json` 的 `version`，并在 [CHANGELOG](../CHANGELOG.md) 中记录。
2. 构建，运行一遍逻辑自检。
3. 把 `ActSelector.json` 和 `ActSelector.dll` 放进名为 `ActSelector` 的文件夹，整个文件夹打包为 zip（解压后直接得到这个文件夹，可以整个拖进 `mods`）。

## 适配新游戏版本

1. 换上新版的三个引用程序集，修改 `src/ActSelector.csproj` 的 `ActSelectorSts2Target`、`tools/build_and_deploy.sh` 的 `TARGET` 和清单中的 `min_game_version`。
2. 修复编译错误后运行逻辑自检。补丁目标消失或改名时，`patches` 一项会报出差异；启动日志中也会有 `Applied <成功>/<总数> patch classes.` 及失败补丁类的报错。
3. 编译通过不代表行为没有变化，下面几处要对照新版原版代码再核对一遍：
   - `BeginRunLocally`（私有方法，按名称挂接）是否仍是选人界面开局时调用 `GetRandomList` 的地方；
   - `ReadyStatePatches` 挂接的 `OnEmbarkPressed` / `OnUnreadyPressed`（私有）是否还在；
   - 出发开局是否仍经过 `StartRunLobby.CleanUp`，客机加入流程中消息是否仍会被丢弃；
   - `NHotkeyManager` 的阻挡屏幕与热键绑定接口；
   - 战斗背景的原点：原版战斗房间把背景挂在画面中心往右 23 像素处（`CombatBackdrop.Origin`），布局变化时背景会偏移；
   - 原版的 `MegaLabel` 是否仍在 `_Ready` 中把字体换回常规体（所以菜单文字用普通 `Label` 搭配原版的替换字体）；
   - `ModManager` 是否仍把模组文件夹中的每个 `.json` 当作清单解析（声明文件因此使用 `.jsonc`），`GetLoadedMods()` 与 `Mod.path` 是否还在；
   - BaseLib、RitsuLib 向随机池添加幕的规则（「默认适配」依赖它们）。
