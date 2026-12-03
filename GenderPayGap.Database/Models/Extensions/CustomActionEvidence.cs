using GenderPayGap.Core;

namespace GenderPayGap.Database;

public partial class CustomActionEvidence
{
    public bool IsComplete => (EvidenceType != CustomActionEvidenceType.Other || !string.IsNullOrWhiteSpace(EvidenceTypeOther)) &&
                              !string.IsNullOrWhiteSpace(LinkToEvidence) &&
                              !string.IsNullOrWhiteSpace(DescriptionOfResource);
}
