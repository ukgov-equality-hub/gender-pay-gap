using System.Net;
using System.Security.Claims;
using GenderPayGap.Core;
using GenderPayGap.Core.Classes;
using GenderPayGap.Core.Interfaces;
using GenderPayGap.Database;
using GenderPayGap.Extensions;
using GenderPayGap.WebUI.Controllers.AddOrganisation;
using GenderPayGap.WebUI.ExternalServices.CompaniesHouse;
using GenderPayGap.WebUI.Models.AddOrganisation;
using GenderPayGap.WebUI.Repositories;
using GenderPayGap.WebUI.Services;
using GenderPayGap.WebUI.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;

namespace GenderPayGap.WebUI.Tests.Controllers
{
    [TestFixture]
    [SetCulture("en-GB")]
    public class AddOrganisationCompaniesHouseMissingAddressTests
    {

        private const string CompanyNumber = "RS001234";
        private const string CompanyName = "TEST HOUSING LIMITED";

        private IDataRepository dataRepository;
        private User user;

        [SetUp]
        public void BeforeEach()
        {
            UiTestHelper.SetDefaultEncryptionKeys();

            user = new User
            {
                UserId = 1,
                EmailAddress = "user@example.com",
                Firstname = "Test",
                Lastname = "User",
                JobTitle = "Tester",
                PasswordHash = "PasswordHash",
                Status = UserStatuses.Active,
                EmailVerifiedDate = VirtualDateTime.Now
            };
            var sicSection = new SicSection {SicSectionId = "L", Description = "Real estate activities"};
            var sicCode = new SicCode {SicCodeId = 68201, SicSection = sicSection, Description = "Renting of Housing Association real estate"};

            dataRepository = new SqlRepository(UiTestHelper.CreateInMemoryTestDatabase(user, sicSection, sicCode));
        }

        [TearDown]
        public void TearDown()
        {
            dataRepository.Dispose();
        }


        [TestCase(null)]
        [TestCase("{}")]
        public void FoundGet_When_Companies_House_Has_No_Address_Then_Redirects_To_Manual_Address_Page(string addressJson)
        {
            IActionResult result = FoundController(addressJson)
                .FoundGet(new AddOrganisationFoundViewModel {CompanyNumber = CompanyNumber, Query = "test housing"});

            AssertRedirectsToManualAddressPage(result);
        }

        [TestCase(null)]
        [TestCase("{}")]
        public void FoundPost_When_Companies_House_Has_No_Address_Then_Redirects_To_Manual_Address_Page(string addressJson)
        {
            IActionResult result = FoundController(addressJson)
                .FoundPost(new AddOrganisationFoundViewModel {CompanyNumber = CompanyNumber, Query = "test housing"});

            AssertRedirectsToManualAddressPage(result);
            Assert.That(dataRepository.GetAll<Organisation>().Count(), Is.EqualTo(0));
        }

        [Test]
        public void FoundGet_When_Companies_House_Has_An_Address_Then_Shows_Found_Page()
        {
            IActionResult result = FoundController("{\"address_line_1\": \"1 High Street\"}")
                .FoundGet(new AddOrganisationFoundViewModel {CompanyNumber = CompanyNumber});

            Assert.That(((ViewResult) result).ViewName, Is.EqualTo("Found"));
        }

        [Test]
        public void ManualConfirmPost_Saves_Pending_Organisation_With_Companies_House_Name_And_Number_And_Users_Address()
        {
            AddOrganisationManualViewModel viewModel = ManualViewModel();
            viewModel.OrganisationName = "A name that was changed in the url";

            var result = (RedirectToActionResult) ManualConfirmController(null).ManualConfirmPost(viewModel);

            Assert.That(result.ActionName, Is.EqualTo("Confirmation"));
            Organisation organisation = dataRepository.GetAll<Organisation>().Single();
            Assert.That(organisation.CompanyNumber, Is.EqualTo(CompanyNumber));
            Assert.That(organisation.OrganisationName, Is.EqualTo(CompanyName));
            Assert.That(organisation.Status, Is.EqualTo(OrganisationStatuses.Pending));
            Assert.That(organisation.GetLatestAddress().Address1, Is.EqualTo("1 High Street"));
            Assert.That(organisation.GetSicCodes().Single().SicCodeId, Is.EqualTo(68201));
            Assert.That(organisation.UserOrganisations.Single().Method, Is.EqualTo(RegistrationMethods.Manual));
        }

