using System.ComponentModel.DataAnnotations;
using System.Reflection;
using GenderPayGap.Core;
using GenderPayGap.Core.Helpers;
using GenderPayGap.Core.Interfaces;
using GenderPayGap.Database;
using GenderPayGap.WebUI.Controllers.ActionPlans;
using GenderPayGap.WebUI.Models.ActionPlans;
using Moq;

namespace GenderPayGap.WebUI.Tests.Controllers;

[TestFixture]
public class CustomActionTests
{
    private static (Organisation organisation, CustomAction customAction, CustomActionEvidence evidence) CreateSubmittedPlanWithCustomAction()
    {
        var evidence = new CustomActionEvidence
        {
            CustomActionEvidenceId = 42,
            EvidenceType = CustomActionEvidenceType.LiteratureReview | CustomActionEvidenceType.PeerReviewedResearch,
            LinkToEvidence = "https://example.com",
            DescriptionOfResource = "Resource"
        };
        var customAction = new CustomAction
        {
            CustomActionId = 21,
            NewStatus = ActionStatus.NewOrInProgress,
            Tag = ActionTag.GenderPayGap,
            Title = "Title",
            CustomActionEvidences = new List<CustomActionEvidence> {evidence}
        };
        evidence.CustomAction = customAction;
        var submitted = new ActionPlan
        {
            ReportingYear = 2026,
            Status = ActionPlanStatus.Submitted,
            CustomActions = new List<CustomAction> {customAction}
        };
        var organisation = new Organisation {ActionPlans = new List<ActionPlan> {submitted}};
        submitted.Organisation = organisation;
        return (organisation, customAction, evidence);
    }

    private static T InvokePrivate<T>(ActionPlanController controller, string methodName, params object[] args)
    {
        MethodInfo method = typeof(ActionPlanController).GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
        return (T) method.Invoke(controller, args);
    }

    [Test]
    public void EditingCustomActionInSubmittedPlanReturnsItsCopyInTheNewDraft()
    {
        (Organisation organisation, CustomAction submittedCustomAction, _) = CreateSubmittedPlanWithCustomAction();
        var controller = new ActionPlanController(new Mock<IDataRepository>().Object);

        var draftCustomAction = InvokePrivate<CustomAction>(controller, "GetOrCreateDraftCustomAction", organisation, 2026, submittedCustomAction);

        Assert.That(draftCustomAction, Is.Not.SameAs(submittedCustomAction));
        Assert.That(draftCustomAction.ActionPlan.Status, Is.EqualTo(ActionPlanStatus.Draft));
        Assert.That(draftCustomAction.Title, Is.EqualTo(submittedCustomAction.Title));
    }

    [Test]
    public void EditingEvidenceInSubmittedPlanReturnsItsCopyInTheNewDraft()
    {
        (Organisation organisation, _, CustomActionEvidence submittedEvidence) = CreateSubmittedPlanWithCustomAction();
        var controller = new ActionPlanController(new Mock<IDataRepository>().Object);

        var draftEvidence = InvokePrivate<CustomActionEvidence>(controller, "GetOrCreateDraftCustomActionEvidence", organisation, 2026, submittedEvidence);

        Assert.That(draftEvidence, Is.Not.SameAs(submittedEvidence));
        Assert.That(draftEvidence.CustomAction.ActionPlan.Status, Is.EqualTo(ActionPlanStatus.Draft));
        Assert.That(draftEvidence.EvidenceType, Is.EqualTo(submittedEvidence.EvidenceType));
    }

    [Test]
    public void EditingCustomActionInDraftPlanReturnsTheSameCustomAction()
    {
        (Organisation organisation, CustomAction customAction, _) = CreateSubmittedPlanWithCustomAction();
        customAction.ActionPlan = organisation.ActionPlans.Single();
        customAction.ActionPlan.Status = ActionPlanStatus.Draft;
        var controller = new ActionPlanController(new Mock<IDataRepository>().Object);

        var draftCustomAction = InvokePrivate<CustomAction>(controller, "GetOrCreateDraftCustomAction", organisation, 2026, customAction);

        Assert.That(draftCustomAction, Is.SameAs(customAction));
    }

    [Test]
    public void EvidenceTypeFlagsRoundTripThroughList()
    {
        var types = new List<CustomActionEvidenceType> {CustomActionEvidenceType.EvaluationReport, CustomActionEvidenceType.InternalEvidence};

        CustomActionEvidenceType flags = types.ToFlags();

        Assert.That(flags, Is.EqualTo(CustomActionEvidenceType.EvaluationReport | CustomActionEvidenceType.InternalEvidence));
        Assert.That(flags.ToList(), Is.EqualTo(types));
        Assert.That(new List<CustomActionEvidenceType>().ToFlags(), Is.EqualTo(CustomActionEvidenceType.None));
    }

    [TestCase(CustomActionEvidenceType.None, null, false)]
    [TestCase(CustomActionEvidenceType.LiteratureReview, null, true)]
    [TestCase(CustomActionEvidenceType.Other, null, false)]
    [TestCase(CustomActionEvidenceType.Other, "Survey", true)]
    public void EvidenceIsCompleteOnlyWithAValidType(CustomActionEvidenceType type, string other, bool expectedComplete)
    {
        var evidence = new CustomActionEvidence
        {
            EvidenceType = type,
            EvidenceTypeOther = other,
            LinkToEvidence = "https://example.com",
            DescriptionOfResource = "Resource"
        };

        Assert.That(evidence.IsComplete, Is.EqualTo(expectedComplete));
    }

    [TestCase(65, true)]
    [TestCase(66, false)]
    public void TitleIsLimitedTo65Characters(int length, bool expectedValid)
    {
        var model = new CustomActionTitleAndStatusViewModel {Title = new string('a', length)};

        bool valid = Validator.TryValidateProperty(model.Title,
            new ValidationContext(model) {MemberName = nameof(model.Title)}, new List<ValidationResult>());

        Assert.That(valid, Is.EqualTo(expectedValid));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void TitleIsRequired(string title)
    {
        var model = new CustomActionTitleAndStatusViewModel {Title = title};

        bool valid = Validator.TryValidateProperty(model.Title,
            new ValidationContext(model) {MemberName = nameof(model.Title)}, new List<ValidationResult>());

        Assert.That(valid, Is.False);
    }
}
