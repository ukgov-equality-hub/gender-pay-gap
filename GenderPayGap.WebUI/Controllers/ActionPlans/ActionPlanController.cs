using GenderPayGap.Core;
using GenderPayGap.Core.Helpers;
using GenderPayGap.Core.Interfaces;
using GenderPayGap.Database;
using GenderPayGap.Database.Models;
using GenderPayGap.WebUI.ErrorHandling;
using GenderPayGap.WebUI.Helpers;
using GenderPayGap.WebUI.Models.ActionPlans;
using GenderPayGap.WebUI.Models.CheckReportingYear;
using GenderPayGap.WebUI.Models.ManageOrganisations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GenderPayGap.WebUI.Controllers.ActionPlans;

[Authorize(Roles = LoginRoles.GpgEmployer)]
[Route("account/organisations")]
public class ActionPlanController: Controller
{
    private readonly IDataRepository dataRepository;
    
    public ActionPlanController(IDataRepository dataRepository)
    {
        this.dataRepository = dataRepository;
    }

    // Employers who report just after the deadline sometimes click on the new reporting year by mistake.
    // This interruption page checks that they meant to create an action plan for this year, not the previous year.
    [HttpGet("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/check-reporting-year")]
    public IActionResult CheckReportingYearForActionPlanGet(string encryptedOrganisationId, int reportingYear)
    {
        long organisationId = ControllerHelper.DecryptOrganisationIdOrThrow404(encryptedOrganisationId);
        User user = ControllerHelper.GetGpgUserFromAspNetUser(User, dataRepository);
        ControllerHelper.ThrowIfUserAccountRetiredOrEmailNotVerified(user);
        ControllerHelper.ThrowIfUserDoesNotHavePermissionsForGivenOrganisation(User, dataRepository, organisationId);
        ControllerHelper.ThrowIfReportingYearIsOutsideOfRange(reportingYear, organisationId, dataRepository);

        Organisation organisation = dataRepository.Get<Organisation>(organisationId);
        List<DraftReturn> allDraftReturns =
            dataRepository.GetAll<DraftReturn>()
                .Where(d => d.OrganisationId == organisationId)
                .ToList();
        var manageOrganisationViewModel = new ManageOrganisationViewModel(organisation, user, allDraftReturns);

        if (!manageOrganisationViewModel.ShouldCheckReportingYearBeforeCreatingActionPlan(reportingYear))
        {
            return RedirectToAction("ActionPlanIntroGet", new {encryptedOrganisationId, reportingYear});
        }

        int previousReportingYear = reportingYear - 1;

        // If the employer has to confirm their sector and headcount for the previous year before reporting,
        // send them there first (the same as the Manage Organisation page does)
        string reportForPreviousYearUrl = manageOrganisationViewModel.ForceUpdateBusinessInfo(previousReportingYear)
            ? Url.Action("ConfirmSectorForYearGet", "Scope", new {encryptedOrganisationId, reportingYear = previousReportingYear})
            : Url.Action("ActionPlanIntroGet", new {encryptedOrganisationId, reportingYear = previousReportingYear});

        var viewModel = new CheckReportingYearViewModel
        {
            Organisation = organisation,
            ReportingYear = reportingYear,
            ReportForPreviousYearUrl = reportForPreviousYearUrl,
            ContinueWithThisYearUrl = Url.Action("ActionPlanIntroGet", new {encryptedOrganisationId, reportingYear})
        };

        return View("CheckReportingYearForActionPlan", viewModel);
    }

    [HttpGet("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/intro")]
    public IActionResult ActionPlanIntroGet(string encryptedOrganisationId, int reportingYear)
    {
        long organisationId = ControllerHelper.DecryptOrganisationIdOrThrow404(encryptedOrganisationId);
        ControllerHelper.ThrowIfUserAccountRetiredOrEmailNotVerified(User, dataRepository);
        ControllerHelper.ThrowIfUserDoesNotHavePermissionsForGivenOrganisation(User, dataRepository, organisationId);
        ControllerHelper.ThrowIfReportingYearIsOutsideOfRange(reportingYear, organisationId, dataRepository);
        
        Organisation organisation = dataRepository.Get<Organisation>(organisationId);
        
        ActionPlanIntroViewModel viewModel = new ActionPlanIntroViewModel
        {
            Organisation = organisation,
            ReportingYear = reportingYear
        };
        
        return View("ActionPlanIntro", viewModel);
    }

    [HttpGet("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/task-list")]
    public IActionResult ActionPlanTaskListGet(string encryptedOrganisationId, int reportingYear)
    {
        long organisationId = ControllerHelper.DecryptOrganisationIdOrThrow404(encryptedOrganisationId);
        ControllerHelper.ThrowIfUserAccountRetiredOrEmailNotVerified(User, dataRepository);
        ControllerHelper.ThrowIfUserDoesNotHavePermissionsForGivenOrganisation(User, dataRepository, organisationId);
        ControllerHelper.ThrowIfReportingYearIsOutsideOfRange(reportingYear, organisationId, dataRepository);
        
        Organisation organisation = dataRepository.Get<Organisation>(organisationId);
        ActionPlan actionPlan = organisation.GetLatestSubmittedOrDraftActionPlan(reportingYear);
        
        ActionPlanTaskListViewModel viewModel = new ActionPlanTaskListViewModel
        {
            Organisation = organisation,
            ReportingYear = reportingYear,
            ActionPlan = actionPlan
        };
        
        return View("ActionPlanTaskList", viewModel);
    }

    [HttpGet("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/select-actions-gender-pay-gap")]
    public IActionResult ActionPlanSelectActionsGenderPayGapGet(string encryptedOrganisationId, int reportingYear)
    {
        return ActionPlanSelectActions(encryptedOrganisationId, reportingYear, ActionTag.GenderPayGap);
    }

    [HttpGet("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/select-actions-menopause")]
    public IActionResult ActionPlanSelectActionsMenopauseGet(string encryptedOrganisationId, int reportingYear)
    {
        return ActionPlanSelectActions(encryptedOrganisationId, reportingYear, ActionTag.Menopause);
    }

    private IActionResult ActionPlanSelectActions(string encryptedOrganisationId, int reportingYear, ActionTag actionTag)
    {
        long organisationId = ControllerHelper.DecryptOrganisationIdOrThrow404(encryptedOrganisationId);
        ControllerHelper.ThrowIfUserAccountRetiredOrEmailNotVerified(User, dataRepository);
        ControllerHelper.ThrowIfUserDoesNotHavePermissionsForGivenOrganisation(User, dataRepository, organisationId);
        ControllerHelper.ThrowIfReportingYearIsOutsideOfRange(reportingYear, organisationId, dataRepository);
        
        Organisation organisation = dataRepository.Get<Organisation>(organisationId);
        ActionPlan actionPlan = organisation.GetLatestSubmittedOrDraftActionPlan(reportingYear);
        
        ActionPlanListViewModel viewModel = new ActionPlanListViewModel
        {
            Organisation = organisation,
            ReportingYear = reportingYear,
            ActionPlan = actionPlan,
            ActionTag = actionTag
        };
        
        return View("ActionPlanList", viewModel);
    }

    [HttpGet("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/select-actions-gender-pay-gap/{whichAction}")]
    public IActionResult ActionPlanGenderPayGapActionGet(string encryptedOrganisationId, int reportingYear, Actions whichAction)
    {
        return ActionPlanActionGet(encryptedOrganisationId, reportingYear, whichAction, ActionTag.GenderPayGap);
    }
    
