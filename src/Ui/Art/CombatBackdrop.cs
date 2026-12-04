using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using ActSelector.Ui.Kit;

namespace ActSelector.Ui.Art;

internal static class CombatBackdrop
{
	public static readonly Vector2I DesignSize = new(1920, 1080);

	private static readonly Vector2 Origin = new(DesignSize.X / 2f + 23f, DesignSize.Y / 2f);

	public static async Task<SubViewport?> RenderAsync(ActModel act, SceneTree tree, Vector2I size, ISet<Resource>? keepAlive = null)
	{
		if (AssetsOf(act) is not { } assets)
		{
			return null;
		}

		string[] paths = ScenePaths(assets).ToArray();
		PackedScene?[] loaded = await Task.WhenAll(paths.Select(path => LoadAsync(path, tree)));
		Dictionary<string, PackedScene?> scenes = paths.Zip(loaded).ToDictionary(pair => pair.First, pair => pair.Second, StringComparer.Ordinal);
		keepAlive?.UnionWith(loaded.OfType<PackedScene>());
		Control? background = Assemble(act, assets, path => scenes.GetValueOrDefault(path));
		return background == null ? null : Viewport($"Backdrop_{act.Id.Entry}", size, background);
	}

	internal static Control? Build(ActModel act)
	{
		return AssetsOf(act) is { } assets
			? Assemble(act, assets, path => ResourceLoader.Exists(path) ? ResourceLoader.Load<PackedScene>(path) : null)
			: null;
	}

	private static SubViewport Viewport(string name, Vector2I size, Control background)
	{
		SubViewport viewport = new()
		{
			Name = name,
			Size = size,
			Size2DOverride = DesignSize,
			Size2DOverrideStretch = true,
			Disable3D = true,
			TransparentBg = false,
			HandleInputLocally = false,
			GuiDisableInput = true,
			RenderTargetUpdateMode = SubViewport.UpdateMode.Always
		};
		Control origin = viewport.Add(new Control { Name = "Origin", Position = Origin, MouseFilter = Control.MouseFilterEnum.Ignore });
		origin.AddChild(background);
		return viewport;
	}

	private static BackgroundAssets? AssetsOf(ActModel act)
	{
		try
		{
			BackgroundAssets assets = act.GenerateBackgroundAssets(new Rng(0uL));
			return !string.IsNullOrWhiteSpace(assets.BackgroundScenePath) && ResourceLoader.Exists(assets.BackgroundScenePath) ? assets : null;
		}
		catch (Exception ex)
		{
			ModLog.Warn($"Failed to resolve the background of {act.Id.Entry}: {ex}");
			return null;
		}
	}

	private static IEnumerable<string> ScenePaths(BackgroundAssets assets)
	{
		IEnumerable<string> paths = assets.BgLayers.Prepend(assets.BackgroundScenePath);
		return (assets.FgLayer == null ? paths : paths.Append(assets.FgLayer)).Distinct();
	}

	private static async Task<PackedScene?> LoadAsync(string path, SceneTree tree)
	{
		try
		{
			if (!ResourceLoader.Exists(path))
			{
				return null;
			}

			if (ResourceLoader.HasCached(path) || ResourceLoader.LoadThreadedRequest(path, nameof(PackedScene)) != Error.Ok)
			{
				return ResourceLoader.Load<PackedScene>(path);
			}

			while (ResourceLoader.LoadThreadedGetStatus(path) == ResourceLoader.ThreadLoadStatus.InProgress)
			{
				await tree.NextFrame();
			}

			return ResourceLoader.LoadThreadedGetStatus(path) == ResourceLoader.ThreadLoadStatus.Loaded
				? ResourceLoader.LoadThreadedGet(path) as PackedScene
				: ResourceLoader.Load<PackedScene>(path);
		}
		catch (Exception ex)
		{
			ModLog.Warn($"Failed to load {path}: {ex}");
			return null;
		}
	}

	private static Control? Assemble(ActModel act, BackgroundAssets assets, Func<string, PackedScene?> sceneAt)
	{
		Control? root = null;
		try
		{
			root = Instantiate(sceneAt(assets.BackgroundScenePath));
			if (root == null)
			{
				return null;
			}

			for (int i = 0; i < assets.BgLayers.Count; i++)
			{
				Mount(root, $"Layer_{i:D2}", sceneAt(assets.BgLayers[i]));
			}

			if (assets.FgLayer != null)
			{
				Mount(root, "Foreground", sceneAt(assets.FgLayer));
			}

			Prepare(root);
			return root;
		}
		catch (Exception ex)
		{
			root?.Free();
			ModLog.Warn($"Failed to build the combat background of {act.Id.Entry}: {ex}");
			return null;
		}
	}

	private static void Mount(Control root, string slotName, PackedScene? layerScene)
	{
		if (root.GetNodeOrNull(slotName) is { } slot && Instantiate(layerScene) is { } layer)
		{
			layer.Visible = true;
			slot.AddChild(layer);
		}
	}

	private static Control? Instantiate(PackedScene? scene)
	{
		if (scene?.Instantiate() is not { } node)
		{
			return null;
		}

		if (node is Control control)
		{
			return control;
		}

		ModLog.Warn($"{scene.ResourcePath} is not a Control ({node.GetClass()}); skipped.");
		node.Free();
		return null;
	}

	private static void Prepare(Node node)
	{
		switch (node)
		{
			case CpuParticles2D cpu:
				cpu.Preprocess = Math.Max(cpu.Preprocess, cpu.Lifetime);
				break;
			case GpuParticles2D gpu:
				gpu.Preprocess = Math.Max(gpu.Preprocess, gpu.Lifetime);
				break;
			case Control control:
				control.MouseFilter = Control.MouseFilterEnum.Ignore;
				break;
		}

		foreach (Node child in node.GetChildren())
		{
			Prepare(child);
		}
	}
}
