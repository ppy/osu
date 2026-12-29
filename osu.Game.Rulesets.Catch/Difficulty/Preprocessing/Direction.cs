// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

namespace osu.Game.Rulesets.Catch.Difficulty.Preprocessing
{
    /// <summary>
    /// Represents the direction of a <see cref="CatchDifficultyHitObject"/> in relation to the one before it.
    /// </summary>
    /// <remarks>
    /// The underlying values are based on the following diagram:
    /// <code><![CDATA[
    ///      o   o   o     - example positions of a hit object
    ///       \  |  /
    ///        \ | /
    ///         \|/
    ///          o         - the previous hit object
    ///  <-------|------->
    /// -1       0       1
    /// ]]></code>
    /// In addition, they match the output of <c>Math.Sign(hitObject.BaseObject.EffectiveX - hitObject.LastObject.EffectiveX)</c>.
    /// </remarks>
    public enum Direction
    {
        Left = -1,
        None = 0,
        Right = 1,
    }
}