    [HttpGet("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/select-actions-menopause/{whichAction}")]
    public IActionResult ActionPlanMenopauseActionGet(string encryptedOrganisationId, int reportingYear, Actions whichAction)
    {
        return ActionPlanActionGet(encryptedOrganisationId, reportingYear, whichAction, ActionTag.Menopause);
    }
    
    private IActionResult ActionPlanActionGet(string encryptedOrganisationId, int reportingYear, Actions whichAction, ActionTag actionTag)
    {
        long organisationId = ControllerHelper.DecryptOrganisationIdOrThrow404(encryptedOrganisationId);
        ControllerHelper.ThrowIfUserAccountRetiredOrEmailNotVerified(User, dataRepository);
        ControllerHelper.ThrowIfUserDoesNotHavePermissionsForGivenOrganisation(User, dataRepository, organisationId);
        ControllerHelper.ThrowIfReportingYearIsOutsideOfRange(reportingYear, organisationId, dataRepository);
        
        Organisation organisation = dataRepository.Get<Organisation>(organisationId);
        ActionPlan actionPlan = organisation.GetLatestSubmittedOrDraftActionPlan(reportingYear);
        ActionInActionPlan actionInActionPlan = actionPlan?.ActionsInActionPlans.FirstOrDefault(a => a.Action == whichAction);
        
        ActionPlanEditActionViewModel viewModel = new()
        {
            Organisation = organisation,
            ReportingYear = reportingYear,
            Action = whichAction,
            Status = actionInActionPlan?.NewStatus,
            SupportingText = actionInActionPlan?.SupportingText,
            ActionTag = actionTag
        };
        
        return View("ActionPlanAction", viewModel);
    }
    
    [ValidateAntiForgeryToken]
    [HttpPost("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/select-actions-gender-pay-gap/{whichAction}")]
    public IActionResult ActionPlanGenderPayGapActionPost(string encryptedOrganisationId, int reportingYear, Actions whichAction, ActionPlanEditActionViewModel viewModel)
    {
        return ActionPlanActionPost(encryptedOrganisationId, reportingYear, whichAction, viewModel, ActionTag.GenderPayGap);
    }
    
    [ValidateAntiForgeryToken]
    [HttpPost("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/select-actions-menopause/{whichAction}")]
    public IActionResult ActionPlanMenopauseActionPost(string encryptedOrganisationId, int reportingYear, Actions whichAction, ActionPlanEditActionViewModel viewModel)
    {
        return ActionPlanActionPost(encryptedOrganisationId, reportingYear, whichAction, viewModel, ActionTag.Menopause);
    }
    
    private IActionResult ActionPlanActionPost(string encryptedOrganisationId, int reportingYear, Actions whichAction, ActionPlanEditActionViewModel viewModel, ActionTag actionTag)
    {
        long organisationId = ControllerHelper.DecryptOrganisationIdOrThrow404(encryptedOrganisationId);
        ControllerHelper.ThrowIfUserAccountRetiredOrEmailNotVerified(User, dataRepository);
        ControllerHelper.ThrowIfUserDoesNotHavePermissionsForGivenOrganisation(User, dataRepository, organisationId);
        ControllerHelper.ThrowIfReportingYearIsOutsideOfRange(reportingYear, organisationId, dataRepository);
        
        Organisation organisation = dataRepository.Get<Organisation>(organisationId);

        if (!ModelState.IsValid)
        {
            viewModel.Organisation = organisation;
            viewModel.ReportingYear = reportingYear;
            viewModel.Action = whichAction;
            viewModel.ActionTag = actionTag;
            return View("ActionPlanAction", viewModel);
        }
        
        ActionPlan submittedOrDraftActionPlan = organisation.GetLatestSubmittedOrDraftActionPlan(reportingYear);
        ActionInActionPlan actionInSubmittedOrDraftActionPlan = submittedOrDraftActionPlan?.ActionsInActionPlans.FirstOrDefault(a => a.Action == whichAction);
        
        if (UserHasMadeChangesToActionInActionPlan(actionInSubmittedOrDraftActionPlan, viewModel))
        {
            ActionPlan draftActionPlan = GetOrCreateDraftActionPlan(organisation, reportingYear, ActionPlanType.Original);
            ActionInActionPlan actionInDraftActionPlan = draftActionPlan?.ActionsInActionPlans.FirstOrDefault(a => a.Action == whichAction);
            
            switch (viewModel.Status)
            {
                case ActionStatus.DoNotAddToPlan:
                case null:
                    // Status is empty or DoNotAddToPlan
                    if (actionInDraftActionPlan != null)
                    {
                        dataRepository.Delete(actionInDraftActionPlan);
                    }
                    break;

                case ActionStatus.NewOrInProgress:
                case ActionStatus.Embedded:
                    if (actionInDraftActionPlan == null)
                    {
                        actionInDraftActionPlan = new ActionInActionPlan
                        {
                            ActionPlan = draftActionPlan,
                            Action = whichAction,
                            NewStatus = viewModel.Status.Value,
                            SupportingText = viewModel.SupportingText,
                        };
                        dataRepository.Insert(actionInDraftActionPlan);
                    }
                    else
                    {
                        actionInDraftActionPlan.NewStatus = viewModel.Status.Value;
                        actionInDraftActionPlan.SupportingText = viewModel.SupportingText;
                    }
                    break;

                default:
                    throw new ArgumentOutOfRangeException();
            }
            dataRepository.SaveChanges();
        }
        
        RedirectToActionResult redirectTarget = actionTag == ActionTag.GenderPayGap
            ? RedirectToAction("ActionPlanSelectActionsGenderPayGapGet", new {encryptedOrganisationId, reportingYear = reportingYear})
            : RedirectToAction("ActionPlanSelectActionsMenopauseGet", new {encryptedOrganisationId, reportingYear = reportingYear});
        
        return redirectTarget; 
    }
    
    private bool UserHasMadeChangesToActionInActionPlan(ActionInActionPlan actionInActionPlan, ActionPlanEditActionViewModel viewModel)
    {
        return actionInActionPlan?.NewStatus != viewModel.Status ||
               actionInActionPlan?.SupportingText != viewModel.SupportingText;
    }

    #region Custom actions

    [HttpGet("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/custom-action/intro")]
    public IActionResult CustomActionIntroGet(string encryptedOrganisationId, int reportingYear, [FromQuery] ActionTag? actionTag)
    {
        Organisation organisation = CheckUserCanEditActionPlanAndGetOrganisation(encryptedOrganisationId, reportingYear);

        if (actionTag == null)
        {
            throw new PageNotFoundException();
        }

        var viewModel = new CustomActionIntroViewModel
        {
            Organisation = organisation,
            ReportingYear = reportingYear,
            ActionTag = actionTag.Value,
        };

        return View("CustomActionIntro", viewModel);
    }

    // Step 1 - Title and status

