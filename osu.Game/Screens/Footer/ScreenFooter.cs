// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Input.Bindings;
using osu.Framework.Input.Events;
using osu.Framework.Threading;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.UserInterface;
using osu.Game.Input.Bindings;
using osu.Game.Overlays;
using osu.Game.Overlays.Mods;
using osu.Game.Screens.Menu;
using osuTK;

namespace osu.Game.Screens.Footer
{
    public partial class ScreenFooter : OverlayContainer
    {
        public ScreenBackButton BackButton { get; private set; } = null!;

        /// <summary>
        /// Called when logo tracking begins, intended to bring the osu! logo to the frontmost visually.
        /// </summary>
        public Action<bool>? RequestLogoInFront { private get; init; }

        /// <summary>
        /// The back button was pressed.
        /// </summary>
        public Action? BackButtonPressed { private get; init; }

        public bool HasButtons => leftButtonsFlow.Count > 0 || rightButtonsFlow.Count > 0;

        public const int HEIGHT = 50;

        private static readonly Vector2 spacing = new Vector2(7, 0);
        private const int padding = 60;
        private const float delay_per_button = 30;
        private const double transition_duration = 500;

        // Disable masking because it breaks due to the height of this container being less than the displayed content.
        // The height being set as it is required for transition purposes.
        public override bool UpdateSubTreeMasking() => false;

        private readonly List<OverlayContainer> overlays = new List<OverlayContainer>();

        private Box background = null!;
        private FillFlowContainer<ScreenFooterButton> leftButtonsFlow = null!;
        private FillFlowContainer<ShearedButton> rightButtonsFlow = null!;
        private Container overlayContentContainer = null!;

        // Note: because these are fill flows, they will relayout the buttons moved to them
        // if handled in a wrong way (for example, by inserting them into the container
        // in a different order than they were placed in the original container).
        private FillFlowContainer<ScreenFooterButton> hiddenLeftButtonsContainer = null!;
        private FillFlowContainer<ShearedButton> hiddenRightButtonsContainer = null!;

        private LogoTrackingContainer logoTrackingContainer = null!;
        private IDisposable? logoTracking;

        // TODO: This has some weird update logic local in this class, but it only works for overlay containers.
        // This is not what we want. The footer is to be displayed on *screens* with different colour schemes.
        // It needs to update on screen switch.
        //
        // For now it's locked to Blue to match song select (the most prominent usage).
        [Cached]
        private readonly OverlayColourProvider colourProvider = new OverlayColourProvider(OverlayColourScheme.Blue);

