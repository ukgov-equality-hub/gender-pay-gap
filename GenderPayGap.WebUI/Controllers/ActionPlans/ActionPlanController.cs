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

    [HttpGet("{encryptedOrganisationId}/reporting-year-{reportingYear}/action-plan/custom-action-intro")]
    public IActionResult CustomActionIntroGet(string encryptedOrganisationId, int reportingYear, [FromQuery] ActionTag? actionTag)
    {
        long organisationId = ControllerHelper.DecryptOrganisationIdOrThrow404(encryptedOrganisationId);
        ControllerHelper.ThrowIfUserAccountRetiredOrEmailNotVerified(User, dataRepository);
        ControllerHelper.ThrowIfUserDoesNotHavePermissionsForGivenOrganisation(User, dataRepository, organisationId);
        ControllerHelper.ThrowIfReportingYearIsOutsideOfRange(reportingYear, organisationId, dataRepository);
        
        if (actionTag == null)
        {
            throw new PageNotFoundException();
        }

        var viewModel = new CustomActionIntroViewModel
        {
            Organisation = dataRepository.Get<Organisation>(organisationId),
            ReportingYear = reportingYear,
            ActionTag = actionTag.Value,
        };

        return View("CustomActionIntro", viewModel);
    }
    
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