    [HttpGet("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/custom-action/new/title-and-status")]
    public IActionResult CustomActionNewTitleAndStatusGet(string encryptedOrganisationId, int reportingYear, [FromQuery] ActionTag? actionTag)
    {
        Organisation organisation = CheckUserCanEditActionPlanAndGetOrganisation(encryptedOrganisationId, reportingYear);

        if (actionTag == null)
        {
            throw new PageNotFoundException();
        }

        var viewModel = new CustomActionTitleAndStatusViewModel();
        PopulateCustomActionPageViewModel(viewModel, organisation, reportingYear, actionTag.Value, null, false);

        return View("CustomActionTitleAndStatus", viewModel);
    }

    [HttpGet("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/custom-action/{customActionId:long}/title-and-status")]
    public IActionResult CustomActionTitleAndStatusGet(string encryptedOrganisationId, int reportingYear, long customActionId, [FromQuery] bool returnToReview = false)
    {
        Organisation organisation = CheckUserCanEditActionPlanAndGetOrganisation(encryptedOrganisationId, reportingYear);
        CustomAction customAction = GetCustomActionOrThrow404(organisation, reportingYear, customActionId);

        var viewModel = new CustomActionTitleAndStatusViewModel
        {
            Title = customAction.Title,
            Status = customAction.NewStatus,
        };
        PopulateCustomActionPageViewModel(viewModel, organisation, reportingYear, customAction.Tag, customAction, returnToReview);

        return View("CustomActionTitleAndStatus", viewModel);
    }

    [ValidateAntiForgeryToken]
    [HttpPost("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/custom-action/new/title-and-status")]
    public IActionResult CustomActionNewTitleAndStatusPost(string encryptedOrganisationId, int reportingYear, [FromQuery] ActionTag? actionTag, CustomActionTitleAndStatusViewModel viewModel)
    {
        Organisation organisation = CheckUserCanEditActionPlanAndGetOrganisation(encryptedOrganisationId, reportingYear);

        if (actionTag == null)
        {
            throw new PageNotFoundException();
        }

        ValidateCustomActionStatus(viewModel);
        if (!ModelState.IsValid)
        {
            PopulateCustomActionPageViewModel(viewModel, organisation, reportingYear, actionTag.Value, null, false);
            return View("CustomActionTitleAndStatus", viewModel);
        }

        ActionPlan draftActionPlan = GetOrCreateDraftActionPlan(organisation, reportingYear, ActionPlanType.Original);
        CustomAction customAction = new CustomAction
        {
            ActionPlan = draftActionPlan,
            Tag = actionTag.Value,
            Title = viewModel.Title,
            NewStatus = viewModel.Status.Value,
        };
        draftActionPlan.CustomActions.Add(customAction);
        dataRepository.Insert(customAction);
        dataRepository.SaveChanges();

        return RedirectToAction("CustomActionDescriptionGet", new {encryptedOrganisationId, reportingYear, customActionId = customAction.CustomActionId});
    }

    [ValidateAntiForgeryToken]
    [HttpPost("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/custom-action/{customActionId:long}/title-and-status")]
    public IActionResult CustomActionTitleAndStatusPost(string encryptedOrganisationId, int reportingYear, long customActionId, CustomActionTitleAndStatusViewModel viewModel, [FromQuery] bool returnToReview = false)
    {
        Organisation organisation = CheckUserCanEditActionPlanAndGetOrganisation(encryptedOrganisationId, reportingYear);
        CustomAction customAction = GetCustomActionOrThrow404(organisation, reportingYear, customActionId);

        ValidateCustomActionStatus(viewModel);
        if (!ModelState.IsValid)
        {
            PopulateCustomActionPageViewModel(viewModel, organisation, reportingYear, customAction.Tag, customAction, returnToReview);
            return View("CustomActionTitleAndStatus", viewModel);
        }

        CustomAction draftCustomAction = customAction;
        if (customAction.Title != viewModel.Title || customAction.NewStatus != viewModel.Status)
        {
            draftCustomAction = GetOrCreateDraftCustomAction(organisation, reportingYear, customAction);
            draftCustomAction.Title = viewModel.Title;
            draftCustomAction.NewStatus = viewModel.Status.Value;
            dataRepository.SaveChanges();
        }

        return returnToReview
            ? RedirectToAction("CustomActionReviewGet", new {encryptedOrganisationId, reportingYear, customActionId = draftCustomAction.CustomActionId})
            : RedirectToAction("CustomActionDescriptionGet", new {encryptedOrganisationId, reportingYear, customActionId = draftCustomAction.CustomActionId});
    }

    // Custom actions can't be "Do not add to plan" - to remove one, the user deletes it from the review page
    private void ValidateCustomActionStatus(CustomActionTitleAndStatusViewModel viewModel)
    {
        if (viewModel.Status == ActionStatus.DoNotAddToPlan)
        {
            ModelState.AddModelError(nameof(viewModel.Status), "Choose a status for this action");
        }
    }

    // Step 2 - Description and supporting text

    [HttpGet("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/custom-action/{customActionId:long}/description")]
    public IActionResult CustomActionDescriptionGet(string encryptedOrganisationId, int reportingYear, long customActionId, [FromQuery] bool returnToReview = false)
    {
        Organisation organisation = CheckUserCanEditActionPlanAndGetOrganisation(encryptedOrganisationId, reportingYear);
        CustomAction customAction = GetCustomActionOrThrow404(organisation, reportingYear, customActionId);

        var viewModel = new CustomActionDescriptionViewModel
        {
            Description = customAction.Description,
            SupportingText = customAction.SupportingText,
        };
        PopulateCustomActionPageViewModel(viewModel, organisation, reportingYear, customAction.Tag, customAction, returnToReview);

        return View("CustomActionDescription", viewModel);
    }

    [ValidateAntiForgeryToken]
    [HttpPost("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/custom-action/{customActionId:long}/description")]
    public IActionResult CustomActionDescriptionPost(string encryptedOrganisationId, int reportingYear, long customActionId, CustomActionDescriptionViewModel viewModel, [FromQuery] bool returnToReview = false)
    {
        Organisation organisation = CheckUserCanEditActionPlanAndGetOrganisation(encryptedOrganisationId, reportingYear);
        CustomAction customAction = GetCustomActionOrThrow404(organisation, reportingYear, customActionId);

        if (!ModelState.IsValid)
        {
            PopulateCustomActionPageViewModel(viewModel, organisation, reportingYear, customAction.Tag, customAction, returnToReview);
            return View("CustomActionDescription", viewModel);
        }

        CustomAction draftCustomAction = customAction;
        if (customAction.Description != viewModel.Description || customAction.SupportingText != viewModel.SupportingText)
        {
            draftCustomAction = GetOrCreateDraftCustomAction(organisation, reportingYear, customAction);
            draftCustomAction.Description = viewModel.Description;
            draftCustomAction.SupportingText = viewModel.SupportingText;
            dataRepository.SaveChanges();
        }

        if (returnToReview)
        {
            return RedirectToAction("CustomActionReviewGet", new {encryptedOrganisationId, reportingYear, customActionId = draftCustomAction.CustomActionId});
        }

        CustomActionEvidence firstEvidence = draftCustomAction.CustomActionEvidences.OrderBy(e => e.CustomActionEvidenceId).FirstOrDefault();
        return firstEvidence != null
            ? RedirectToAction("CustomActionEvidenceGet", new {encryptedOrganisationId, reportingYear, customActionId = draftCustomAction.CustomActionId, evidenceId = firstEvidence.CustomActionEvidenceId})
            : RedirectToAction("CustomActionNewEvidenceGet", new {encryptedOrganisationId, reportingYear, customActionId = draftCustomAction.CustomActionId});
    }

