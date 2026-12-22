using GenderPayGap.Core;

namespace GenderPayGap.Database;

public partial class CustomActionEvidence
{
    public long CustomActionEvidenceId { get; set; }
    public long CustomActionId { get; set; }

    public CustomActionEvidenceType EvidenceType { get; set; }
    public string EvidenceTypeOther { get; set; }

    public string LinkToEvidence { get; set; }
    public string DescriptionOfResource { get; set; }

    public virtual CustomAction CustomAction { get; set; }

}
