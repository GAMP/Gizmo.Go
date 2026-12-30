using Gizmo.Go.Core.Models.Profile;
using Gizmo.Go.Core.Models.Registration;

namespace Gizmo.Go.UI.Services.Registration
{
    public sealed class RegistrationSessionService : IRegistrationSessionService
    {
        public event EventHandler? Changed;
        public event EventHandler? Cleared;

        public string Token { get; private set; } = string.Empty;
        public string Destination { get; private set; } = string.Empty;
        public int CodeLength { get; private set; }
        public int ExpiresInSeconds { get; private set; }
        public RegistrationFlow Flow { get; private set; }

        public string? ActualContact { get; private set; }
        public string? Country { get; private set; }

        public bool HasConfirmedMobilePhone =>
            Flow is RegistrationFlow.Sms or RegistrationFlow.Redirect or RegistrationFlow.Call
            && !string.IsNullOrEmpty(ActualContact);

        public bool HasProfileFields => RequiredUserInfo is { } info
            && (info.FirstName
                || info.LastName
                || info.BirthDate
                || info.Sex
                || info.Phone
                || (info.Email && Flow != RegistrationFlow.Email)
                || (info.Mobile && !HasConfirmedMobilePhone));

        public string Username { get; private set; } = string.Empty;
        public string? Password { get; private set; }
        public string? FirstName { get; private set; }
        public string? LastName { get; private set; }
        public DateTime? BirthDate { get; private set; }
        public UserSex Sex { get; private set; } = UserSex.Unspecified;
        public string? Email { get; private set; }
        public string? MobilePhone { get; private set; }
        public string? Phone { get; private set; }
        public string? PhoneE164 { get; private set; }

        public bool ShowAllProviders { get; private set; }
        public IReadOnlyList<RegistrationAgreementChoice> AgreementChoices { get; private set; } = Array.Empty<RegistrationAgreementChoice>();

        public RegistrationProvider? SelectedProvider { get; private set; }
        public RequiredUserInfo? RequiredUserInfo { get; private set; }
        public Guid? FailedProviderChannelGuid { get; private set; }

        public void SetStartResult(string token, string destination, int codeLength, int expiresInSeconds, RegistrationFlow flow)
        {
            Token = token;
            Destination = destination;
            CodeLength = codeLength;
            ExpiresInSeconds = expiresInSeconds;
            Flow = flow;
            Changed?.Invoke(this, EventArgs.Empty);
        }

        public void SetContactDetails(string? actualContact, string? country = null)
        {
            ActualContact = actualContact;
            Country = country;
        }

        public void SetProfileBasics(string username, string? password,
            string? firstName, string? lastName,
            DateTime? birthDate, UserSex sex, string? email)
        {
            Username = username;
            Password = password;
            FirstName = firstName;
            LastName = lastName;
            BirthDate = birthDate;
            Sex = sex;
            Email = email;
        }

        public void SetMobilePhone(string? mobilePhone)
        {
            MobilePhone = mobilePhone;
        }

        public void SetPhone(string? phone)
        {
            Phone = phone;
        }

        public void SetPhoneE164(string? e164)
        {
            PhoneE164 = e164;
        }

        public void SetShowAllProviders(bool value)
        {
            ShowAllProviders = value;
        }

        public void SetAgreementChoices(IEnumerable<RegistrationAgreementChoice> choices)
        {
            AgreementChoices = choices?.ToList() ?? new();
        }

        public void SetSelectedProvider(RegistrationProvider? provider)
        {
            SelectedProvider = provider;
        }

        public void SetRequiredUserInfo(RequiredUserInfo? info)
        {
            RequiredUserInfo = info;
        }

        public void SetFailedProviderChannelGuid(Guid? channelGuid)
        {
            FailedProviderChannelGuid = channelGuid;
        }

        public void ResetStart()
        {
            Token = string.Empty;
            Destination = string.Empty;
            CodeLength = 0;
            ExpiresInSeconds = 0;
            Flow = RegistrationFlow.None;
            ActualContact = null;
            Country = null;
            Changed?.Invoke(this, EventArgs.Empty);
        }

        public void Clear()
        {
            Token = string.Empty;
            Destination = string.Empty;
            CodeLength = 0;
            ExpiresInSeconds = 0;
            Flow = RegistrationFlow.None;
            ActualContact = null;
            Country = null;
            Username = string.Empty;
            Password = null;
            FirstName = null;
            LastName = null;
            BirthDate = null;
            Sex = UserSex.Unspecified;
            Email = null;
            MobilePhone = null;
            Phone = null;
            PhoneE164 = null;
            ShowAllProviders = false;
            AgreementChoices = Array.Empty<RegistrationAgreementChoice>();
            SelectedProvider = null;
            RequiredUserInfo = null;
            FailedProviderChannelGuid = null;
            Changed?.Invoke(this, EventArgs.Empty);
            Cleared?.Invoke(this, EventArgs.Empty);
        }
    }
}