    // Step 3 - Evidence (one page per piece of evidence)

    [HttpGet("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/custom-action/{customActionId:long}/evidence/new")]
    public IActionResult CustomActionNewEvidenceGet(string encryptedOrganisationId, int reportingYear, long customActionId)
    {
        Organisation organisation = CheckUserCanEditActionPlanAndGetOrganisation(encryptedOrganisationId, reportingYear);
        CustomAction customAction = GetCustomActionOrThrow404(organisation, reportingYear, customActionId);

        var viewModel = new CustomActionEvidenceViewModel();
        PopulateCustomActionEvidenceViewModel(viewModel, organisation, reportingYear, customAction, null);

        return View("CustomActionEvidence", viewModel);
    }

    [ValidateAntiForgeryToken]
    [HttpPost("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/custom-action/{customActionId:long}/evidence/new")]
    public IActionResult CustomActionNewEvidencePost(string encryptedOrganisationId, int reportingYear, long customActionId, CustomActionEvidenceViewModel viewModel, [FromForm] string nextStep)
    {
        Organisation organisation = CheckUserCanEditActionPlanAndGetOrganisation(encryptedOrganisationId, reportingYear);
        CustomAction customAction = GetCustomActionOrThrow404(organisation, reportingYear, customActionId);

        ValidateAndTidyEvidence(viewModel);
        if (!ModelState.IsValid)
        {
            PopulateCustomActionEvidenceViewModel(viewModel, organisation, reportingYear, customAction, null);
            return View("CustomActionEvidence", viewModel);
        }

        CustomAction draftCustomAction = customAction;
        if (!viewModel.IsEmpty)
        {
            draftCustomAction = GetOrCreateDraftCustomAction(organisation, reportingYear, customAction);
            CustomActionEvidence evidence = new CustomActionEvidence
            {
                CustomAction = draftCustomAction,
            };
            CopyEvidenceViewModelToEvidence(viewModel, evidence);
            draftCustomAction.CustomActionEvidences.Add(evidence);
            dataRepository.Insert(evidence);
            dataRepository.SaveChanges();
        }

        return RedirectAfterSavingEvidence(encryptedOrganisationId, reportingYear, draftCustomAction, nextStep);
    }

    [HttpGet("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/custom-action/{customActionId:long}/evidence/{evidenceId:long}")]
    public IActionResult CustomActionEvidenceGet(string encryptedOrganisationId, int reportingYear, long customActionId, long evidenceId)
    {
        Organisation organisation = CheckUserCanEditActionPlanAndGetOrganisation(encryptedOrganisationId, reportingYear);
        CustomAction customAction = GetCustomActionOrThrow404(organisation, reportingYear, customActionId);
        CustomActionEvidence evidence = GetCustomActionEvidenceOrThrow404(customAction, evidenceId);

        var viewModel = new CustomActionEvidenceViewModel
        {
            EvidenceTypes = evidence.EvidenceType.ToList(),
            EvidenceTypeOther = evidence.EvidenceTypeOther,
            LinkToEvidence = evidence.LinkToEvidence,
            DescriptionOfResource = evidence.DescriptionOfResource,
        };
        PopulateCustomActionEvidenceViewModel(viewModel, organisation, reportingYear, customAction, evidence);

        return View("CustomActionEvidence", viewModel);
    }

    [ValidateAntiForgeryToken]
    [HttpPost("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/custom-action/{customActionId:long}/evidence/{evidenceId:long}")]
    public IActionResult CustomActionEvidencePost(string encryptedOrganisationId, int reportingYear, long customActionId, long evidenceId, CustomActionEvidenceViewModel viewModel, [FromForm] string nextStep)
    {
        Organisation organisation = CheckUserCanEditActionPlanAndGetOrganisation(encryptedOrganisationId, reportingYear);
        CustomAction customAction = GetCustomActionOrThrow404(organisation, reportingYear, customActionId);
        CustomActionEvidence evidence = GetCustomActionEvidenceOrThrow404(customAction, evidenceId);

        ValidateAndTidyEvidence(viewModel);
        if (!ModelState.IsValid)
        {
            PopulateCustomActionEvidenceViewModel(viewModel, organisation, reportingYear, customAction, evidence);
            return View("CustomActionEvidence", viewModel);
        }

        CustomAction draftCustomAction = customAction;
        if (UserHasMadeChangesToEvidence(evidence, viewModel))
        {
            CustomActionEvidence draftEvidence = GetOrCreateDraftCustomActionEvidence(organisation, reportingYear, evidence);
            CopyEvidenceViewModelToEvidence(viewModel, draftEvidence);
            dataRepository.SaveChanges();
            draftCustomAction = draftEvidence.CustomAction;
        }

        return RedirectAfterSavingEvidence(encryptedOrganisationId, reportingYear, draftCustomAction, nextStep);
    }

    private static void PopulateCustomActionEvidenceViewModel(CustomActionEvidenceViewModel viewModel, Organisation organisation, int reportingYear, CustomAction customAction, CustomActionEvidence evidence)
    {
        PopulateCustomActionPageViewModel(viewModel, organisation, reportingYear, customAction.Tag, customAction, false);
        viewModel.Evidence = evidence;

        viewModel.EvidenceNumber = evidence != null
            ? GetEvidenceNumber(customAction, evidence)
            : customAction.CustomActionEvidences.Count + 1;
    }

    // "Evidence 1", "Evidence 2" etc. - numbered in the order they were added
    private static int GetEvidenceNumber(CustomAction customAction, CustomActionEvidence evidence)
    {
        return customAction.CustomActionEvidences.OrderBy(e => e.CustomActionEvidenceId).ToList().IndexOf(evidence) + 1;
    }

    private void ValidateAndTidyEvidence(CustomActionEvidenceViewModel viewModel)
    {
        viewModel.EvidenceTypes ??= [];

        // The "Other" text box is only shown when "Other" is ticked
        if (!viewModel.EvidenceTypes.Contains(CustomActionEvidenceType.Other))
        {
            viewModel.EvidenceTypeOther = null;
            ModelState.Remove(nameof(viewModel.EvidenceTypeOther));
        }

        if (!string.IsNullOrWhiteSpace(viewModel.LinkToEvidence) &&
            !UriSanitiser.IsValidHttpOrHttpsLink(viewModel.LinkToEvidence))
        {
            ModelState.AddModelError(nameof(viewModel.LinkToEvidence), "Enter a valid web address, starting with http:// or https://");
        }
    }

    private static void CopyEvidenceViewModelToEvidence(CustomActionEvidenceViewModel viewModel, CustomActionEvidence evidence)
    {
        evidence.EvidenceType = viewModel.EvidenceTypes.ToFlags();
        evidence.EvidenceTypeOther = viewModel.EvidenceTypeOther;
        evidence.LinkToEvidence = viewModel.LinkToEvidence;
        evidence.DescriptionOfResource = viewModel.DescriptionOfResource;
    }

    private static bool UserHasMadeChangesToEvidence(CustomActionEvidence evidence, CustomActionEvidenceViewModel viewModel)
    {
        return evidence.EvidenceType != viewModel.EvidenceTypes.ToFlags() ||
               evidence.EvidenceTypeOther != viewModel.EvidenceTypeOther ||
               evidence.LinkToEvidence != viewModel.LinkToEvidence ||
               evidence.DescriptionOfResource != viewModel.DescriptionOfResource;
    }

