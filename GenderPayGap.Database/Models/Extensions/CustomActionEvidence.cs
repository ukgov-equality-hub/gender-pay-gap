using GenderPayGap.Core;

namespace GenderPayGap.Database;

public partial class CustomActionEvidence
{
    public bool IsEvidenceTypeComplete => EvidenceType != CustomActionEvidenceType.None &&
                                          (!EvidenceType.HasFlag(CustomActionEvidenceType.Other) || !string.IsNullOrWhiteSpace(EvidenceTypeOther));

    public bool IsComplete => IsEvidenceTypeComplete &&
                              !string.IsNullOrWhiteSpace(LinkToEvidence) &&
                              !string.IsNullOrWhiteSpace(DescriptionOfResource);
}
