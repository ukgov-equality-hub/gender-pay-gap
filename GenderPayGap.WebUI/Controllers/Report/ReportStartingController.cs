using GenderPayGap.Core.Helpers;
using GenderPayGap.Core.Interfaces;
using GenderPayGap.Database;
using GenderPayGap.Database.Models;
using GenderPayGap.WebUI.Helpers;
using GenderPayGap.WebUI.Models.CheckReportingYear;
using GenderPayGap.WebUI.Models.ManageOrganisations;
using GenderPayGap.WebUI.Models.ReportStarting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GenderPayGap.WebUI.Controllers.Report
{
    [Authorize(Roles = LoginRoles.GpgEmployer)]
    [Route("account/organisations")]
    public class ReportStartingController: Controller
    {
        private readonly IDataRepository dataRepository;
        public ReportStartingController(IDataRepository dataRepository)
        {
            this.dataRepository = dataRepository;
        }
        
        #region GET

        // Employers who report just after the deadline sometimes click on the new reporting year by mistake.
        // This interruption page checks that they meant to report for this year, not the previous year.
        [HttpGet("{encryptedOrganisationId}/reporting-year-{reportingYear}/report/check-reporting-year")]
        public IActionResult CheckReportingYearForGpgReportGet(string encryptedOrganisationId, int reportingYear)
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

            if (!manageOrganisationViewModel.ShouldCheckReportingYearBeforeCreatingGpgReport(reportingYear))
            {
                return RedirectToAction("ReportingStart", new {encryptedOrganisationId, reportingYear});
            }

            int previousReportingYear = reportingYear - 1;

            // If the employer has to confirm their sector and headcount for the previous year before reporting,
            // send them there first (the same as the Manage Organisation page does)
            string reportForPreviousYearUrl = manageOrganisationViewModel.ForceUpdateBusinessInfo(previousReportingYear)
                ? Url.Action("ConfirmSectorForYearGet", "Scope", new {encryptedOrganisationId, reportingYear = previousReportingYear})
                : Url.Action("ReportingStart", new {encryptedOrganisationId, reportingYear = previousReportingYear});

            var viewModel = new CheckReportingYearViewModel
            {
                Organisation = organisation,
                ReportingYear = reportingYear,
                ReportForPreviousYearUrl = reportForPreviousYearUrl,
                ContinueWithThisYearUrl = Url.Action("ReportingStart", new {encryptedOrganisationId, reportingYear})
            };

            return View("CheckReportingYearForGpgReport", viewModel);
        }

        [HttpGet("{encryptedOrganisationId}/reporting-year-{reportingYear}/report/start")]
        public IActionResult ReportingStart(string encryptedOrganisationId, int reportingYear)
        {
             long organisationId = ControllerHelper.DecryptOrganisationIdOrThrow404(encryptedOrganisationId);
             
             ControllerHelper.ThrowIfUserAccountRetiredOrEmailNotVerified(User, dataRepository);
             ControllerHelper.ThrowIfUserDoesNotHavePermissionsForGivenOrganisation(User, dataRepository, organisationId);
             ControllerHelper.ThrowIfReportingYearIsOutsideOfRange(reportingYear, organisationId, dataRepository);

             var viewModel = new ReportStartingViewModel();
             
             PopulateViewModel(viewModel, organisationId, reportingYear);

             return View("ReportStarting", viewModel);
        }

        private void PopulateViewModel(ReportStartingViewModel viewModel, long organisationId, int reportingYear)
         {
             Organisation organisation = dataRepository.Get<Organisation>(organisationId);

             viewModel.Organisation = organisation;
             viewModel.ReportingYear = reportingYear;
             viewModel.SnapshotDate = organisation.SectorType.GetAccountingStartDate(reportingYear);
         }

        #endregion
    }
}
