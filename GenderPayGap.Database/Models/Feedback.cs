using System.ComponentModel.DataAnnotations;
using GenderPayGap.Core;

namespace GenderPayGap.Database.Models
{
    public class Feedback
    {

        public long FeedbackId { get; set; }

        #region DifficultyTypes

        public DifficultyTypes? Difficulty { get; set; }

        public DifficultyTypes? DifficultyActionPlan { get; set; }

        #endregion

        [MaxLength(5000)]
        public string Details { get; set; }

        public string YourName { get; set; }
        public string EmailAddress { get; set; }
        [Obsolete]
        public string PhoneNumber { get; set; }

        public DateTime CreatedDate { get; set; }

        public bool HasBeenAnonymised { get; set; }

        #region HowDidYouHearAboutGpg

        public bool? NewsArticle { get; set; }

        public bool? SocialMedia { get; set; }

        public bool? CompanyIntranet { get; set; }

        public bool? EmployerUnion { get; set; }

        public bool? InternetSearch { get; set; }

        public bool? Charity { get; set; }

        public bool? LobbyGroup { get; set; }

        public bool? Report { get; set; }

        public bool? OtherSource { get; set; }

        [MaxLength(5000)]
        public string OtherSourceText { get; set; }

        #endregion

        #region WhyVisitSite

        public bool? FindOutAboutGpg { get; set; }

        public bool? ReportOrganisationGpgData { get; set; }

        public bool? CloseOrganisationGpg { get; set; }

        public bool? ViewSpecificOrganisationGpg { get; set; }

        [Obsolete]
        public bool? ActionsToCloseGpg { get; set; }

        public bool? WhyVisitSite_FindOutMoreAboutCreatingAnActionPlan { get; set; }

        public bool? WhyVisitSite_CreateAnActionPlanForMyOrganisation { get; set; }

        public bool? WhyVisitSite_LookAtActionPlansForOrganisationsOrSectors { get; set; }

        public bool? OtherReason { get; set; }

        [MaxLength(5000)]
        public string OtherReasonText { get; set; }

        #endregion

        #region WhoAreYou

        public bool? EmployeeInterestedInOrganisationData { get; set; }

        public bool? WhoAreYou_EmployeeInterestedInOrganisationActionPlan { get; set; }

        public bool? ManagerInvolvedInGpgReport { get; set; }

        public bool? WhoAreYou_EmployeeResponsibleForSubmittingActionPlan { get; set; }

        public bool? ResponsibleForReportingGpg { get; set; }

        public bool? PersonInterestedInGeneralGpg { get; set; }

        public bool? PersonInterestedInSpecificOrganisationGpg { get; set; }

        public bool? OtherPerson { get; set; }

        [MaxLength(5000)]
        public string OtherPersonText { get; set; }

        #endregion

        public FeedbackStatus FeedbackStatus { get; set; }
    }

    public enum DifficultyTypes
    {

        VeryEasy = 0,
        Easy = 1,
        Neutral = 2,
        Difficult = 3,
        VeryDifficult = 4,
        NotApplicable = 5,

    }
}