    private IActionResult RedirectAfterSavingEvidence(string encryptedOrganisationId, int reportingYear, CustomAction customAction, string nextStep)
    {
        return nextStep == "add-another"
            ? RedirectToAction("CustomActionNewEvidenceGet", new {encryptedOrganisationId, reportingYear, customActionId = customAction.CustomActionId})
            : RedirectToAction("CustomActionReviewGet", new {encryptedOrganisationId, reportingYear, customActionId = customAction.CustomActionId});
    }

    [HttpGet("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/custom-action/{customActionId:long}/evidence/{evidenceId:long}/remove")]
    public IActionResult CustomActionRemoveEvidenceGet(string encryptedOrganisationId, int reportingYear, long customActionId, long evidenceId)
    {
        Organisation organisation = CheckUserCanEditActionPlanAndGetOrganisation(encryptedOrganisationId, reportingYear);
        CustomAction customAction = GetCustomActionOrThrow404(organisation, reportingYear, customActionId);
        CustomActionEvidence evidence = GetCustomActionEvidenceOrThrow404(customAction, evidenceId);

        var viewModel = new CustomActionRemoveEvidenceViewModel
        {
            Evidence = evidence,
            EvidenceNumber = GetEvidenceNumber(customAction, evidence),
        };
        PopulateCustomActionPageViewModel(viewModel, organisation, reportingYear, customAction.Tag, customAction, false);

        return View("CustomActionRemoveEvidence", viewModel);
    }

    [ValidateAntiForgeryToken]
    [HttpPost("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/custom-action/{customActionId:long}/evidence/{evidenceId:long}/remove")]
    public IActionResult CustomActionRemoveEvidencePost(string encryptedOrganisationId, int reportingYear, long customActionId, long evidenceId)
    {
        Organisation organisation = CheckUserCanEditActionPlanAndGetOrganisation(encryptedOrganisationId, reportingYear);
        CustomAction customAction = GetCustomActionOrThrow404(organisation, reportingYear, customActionId);
        CustomActionEvidence evidence = GetCustomActionEvidenceOrThrow404(customAction, evidenceId);

        CustomActionEvidence draftEvidence = GetOrCreateDraftCustomActionEvidence(organisation, reportingYear, evidence);
        CustomAction draftCustomAction = draftEvidence.CustomAction;
        draftCustomAction.CustomActionEvidences.Remove(draftEvidence);
        dataRepository.Delete(draftEvidence);
        dataRepository.SaveChanges();

        return RedirectToAction("CustomActionReviewGet", new {encryptedOrganisationId, reportingYear, customActionId = draftCustomAction.CustomActionId});
    }

    private static CustomActionEvidence GetCustomActionEvidenceOrThrow404(CustomAction customAction, long evidenceId)
    {
        return customAction.CustomActionEvidences.FirstOrDefault(e => e.CustomActionEvidenceId == evidenceId)
               ?? throw new PageNotFoundException();
    }

    private CustomActionEvidence GetOrCreateDraftCustomActionEvidence(Organisation organisation, int reportingYear, CustomActionEvidence evidence)
    {
        GetOrCreateDraftActionPlanWithCloneMap(organisation, reportingYear, ActionPlanType.Original, out DraftActionPlanCloneMap cloneMap);
        return cloneMap.CustomActionEvidences.GetValueOrDefault(evidence, evidence);
    }

    // Review

    [HttpGet("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/custom-action/{customActionId:long}/review")]
    public IActionResult CustomActionReviewGet(string encryptedOrganisationId, int reportingYear, long customActionId)
    {
        Organisation organisation = CheckUserCanEditActionPlanAndGetOrganisation(encryptedOrganisationId, reportingYear);
        CustomAction customAction = GetCustomActionOrThrow404(organisation, reportingYear, customActionId);

        var viewModel = new CustomActionReviewViewModel();
        PopulateCustomActionPageViewModel(viewModel, organisation, reportingYear, customAction.Tag, customAction, false);

        return View("CustomActionReview", viewModel);
    }

    // Delete

    [HttpGet("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/custom-action/{customActionId:long}/delete")]
    public IActionResult CustomActionDeleteGet(string encryptedOrganisationId, int reportingYear, long customActionId)
    {
        Organisation organisation = CheckUserCanEditActionPlanAndGetOrganisation(encryptedOrganisationId, reportingYear);
        CustomAction customAction = GetCustomActionOrThrow404(organisation, reportingYear, customActionId);

        var viewModel = new CustomActionDeleteViewModel();
        PopulateCustomActionPageViewModel(viewModel, organisation, reportingYear, customAction.Tag, customAction, false);

        return View("CustomActionDelete", viewModel);
    }

    [ValidateAntiForgeryToken]
    [HttpPost("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/custom-action/{customActionId:long}/delete")]
    public IActionResult CustomActionDeletePost(string encryptedOrganisationId, int reportingYear, long customActionId)
    {
        Organisation organisation = CheckUserCanEditActionPlanAndGetOrganisation(encryptedOrganisationId, reportingYear);
        CustomAction customAction = GetCustomActionOrThrow404(organisation, reportingYear, customActionId);

        // If the plan is Submitted, this deletes the copy in the new Draft plan (the Submitted plan is left as it is)
        // The custom action's evidence is deleted with it (cascade delete)
        CustomAction draftCustomAction = GetOrCreateDraftCustomAction(organisation, reportingYear, customAction);
        draftCustomAction.ActionPlan.CustomActions.Remove(draftCustomAction);
        dataRepository.Delete(draftCustomAction);
        dataRepository.SaveChanges();

        return RedirectToActionsList(encryptedOrganisationId, reportingYear, customAction.Tag);
    }

    // The id of the "Custom actions" heading on the "Select actions" pages
    public const string CustomActionsSectionAnchor = "custom-actions";

    private IActionResult RedirectToActionsList(string encryptedOrganisationId, int reportingYear, ActionTag actionTag)
    {
        return actionTag == ActionTag.GenderPayGap
            ? RedirectToAction("ActionPlanSelectActionsGenderPayGapGet", "ActionPlan", new {encryptedOrganisationId, reportingYear}, CustomActionsSectionAnchor)
            : RedirectToAction("ActionPlanSelectActionsMenopauseGet", "ActionPlan", new {encryptedOrganisationId, reportingYear}, CustomActionsSectionAnchor);
    }

    // Custom action helpers (used by all the steps)

    private Organisation CheckUserCanEditActionPlanAndGetOrganisation(string encryptedOrganisationId, int reportingYear)
    {
        long organisationId = ControllerHelper.DecryptOrganisationIdOrThrow404(encryptedOrganisationId);
        ControllerHelper.ThrowIfUserAccountRetiredOrEmailNotVerified(User, dataRepository);
        ControllerHelper.ThrowIfUserDoesNotHavePermissionsForGivenOrganisation(User, dataRepository, organisationId);
        ControllerHelper.ThrowIfReportingYearIsOutsideOfRange(reportingYear, organisationId, dataRepository);

        return dataRepository.Get<Organisation>(organisationId);
    }