        public ScreenFooter(InputReceptor? receptor = null)
        {
            RelativeSizeAxes = Axes.X;
            Height = HEIGHT;
            Anchor = Anchor.BottomLeft;
            Origin = Anchor.BottomLeft;

            if (receptor == null)
                Add(receptor = new InputReceptor());

            receptor.OnBackPressed = () => BackButton.TriggerClickWithSound();
            receptor.OnSelectPressed = () =>
            {
                var button = rightButtonsFlow.LastOrDefault();
                if (button == null)
                    return false;

                button.TriggerClickWithSound();
                return true;
            };
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            InternalChildren = new Drawable[]
            {
                background = new Box
                {
                    RelativeSizeAxes = Axes.Both,
                    Colour = colourProvider.Background5
                },
                new GridContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    Padding = new MarginPadding
                    {
                        Left = OsuGame.SCREEN_EDGE_MARGIN + ScreenBackButton.BUTTON_WIDTH + padding,
                        Right = OsuGame.SCREEN_EDGE_MARGIN,
                    },
                    ColumnDimensions = new[]
                    {
                        new Dimension(GridSizeMode.AutoSize),
                        new Dimension(),
                    },
                    Content = new[]
                    {
                        new Drawable[]
                        {
                            leftButtonsFlow = new FillFlowContainer<ScreenFooterButton>
                            {
                                Name = @"Left footer buttons",
                                Anchor = Anchor.BottomLeft,
                                Origin = Anchor.BottomLeft,
                                Y = ScreenFooterButton.CORNER_RADIUS,
                                Direction = FillDirection.Horizontal,
                                Spacing = spacing,
                                AutoSizeAxes = Axes.Both,
                            },
                            overlayContentContainer = new Container
                            {
                                Name = @"Overlay-provided content",
                                RelativeSizeAxes = Axes.Both,
                                Y = -OsuGame.SCREEN_EDGE_MARGIN,
                            },
                        },
                    }
                },
                rightButtonsFlow = new FillFlowContainer<ShearedButton>
                {
                    Name = @"Right footer buttons",
                    Anchor = Anchor.BottomRight,
                    Origin = Anchor.BottomRight,
                    Y = -OsuGame.SCREEN_EDGE_MARGIN,
                    Direction = FillDirection.Horizontal,
                    Spacing = spacing,
                    AutoSizeAxes = Axes.Both,
                    Padding = new MarginPadding { Right = OsuGame.SCREEN_EDGE_MARGIN },
                },
                BackButton = new ScreenBackButton
                {
                    Margin = new MarginPadding { Bottom = OsuGame.SCREEN_EDGE_MARGIN, Left = OsuGame.SCREEN_EDGE_MARGIN },
                    Anchor = Anchor.BottomLeft,
                    Origin = Anchor.BottomLeft,
                    Action = onBackPressed,
                },
                hiddenLeftButtonsContainer = new FillFlowContainer<ScreenFooterButton>
                {
                    Name = "Hidden left footer buttons",
                    Margin = new MarginPadding { Left = OsuGame.SCREEN_EDGE_MARGIN + ScreenBackButton.BUTTON_WIDTH + padding },
                    Y = ScreenFooterButton.CORNER_RADIUS,
                    Anchor = Anchor.BottomLeft,
                    Origin = Anchor.BottomLeft,
                    Direction = FillDirection.Horizontal,
                    Spacing = spacing,
                    AutoSizeAxes = Axes.Both,
                },
                hiddenRightButtonsContainer = new FillFlowContainer<ShearedButton>
                {
                    Name = "Hidden right footer buttons",
                    Margin = new MarginPadding { Bottom = OsuGame.SCREEN_EDGE_MARGIN, Right = OsuGame.SCREEN_EDGE_MARGIN },
                    Anchor = Anchor.BottomRight,
                    Origin = Anchor.BottomRight,
                    Direction = FillDirection.Horizontal,
                    Spacing = spacing,
                    AutoSizeAxes = Axes.Both,
                },
                (logoTrackingContainer = new LogoTrackingContainer
                {
                    RelativeSizeAxes = Axes.Both,
                }).WithChild(logoTrackingContainer.LogoFacade.With(f =>
                {
                    f.Anchor = Anchor.BottomRight;
                    f.Origin = Anchor.Centre;
                    f.Position = new Vector2(-76, -36);
                })),
            };
        }

        private ScheduledDelegate? changeLogoDepthDelegate;

        public void StartTrackingLogo(OsuLogo logo, float duration = 0, Easing easing = Easing.None)
        {
            changeLogoDepthDelegate?.Cancel();
            changeLogoDepthDelegate = null;

            logoTracking = logoTrackingContainer.StartTracking(logo, duration, easing);
            RequestLogoInFront?.Invoke(true);
        }

        public void StopTrackingLogo()
        {
            logoTracking?.Dispose();
            logoTracking = null;

            changeLogoDepthDelegate = Scheduler.AddDelayed(() => RequestLogoInFront?.Invoke(false), transition_duration);
        }

        protected override void PopIn()
        {
            leftButtonsFlow.FadeIn(transition_duration / 4, Easing.OutQuint);

            this.MoveToY(0, transition_duration, Easing.OutQuint)
                .FadeIn();
        }

        protected override void PopOut()
        {
            // Really we shouldn't need to do this, but some buttons protrude vertically more than expected
            // (see FooterButtonMods).
            leftButtonsFlow.FadeOut(transition_duration, Easing.OutQuint);

            this.MoveToY(ScreenFooterButton.HEIGHT, transition_duration, Easing.OutQuint)
                .Then()
                .FadeOut();
        }

