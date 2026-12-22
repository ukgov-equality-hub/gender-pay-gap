using GenderPayGap.Core;
using GenderPayGap.Core.Helpers;
using GenderPayGap.Database;
using GovUkDesignSystemDotNet;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace GenderPayGap.WebUI.Models.ActionPlans;

public abstract class CustomActionPageViewModel
{
    [BindNever /* Output Only - only used for sending data from the Controller to the View */]
    public Organisation Organisation { get; set; }

    [BindNever /* Output Only - only used for sending data from the Controller to the View */]
    public int ReportingYear { get; set; }

    [BindNever /* Output Only - only used for sending data from the Controller to the View */]
    public ActionTag ActionTag { get; set; }

    // Null when the user is creating a new custom action
    [BindNever /* Output Only - only used for sending data from the Controller to the View */]
    public CustomAction CustomAction { get; set; }

    // True when the user came from the "Review your custom action" page, so should be sent back there afterwards
    [BindNever /* Output Only - only used for sending data from the Controller to the View */]
    public bool ReturnToReview { get; set; }

    // ValidateNever: computed from ActionTag, which is only set after model binding and validation
    [ValidateNever]
    public string ActionsTo => ActionTag switch
    {
        ActionTag.GenderPayGap => "address your gender pay gap",
        ActionTag.Menopause => "support employees experiencing menopause",
        _ => throw new ArgumentOutOfRangeException()
    };
}

public class CustomActionIntroViewModel : CustomActionPageViewModel
{
}

public class CustomActionTitleAndStatusViewModel : CustomActionPageViewModel
{
    public const int TitleMaxLength = 65;

    // Title and status are required (unlike the fields on the later pages), so every saved custom action has a name and status
    [GovUkValidateRequired(ErrorMessageIfMissing = "Enter a title for this action")]
    [GovUkValidateCharacterCount(Limit = TitleMaxLength, Units = CharacterCountMaxLengthUnit.Characters, NameAtStartOfSentence = "Title", NameWithinSentence = "title")]
    public string Title { get; set; }

    [GovUkValidateRequired(ErrorMessageIfMissing = "Choose a status for this action")]
    public ActionStatus? Status { get; set; }
}

public class CustomActionDescriptionViewModel : CustomActionPageViewModel
{
    public const int MaxWords = 100;

    [GovUkValidateCharacterCount(Limit = MaxWords, Units = CharacterCountMaxLengthUnit.Words, NameAtStartOfSentence = "Description", NameWithinSentence = "description")]
    public string Description { get; set; }

    [GovUkValidateCharacterCount(Limit = MaxWords, Units = CharacterCountMaxLengthUnit.Words, NameAtStartOfSentence = "Supporting text", NameWithinSentence = "supporting text")]
    public string SupportingText { get; set; }
}

public class CustomActionEvidenceViewModel : CustomActionPageViewModel
{
    public const int EvidenceTypeOtherMaxLength = 100;
    public const int LinkToEvidenceMaxLength = 500;
    public const int DescriptionOfResourceMaxLength = 300;

    // Null when the user is adding a new piece of evidence
    [BindNever /* Output Only - only used for sending data from the Controller to the View */]
    public CustomActionEvidence Evidence { get; set; }

    [BindNever /* Output Only - only used for sending data from the Controller to the View */]
    public int EvidenceNumber { get; set; }

    public List<CustomActionEvidenceType> EvidenceTypes { get; set; } = [];

    [GovUkValidateCharacterCount(Limit = EvidenceTypeOtherMaxLength, Units = CharacterCountMaxLengthUnit.Characters, NameAtStartOfSentence = "Other type of evidence", NameWithinSentence = "other type of evidence")]
    public string EvidenceTypeOther { get; set; }

    [GovUkValidateCharacterCount(Limit = LinkToEvidenceMaxLength, Units = CharacterCountMaxLengthUnit.Characters, NameAtStartOfSentence = "Link to evidence", NameWithinSentence = "link to evidence")]
    public string LinkToEvidence { get; set; }

    [GovUkValidateCharacterCount(Limit = DescriptionOfResourceMaxLength, Units = CharacterCountMaxLengthUnit.Characters, NameAtStartOfSentence = "Description of the resource", NameWithinSentence = "description of the resource")]
    public string DescriptionOfResource { get; set; }

    [ValidateNever]
    public bool IsEmpty => EvidenceTypes.Count == 0 &&
                           string.IsNullOrWhiteSpace(EvidenceTypeOther) &&
                           string.IsNullOrWhiteSpace(LinkToEvidence) &&
                           string.IsNullOrWhiteSpace(DescriptionOfResource);
}

public class CustomActionReviewViewModel : CustomActionPageViewModel
{
    [ValidateNever]
    public List<CustomActionEvidence> Evidences => CustomAction.CustomActionEvidences
        .OrderBy(e => e.CustomActionEvidenceId)
        .ToList();
}

public class CustomActionRemoveEvidenceViewModel : CustomActionPageViewModel
{
    [BindNever /* Output Only - only used for sending data from the Controller to the View */]
    public CustomActionEvidence Evidence { get; set; }

    [BindNever /* Output Only - only used for sending data from the Controller to the View */]
    public int EvidenceNumber { get; set; }
}

public class CustomActionDeleteViewModel : CustomActionPageViewModel
{
}