    // Only custom actions in the organisation's latest Submitted or Draft action plan can be viewed / edited
    private static CustomAction GetCustomActionOrThrow404(Organisation organisation, int reportingYear, long customActionId)
    {
        ActionPlan actionPlan = organisation.GetLatestSubmittedOrDraftActionPlan(reportingYear);
        CustomAction customAction = actionPlan?.CustomActions.FirstOrDefault(ca => ca.CustomActionId == customActionId);
        
        if (customAction == null)
        {
            throw new PageNotFoundException();
        }

        return customAction;
    }

    // If the custom action is in a Submitted action plan, this creates a Draft action plan and returns the copy of the custom action in it
    private CustomAction GetOrCreateDraftCustomAction(Organisation organisation, int reportingYear, CustomAction customAction)
    {
        GetOrCreateDraftActionPlanWithCloneMap(organisation, reportingYear, ActionPlanType.Original, out DraftActionPlanCloneMap cloneMap);
        return cloneMap.CustomActions.GetValueOrDefault(customAction, customAction);
    }

    private static void PopulateCustomActionPageViewModel(CustomActionPageViewModel viewModel, Organisation organisation, int reportingYear, ActionTag actionTag, CustomAction customAction, bool returnToReview)
    {
        viewModel.Organisation = organisation;
        viewModel.ReportingYear = reportingYear;
        viewModel.ActionTag = actionTag;
        viewModel.CustomAction = customAction;
        viewModel.ReturnToReview = returnToReview;
    }

    #endregion
    
    [HttpGet("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/supporting-narrative-and-link")]
    public IActionResult ActionPlanSupportingNarrativeAndLinkGet(string encryptedOrganisationId, int reportingYear)
    {
        long organisationId = ControllerHelper.DecryptOrganisationIdOrThrow404(encryptedOrganisationId);
        ControllerHelper.ThrowIfUserAccountRetiredOrEmailNotVerified(User, dataRepository);
        ControllerHelper.ThrowIfUserDoesNotHavePermissionsForGivenOrganisation(User, dataRepository, organisationId);
        ControllerHelper.ThrowIfReportingYearIsOutsideOfRange(reportingYear, organisationId, dataRepository);
        
        Organisation organisation = dataRepository.Get<Organisation>(organisationId);
        ActionPlan actionPlan = organisation.GetLatestSubmittedOrDraftActionPlan(reportingYear);
        
        ActionPlanSupportingNarrativeAndLinkViewModel viewModel = new()
        {
            Organisation = organisation,
            ReportingYear = reportingYear,
            SupportingNarrative = actionPlan?.SupportingNarrative,
            LinkToReport = actionPlan?.LinkToReport,
        };
        
        return View("ActionPlanSupportingNarrativeAndLink", viewModel);
    }

    [ValidateAntiForgeryToken]
    [HttpPost("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/supporting-narrative-and-link")]
    public IActionResult ActionPlanSupportingNarrativeAndLinkPost(string encryptedOrganisationId, int reportingYear, ActionPlanSupportingNarrativeAndLinkViewModel viewModel)
    {
        long organisationId = ControllerHelper.DecryptOrganisationIdOrThrow404(encryptedOrganisationId);
        ControllerHelper.ThrowIfUserAccountRetiredOrEmailNotVerified(User, dataRepository);
        ControllerHelper.ThrowIfUserDoesNotHavePermissionsForGivenOrganisation(User, dataRepository, organisationId);
        ControllerHelper.ThrowIfReportingYearIsOutsideOfRange(reportingYear, organisationId, dataRepository);
        
        Organisation organisation = dataRepository.Get<Organisation>(organisationId);

        if (!string.IsNullOrEmpty(viewModel.LinkToReport) &&
            !UriSanitiser.IsValidHttpOrHttpsLink(viewModel.LinkToReport))
        {
            ModelState.AddModelError(nameof(viewModel.LinkToReport), "Please enter a valid web address");
        }
        
        if (!ModelState.IsValid)
        {
            viewModel.Organisation = organisation;
            viewModel.ReportingYear = reportingYear;
            return View("ActionPlanSupportingNarrativeAndLink", viewModel);
        }
        
        ActionPlan submittedOrDraftActionPlan = organisation.GetLatestSubmittedOrDraftActionPlan(reportingYear);
        
        if (UserHasMadeChangesToSupportingNarrativeOrLink(submittedOrDraftActionPlan, viewModel))
        {
            ActionPlan draftActionPlan = GetOrCreateDraftActionPlan(organisation, reportingYear, ActionPlanType.Original);
            
            draftActionPlan.SupportingNarrative = viewModel.SupportingNarrative;
            draftActionPlan.LinkToReport = viewModel.LinkToReport;
            
            dataRepository.SaveChanges();
        }
        
        return RedirectToAction("ActionPlanTaskListGet", new {encryptedOrganisationId, reportingYear = reportingYear});
    }

    private bool UserHasMadeChangesToSupportingNarrativeOrLink(ActionPlan actionPlan, ActionPlanSupportingNarrativeAndLinkViewModel viewModel)
    {
        return actionPlan?.SupportingNarrative != viewModel.SupportingNarrative ||
               actionPlan?.LinkToReport != viewModel.LinkToReport;
    }

    [HttpGet("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/responsible-person")]
    public IActionResult ActionPlanResponsiblePersonGet(string encryptedOrganisationId, int reportingYear)
    {
        long organisationId = ControllerHelper.DecryptOrganisationIdOrThrow404(encryptedOrganisationId);
        ControllerHelper.ThrowIfUserAccountRetiredOrEmailNotVerified(User, dataRepository);
        ControllerHelper.ThrowIfUserDoesNotHavePermissionsForGivenOrganisation(User, dataRepository, organisationId);
        ControllerHelper.ThrowIfReportingYearIsOutsideOfRange(reportingYear, organisationId, dataRepository);
        
        Organisation organisation = dataRepository.Get<Organisation>(organisationId);
        ActionPlan actionPlan = organisation.GetLatestSubmittedOrDraftActionPlan(reportingYear);
        
        ActionPlanResponsiblePersonViewModel viewModel = new()
        {
            Organisation = organisation,
            ReportingYear = reportingYear,
            ResponsiblePersonFirstName = actionPlan?.ResponsiblePersonFirstName,
            ResponsiblePersonLastName = actionPlan?.ResponsiblePersonLastName,
            ResponsiblePersonJobTitle = actionPlan?.ResponsiblePersonJobTitle,
        };
        
        return View("ActionPlanResponsiblePerson", viewModel);
    }

    [ValidateAntiForgeryToken]
    [HttpPost("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/responsible-person")]
    public IActionResult ActionPlanResponsiblePersonPost(string encryptedOrganisationId, int reportingYear, ActionPlanResponsiblePersonViewModel viewModel)
    {
        long organisationId = ControllerHelper.DecryptOrganisationIdOrThrow404(encryptedOrganisationId);
        ControllerHelper.ThrowIfUserAccountRetiredOrEmailNotVerified(User, dataRepository);
        ControllerHelper.ThrowIfUserDoesNotHavePermissionsForGivenOrganisation(User, dataRepository, organisationId);
        ControllerHelper.ThrowIfReportingYearIsOutsideOfRange(reportingYear, organisationId, dataRepository);
        
        Organisation organisation = dataRepository.Get<Organisation>(organisationId);

        if (!ModelState.IsValid)
        {
            viewModel.Organisation = organisation;
            viewModel.ReportingYear = reportingYear;
            return View("ActionPlanResponsiblePerson", viewModel);
        }
        
        ActionPlan submittedOrDraftActionPlan = organisation.GetLatestSubmittedOrDraftActionPlan(reportingYear);
        
        if (UserHasMadeChangesToResponsiblePerson(submittedOrDraftActionPlan, viewModel))
        {
            ActionPlan draftActionPlan = GetOrCreateDraftActionPlan(organisation, reportingYear, ActionPlanType.Original);
            
            draftActionPlan.ResponsiblePersonFirstName = viewModel.ResponsiblePersonFirstName;
            draftActionPlan.ResponsiblePersonLastName = viewModel.ResponsiblePersonLastName;
            draftActionPlan.ResponsiblePersonJobTitle = viewModel.ResponsiblePersonJobTitle;
            
            dataRepository.SaveChanges();
        }
        
        return RedirectToAction("ActionPlanTaskListGet", new {encryptedOrganisationId, reportingYear = reportingYear});
    }

