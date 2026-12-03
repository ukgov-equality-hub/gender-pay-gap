using GenderPayGap.Core;
using Newtonsoft.Json;

namespace GenderPayGap.Database;

[JsonObject(MemberSerialization.OptIn)]
public partial class CustomActionEvidence
{
    [JsonProperty]
    public long CustomActionEvidenceId { get; set; }
    [JsonProperty]
    public long CustomActionId { get; set; }

    [JsonProperty]
    public CustomActionEvidenceType EvidenceType { get; set; }
    [JsonProperty]
    public string EvidenceTypeOther { get; set; }

    [JsonProperty]
    public string LinkToEvidence { get; set; }
    [JsonProperty]
    public string DescriptionOfResource { get; set; }

    public virtual CustomAction CustomAction { get; set; }

}
