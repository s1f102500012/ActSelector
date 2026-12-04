using Godot;
using MegaCrit.Sts2.Core.Models;
using ActSelector.Ui.Art;
using ActSelector.Ui.Kit;
using Trans = Godot.Tween.TransitionType;

namespace ActSelector.Ui;

internal sealed class HeroStage
{
	private const double LiveDelay = 0.14;
	private const float SettleFrom = 1.07f;
	private const float DriftTo = 1.04f;
	private const float DriftSeconds = 14f;

	private readonly Control _stage;

	private readonly HashSet<Resource> _keepAlive = [];

	private Layer? _current;
	private readonly TweenSlot _tint;

	public HeroStage(Control parent)
	{
		_stage = parent.Fill(Nodes.Passive<Control>("Stage"));
		_stage.ClipContents = true;
		_tint = new TweenSlot(_stage);
	}

	public void Show(ActModel act, Texture2D? still, bool instant, bool live = true)
	{
		string key = act.Key();
		if (_current is { IsValid: true } shown && shown.Key == key)
		{
			return;
		}

		_current?.FadeOutAndFree(instant ? 0.01f : 0.45f);
		Layer layer = new(_stage, key, still);
		_current = layer;
		layer.FadeIn(instant);
		layer.StartKenBurns();
		if (live)
		{
			_ = AttachLiveAsync(layer, act);
		}
	}

	public void OfferStill(ActModel act, Texture2D? texture)
	{
		if (_current is { IsValid: true } layer && layer.Key == act.Key() && layer.Still.Texture == null)
		{
			layer.Still.Texture = texture;
		}
	}

	public void SetDimmed(bool dimmed, bool animate)
	{
		Color tint = dimmed ? Palette.Dimmed : Colors.White;
		if (animate)
		{
			_tint.Restart().TweenProperty(_stage, Prop.Modulate, tint, 0.3f);
		}
		else
		{
			_tint.Stop();
			_stage.Modulate = tint;
		}
	}

	public void Release()
	{
		foreach (Node layer in _stage.GetChildren())
		{
			layer.QueueFree();
		}

		_current = null;
		_keepAlive.Clear();
	}

	private async Task AttachLiveAsync(Layer layer, ActModel act)
	{
		try
		{
			SceneTree tree = _stage.GetTree();
			await tree.Seconds(LiveDelay);
			if (!IsCurrent(layer))
			{
				return;
			}

			HashSet<Resource> scenes = [];
			SubViewport? viewport = await CombatBackdrop.RenderAsync(act, tree, CombatBackdrop.DesignSize, scenes);
			if (viewport == null)
			{
				return;
			}

			if (!IsCurrent(layer))
			{
				viewport.QueueFree();
				return;
			}

			_keepAlive.UnionWith(scenes);
			layer.ShowLive(viewport);
		}
		catch (Exception ex)
		{
			ModLog.Warn($"Live background failed for {act.Id.Entry}: {ex}");
		}
	}

	private bool IsCurrent(Layer layer) => _current == layer && layer.IsValid && layer.Root.IsInsideTree();

	private sealed class Layer
	{
		public Layer(Control stage, string key, Texture2D? still)
		{
			Key = key;
			Root = stage.Fill(Nodes.Passive<Control>("Hero"));
			Zoom = Root.Fill(Nodes.Passive<Control>("Zoom"));
			Zoom.PivotOffset = stage.Size / 2f;
			Zoom.Resized += () => Zoom.PivotOffset = Zoom.Size / 2f;
			Still = Zoom.Fill(Nodes.Cover("Still"));
			Still.Texture = still;
		}

		public string Key { get; }

		public Control Root { get; }

		public Control Zoom { get; }

		public TextureRect Still { get; }

		public bool IsValid => GodotObject.IsInstanceValid(Root);

		public void FadeIn(bool instant)
		{
			Root.Modulate = Palette.Opacity(instant ? 1f : 0f);
			if (!instant)
			{
				Root.CreateTween().TweenProperty(Root, Prop.Alpha, 1f, 0.4f).Out(Trans.Cubic);
			}
		}

		public void FadeOutAndFree(float duration)
		{
			if (!IsValid)
			{
				return;
			}

			Tween fade = Root.CreateTween();
			fade.TweenProperty(Root, Prop.Alpha, 0f, duration);
			fade.Then(Root.QueueFree);
		}

		public void StartKenBurns()
		{
			Zoom.Scale = Vector2.One * SettleFrom;
			Tween settle = Zoom.CreateTween();
			settle.TweenProperty(Zoom, Prop.Scale, Vector2.One, 1.4f).Out(Trans.Expo);
			settle.Then(() =>
			{
				Tween drift = Zoom.CreateTween().SetLoops();
				drift.TweenProperty(Zoom, Prop.Scale, Vector2.One * DriftTo, DriftSeconds).InOut(Trans.Sine);
				drift.TweenProperty(Zoom, Prop.Scale, Vector2.One, DriftSeconds).InOut(Trans.Sine);
			});
		}

		public void ShowLive(SubViewport viewport)
		{
			Root.AddChild(viewport);
			TextureRect live = Zoom.Fill(Nodes.Cover("Live"));
			live.Texture = viewport.GetTexture();
			live.Modulate = Palette.Opacity(0f);
			Tween reveal = live.CreateTween();
			reveal.TweenInterval(0.06f);
			reveal.TweenProperty(live, Prop.Alpha, 1f, Still.Texture == null ? 0.45f : 0.6f);
			reveal.Then(() => Still.Visible = false);
		}
	}
}
