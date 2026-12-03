using GenderPayGap.Core;
using GenderPayGap.Core.Helpers;
using Newtonsoft.Json;

namespace GenderPayGap.Database;

[JsonObject(MemberSerialization.OptIn)]
public partial class CustomAction
{
    public CustomAction()
    {
        CustomActionEvidences = new HashSet<CustomActionEvidence>();
    }
    
    [JsonProperty]
    public long CustomActionId { get; set; }
    [JsonProperty]
    public long ActionPlanId { get; set; }

    [JsonProperty]
    public ActionStatus? OldStatus { get; set; }
    [JsonProperty]
    public ActionStatus NewStatus { get; set; }

    [JsonProperty]
    public ActionTag Tag { get; set; }
    [JsonProperty]
    public string Title { get; set; }
    [JsonProperty]
    public string Description { get; set; }
    [JsonProperty]
    public string SupportingText { get; set; }

    public virtual ActionPlan ActionPlan { get; set; }

    public virtual ICollection<CustomActionEvidence> CustomActionEvidences { get; set; }
}
