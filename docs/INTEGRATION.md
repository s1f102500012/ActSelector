# 接入文档（给模组作者）

[English](INTEGRATION.en.md) · [README](../README.md)

阶段开关会在选人界面按阶段列出候选幕。如果你的模组新增了幕，可按需求选择接入方式：

| 方式 | 适用场景 |
| --- | --- |
| 无需配置 | 幕已经在原版随机池中 |
| 声明文件 `act_selector.jsonc` | 修改名称、替换图片、设为默认关闭、不在菜单中列出，或登记不在随机池中的幕 |
| 代码接口 `ActSelectorApi` | 需要按条件声明，或查询玩家的开关设置 |

不需要按条件声明时，使用声明文件即可：它没有加载顺序问题，也不需要引用本模组的 DLL。

## 默认适配

菜单默认列出原版随机池（`ModelDb.ActsByIndex`）中的全部幕，并默认开启：

- **BaseLib**：所有 `CustomActModel` 都会加入随机池，因此都会列出。
- **RitsuLib**：只有作者允许进入随机池（`IModActRandomListPolicy.AllowInRandomActList` 为 `true`）的幕才在随机池中；`ModActTemplate` 默认不允许，这类幕需要通过声明登记。
- **直接向 `ModelDb.Acts` 添加幕的模组**：只要幕进入随机池，就会列出。

不在随机池中的幕（例如只能通过事件进入的幕、第 4 幕这类追加幕）不会自动列出。

## 声明文件

在模组文件夹中（与模组清单 `<ModId>.json` 同级）创建 `act_selector.jsonc`：

```jsonc
{
  "acts": [
    {
      // 幕的 Id.Entry（必填）
      "id": "MYMOD_ACT_EXAMPLE_ACT",
      // "on" 或 "off"；省略时随机池中的幕默认开启，其余默认关闭
      "default": "off",
      // 菜单中的显示名；也可以只写一个字符串
      "name": { "zhs": "示例幕", "eng": "Example Act" },
      // 替换卡片左上角与标题旁的模组名
      "source": { "zhs": "示例模组", "eng": "Example Mod" },
      // res:// 路径，或相对本文件的图片路径；16:9 最合适
      "image": "art/example_act.png"
    },
    {
      // 不在菜单中列出：随机池中的幕仍按 default 参与随机，玩家无法修改
      "id": "MYMOD_ACT_EVENT_ONLY_ACT",
      "hidden": true,
      "default": "off"
    }
  ]
}
```

扩展名必须是 `.jsonc`，不能改成 `.json`：游戏会把模组文件夹（含子文件夹）中的每个 `.json` 文件都当作模组清单解析，带注释的会报错，顶层含 `id` 的会被当作一个模组登记。游戏不会读取 `.jsonc` 文件，因此可以使用注释与结尾逗号。

文件内容可以是 `{"acts": [...]}`、条目数组 `[...]`，或单独一条声明 `{...}`。

| 字段 | 必填 | 说明 |
| --- | --- | --- |
| `id` | 是 | 幕的 `Id.Entry`，即 `ModelDb.GetId<你的幕类型>().Entry` |
| `default` | 否 | `"on"` 或 `"off"`（也接受 `true` / `false`）。省略时：随机池中的幕默认开启，其余默认关闭 |
| `hidden` | 否 | 为 `true` 时不在菜单中列出，玩家无法修改。随机池中的幕按 `default` 决定是否参与随机；不在随机池中的幕等同于未声明 |
| `name` | 否 | 菜单中的显示名称。可以是一个字符串，或「语言代码 → 名称」对象（`zhs`、`zht`、`eng`、`jpn`、`kor` 等，与游戏一致；不区分大小写） |
| `source` | 否 | 卡片左上角与标题旁的来源名称，替换模组名；格式同 `name` |
| `image` | 否 | 卡面与大图：`res://` 路径（你的 PCK 中导入过的图片），或相对声明文件的图片文件路径（PNG、JPG 等）。按铺满裁切显示，16:9 最合适；大图会铺满全屏，建议 1920×1080。指定图片后，大图显示这张静态图，不再渲染战斗背景 |

`name` 与 `source` 按「当前语言 → 单个字符串 → `eng` → 第一项」的顺序取值，空白文字视为未填写。省略 `name` 时使用幕自身的本地化标题；省略 `source` 时使用模组名。

## 规则