        [TestCase(OrganisationStatuses.Active)]
        [TestCase(OrganisationStatuses.Pending)]
        public void ManualConfirmPost_When_Organisation_Already_Exists_Then_Redirects_To_Found_Page(OrganisationStatuses status)
        {
            AddExistingOrganisation(status);

            var result = (RedirectToActionResult) ManualConfirmController(null).ManualConfirmPost(ManualViewModel());

            Assert.That(result.ActionName, Is.EqualTo("FoundGet"));
            Assert.That(result.RouteValues["companyNumber"], Is.EqualTo(CompanyNumber));
            Assert.That(dataRepository.GetAll<Organisation>().Count(), Is.EqualTo(1));
        }

        [Test]
        public void ManualConfirmPost_When_Companies_House_Has_An_Address_Then_Redirects_To_Found_Page()
        {
            var result = (RedirectToActionResult) ManualConfirmController("{\"address_line_1\": \"1 High Street\"}")
                .ManualConfirmPost(ManualViewModel());

            Assert.That(result.ActionName, Is.EqualTo("FoundGet"));
            Assert.That(dataRepository.GetAll<Organisation>().Count(), Is.EqualTo(0));
        }

        [TestCase(OrganisationStatuses.Retired)]
        [TestCase(OrganisationStatuses.Deleted)]
        public void ManualConfirmPost_When_Organisation_Is_Retired_Or_Deleted_Then_Reuses_It_As_Pending(OrganisationStatuses status)
        {
            Organisation existingOrganisation = AddExistingOrganisation(status);

            var result = (RedirectToActionResult) ManualConfirmController(null).ManualConfirmPost(ManualViewModel());

            Assert.That(result.ActionName, Is.EqualTo("Confirmation"));
            Organisation organisation = dataRepository.GetAll<Organisation>().Single();
            Assert.That(organisation.OrganisationId, Is.EqualTo(existingOrganisation.OrganisationId));
            Assert.That(organisation.Status, Is.EqualTo(OrganisationStatuses.Pending));
            Assert.That(organisation.OrganisationName, Is.EqualTo(CompanyName));
            Assert.That(organisation.GetLatestAddress().Address1, Is.EqualTo("1 High Street"));
            Assert.That(organisation.OrganisationAddresses.Count(a => a.Status != AddressStatuses.Retired), Is.EqualTo(1));
            Assert.That(organisation.GetSicCodes().Count(), Is.EqualTo(1));
        }

        [Test]
        public void ManualConfirmPost_Without_Company_Number_Still_Saves_Name_From_User()
        {
            AddOrganisationManualViewModel viewModel = ManualViewModel();
            viewModel.CompanyNumber = null;
            viewModel.OrganisationName = "Name from user";

            ManualConfirmController(null).ManualConfirmPost(viewModel);

            Organisation organisation = dataRepository.GetAll<Organisation>().Single();
            Assert.That(organisation.CompanyNumber, Is.Null);
            Assert.That(organisation.OrganisationName, Is.EqualTo("Name from user"));
        }

        [Test]
        public void Update_From_Companies_House_Keeps_Address_And_Sic_Codes_From_User_When_Companies_House_Has_None()
        {
            ManualConfirmController(null).ManualConfirmPost(ManualViewModel());
            Organisation organisation = dataRepository.GetAll<Organisation>().Single();
            CompaniesHouseCompany company = CompaniesHouseApi(null).GetCompany(CompanyNumber);
            var service = new UpdateFromCompaniesHouseService(dataRepository, CompaniesHouseApi(null));

            service.UpdateSicCode(organisation, company);
            service.UpdateAddress(organisation, company);

            Assert.That(organisation.GetSicCodes().Single().SicCodeId, Is.EqualTo(68201));
            Assert.That(organisation.OrganisationAddresses.Single().Address1, Is.EqualTo("1 High Street"));
        }


