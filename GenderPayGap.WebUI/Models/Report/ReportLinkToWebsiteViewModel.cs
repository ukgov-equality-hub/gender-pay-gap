using GenderPayGap.Database;
using GovUkDesignSystemDotNet;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace GenderPayGap.WebUI.Models.Report
{
    public class ReportLinkToWebsiteViewModel 
    {

        [BindNever /* Output Only - only used for sending data from the Controller to the View */]
        public Organisation Organisation { get; set; }
        
        [BindNever /* Output Only - only used for sending data from the Controller to the View */]
        public int ReportingYear { get; set; }
        
        [BindNever /* Output Only - only used for sending data from the Controller to the View */]
        public bool IsEditingSubmittedReturn { get; set; }
        
        [GovUkValidateCharacterCount(Limit = 255, Units = CharacterCountMaxLengthUnit.Characters, NameAtStartOfSentence = "The link to organisation website", NameWithinSentence = "the link to organisation website")]
        public string LinkToOrganisationWebsite { get; set; }

    }
}
