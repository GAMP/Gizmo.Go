using System.Linq.Expressions;
using Gizmo.Go.UI.View.Services.Pages.PasswordRecovery;
using Gizmo.Go.UI.View.States;
using Gizmo.Go.UI.View.States.Pages.PasswordRecovery;
using Gizmo.UI.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Gizmo.Go.UI.Pages.PasswordRecovery
{
    public partial class PasswordRecoverySetNewPassword : ComponentBase, IDisposable
    {
        [Inject]
        private PasswordRecoverySetNewPasswordViewState PasswordRecoverySetNewPasswordViewState { get; set; } = null!;

        [Inject]
        private PasswordRecoverySetNewPasswordViewService PasswordRecoverySetNewPasswordViewService { get; set; } = null!;

        [Inject]
        private ILocalizationService LocalizationService { get; set; } = null!;

        private PasswordTooltipViewState Tooltip => PasswordRecoverySetNewPasswordViewState.PasswordTooltip;

        // both fields are validated while typing, so their messages are current here
        private bool IsSubmitDisabled =>
            PasswordRecoverySetNewPasswordViewState.IsLoading
            || string.IsNullOrEmpty(PasswordRecoverySetNewPasswordViewState.NewPassword)
            || string.IsNullOrEmpty(PasswordRecoverySetNewPasswordViewState.RepeatPassword)
            || PasswordError is not null
            || GetFirstError(() => PasswordRecoverySetNewPasswordViewState.RepeatPassword) is not null;

        protected override void OnInitialized()
        {
            this.SubscribeChange(PasswordRecoverySetNewPasswordViewState);
            this.SubscribeChange(PasswordRecoverySetNewPasswordViewState.PasswordTooltip);
            base.OnInitialized();
        }

        public void Dispose()
        {
            this.UnsubscribeChange(PasswordRecoverySetNewPasswordViewState);
            this.UnsubscribeChange(PasswordRecoverySetNewPasswordViewState.PasswordTooltip);
        }

        private string? GetFirstError<T>(Expression<Func<T>> accessor) =>
            PasswordRecoverySetNewPasswordViewService.EditContext.GetValidationMessages(FieldIdentifier.Create(accessor)).FirstOrDefault();

        private string? PasswordError => GetFirstError(() => PasswordRecoverySetNewPasswordViewState.NewPassword);

        // the rules list shows what the password lacks, so the text is only for other errors
        private bool ArePasswordRulesPassed => Tooltip.PassedRules >= Tooltip.TotalRules;

        private void OnNewPasswordChanged(string value) => PasswordRecoverySetNewPasswordViewService.SetNewPassword(value);

        private void OnRepeatPasswordChanged(string value) => PasswordRecoverySetNewPasswordViewService.SetRepeatPassword(value);

        // the Enter key submits the form as the button does
        private Task SubmitAsync() => IsSubmitDisabled ? Task.CompletedTask : PasswordRecoverySetNewPasswordViewService.SubmitAsync();

        private async Task NavigateBack() => await PasswordRecoverySetNewPasswordViewService.NavigateBackAsync();
    }
}