    private bool UserHasMadeChangesToResponsiblePerson(ActionPlan actionPlan, ActionPlanResponsiblePersonViewModel viewModel)
    {
        return actionPlan?.ResponsiblePersonFirstName != viewModel.ResponsiblePersonFirstName ||
               actionPlan?.ResponsiblePersonLastName != viewModel.ResponsiblePersonLastName ||
               actionPlan?.ResponsiblePersonJobTitle != viewModel.ResponsiblePersonJobTitle;
    }

    [HttpGet("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/discard-draft")]
    public IActionResult ActionPlanDiscardDraftGet(string encryptedOrganisationId, int reportingYear)
    {
        long organisationId = ControllerHelper.DecryptOrganisationIdOrThrow404(encryptedOrganisationId);
        ControllerHelper.ThrowIfUserAccountRetiredOrEmailNotVerified(User, dataRepository);
        ControllerHelper.ThrowIfUserDoesNotHavePermissionsForGivenOrganisation(User, dataRepository, organisationId);
        ControllerHelper.ThrowIfReportingYearIsOutsideOfRange(reportingYear, organisationId, dataRepository);
        
        Organisation organisation = dataRepository.Get<Organisation>(organisationId);
        ActionPlan actionPlan = organisation.GetLatestDraftActionPlan(reportingYear);

        if (actionPlan == null)
        {
            throw new PageNotFoundException();
        }
        
        return View("ActionPlanDiscardDraft", actionPlan);
    }

    [ValidateAntiForgeryToken]
    [HttpPost("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/discard-draft")]
    public IActionResult ActionPlanDiscardDraftPost(string encryptedOrganisationId, int reportingYear)
    {
        long organisationId = ControllerHelper.DecryptOrganisationIdOrThrow404(encryptedOrganisationId);
        ControllerHelper.ThrowIfUserAccountRetiredOrEmailNotVerified(User, dataRepository);
        ControllerHelper.ThrowIfUserDoesNotHavePermissionsForGivenOrganisation(User, dataRepository, organisationId);
        ControllerHelper.ThrowIfReportingYearIsOutsideOfRange(reportingYear, organisationId, dataRepository);
        
        Organisation organisation = dataRepository.Get<Organisation>(organisationId);
        ActionPlan actionPlan = organisation.GetLatestDraftActionPlan(reportingYear);
        
        if (actionPlan == null)
        {
            throw new PageNotFoundException();
        }

        actionPlan.DeleteActionPlan();
        dataRepository.SaveChanges();

        return View("ActionPlanDraftDiscarded", actionPlan);
    }

    [HttpGet("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/provisional-plan")]
    public IActionResult ActionPlanProvisionalPlanGet(string encryptedOrganisationId, int reportingYear)
    {
        long organisationId = ControllerHelper.DecryptOrganisationIdOrThrow404(encryptedOrganisationId);
        ControllerHelper.ThrowIfUserAccountRetiredOrEmailNotVerified(User, dataRepository);
        ControllerHelper.ThrowIfUserDoesNotHavePermissionsForGivenOrganisation(User, dataRepository, organisationId);
        ControllerHelper.ThrowIfReportingYearIsOutsideOfRange(reportingYear, organisationId, dataRepository);
        
        Organisation organisation = dataRepository.Get<Organisation>(organisationId);
        ActionPlan actionPlan = organisation.GetLatestSubmittedOrDraftActionPlan(reportingYear);
        
        var viewModel = new ActionPlanPreviewViewModel
        {
            Organisation = organisation,
            ReportingYear = reportingYear,
            ActionPlan = actionPlan,
        };
        
        return View("ActionPlanProvisionalPlan", viewModel);
    }

    [ValidateAntiForgeryToken]
    [HttpPost("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/provisional-plan")]
    public IActionResult ActionPlanProvisionalPlanPost(string encryptedOrganisationId, int reportingYear)
    {
        long organisationId = ControllerHelper.DecryptOrganisationIdOrThrow404(encryptedOrganisationId);
        ControllerHelper.ThrowIfUserAccountRetiredOrEmailNotVerified(User, dataRepository);
        ControllerHelper.ThrowIfUserDoesNotHavePermissionsForGivenOrganisation(User, dataRepository, organisationId);
        ControllerHelper.ThrowIfReportingYearIsOutsideOfRange(reportingYear, organisationId, dataRepository);
        
        Organisation organisation = dataRepository.Get<Organisation>(organisationId);
        ActionPlan actionPlan = organisation.GetLatestSubmittedOrDraftActionPlan(reportingYear);

        if (actionPlan == null)
        {
            ModelState.AddModelError(
                "edit-action-plan-link",
                "You must add actions to your action plan before publishing it"
            );
        }
        else if (actionPlan.Status == ActionPlanStatus.Submitted)
        {
            ModelState.AddModelError(
                "edit-action-plan-link",
                "This action plan has already been published. Please make some changes before trying to publish it again"
            );
        }
        else
        {
            if (!actionPlan.HasAtLeastOneNewOrInProgressGenderPayGapAction())
            {
                string errorMessage = $"You must select at least one ‘new or in progress’ action from the page ‘{ActionTag.GenderPayGap.GetDisplayName()}’";
                if (actionPlan.HasAnyCompletedGenderPayGapActions())
                {
                    errorMessage += ". Actions you have selected as ‘embedded’ do not count towards your action plan";
                }
                
                ModelState.AddModelError("edit-action-plan-link", errorMessage);
            }
            if (!actionPlan.HasAtLeastOneNewOrInProgressMenopauseAction())
            {
                string errorMessage = $"You must select at least one ‘new or in progress’ action from the page ‘{ActionTag.Menopause.GetDisplayName()}’";
                if (actionPlan.HasAnyCompletedMenopauseActions())
                {
                    errorMessage += ". Actions you have selected as ‘embedded’ do not count towards your action plan";
                }
                
                ModelState.AddModelError("edit-action-plan-link", errorMessage);
            }
            if (!actionPlan.HasAtLeastTwoNewOrInProgressActions())
            {
                string errorMessage = $"You must select at least 2 ‘new or in progress’ actions";
                if (actionPlan.SingleSelectedActionHasBothGenderPayGapAndMenopauseTags())
                {
                    errorMessage += $". The action ‘{actionPlan.GetNewOrInProgressActions()[0].ActionDetails.Name}’ "
                                    + "appears on both the gender pay gap and menopause pages, but only counts in one category";
                }
                
                ModelState.AddModelError("edit-action-plan-link", errorMessage);
            }
            if (!UriSanitiser.IsValidHttpOrHttpsLink(actionPlan.LinkToReport))
            {
                ModelState.AddModelError(
                    "edit-action-plan-link",
                    $"You must enter a link to your organisation's website");
            }
            if (!actionPlan.HasCompletedResponsiblePersonDetailsIfNeeded())
            {
                ModelState.AddModelError(
                    "edit-action-plan-link",
                    $"You must enter the details of the person responsible for your organisation's action plan");
            }
        }

        if (!ModelState.IsValid)
        {
            var viewModel = new ActionPlanPreviewViewModel
            {
                Organisation = organisation,
                ReportingYear = reportingYear,
                ActionPlan = actionPlan,
            };
    
            return View("ActionPlanProvisionalPlan", viewModel);
        }
        
        actionPlan.SubmitActionPlan();
        dataRepository.SaveChanges();

        return RedirectToAction("ActionPlanSubmittedConfirmationGet", new {encryptedOrganisationId, reportingYear = reportingYear});
    }

