using System.Reflection;
using GenderPayGap.Core;
using GenderPayGap.Core.Helpers;
using GenderPayGap.Core.Interfaces;
using GenderPayGap.Database;
using GenderPayGap.WebUI.Controllers.ActionPlans;
using Moq;

namespace GenderPayGap.WebUI.Tests.Controllers;

[TestFixture]
public class ActionPlanControllerTests
{
    [Test]
    public void CreatingDraftFromSubmittedPlanClonesCustomActionsAndEvidence()
    {
        var evidence = new CustomActionEvidence
        {
            CustomActionEvidenceId = 42,
            EvidenceType = (CustomActionEvidenceType) 1,
            EvidenceTypeOther = "Other evidence",
            LinkToEvidence = "https://example.com",
            DescriptionOfResource = "Resource"
        };
        var customAction = new CustomAction
        {
            CustomActionId = 21,
            OldStatus = (ActionStatus) 1,
            NewStatus = (ActionStatus) 2,
            Tag = (ActionTag) 1,
            Title = "Title",
            Description = "Description",
            SupportingText = "Supporting text",
            CustomActionEvidences = new List<CustomActionEvidence> {evidence}
        };
        var submitted = new ActionPlan
        {
            ReportingYear = 2026,
            Status = ActionPlanStatus.Submitted,
            CustomActions = new List<CustomAction> {customAction}
        };
        var organisation = new Organisation {ActionPlans = new List<ActionPlan> {submitted}};
        var repository = new Mock<IDataRepository>();
        var controller = new ActionPlanController(repository.Object);
        var method = typeof(ActionPlanController).GetMethod("GetOrCreateDraftActionPlan", BindingFlags.Instance | BindingFlags.NonPublic);

        var draft = (ActionPlan) method.Invoke(controller, new object[] {organisation, 2026, ActionPlanType.Original});

        var clonedAction = draft.CustomActions.Single();
        var clonedEvidence = clonedAction.CustomActionEvidences.Single();
        Assert.That(clonedAction, Is.Not.SameAs(customAction));
        Assert.That(clonedAction.CustomActionId, Is.EqualTo(0));
        Assert.That(clonedAction.ActionPlan, Is.SameAs(draft));
        Assert.That(clonedAction.OldStatus, Is.EqualTo(customAction.OldStatus));
        Assert.That(clonedAction.NewStatus, Is.EqualTo(customAction.NewStatus));
        Assert.That(clonedAction.Tag, Is.EqualTo(customAction.Tag));
        Assert.That(clonedAction.Title, Is.EqualTo(customAction.Title));
        Assert.That(clonedAction.Description, Is.EqualTo(customAction.Description));
        Assert.That(clonedAction.SupportingText, Is.EqualTo(customAction.SupportingText));
        Assert.That(clonedEvidence, Is.Not.SameAs(evidence));
        Assert.That(clonedEvidence.CustomActionEvidenceId, Is.EqualTo(0));
        Assert.That(clonedEvidence.CustomAction, Is.SameAs(clonedAction));
        Assert.That(clonedEvidence.EvidenceType, Is.EqualTo(evidence.EvidenceType));
        Assert.That(clonedEvidence.EvidenceTypeOther, Is.EqualTo(evidence.EvidenceTypeOther));
        Assert.That(clonedEvidence.LinkToEvidence, Is.EqualTo(evidence.LinkToEvidence));
        Assert.That(clonedEvidence.DescriptionOfResource, Is.EqualTo(evidence.DescriptionOfResource));
        repository.Verify(r => r.Insert(clonedAction), Times.Once);
        repository.Verify(r => r.Insert(clonedEvidence), Times.Once);
    }
}