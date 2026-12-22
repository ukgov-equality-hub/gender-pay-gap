using GenderPayGap.Core;
using GenderPayGap.Extensions;

namespace GenderPayGap.Database;

public partial class ActionPlan
{
    public ActionPlan()
    {
        ActionsInActionPlans = new HashSet<ActionInActionPlan>();
        CustomActions = new HashSet<CustomAction>();
    }

    public long ActionPlanId { get; set; }
    public long OrganisationId { get; set; }
    public int ReportingYear { get; set; }

    public DateTime DraftCreatedDate { get; set; } = VirtualDateTime.Now;
    public DateTime? SubmittedDate { get; set; }
    public DateTime? DeletedDate { get; set; }

    public ActionPlanStatus Status { get; set; }
    public ActionPlanType ActionPlanType { get; set; }

    public string SupportingNarrative { get; set; }
    public string LinkToReport { get; set; }

    public string ResponsiblePersonFirstName { get; set; }
    public string ResponsiblePersonLastName { get; set; }
    public string ResponsiblePersonJobTitle { get; set; }

    public virtual Organisation Organisation { get; set; }

    public virtual ICollection<ActionInActionPlan> ActionsInActionPlans { get; set; }

    public virtual ICollection<CustomAction> CustomActions { get; set; }
}