        private static void AssertRedirectsToManualAddressPage(IActionResult result)
        {
            var redirect = (RedirectToActionResult) result;
            Assert.That(redirect.ControllerName, Is.EqualTo("AddOrganisationManualAddress"));
            Assert.That(redirect.ActionName, Is.EqualTo("ManualAddress"));
            Assert.That(redirect.RouteValues["OrganisationName"], Is.EqualTo(CompanyName));
            Assert.That(redirect.RouteValues["CompanyNumber"], Is.EqualTo(CompanyNumber));
            Assert.That(redirect.RouteValues["Sector"], Is.EqualTo(AddOrganisationSector.Private));
            Assert.That(redirect.RouteValues["Query"], Is.EqualTo("test housing"));
        }

        private static AddOrganisationManualViewModel ManualViewModel()
        {
            return new AddOrganisationManualViewModel
            {
                Sector = AddOrganisationSector.Private,
                OrganisationName = CompanyName,
                CompanyNumber = CompanyNumber,
                Address1 = "1 High Street",
                IsUkAddress = AddOrganisationIsUkAddress.Yes,
                SicCodes = new List<int> {68201}
            };
        }

        private Organisation AddExistingOrganisation(OrganisationStatuses status)
        {
            var organisation = new Organisation
            {
                OrganisationName = "Old name",
                CompanyNumber = CompanyNumber,
                SectorType = SectorTypes.Private,
                Status = status
            };
            organisation.OrganisationAddresses.Add(
                new OrganisationAddress
                {
                    Address1 = "Old address", Status = AddressStatuses.Active, Created = VirtualDateTime.Now.AddYears(-1)
                });
            organisation.OrganisationSicCodes.Add(
                new OrganisationSicCode {SicCodeId = 68201, Source = "CoHo", Created = VirtualDateTime.Now.AddYears(-1)});
            dataRepository.Insert(organisation);
            dataRepository.SaveChanges();
            return organisation;
        }

        private AddOrganisationFoundController FoundController(string addressJson)
        {
            CompaniesHouseAPI api = CompaniesHouseApi(addressJson);
            return WithUser(new AddOrganisationFoundController(dataRepository, api, OrganisationService(api), RegistrationRepository()));
        }

        private AddOrganisationManualConfirmController ManualConfirmController(string addressJson)
        {
            CompaniesHouseAPI api = CompaniesHouseApi(addressJson);
            return WithUser(new AddOrganisationManualConfirmController(dataRepository, api, OrganisationService(api), RegistrationRepository()));
        }

        private OrganisationService OrganisationService(CompaniesHouseAPI api)
        {
            return new OrganisationService(dataRepository, api, new AuditLogger(dataRepository));
        }

        private RegistrationRepository RegistrationRepository()
        {
            return new RegistrationRepository(dataRepository, new AuditLogger(dataRepository), null, null);
        }

        private T WithUser<T>(T controller) where T : Controller
        {
            var identity = new ClaimsIdentity(new[] {new Claim("user_id", user.UserId.ToString())}, "Test");
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext {User = new ClaimsPrincipal(identity)}
            };
            return controller;
        }

        private static CompaniesHouseAPI CompaniesHouseApi(string addressJson)
        {
            string json = "{"
                          + $"\"company_name\": {JsonConvert.SerializeObject(CompanyName)}, \"company_number\": \"{CompanyNumber}\""
                          + (addressJson == null ? "" : $", \"registered_office_address\": {addressJson}")
                          + "}";
            return new CompaniesHouseAPI(new HttpClient(new FakeHandler(json)) {BaseAddress = CompaniesHouseAPI.BaseUri});
        }

        private class FakeHandler(string json) : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) {Content = new StringContent(json)});
            }
        }

    }
}
