using GovUkDesignSystemDotNet;

namespace GenderPayGap.WebUI.Models.Admin
{
    public class AdminAddNewAdminUserViewModel 
    {

        [GovUkValidateRequired(ErrorMessageIfMissing = "Enter an email address")]
        public string EmailAddress { get; set; }

        public bool ReadOnly { get; set; }

    }
}
