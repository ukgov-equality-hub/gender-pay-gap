using GovUkDesignSystemDotNet;

namespace GenderPayGap.WebUI.Models.Account
{
    public class PasswordResetViewModel 
    {

        [GovUkValidateRequired(ErrorMessageIfMissing = "Enter your email address")]
        public string EmailAddress { get; set; }

    }
}
