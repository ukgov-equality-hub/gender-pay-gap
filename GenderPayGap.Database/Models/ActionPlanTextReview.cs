using GenderPayGap.Core;
using GenderPayGap.Extensions;

namespace GenderPayGap.Database.Models;

public class ActionPlanTextReview
{
    public long ActionPlanTextReviewId { get; set; }
    public long OrganisationId { get; set; }
    public int ReportingYear { get; set; }
    public long? ActionPlanId { get; set; }
    
    public DateTime DateCreated { get; set; } = VirtualDateTime.Now;
    
    public ActionPlanTypeOfTextReviewed TypeOfTextReviewed { get; set; }
    public ActionPlanCriteriaReviewedAgainst CriteriaReviewedAgainst { get; set; }
    public string TextToReview { get; set; }
    public string Prompt { get; set; }
    public ActionPlanReviewResponseMetRequirements MetRequirements { get; set; }
    public string ReviewFeedback { get; set; }
    
    public virtual Organisation Organisation { get; set; }
    public virtual ActionPlan ActionPlan { get; set; }
}
