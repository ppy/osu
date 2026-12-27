// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Localisation;

namespace osu.Game.Localisation.SkinComponents
{
    public static class SkinnableComponentStrings
    {
        private const string prefix = @"osu.Game.Resources.Localisation.SkinComponents.SkinnableComponentStrings";

        /// <summary>
        /// "Sprite name"
        /// </summary>
        public static LocalisableString SpriteName => new TranslatableString(getKey(@"sprite_name"), @"Sprite name");

        /// <summary>
        /// "Font"
        /// </summary>
        public static LocalisableString Font => new TranslatableString(getKey(@"font"), @"Font");

        /// <summary>
        /// "Text"
        /// </summary>
        public static LocalisableString TextElementText => new TranslatableString(getKey(@"text_element_text"), @"Text");

        /// <summary>
        /// "Corner radius"
        /// </summary>
        public static LocalisableString CornerRadius => new TranslatableString(getKey(@"corner_radius"), @"Corner radius");

        /// <summary>
        /// "How rounded the corners should be."
        /// </summary>
        public static LocalisableString CornerRadiusDescription => new TranslatableString(getKey(@"corner_radius_description"), @"How rounded the corners should be.");

        /// <summary>
        /// "Show label"
        /// </summary>
        public static LocalisableString ShowLabel => new TranslatableString(getKey(@"show_label"), @"Show label");

        /// <summary>
        /// "Show labels"
        /// </summary>
        public static LocalisableString ShowLabels => new TranslatableString(getKey(@"show_labels"), @"Show labels");

        /// <summary>
        /// "Visible time range"
        /// </summary>
        public static LocalisableString VisibleTimeRange => new TranslatableString(getKey(@"visible_range"), @"Visible time range");

        /// <summary>
        /// "Colour"
        /// </summary>
        public static LocalisableString Colour => new TranslatableString(getKey(@"colour"), @"Colour");

        /// <summary>
        /// "Text colour"
        /// </summary>
        public static LocalisableString TextColour => new TranslatableString(getKey(@"text_colour"), @"Text colour");

        /// <summary>
        /// "Text weight"
        /// </summary>
        public static LocalisableString TextWeight => new TranslatableString(getKey(@"text_weight"), @"Text weight");

        /// <summary>
        /// "Use relative size"
        /// </summary>
        public static LocalisableString UseRelativeSize => new TranslatableString(getKey(@"use_relative_size"), @"Use relative size");

        /// <summary>
        /// "Collapse during gameplay"
        /// </summary>
        public static LocalisableString CollapseDuringGameplay => new TranslatableString(getKey(@"collapse_during_gameplay"), @"Collapse during gameplay");

        /// <summary>
        /// "If enabled, the leaderboard will become more compact during active gameplay."
        /// </summary>
        public static LocalisableString CollapseDuringGameplayDescription => new TranslatableString(getKey(@"if_enabled_the_leaderboard_will"), @"If enabled, the leaderboard will become more compact during active gameplay.");

        /// <summary>
        /// "Opacity"
        /// </summary>
        public static LocalisableString Opacity => new TranslatableString(getKey(@"opacity"), @"Opacity");

        /// <summary>
        /// "Screen animation group"
        /// </summary>
        public static LocalisableString ScreenAnimationGroup => new TranslatableString(getKey(@"screen_animation_sequence"), @"Screen animation group");

        /// <summary>
        /// "This screen supports reordering the sequence of individual components appearing. Earlier group numbers play before later ones. Using the same group for more than one component makes them appear together."
        /// </summary>
        public static LocalisableString ScreenAnimationGroupDescription => new TranslatableString(getKey(@"screen_animation_sequence_description"), @"This screen supports reordering the sequence of individual components appearing. Earlier group numbers play before later ones. Using the same group for more than one component makes them appear together.");

        /// <summary>
        /// "Wireframe opacity"
        /// </summary>
        public static LocalisableString WireframeOpacity => new TranslatableString(getKey(@"wireframe_opacity"), @"Wireframe opacity");

        /// <summary>
        /// "Controls the opacity of the wireframes behind the digits."
        /// </summary>
        public static LocalisableString WireframeOpacityDescription => new TranslatableString(getKey(@"wireframe_opacity_description"), @"Controls the opacity of the wireframes behind the digits.");

        /// <summary>
        /// "Inverted shear"
        /// </summary>
        public static LocalisableString InvertedShear => new TranslatableString(getKey(@"inverted_shear"), @"Inverted shear");

        /// <summary>
        /// "Text animation"
        /// </summary>
        public static LocalisableString TextAnimation => new TranslatableString(getKey(@"text_animation"), @"Text animation");

        /// <summary>
        /// "Some components have a built-in text animation. Toggling this off will make the text static"
        /// </summary>
        public static LocalisableString TextAnimationDescription => new TranslatableString(getKey(@"text_animation_description"), @"Some components have a built-in text animation. Toggling this off will make the text static");

        /// <summary>
        /// "Bar height"
        /// </summary>
        public static LocalisableString BarHeight => new TranslatableString(getKey(@"bar_height"), @"Bar height");

        private static string getKey(string key) => $@"{prefix}:{key}";
    }
}
