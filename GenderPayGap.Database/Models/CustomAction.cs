using GenderPayGap.Core;
using GenderPayGap.Core.Helpers;

namespace GenderPayGap.Database;

public partial class CustomAction
{
    public CustomAction()
    {
        CustomActionEvidences = new HashSet<CustomActionEvidence>();
    }
    
    public long CustomActionId { get; set; }
    public long ActionPlanId { get; set; }

    public ActionStatus? OldStatus { get; set; }
    public ActionStatus NewStatus { get; set; }

    public ActionTag Tag { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
    public string SupportingText { get; set; }

    public virtual ActionPlan ActionPlan { get; set; }

    public virtual ICollection<CustomActionEvidence> CustomActionEvidences { get; set; }
}
