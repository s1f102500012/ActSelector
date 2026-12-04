using Godot;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Unlocks;
using ActSelector.Toggles;
using ActSelector.Ui.Art;
using ActSelector.Ui.Kit;
using Trans = Godot.Tween.TransitionType;

namespace ActSelector.Ui;

internal sealed class ActMenu
{
	public const string RootName = "ActSelectorOverlay";

	private const float TitleGap = 48f;

	private static int _rememberedFocus = -1;

	private readonly Func<UnlockState> _unlocks;
	private readonly Control _root;
	private readonly Control _sheet;

	private readonly TweenSlot _sheetFade;

	private readonly HotkeyScope _hotkeys;
	private readonly HeroStage _hero;
	private readonly TitleBlock _title;
	private readonly StatusPanel _status;
	private readonly CardRow _row;
	private readonly ArrowTab _tab;
	private readonly Toast _toast;

	private int _focus;
	private bool _open;
	private bool _artRequested;

	public ActMenu(Control screen, IReadOnlyList<IReadOnlyList<ActInfo>> slots, Func<UnlockState> unlocks)
	{
		if (slots.All(slot => slot.Count == 0))
		{
			throw new ArgumentException("The menu needs at least one act.", nameof(slots));
		}

		_unlocks = unlocks;
		_root = screen.Fill(new Control { Name = RootName, MouseFilter = Control.MouseFilterEnum.Ignore, ZIndex = 500 });

		_sheet = _root.Fill(new Control { Name = "Sheet", Visible = false, MouseFilter = Control.MouseFilterEnum.Stop });
		_sheetFade = new TweenSlot(_root);
		_sheet.Fill(new ColorRect { Color = Colors.Black, MouseFilter = Control.MouseFilterEnum.Ignore });
		_hero = new HeroStage(_sheet);
		_sheet.Fill(Nodes.Gradient(Vector2.Zero, Vector2.Right,
			(0f, Palette.Black(0.82f)), (0.26f, Palette.Black(0.6f)), (0.5f, Palette.Black(0.12f)), (0.72f, Palette.Black(0f)), (1f, Palette.Black(0.18f))));
		_sheet.Fill(Nodes.Gradient(Vector2.Zero, Vector2.Down,
			(0f, Palette.Black(0.4f)), (0.2f, Palette.Black(0f)), (0.5f, Palette.Black(0f)), (0.72f, Palette.Black(0.72f)), (1f, Palette.Black(0.94f))));
		_title = new TitleBlock(_sheet, rightMargin: StatusPanel.ReservedRight + TitleGap);
		_status = new StatusPanel(_sheet);
		_row = new CardRow(_sheet, slots);

		_tab = new ArrowTab(_root);
		_toast = new Toast(_root);

		_tab.Pressed += () =>
		{
			Sfx.Click();
			SetOpen(!_open, animate: true);
		};
		_status.TogglePressed += () => Toggle(FocusedCard);
		_row.Stepped += direction => Focus((_focus + direction + Cards.Count) % Cards.Count, direction);
		_hotkeys = new HotkeyScope(_sheet,
			(MegaInput.cancel, Collapse),
			(MegaInput.pauseAndBack, Collapse),
			(MegaInput.back, Collapse),
			(MegaInput.left, () => _row.Step(-1)),
			(MegaInput.right, () => _row.Step(+1)),
			(MegaInput.select, () => Toggle(FocusedCard)));
		foreach (ActCard card in Cards)
		{
			card.Pressed += () => OnCardPressed(card);
			card.TickPressed += () =>
			{
				Focus(card.Index);
				Toggle(card);
			};
		}

		ActToggles.Changed += OnTogglesChanged;
		_root.TreeExiting += () => ActToggles.Changed -= OnTogglesChanged;

		_focus = _rememberedFocus >= 0 && _rememberedFocus < Cards.Count ? _rememberedFocus : DefaultFocus();
		_title.Bind(FocusedCard.Info);
		Refresh(animate: false);
	}

	public bool IsAlive => GodotObject.IsInstanceValid(_root) && _root.IsInsideTree();

	private IReadOnlyList<ActCard> Cards => _row.Cards;

	private ActCard FocusedCard => Cards[_focus];

	public void SetOpen(bool open, bool animate)
	{
		if (!IsAlive || (animate && open == _open))
		{
			return;
		}

		_open = open;
		_tab.PointTo(open, animate);
		_sheet.MouseBehaviorRecursive = open ? Control.MouseBehaviorRecursiveEnum.Inherited : Control.MouseBehaviorRecursiveEnum.Disabled;
		if (open)
		{
			_hotkeys.Activate();
			_root.GetViewport()?.GuiReleaseFocus();
			_sheet.Visible = true;
			RequestCardArt();
			Refresh(animate: false);
			_title.Bind(FocusedCard.Info);
			ShowHero(instant: !animate);
		}
		else
		{
			_hotkeys.Deactivate();
		}

		if (animate)
		{
			if (open)
			{
				PlayEntrance();
			}
			else
			{
				PlayExit();
			}

			return;
		}

		_sheetFade.Stop();
		_sheet.Modulate = Palette.Opacity(open ? 1f : 0f);
		_sheet.Visible = open;
		ResetPose();
		if (!open)
		{
			_hero.Release();
		}
	}

