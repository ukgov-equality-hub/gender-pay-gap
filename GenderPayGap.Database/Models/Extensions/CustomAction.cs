namespace GenderPayGap.Database;

public partial class CustomAction
{
    public bool IsComplete => !string.IsNullOrWhiteSpace(Title) &&
                              !string.IsNullOrWhiteSpace(Description) &&
                              !string.IsNullOrWhiteSpace(SupportingText) &&
                              CustomActionEvidences.Count > 0 &&
                              CustomActionEvidences.All(customActionEvidence => customActionEvidence.IsComplete);
}