- **只认已注册的幕**：`id` 必须是已注册进 `ModelDb` 的 `ActModel`；找不到时忽略这条声明，并在日志中警告。
- **阶段由幕的 `Index` 决定**：`0` 对应第1阶段。只能落在随机池已有的阶段上（原版为 3 个），超出范围的声明会被忽略。
- **登记进来的幕默认关闭**：除非写了 `"default": "on"`，玩家开启后才会被抽到。
- **开启登记幕时的抽取**：某阶段开启了登记进来的幕时，该阶段在全部已开启且已解锁的幕中均匀抽取一个；单人时原版「优先给出未遇到过的幕」在该阶段不再适用。没有开启登记幕时，规则与原版随机池完全相同。
- **解锁判定**：按幕自身的 `IsUnlocked` 判断，联机时按房间内所有玩家解锁内容的并集。某阶段已开启的幕均未解锁时，该阶段按原版规则出幕。
- **菜单中至少留一个**：玩家不能把某阶段在菜单中列出的幕全部关闭；不在菜单中列出的幕即使开启也不计入。
- **多份声明合并**：同一幕有多份声明时，文件按模组加载顺序读取，代码接口登记的排在文件之后；后来的声明只覆盖它写了的字段。经代码接口为同一幕重复声明时，先后取决于调用时机（桥接代码延迟重试的调用会排在后面），不保证与模组加载顺序一致；需要确定的覆盖顺序时，请使用声明文件。
- **读取时机**：声明文件在首次用到时（进入选人界面时）读取。代码接口应在模组初始化时调用；选人界面已经打开后再登记的，下次进入选人界面才会出现在菜单中。
- **联机**：房主把自己开启的幕的完整名单发给客机，客机按名单定幕。房间内的玩家本来就需要安装相同的模组。

玩家也可以自行编写声明：把 `act_selector.jsonc` 放进任意一个已加载模组的文件夹（例如 `mods/ActSelector/`），效果相同。

## 代码接口

`ActSelector.ActSelectorApi` 是公开的静态类，参数和返回值只用基本类型，便于通过反射调用、无需引用本模组的 DLL：

| 成员 | 说明 |
| --- | --- |
| `const int Version` | 接口版本，只增不减，新增方法时加一。当前为 `1` |
| `int Declare(string json, string? imageBaseDir)` | 登记声明，格式与声明文件相同。`imageBaseDir` 是相对图片路径的起点，一般传自己的模组文件夹；传 `null` 时只能使用 `res://` 路径，相对路径的图片不会读取。返回登记的条数，格式错误时返回 `0` 并记录日志 |
| `bool IsCandidate(string actId)` | 该幕是否为候选（在随机池中，或已登记） |
| `bool IsEnabled(string actId)` | 按当前设置该幕是否开启（联机客机看房主的名单）。不是候选的幕返回 `false` |

`IsCandidate` 与 `IsEnabled` 在游戏建好模型表之前（模组初始化期间）一律返回 `false`，请在主菜单出现之后查询。`IsEnabled` 反映的是设置，不是本局结果：要判断本局包含哪些幕，请查看本局的幕列表。

### 桥接代码

把下面的类复制到你的模组中（同一份代码见 [`examples/ActSelectorBridge.cs`](../examples/ActSelectorBridge.cs)，本模组的自检会编译并实际调用它）：

```csharp
using System;
using System.Linq;
using System.Reflection;
using Godot;

internal static class ActSelectorBridge
{
	private const string ApiType = "ActSelector.ActSelectorApi";

	private static Type? _api;

	public static void Declare(string json, string? imageBaseDir)
	{
		if (!TryDeclare(json, imageBaseDir))
		{
			Callable.From(() => { TryDeclare(json, imageBaseDir); }).CallDeferred();
		}
	}

	public static bool? IsEnabled(string actId) =>
		Find("IsEnabled", typeof(string))?.Invoke(null, new object[] { actId }) as bool?;

	private static bool TryDeclare(string json, string? imageBaseDir) =>
		Find("Declare", typeof(string), typeof(string)) is { } declare
		&& declare.Invoke(null, new object?[] { json, imageBaseDir }) is int;

	private static MethodInfo? Find(string name, params Type[] parameters)
	{
		_api ??= AppDomain.CurrentDomain.GetAssemblies()
			.Select(assembly => assembly.GetType(ApiType, throwOnError: false))
			.FirstOrDefault(type => type != null);
		return _api?.GetMethod(name, BindingFlags.Public | BindingFlags.Static, null, parameters, null);
	}
}
```

在模组初始化时调用：

```csharp
string folder = Path.GetDirectoryName(typeof(MyMod).Assembly.Location)!;
ActSelectorBridge.Declare("""{ "acts": [{ "id": "MYMOD_ACT_EXAMPLE_ACT", "default": "off" }] }""", folder);
```

游戏逐个加载模组，没有「全部模组加载完成」的事件。阶段开关可能晚于你的模组加载，所以桥接类找不到接口时，会用 `CallDeferred` 在全部模组加载完成后再试一次。

## 限制

- 不是 `ActModel` 的「换皮幕」（例如只替换背景或敌人、不注册新幕的模组）无法接入。
- 未考虑与自行接管选幕流程的模组（例如 ActLikeIt2）共存。
- 只影响从选人界面开始的对局，不影响自定义模式和每日挑战。

## 调试

游戏日志中以 `[ActSelector]` 开头的行：

- `Read <N> act declaration(s) from <ModId>.`：读到了该模组的声明文件。
- `Registered <N> act declaration(s) through the API.`：代码接口登记成功。
- `Candidates: act 1 [...]; act 2 [...]`：每次建好候选列表时的结果。`added` 表示登记进来的幕，`off` 表示默认关闭，`hidden` 表示不在菜单中列出。
- `Act declaration from <来源>: ...; ignored.`：这条声明没有生效，后面附原因。
- `Image for <幕> not found: <路径>`：没有读到声明的图片，改用战斗背景。
