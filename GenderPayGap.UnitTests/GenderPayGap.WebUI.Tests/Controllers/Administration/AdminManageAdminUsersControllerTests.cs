using System.ComponentModel.DataAnnotations;
using GenderPayGap.Core;
using GenderPayGap.Database;
using GenderPayGap.WebUI.Controllers.Admin;
using GenderPayGap.WebUI.Models.Admin;
using GenderPayGap.WebUI.Tests.Builders;
using GenderPayGap.WebUI.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;

namespace GenderPayGap.WebUI.Tests.Controllers.Administration
{
    [TestFixture]
    public class AdminManageAdminUsersControllerTests
    {

        [SetUp]
        public void SetUp()
        {
            UiTestHelper.SetDefaultEncryptionKeys();
        }

        [Test]
        public void AddNewAdminUserViewModel_RequiresEmailAddress()
        {
            var viewModel = new AdminAddNewAdminUserViewModel();
            var validationResults = new List<ValidationResult>();

            bool isValid = Validator.TryValidateObject(
                viewModel,
                new ValidationContext(viewModel),
                validationResults,
                validateAllProperties: true);

            Assert.That(isValid, Is.False);
            Assert.That(validationResults.Select(result => result.ErrorMessage),
                Does.Contain("Enter an email address"));
        }

        [Test]
        public void AddNewAdminUserPost_WhenEmailAddressIsNotFound_ReturnsViewWithEmailError()
        {
            var controller = new ControllerBuilder<AdminManageAdminUsersController>().Build();

            var result = (ViewResult) controller.AddNewAdminUserPost(new AdminAddNewAdminUserViewModel
            {
                EmailAddress = "unknown@example.com"
            });

            Assert.That(result.ViewName, Is.EqualTo("AddNewAdminUser"));
            Assert.That(controller.ModelState[nameof(AdminAddNewAdminUserViewModel.EmailAddress)].Errors,
                Has.Count.EqualTo(1));
        }

        [TestCase(false, UserRole.Admin)]
        [TestCase(true, UserRole.AdminReadOnly)]
        public void AddNewAdminUserPost_PreservesRoleSelectionThroughConfirmation(bool readOnly, UserRole expectedRole)
        {
            User newAdminUser = new UserBuilder().Build();
            User adminUserMakingChange = new UserBuilder().Build();

            var controller = new ControllerBuilder<AdminManageAdminUsersController>()
                .WithLoggedInUser(adminUserMakingChange)
                .WithDatabaseObjects(newAdminUser, adminUserMakingChange)
                .Build();

            var addResult = (RedirectToActionResult) controller.AddNewAdminUserPost(new AdminAddNewAdminUserViewModel
            {
                EmailAddress = newAdminUser.EmailAddress,
                ReadOnly = readOnly
            });

            Assert.That(addResult.ActionName, Is.EqualTo("ConfirmNewAdminUserGet"));
            Assert.That(addResult.RouteValues["readOnly"], Is.EqualTo(readOnly));

            var confirmResult = controller.ConfirmNewAdminUserPost(newAdminUser.UserId, readOnly);

            Assert.That(confirmResult, Is.TypeOf<RedirectToActionResult>());
            Assert.That(newAdminUser.UserRole, Is.EqualTo(expectedRole));
        }

        [TestCase(false, UserRole.Admin)]
        [TestCase(true, UserRole.AdminReadOnly)]
        public void ChangeTypeOfAdminUserPost_UpdatesRoleFromReadOnlySelection(bool readOnly, UserRole expectedRole)
        {
            User adminUser = new UserBuilder().Build();
            adminUser.UserRole = UserRole.Admin;
            User adminUserMakingChange = new UserBuilder().Build();

            var controller = new ControllerBuilder<AdminManageAdminUsersController>()
                .WithLoggedInUser(adminUserMakingChange)
                .WithDatabaseObjects(adminUser, adminUserMakingChange)
                .Build();

            var result = controller.ChangeTypeOfAdminUserPost(adminUser.UserId, new AdminChangeTypeOfAdminUserViewModel
            {
                ReadOnly = readOnly
            });

            Assert.That(result, Is.TypeOf<RedirectToActionResult>());
            Assert.That(adminUser.UserRole, Is.EqualTo(expectedRole));
        }

    }
}