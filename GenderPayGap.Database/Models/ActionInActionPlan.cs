using GenderPayGap.Core;

namespace GenderPayGap.Database;

public partial class ActionInActionPlan
{
    public long ActionInActionPlanId { get; set; }
    public long ActionPlanId { get; set; }
    public Actions Action { get; set; }

    public ActionStatus? OldStatus { get; set; }
    public ActionStatus NewStatus { get; set; }

    public string SupportingText { get; set; }

    public virtual ActionPlan ActionPlan { get; set; }

}