	public void Remove()
	{
		if (!GodotObject.IsInstanceValid(_root))
		{
			return;
		}

		_root.GetParent()?.RemoveChild(_root);
		_root.QueueFree();
	}

	public void RefreshHints()
	{
		if (IsAlive)
		{
			Refresh(animate: true);
		}
	}

	public void SetLocked(bool locked)
	{
		if (!IsAlive)
		{
			return;
		}

		if (locked)
		{
			SetOpen(false, animate: true);
		}

		_tab.SetLocked(locked);
	}

	private void Collapse()
	{
		Sfx.Click();
		SetOpen(false, animate: true);
	}

	private void PlayEntrance()
	{
		_sheet.Modulate = Palette.Opacity(0f);
		_sheetFade.Restart().TweenProperty(_sheet, Prop.Alpha, 1f, 0.26f).Out(Trans.Cubic);
		_title.Enter();
		_status.Enter();
		_row.Enter();
	}

	private void PlayExit()
	{
		_title.Exit();
		_status.Exit();
		_row.Exit();
		Tween fade = _sheetFade.Restart();
		fade.TweenProperty(_sheet, Prop.Alpha, 0f, 0.22f).In(Trans.Cubic);
		fade.Then(() =>
		{
			_sheet.Visible = false;
			ResetPose();
			_hero.Release();
		});
	}

	private void ResetPose()
	{
		_title.ResetPose();
		_status.ResetPose();
		_row.ResetPose();
	}

	private void ShowHero(bool instant)
	{
		ActInfo info = FocusedCard.Info;
		if (info.DeclaredArt is { } art)
		{
			_hero.Show(info.Act, art, instant, live: false);
			return;
		}

		_hero.Show(info.Act, CardArt.Cached(info.Act), instant);
	}

	private void RequestCardArt()
	{
		if (_artRequested)
		{
			return;
		}

		_artRequested = true;
		foreach (ActCard card in Cards.Skip(_focus).Concat(Cards.Take(_focus)))
		{
			_ = ShowArtWhenReadyAsync(card);
		}
	}

	private async Task ShowArtWhenReadyAsync(ActCard card)
	{
		try
		{
			Texture2D? art = card.Info.DeclaredArt ?? await CardArt.GetAsync(card.Info.Act, _root.GetTree());
			if (!IsAlive)
			{
				return;
			}

			card.SetArt(art);
			_hero.OfferStill(card.Info.Act, art);
		}
		catch (Exception ex)
		{
			ModLog.Warn($"Card art failed for {card.Info.Act.Id.Entry}: {ex}");
		}
	}

	private int DefaultFocus() => Cards.FirstOrDefault(card => card.Info.IsModded)?.Index ?? 0;

	private void Focus(int index, int? direction = null)
	{
		if (index < 0 || index >= Cards.Count || index == _focus)
		{
			return;
		}

		int slideDirection = direction ?? Math.Sign(index - _focus);
		_focus = _rememberedFocus = index;
		Refresh(animate: true);
		if (_open)
		{
			_title.SlideTo(FocusedCard.Info, slideDirection);
			ShowHero(instant: false);
		}
		else
		{
			_title.Snap(FocusedCard.Info);
		}
	}

	private void OnCardPressed(ActCard card)
	{
		if (card.Index == _focus)
		{
			Toggle(card);
			return;
		}

		Sfx.Click();
		Focus(card.Index);
	}

	private void Toggle(ActCard card)
	{
		switch (ActToggles.Toggle(card.Info.Candidate))
		{
			case ActToggles.ToggleResult.Changed:
				Sfx.Click();
				break;
			case ActToggles.ToggleResult.LastInSlot:
				_toast.Show(Texts.KeepOnePerSlot);
				card.Shake();
				break;
			case ActToggles.ToggleResult.NotAllowed:
				_toast.Show(Texts.HostDecides);
				break;
		}
	}

	private void OnTogglesChanged() => Refresh(animate: true);

	private void Refresh(bool animate)
	{
		bool motion = animate && _open;
		foreach (ActCard card in Cards)
		{
			card.Render(focused: card.Index == _focus, enabled: ActToggles.IsEnabled(card.Info.Candidate), motion);
		}

		ActInfo focused = FocusedCard.Info;
		bool enabled = ActToggles.IsEnabled(focused.Candidate);
		_status.Show(focused, enabled, HintFor(focused), motion);
		_hero.SetDimmed(!enabled, motion);
	}

	private string HintFor(ActInfo info)
	{
		List<string> lines = [];
		if (ActToggles.SessionType == NetGameType.Client)
		{
			lines.Add(ActToggles.HasHostList ? Texts.SetByHost : Texts.WaitingForHost);
		}

		(int enabled, int total) = ActToggles.CountSlot(info.Slot);
		lines.Add(Texts.SlotSummary(enabled, total));
		if (!info.Candidate.InPool)
		{
			lines.Add(Texts.OptIn);
		}

		if (!info.Act.IsUnlocked(_unlocks()))
		{
			lines.Add(Texts.Locked);
		}

		return string.Join("\n", lines);
	}

	internal int CardCount => Cards.Count;

	internal void FocusCard(int index) => Focus(index);

	internal void ToggleFocused() => Toggle(FocusedCard);
}
