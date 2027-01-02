// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.UserInterface;
using osu.Framework.Localisation;
using osu.Game.Configuration;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.Localisation;
using osu.Game.Online.Chat;
using osuTK;

namespace osu.Game.Overlays.Settings.Sections.UserInterface
{
    public partial class GeneralSettings : SettingsSubsection
    {
        protected override LocalisableString Header => CommonStrings.General;

        private readonly Bindable<bool> useResultsV2 = new BindableBool();

        [BackgroundDependencyLoader]
        private void load(OsuConfigManager config)
        {
            config.BindWith(OsuSetting.UseResultsV2, useResultsV2);

            Children = new Drawable[]
            {
                new SettingsItemV2(new FormCheckBox
                {
                    Caption = UserInterfaceStrings.CursorRotation,
                    Current = config.GetBindable<bool>(OsuSetting.CursorRotation)
                })
                {
                    Keywords = [@"spin"],
                },
                new SettingsItemV2(new FormSliderBar<float>
                {
                    Caption = UserInterfaceStrings.MenuCursorSize,
                    Current = config.GetBindable<float>(OsuSetting.MenuCursorSize),
                    KeyboardStep = 0.01f,
                    LabelFormat = v => $"{v:0.##}x"
                }),
                new SettingsItemV2(new FormSliderBar<float>
                {
                    Caption = UserInterfaceStrings.Parallax,
                    Current = config.GetBindable<float>(OsuSetting.MenuParallaxScale),
                    DisplayAsPercentage = true,
                    LabelFormat = v => v == 0 ? CommonStrings.Disabled : FormSliderBar<float>.DefaultLabelFormat(v, true),
                }),
                new SettingsItemV2(new FormSliderBar<double>
                {
                    Caption = UserInterfaceStrings.HoldToConfirmActivationTime,
                    Current = config.GetBindable<double>(OsuSetting.UIHoldActivationDelay),
                    KeyboardStep = 50,
                    LabelFormat = v => $"{v:N0} ms",
                })
                {
                    Keywords = [@"delay"],
                    ApplyClassicDefault = c => ((IHasCurrentValue<double>)c).Current.Value = 0,
                },
                new SettingsFilterableGroup
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Direction = FillDirection.Vertical,
                    Spacing = new Vector2(SettingsSection.ITEM_SPACING_V2),
                    Children = new Drawable[]
                    {
                        new SettingsItemV2(new FormCheckBox
                        {
                            Caption = UserInterfaceStrings.UseNewResultsScreen,
                            Current = useResultsV2,
                        }),
                        new ResultsScreenV2Disclaimer { UseResultsV2 = { BindTarget = useResultsV2 } }
                    }
                }
            };
        }

        private partial class ResultsScreenV2Disclaimer : CompositeDrawable, IHasFilterTerms
        {
            private IBindable<string> disclaimerText = new Bindable<string>();
            public readonly Bindable<bool> UseResultsV2 = new BindableBool();

            private LinkFlowContainer linkContainer = null!;

            [Resolved]
            private LocalisationManager localisation { get; set; } = null!;

            [BackgroundDependencyLoader]
            private void load(OverlayColourProvider colourProvider)
            {
                RelativeSizeAxes = Axes.X;
                AutoSizeAxes = Axes.Y;
                Padding = SettingsPanel.CONTENT_PADDING;

                InternalChild = new Container
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Masking = true,
                    CornerRadius = 5,
                    CornerExponent = 2.5f,
                    Children =
                    [
                        new Box
                        {
                            RelativeSizeAxes = Axes.Both,
                            Colour = colourProvider.Dark2,
                        },
                        new FillFlowContainer
                        {
                            RelativeSizeAxes = Axes.X,
                            AutoSizeAxes = Axes.Y,
                            Direction = FillDirection.Vertical,
                            Spacing = new Vector2(5f),
                            Padding = new MarginPadding { Horizontal = 8, Vertical = 10 },
                            Child = linkContainer = new LinkFlowContainer(cp =>
                            {
                                cp.Colour = colourProvider.Content2;
                                cp.Font = OsuFont.Style.Caption1.With(weight: FontWeight.SemiBold);
                            })
                            {
                                TextAnchor = Anchor.CentreLeft,
                                Anchor = Anchor.CentreLeft,
                                Origin = Anchor.CentreLeft,
                                RelativeSizeAxes = Axes.X,
                                AutoSizeAxes = Axes.Y,
                            },
                        },
                    ],
                };

                const string url = @"https://osu.ppy.sh/community/forums/topics/2270458";
                disclaimerText = localisation.GetLocalisedBindableString(UserInterfaceStrings.UseNewResultsScreenDisclaimer(url));
            }

            protected override void LoadComplete()
            {
                base.LoadComplete();

                disclaimerText.BindValueChanged(_ =>
                {
                    linkContainer.Clear();
                    linkContainer.NewLine();

                    var formattedSource = MessageFormatter.FormatText(disclaimerText.Value);

                    FilterTerms = new LocalisableString[] { formattedSource.Text };
                    linkContainer.AddLinks(formattedSource.Text, formattedSource.Links);
                }, true);

                UseResultsV2.BindValueChanged(val => this.FadeTo(val.NewValue ? 1 : 0), true);
            }

            public IEnumerable<LocalisableString> FilterTerms { get; private set; } = Enumerable.Empty<LocalisableString>();
        }
    }
}
