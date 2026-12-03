using GenderPayGap.Database;
using GovUkDesignSystemDotNet;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace GenderPayGap.WebUI.Models.Report
{
    public class ReportResponsiblePersonViewModel 
    {

        [BindNever /* Output Only - only used for sending data from the Controller to the View */]
        public Organisation Organisation { get; set; }
        [BindNever /* Output Only - only used for sending data from the Controller to the View */]
        public int ReportingYear { get; set; }
        [BindNever /* Output Only - only used for sending data from the Controller to the View */]
        public bool IsEditingSubmittedReturn { get; set; }
        public bool IsEditingForTheFirstTime { get; set; }
        
        [GovUkValidateCharacterCount(Limit = 50, Units = CharacterCountMaxLengthUnit.Characters,
            NameAtStartOfSentence = "The responsible person first name",
            NameWithinSentence = "the responsible person first name")]
        public string ResponsiblePersonFirstName { get; set; }
        
        [GovUkValidateCharacterCount(Limit = 50, Units = CharacterCountMaxLengthUnit.Characters,
            NameAtStartOfSentence = "The responsible person last name",
            NameWithinSentence = "the responsible person last name")]
        public string ResponsiblePersonLastName { get; set; }
        
        [GovUkValidateCharacterCount(Limit = 100, Units = CharacterCountMaxLengthUnit.Characters,
            NameAtStartOfSentence = "The responsible person job title",
            NameWithinSentence = "the responsible person job title")]
        public string ResponsiblePersonJobTitle { get; set; }

    }
}
