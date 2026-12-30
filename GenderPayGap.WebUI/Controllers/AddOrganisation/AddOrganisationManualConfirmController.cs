using GenderPayGap.Core;
using GenderPayGap.Core.Interfaces;
using GenderPayGap.Database;
using GenderPayGap.Extensions;
using GenderPayGap.WebUI.ExternalServices.CompaniesHouse;
using GenderPayGap.WebUI.Helpers;
using GenderPayGap.WebUI.Models.AddOrganisation;
using GenderPayGap.WebUI.Repositories;
using GenderPayGap.WebUI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GenderPayGap.WebUI.Controllers.AddOrganisation
{
    [Authorize(Roles = LoginRoles.GpgEmployer)]
    [Route("add-employer")]
    public class AddOrganisationManualConfirmController : Controller
    {

        private readonly IDataRepository dataRepository;
        private readonly CompaniesHouseAPI companiesHouseApi;
        private readonly OrganisationService organisationService;
        private readonly RegistrationRepository registrationRepository;

        public AddOrganisationManualConfirmController(
            IDataRepository dataRepository,
            CompaniesHouseAPI companiesHouseApi,
            OrganisationService organisationService,
            RegistrationRepository registrationRepository)
        {
            this.dataRepository = dataRepository;
            this.companiesHouseApi = companiesHouseApi;
            this.organisationService = organisationService;
            this.registrationRepository = registrationRepository;
        }


        [HttpGet("manual/confirm")]
        public IActionResult ManualConfirmGet(AddOrganisationManualViewModel viewModel)
        {
            ControllerHelper.ThrowIfUserAccountRetiredOrEmailNotVerified(User, dataRepository);

            ValidateManuallyEnteredOrganisationDetails(viewModel);

            PopulateViewModel(viewModel);

            return View("ManualConfirm", viewModel);
        }

        [HttpPost("manual/confirm")]
        [ValidateAntiForgeryToken]
        public IActionResult ManualConfirmPost(AddOrganisationManualViewModel viewModel)
        {
            ControllerHelper.ThrowIfUserAccountRetiredOrEmailNotVerified(User, dataRepository);

            ValidateManuallyEnteredOrganisationDetails(viewModel);

            if (!ModelState.IsValid)
            {
                return RedirectToAction("ManualConfirmGet", "AddOrganisationManualConfirm", viewModel);
            }

            if (!string.IsNullOrWhiteSpace(viewModel.CompanyNumber))
            {
                // The name and company number came from the URL / form, so check them against Companies House
                CompaniesHouseCompany companiesHouseCompany = companiesHouseApi.GetCompany(viewModel.CompanyNumber);
                viewModel.CompanyNumber = companiesHouseCompany.CompanyNumber ?? viewModel.CompanyNumber;
                viewModel.OrganisationName = UpdateFromCompaniesHouseService.FirstHundredChars(companiesHouseCompany.CompanyName);

                bool organisationAlreadyExists = dataRepository.GetAll<Organisation>()
                    .Where(o => o.CompanyNumber == viewModel.CompanyNumber)
                    .Any(o => o.Status == OrganisationStatuses.Active || o.Status == OrganisationStatuses.Pending);

                if (organisationAlreadyExists || !UpdateFromCompaniesHouseService.IsCompaniesHouseAddressMissing(companiesHouseCompany))
                {
                    // We already have this organisation (e.g. a colleague has just added it), or Companies House has its address
                    // Either way, the "Found" page is the right place to add it
                    return RedirectToAction(
                        "FoundGet",
                        "AddOrganisationFound",
                        new { companyNumber = viewModel.CompanyNumber, query = viewModel.Query, sector = viewModel.Sector });
                }
            }

            User user = ControllerHelper.GetGpgUserFromAspNetUser(User, dataRepository);

            Organisation organisation = organisationService.CreateOrganisationFromManualDataEntry(
                viewModel.GetSectorType(),
                viewModel.OrganisationName,
                viewModel.PoBox,
                viewModel.Address1,
                viewModel.Address2,
                viewModel.Address3,
                viewModel.TownCity,
                viewModel.County,
                viewModel.Country,
                viewModel.PostCode,
                viewModel.GetIsUkAddressAsBoolean(),
                viewModel.CompanyNumber, // This is null, unless the user chose a company from Companies House
                viewModel.SicCodes,
                user);

            UserOrganisation userOrganisation = registrationRepository.CreateRegistration(organisation, user, Url);

            return RedirectToConfirmationPage(userOrganisation);
        }

        private void ValidateManuallyEnteredOrganisationDetails(AddOrganisationManualViewModel viewModel)
        {
            if (string.IsNullOrWhiteSpace(viewModel.OrganisationName))
            {
                ModelState.AddModelError(nameof(viewModel.OrganisationName), "Enter the name of the organisation");
            }

            if (string.IsNullOrWhiteSpace(viewModel.Address1))
            {
                ModelState.AddModelError(nameof(viewModel.Address1), "Enter the registered address of the organisation");
            }

            if (!viewModel.IsUkAddress.HasValue)
            {
                ModelState.AddModelError(nameof(viewModel.IsUkAddress), "Select if this organisation's address is a UK address");
            }

            if (!viewModel.Sector.HasValue)
            {
                ModelState.AddModelError(nameof(viewModel.Sector), "Choose which type of organisation you would like to add");
            }
        }

        private void PopulateViewModel(AddOrganisationManualViewModel viewModel)
        {
            if (viewModel.SicCodes == null)
            {
                viewModel.SicCodes = new List<int>();
            }

            viewModel.SelectedSicCodes = dataRepository.GetAll<SicCode>()
                .Where(sc => viewModel.SicCodes.Contains(sc.SicCodeId))
                .ToList();
        }

        private IActionResult RedirectToConfirmationPage(UserOrganisation userOrganisation)
        {
            string confirmationId = $"{userOrganisation.UserId}:{userOrganisation.OrganisationId}";
            string encryptedConfirmationId = Encryption.EncryptString(confirmationId);
            return RedirectToAction("Confirmation", "AddOrganisationConfirmation", new { confirmationId = encryptedConfirmationId });
        }

    }
}
