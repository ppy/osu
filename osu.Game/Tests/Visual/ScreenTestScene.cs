// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Development;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Logging;
using osu.Framework.Testing;
using osu.Game.Configuration;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Overlays;
using osu.Game.Screens;
using osu.Game.Screens.Footer;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.Tests.Visual
{
    /// <summary>
    /// A test case which can be used to test a screen (that relies on OnEntering being called to execute startup instructions).
    /// </summary>
    public abstract partial class ScreenTestScene : OsuManualInputManagerTestScene, IOverlayManager
    {
        protected readonly OsuScreenStack Stack;

        private readonly Container content;
        private readonly Container overlayContent;

        [Cached(typeof(IScalingContainerDrawSizeSource))]
        private DrawSizeProvider drawSizeProvider = new DrawSizeProvider();

        private float aimAspectRatio = 1.6f;

        protected override Container<Drawable> Content => content;

        [Cached(typeof(IDialogOverlay))]
        protected DialogOverlay DialogOverlay { get; private set; }

        [Cached]
        protected ScreenFooter ScreenFooter { get; private set; }

        protected ScalingContainer ScalingContainer { get; }

        private float footerOffset => ScreenFooter.DrawHeight * (1 - (ScreenFooter.Y / ScreenFooterButton.HEIGHT));

        protected ScreenTestScene()
        {
            ScreenStackFooter screenStackFooter;
            ScreenFooter.InputReceptor inputReceptor;

            base.Content.Add(ScalingContainer = new ScalingContainer(ScalingMode.Everything)
            {
                Anchor = Anchor.Centre,
                Origin = Anchor.Centre,
                BorderColour = Color4.Orange,
                BorderThickness = 1,
                Masking = true,
                Children = new Drawable[]
                {
                    inputReceptor = new ScreenFooter.InputReceptor(),
                    new PopoverContainer
                    {
                        RelativeSizeAxes = Axes.Both,
                        Children = new Drawable[]
                        {
                            Stack = new OsuScreenStack
                            {
                                Name = nameof(ScreenTestScene),
                                RelativeSizeAxes = Axes.Both
                            },
                            // TODO: is this ever used? it probably shouldn't be.
                            content = new Container { RelativeSizeAxes = Axes.Both },
                            overlayContent = new Container
                            {
                                RelativeSizeAxes = Axes.Both,
                                Child = DialogOverlay = new DialogOverlay()
                            },
                            screenStackFooter = new ScreenStackFooter(Stack, inputReceptor)
                            {
                                BackButtonPressed = BackButtonPressed,
                            }
                        }
                    }
                }
            });

            ScreenFooter = screenStackFooter.Footer;
            Stack.ScreenPushed += (_, newScreen) => Logger.Log($"{nameof(ScreenTestScene)} screen changed → {newScreen}");
            Stack.ScreenExited += (_, newScreen) => Logger.Log($"{nameof(ScreenTestScene)} screen changed ← {newScreen}");
        }

        [Resolved]
        private OsuConfigManager config { get; set; } = null!;

        protected override void LoadComplete()
        {
            base.LoadComplete();

            AddSliderStep("ui scale", 0.8f, 1.6f, 1f, scale => config.SetValue(OsuSetting.UIScale, scale));

            // minimum values for these match an iphone
            AddSliderStep("draw size height", 1024f * (1320f / 2868), 1280f, 768f, scale => drawSizeProvider.ScalingContainerTargetDrawSize = new Vector2(1024, scale));
            AddSliderStep("aspect adjust", 1, 2868 / 1320f, 1.6f, scale => aimAspectRatio = scale);
        }

        protected override void Update()
        {
            base.Update();

            if (!DebugUtils.IsNUnitRunning)
            {
                float actualAspect = InputManager.DrawWidth / InputManager.DrawHeight;

                if (aimAspectRatio < actualAspect)
                {
                    ScalingContainer.Size = new Vector2(aimAspectRatio / actualAspect, 1);
                }
                else
                    ScalingContainer.Size = new Vector2(1, actualAspect / aimAspectRatio);
            }

            // Matches OsuGame implementation.
            Stack.Padding = new MarginPadding
            {
                Bottom = footerOffset,
            };
        }

        protected virtual void BackButtonPressed() => Stack.Exit();

        protected void LoadScreen(OsuScreen screen) => Stack.Push(screen);

        [SetUpSteps]
        public virtual void SetUpSteps() => addExitAllScreensStep();

        [TearDownSteps]
        public virtual void TearDownSteps()
        {
            if (DebugUtils.IsNUnitRunning)
                addExitAllScreensStep();
        }

        private void addExitAllScreensStep()
        {
            AddUntilStep("exit all screens", () =>
            {
                if (Stack.CurrentScreen == null) return true;

                Stack.Exit();
                return false;
            });
        }

        private class DrawSizeProvider : IScalingContainerDrawSizeSource
        {
            public Vector2 ScalingContainerTargetDrawSize { get; set; } = OsuGame.DEFAULT_TARGET_DRAW_SIZE;
        }

        #region IOverlayManager

        IBindable<OverlayActivation> IOverlayManager.OverlayActivationMode { get; } = new Bindable<OverlayActivation>(OverlayActivation.All);

        // in the blocking methods below it is important to be careful about threading (e.g. use `Expire()` rather than `Remove()`, and schedule transforms),
        // because in the worst case the clean-up methods could be called from async disposal.

        IDisposable IOverlayManager.RegisterBlockingOverlay(OverlayContainer overlayContainer)
        {
            overlayContent.Add(overlayContainer);
            return new InvokeOnDisposal(() => overlayContainer.Expire());
        }

        void IOverlayManager.ShowBlockingOverlay(OverlayContainer overlay)
            => Schedule(() => Stack.FadeColour(OsuColour.Gray(0.5f), 500, Easing.OutQuint));

        void IOverlayManager.HideBlockingOverlay(OverlayContainer overlay)
            => Schedule(() => Stack.FadeColour(Colour4.White, 500, Easing.OutQuint));

        #endregion
    }
}