    [HttpGet("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/submitted-confirmation")]
    public IActionResult ActionPlanSubmittedConfirmationGet(string encryptedOrganisationId, int reportingYear)
    {
        long organisationId = ControllerHelper.DecryptOrganisationIdOrThrow404(encryptedOrganisationId);
        ControllerHelper.ThrowIfUserAccountRetiredOrEmailNotVerified(User, dataRepository);
        ControllerHelper.ThrowIfUserDoesNotHavePermissionsForGivenOrganisation(User, dataRepository, organisationId);
        ControllerHelper.ThrowIfReportingYearIsOutsideOfRange(reportingYear, organisationId, dataRepository);
        
        Organisation organisation = dataRepository.Get<Organisation>(organisationId);
        ActionPlan actionPlan = organisation.GetLatestSubmittedOrDraftActionPlan(reportingYear);

        if (actionPlan?.Status != ActionPlanStatus.Submitted)
        {
            throw new PageNotFoundException();
        }
        
        return View("ActionPlanSubmittedConfirmation", actionPlan);
    }


    private ActionPlan GetOrCreateDraftActionPlan(Organisation organisation, int reportingYear, ActionPlanType actionPlanType)
    {
        return GetOrCreateDraftActionPlanWithCloneMap(organisation, reportingYear, actionPlanType, out _);
    }

    // Records which draft entity was cloned from which submitted entity,
    // so that a page editing a submitted custom action can find its copy in the new draft
    private class DraftActionPlanCloneMap
    {
        public Dictionary<CustomAction, CustomAction> CustomActions { get; } = new(ReferenceEqualityComparer.Instance);
        public Dictionary<CustomActionEvidence, CustomActionEvidence> CustomActionEvidences { get; } = new(ReferenceEqualityComparer.Instance);
    }

    private ActionPlan GetOrCreateDraftActionPlanWithCloneMap(Organisation organisation, int reportingYear, ActionPlanType actionPlanType, out DraftActionPlanCloneMap cloneMap)
    {
        cloneMap = new DraftActionPlanCloneMap();
        ActionPlan submittedOrDraftActionPlan = organisation.GetLatestSubmittedOrDraftActionPlan(reportingYear);

        switch (submittedOrDraftActionPlan?.Status)
        {
            case ActionPlanStatus.Draft:
                // This is the Draft Action Plan - let's use it
                return submittedOrDraftActionPlan;

            case ActionPlanStatus.Submitted:
                // This is a Submitted Action Plan - take a clone of it and make that the new Draft Action Plan 
                ActionPlan newDraftActionPlan = new()
                {
                    Organisation = organisation,
                    ReportingYear = reportingYear,
                    Status = ActionPlanStatus.Draft,
                    
                    SupportingNarrative = submittedOrDraftActionPlan.SupportingNarrative,
                    LinkToReport = submittedOrDraftActionPlan.LinkToReport,
                    ResponsiblePersonFirstName = submittedOrDraftActionPlan.ResponsiblePersonFirstName,
                    ResponsiblePersonLastName = submittedOrDraftActionPlan.ResponsiblePersonLastName,
                    ResponsiblePersonJobTitle = submittedOrDraftActionPlan.ResponsiblePersonJobTitle,
                        
                    ActionPlanType = actionPlanType,
                };
                dataRepository.Insert(newDraftActionPlan);

                foreach (ActionInActionPlan actionInSubmittedActionPlan in submittedOrDraftActionPlan.ActionsInActionPlans)
                {
                    ActionInActionPlan actionInDraftActionPlan = new ActionInActionPlan
                    {
                        ActionPlan = newDraftActionPlan,
                        Action = actionInSubmittedActionPlan.Action,
                        OldStatus = actionInSubmittedActionPlan.OldStatus,
                        NewStatus = actionInSubmittedActionPlan.NewStatus,
                        SupportingText = actionInSubmittedActionPlan.SupportingText,
                    };
                    newDraftActionPlan.ActionsInActionPlans.Add(actionInDraftActionPlan);
                    dataRepository.Insert(actionInDraftActionPlan);
                }

                foreach (CustomAction submittedCustomAction in submittedOrDraftActionPlan.CustomActions)
                {
                    CustomAction draftCustomAction = new CustomAction
                    {
                        ActionPlan = newDraftActionPlan,
                        OldStatus = submittedCustomAction.OldStatus,
                        NewStatus = submittedCustomAction.NewStatus,
                        Tag = submittedCustomAction.Tag,
                        Title = submittedCustomAction.Title,
                        Description = submittedCustomAction.Description,
                        SupportingText = submittedCustomAction.SupportingText,
                    };
                    newDraftActionPlan.CustomActions.Add(draftCustomAction);
                    dataRepository.Insert(draftCustomAction);
                    cloneMap.CustomActions[submittedCustomAction] = draftCustomAction;

                    foreach (CustomActionEvidence submittedCustomActionEvidence in submittedCustomAction.CustomActionEvidences)
                    {
                        CustomActionEvidence draftCustomActionEvidence = new CustomActionEvidence
                        {
                            CustomAction = draftCustomAction,
                            EvidenceType = submittedCustomActionEvidence.EvidenceType,
                            EvidenceTypeOther = submittedCustomActionEvidence.EvidenceTypeOther,
                            LinkToEvidence = submittedCustomActionEvidence.LinkToEvidence,
                            DescriptionOfResource = submittedCustomActionEvidence.DescriptionOfResource,
                        };
                        draftCustomAction.CustomActionEvidences.Add(draftCustomActionEvidence);
                        dataRepository.Insert(draftCustomActionEvidence);
                        cloneMap.CustomActionEvidences[submittedCustomActionEvidence] = draftCustomActionEvidence;
                    }
                }

                dataRepository.SaveChanges();
                return newDraftActionPlan;

            case null:
                // There is no Submitted or Draft Action Plan - create a new Draft Action Plan
                ActionPlan draftActionPlan = new()
                {
                    Organisation = organisation,
                    ReportingYear = reportingYear,
                    Status = ActionPlanStatus.Draft,
                        
                    ActionPlanType = actionPlanType,
                };
                dataRepository.Insert(draftActionPlan);
                dataRepository.SaveChanges();
                return draftActionPlan;

            default:
                throw new ArgumentOutOfRangeException();
        }
    }

}