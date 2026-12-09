using GenderPayGap.Core;
using GenderPayGap.Core.Helpers;
using GenderPayGap.Database;
using GovUkDesignSystemDotNet;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace GenderPayGap.WebUI.Models.ActionPlans;

public class ActionPlanActionTextReviewViewModel
{
    [BindNever /* Output Only - only used for sending data from the Controller to the View */]
    public Organisation Organisation { get; set; }

    [BindNever /* Output Only - only used for sending data from the Controller to the View */]
    public int ReportingYear { get; set; }
    
    [BindNever /* Output Only - only used for sending data from the Controller to the View */]
    public Actions Action { get; set; }

    [BindNever /* Output Only - only used for sending data from the Controller to the View */]
    public ActionDetails ActionDetails => ActionsHelper.DictionaryOfAllActions.TryGetValue(Action, out ActionDetails details) ? details : null;

    [BindNever /* Output Only - only used for sending data from the Controller to the View */]
    public ActionTag ActionTag { get; set; }

    [BindNever /* Output Only - only used for sending data from the Controller to the View */]
    public ActionStatus Status { get; set; }

    [BindNever /* Output Only - only used for sending data from the Controller to the View */]
    public string SupportingText { get; set; }

    [BindNever /* Output Only - only used for sending data from the Controller to the View */]
    public List<ActionPlanActionTextReviewCriteriaViewModel> CriteriaViewModels { get; set; } = [];
    
    public bool AllCriteriaMet => CriteriaViewModels.All(x => x.MetRequirements == ActionPlanReviewResponseMetRequirements.FullyMetRequirements);
}

public class ActionPlanActionTextReviewCriteriaViewModel
{
    public ActionPlanCriteriaReviewedAgainst CriteriaReviewedAgainst { get; set; }
    
    public ActionPlanReviewResponseMetRequirements MetRequirements { get; set; }
    
    public string ReviewFeedback { get; set; }
    
    public TagViewModel GetMetRequirementsTag()
    {
        string tagColourClass;
        
        switch (MetRequirements)
        {
            case ActionPlanReviewResponseMetRequirements.DidNotMeetRequirements:
                tagColourClass = "govuk-tag--red";
                break;
            case ActionPlanReviewResponseMetRequirements.PartiallyMetRequirements:
                tagColourClass = "govuk-tag--yellow";
                break;
            case ActionPlanReviewResponseMetRequirements.FullyMetRequirements:
                tagColourClass = "govuk-tag--green";
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
        
        return new TagViewModel
        {
            HtmlOrText = new(MetRequirements.GetDisplayName()),
            Classes = [tagColourClass],
            Attributes = new() {{"style", "max-width: unset;"}},
        };
    }

}
