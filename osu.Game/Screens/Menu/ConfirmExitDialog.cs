// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;
using osu.Game.Localisation;
using osu.Game.Overlays;
using osu.Game.Overlays.Dialog;

namespace osu.Game.Screens.Menu
{
    public partial class ConfirmExitDialog : PopupDialog
    {
        private readonly Action onConfirm;
        private readonly Action? onCancel;

        /// <summary>
        /// Construct a new exit confirmation dialog.
        /// </summary>
        /// <param name="onConfirm">An action to perform on confirmation.</param>
        /// <param name="onCancel">An optional action to perform on cancel.</param>
        public ConfirmExitDialog(Action onConfirm, Action? onCancel = null)
        {
            this.onConfirm = onConfirm;
            this.onCancel = onCancel;
        }

        [BackgroundDependencyLoader]
        private void load(INotificationOverlay notifications)
        {
            Icon = FontAwesome.Solid.ExclamationTriangle;
            HeaderText = DialogStrings.ConfirmExitHeaderText;

            if (notifications.HasOngoingOperations)
            {
                const int visible_ongoing_operations_count = 10;

                var ongoingOperations = notifications.OngoingOperations.ToArray();

                var visibleOngoingOperations = ongoingOperations.Take(visible_ongoing_operations_count).Select(n =>
                {
                    if (n.Progress > 0)
                        return LocalisableString.Interpolate($"{n.Text} ({n.Progress:0%})");

                    return n.Text;
                });
                var ongoingOperationsText = LocalisableString.Join("\n", visibleOngoingOperations);

                var dialogText = ongoingOperations.Length > visible_ongoing_operations_count
                    ? DialogStrings.ConfirmExitBodyTextOtherOngoingOperations(ongoingOperationsText, ongoingOperations.Length - visible_ongoing_operations_count)
                    : DialogStrings.ConfirmExitBodyTextOngoingOperations(ongoingOperationsText);

                BodyText = LocalisableString.Interpolate($"{dialogText}\n\n{DialogStrings.ConfirmDialogBodyText}");
                Buttons = new PopupDialogButton[]
                {
                    new PopupDialogDangerousButton
                    {
                        Text = DialogStrings.ConfirmExitOkButton,
                        Action = onConfirm
                    },
                    new PopupDialogCancelButton
                    {
                        Text = CommonStrings.Back,
                        Action = onCancel
                    },
                };
            }
            else
            {
                BodyText = DialogStrings.ConfirmDialogBodyText;
                Buttons = new PopupDialogButton[]
                {
                    new PopupDialogOkButton
                    {
                        Text = DialogStrings.ConfirmExitOkButton,
                        Action = onConfirm
                    },
                    new PopupDialogCancelButton
                    {
                        Text = DialogStrings.ConfirmExitCancelButton,
                        Action = onCancel
                    },
                };
            }
        }
    }
}