        public void SetButtons(IReadOnlyList<ScreenFooterButton> leftButtons, IReadOnlyList<ShearedButton> rightButtons, Direction direction)
        {
            overlays.Clear();

            this.HidePopover();
            clearActiveOverlayContainer();

            var oldLeftButtons = leftButtonsFlow.ToArray();

            for (int i = 0; i < oldLeftButtons.Length; i++)
            {
                var oldButton = oldLeftButtons[i];
                oldButton.State.Value = Visibility.Hidden;

                leftButtonsFlow.Remove(oldButton, false);
                hiddenLeftButtonsContainer.Add(oldButton);

                if (direction == Direction.Horizontal)
                    makeButtonDisappearToRight(oldButton, i, oldLeftButtons.Length, true);
                else
                    makeButtonDisappearToBottom(oldButton, i, oldLeftButtons.Length, true);
            }

            for (int i = 0; i < leftButtons.Count; i++)
            {
                var newButton = leftButtons[i];

                if (newButton.Overlay != null)
                {
                    newButton.Action = () => showOverlay(newButton.Overlay);
                    overlays.Add(newButton.Overlay);
                }

                Debug.Assert(!newButton.IsLoaded);
                leftButtonsFlow.Add(newButton);

                int index = i;

                // ensure transforms are added after LoadComplete to not be aborted by the FinishTransforms call.
                newButton.OnLoadComplete += _ =>
                {
                    if (direction == Direction.Horizontal)
                        makeButtonAppearFromLeft(newButton, index, leftButtons.Count, 240);
                    else
                        makeButtonAppearFromBottom(newButton, index);
                };
            }

            var oldRightButtons = rightButtonsFlow.ToArray();

            for (int i = 0; i < oldRightButtons.Length; i++)
            {
                var oldButton = oldRightButtons[i];

                rightButtonsFlow.Remove(oldButton, false);
                hiddenRightButtonsContainer.Add(oldButton);

                if (direction == Direction.Horizontal)
                    makeButtonDisappearToRight(oldButton, i, oldRightButtons.Length, true);
                else
                    makeButtonDisappearToBottom(oldButton, i, oldRightButtons.Length, true);
            }

            for (int i = 0; i < rightButtons.Count; i++)
            {
                var newButton = rightButtons[i];

                Debug.Assert(!newButton.IsLoaded);
                rightButtonsFlow.Add(newButton);

                int index = i;

                // ensure transforms are added after LoadComplete to not be aborted by the FinishTransforms call.
                newButton.OnLoadComplete += _ =>
                {
                    if (direction == Direction.Horizontal)
                        makeButtonAppearFromLeft(newButton, index, leftButtons.Count, 240);
                    else
                        makeButtonAppearFromBottom(newButton, index);
                };
            }
        }

        public ShearedOverlayContainer? ActiveOverlay { get; private set; }

        private VisibilityContainer? activeOverlayContent;

        private readonly List<ScreenFooterButton> temporarilyHiddenLeftButtons = new List<ScreenFooterButton>();

        private ScheduledDelegate? autosizeRestoreDelegate;

        public IDisposable RegisterActiveOverlayContainer(ShearedOverlayContainer overlay, out VisibilityContainer? overlayContent)
        {
            if (ActiveOverlay != null)
            {
                throw new InvalidOperationException(@"Cannot set overlay content while one is already present. " +
                                                    $@"The previous overlay ({ActiveOverlay.GetType().Name}) should be hidden first.");
            }

            ActiveOverlay = overlay;

            // On a screen with two overlays, if the user were to hide the first, and then
            // appear the second one before the transforms for reappearing the buttons were
            // to finish, the register overlay handler for the second overlay would run before
            // the clear handler for the second one.
            // Specifically, this would mean that the autosize restore delegate for overlay #1
            // could potentially run after the content for the overlay #2 has been displayed,
            // resetting the autosize bypass for all buttons, and especially those that should
            // be currently hidden.
            //
            // To avoid that, we immediately fire the autosize restore delegate if it happens
            // to exist at this point in time. It has to be forced to run instead of being cancelled,
            // as the set of the buttons whose autosize will be restored by it is not necessarily
            // a subset of the set of buttons whose autosize will be bypassed below (i.e. a visible
            // button would have its autosize bypassed when it shouldn't be, causing the overlay
            // content to overlap it).
            if (autosizeRestoreDelegate?.Completed == false)
                autosizeRestoreDelegate.RunTask();

            Debug.Assert(temporarilyHiddenLeftButtons.Count == 0);

            var targetButton = leftButtonsFlow.SingleOrDefault(b => b.Overlay == overlay);

            temporarilyHiddenLeftButtons.AddRange(targetButton != null
                ? leftButtonsFlow.SkipWhile(b => b != targetButton).Skip(1)
                : leftButtonsFlow);

            for (int i = temporarilyHiddenLeftButtons.Count - 1; i >= 0; i--)
            {
                var button = temporarilyHiddenLeftButtons[i];
                button.State.Value = Visibility.Hidden;

                // Temporarily bypass autosize on the X axis to prevent the buttons taking
                // up space in the flow while they are replaced by the overlay content.
                //
                // Without this, there would be a bunch of empty space between
                // the overlay content and the buttons that remain visible.
                button.BypassAutoSizeAxes = Axes.X;

                makeButtonDisappearToBottom(button, 0, 0, false);
            }

            for (int i = rightButtonsFlow.Count - 1; i >= 0; i--)
            {
                var button = rightButtonsFlow[i];
                makeButtonDisappearToBottom(button, 0, 0, false);
            }

            updateColourScheme(overlay.ColourProvider.Hue);

            overlayContent = overlay.CreateFooterContent();
            activeOverlayContent = overlayContent;
            var content = overlayContent;

            if (content != null)
                overlayContentContainer.Child = content;

            if (temporarilyHiddenLeftButtons.Count > 0)
                this.Delay(60).Schedule(() => content?.Show());
            else
                content?.Show();

            return new InvokeOnDisposal(clearActiveOverlayContainer);
        }

        private void clearActiveOverlayContainer()
        {
            if (ActiveOverlay == null)
                return;

            Debug.Assert(activeOverlayContent != null);

            activeOverlayContent.Hide();
            activeOverlayContent.Expire();

            double timeUntilRun = activeOverlayContent.LatestTransformEndTime - Time.Current;

            for (int i = 0; i < temporarilyHiddenLeftButtons.Count; i++)
            {
                var button = temporarilyHiddenLeftButtons[i];
                button.State.Value = Visibility.Visible;
                makeButtonAppearFromBottom(button, 0);
            }

            temporarilyHiddenLeftButtons.Clear();

            for (int i = rightButtonsFlow.Count - 1; i >= 0; i--)
            {
                var button = rightButtonsFlow[i];
                makeButtonAppearFromBottom(button, 0);
            }

            updateColourScheme(OverlayColourScheme.Aquamarine.GetHue());

            autosizeRestoreDelegate = Scheduler.AddDelayed(() =>
            {
                // overlay content is done displaying, re-enable autosize on all active buttons
                foreach (var button in leftButtonsFlow)
                    button.BypassAutoSizeAxes = Axes.None;
            }, timeUntilRun);

            activeOverlayContent = null;
            ActiveOverlay = null;
        }

        private void updateColourScheme(int hue)
        {
            colourProvider.ChangeColourScheme(hue);

            background.FadeColour(colourProvider.Background5, 150, Easing.OutQuint);

            foreach (var button in leftButtonsFlow)
                button.UpdateDisplay();
        }

        private void makeButtonAppearFromLeft(IScreenFooterButton button, int index, int count, float startDelay)
            => button.AppearFromLeft(startDelay + (count - index) * delay_per_button);

        private void makeButtonAppearFromBottom(IScreenFooterButton button, int index)
            => button.AppearFromBottom(index * delay_per_button);

        private void makeButtonDisappearToRight(IScreenFooterButton button, int index, int count, bool expire)
            => button.DisappearToRight((count - index) * delay_per_button, expire);

        private void makeButtonDisappearToBottom(IScreenFooterButton button, int index, int count, bool expire)
            => button.DisappearToBottom((count - index) * delay_per_button, expire);

        private void showOverlay(OverlayContainer overlay)
        {
            this.HidePopover();

            foreach (var o in overlays.Where(o => o != overlay))
                o.Hide();

            overlay.ToggleVisibility();
        }

        private void onBackPressed()
        {
            if (ActiveOverlay != null)
            {
                if (ActiveOverlay.OnBackButton())
                    return;

                ActiveOverlay.Hide();
                return;
            }

            BackButtonPressed?.Invoke();
        }

        protected override bool OnClick(ClickEvent e)
        {
            var lastRightButton = rightButtonsFlow.LastOrDefault();

            // if the user clicks the gap below and to the right of the last button on the right,
            // they may have made a sweeping movement vaguely towards that corner
            // with the expectation of hitting the button.
            // even if they did not, correct this for them by forcibly hitting button.
            if (lastRightButton != null)
            {
                var mousePosition = e.ScreenSpaceMousePosition;
                var topLeftCornerPosition = lastRightButton.ScreenSpaceDrawQuad.TopLeft;

                if (mousePosition.X >= topLeftCornerPosition.X && mousePosition.Y >= topLeftCornerPosition.Y)
                {
                    lastRightButton.TriggerClickWithSound();
                    return true;
                }
            }

            return base.OnClick(e);
        }

        public partial class InputReceptor : Drawable, IKeyBindingHandler<GlobalAction>
        {
            public Action? OnBackPressed;
            public Func<bool>? OnSelectPressed;

            public bool OnPressed(KeyBindingPressEvent<GlobalAction> e)
            {
                if (e.Repeat)
                    return false;

                switch (e.Action)
                {
                    case GlobalAction.Back:
                        OnBackPressed?.Invoke();
                        return true;

                    case GlobalAction.Select:
                        return OnSelectPressed?.Invoke() == true;
                }

                return false;
            }

            public void OnReleased(KeyBindingReleaseEvent<GlobalAction> e)
            {
            }
        }
    }
}
