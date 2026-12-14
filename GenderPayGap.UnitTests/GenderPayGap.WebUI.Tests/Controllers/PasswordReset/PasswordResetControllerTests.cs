using GenderPayGap.Core;
using GenderPayGap.Database;
using GenderPayGap.Database.Models;
using GenderPayGap.Extensions;
using GenderPayGap.WebUI.Controllers.Account;
using GenderPayGap.WebUI.ErrorHandling;
using GenderPayGap.WebUI.Helpers;
using GenderPayGap.WebUI.Models.Account;
using GenderPayGap.WebUI.Services;
using GenderPayGap.WebUI.Tests.Builders;
using GenderPayGap.WebUI.Tests.TestHelpers;

namespace GenderPayGap.WebUI.Tests.Controllers.PasswordReset
{
    [TestFixture]
    [SetCulture("en-GB")]
    public class PasswordResetControllerTests
    {

        [SetUp]
        public void BeforeEach()
        {
            UiTestHelper.SetDefaultEncryptionKeys();
        }

        [Test]
        [Description("POST: Password reset email is sent when valid email address is provided")]
        public void POST_Password_Reset_Email_Is_Sent_When_Valid_Email_Address_Is_Provided()
        {
            // Arrange
            User user = new UserBuilder().WithEmailAddress("user@test.com").Build();

            var controllerBuilder = new ControllerBuilder<PasswordResetController>();
            var controller = controllerBuilder
                .WithDatabaseObjects(user)
                .WithMockUriHelper()
                .Build();
            
            // Act
            controller.PasswordResetPost(new PasswordResetViewModel
            {
                EmailAddress = "user@test.com"
            });

            // Assert
            Assert.That(controllerBuilder.EmailsSent.Count, Is.EqualTo(1));

            var email = controllerBuilder.EmailsSent.FirstOrDefault();
            Assert.That(email, Is.Not.Null);
            Assert.That(email.TemplateId, Is.EqualTo(EmailTemplates.SendResetPasswordVerificationEmail));
            Assert.That(email.EmailAddress, Is.EqualTo(user.EmailAddress));
        }
        
        [Test]
        [Description("POST: Password reset email is not sent when one has been sent within last 10 minutes")]
        public void POST_Password_Reset_Email_Is_Not_Sent_When_One_Has_Been_Sent_Within_Last_10_Minutes()
        {
            // Arrange
            User user = new UserBuilder().WithEmailAddress("user@test.com").WithPasswordResetCode("code", VirtualDateTime.Now.AddMinutes(-2)).Build();

            var controllerBuilder = new ControllerBuilder<PasswordResetController>();
            var controller = controllerBuilder
                .WithDatabaseObjects(user)
                .WithMockUriHelper()
                .Build();

            // Act
            Assert.Throws<UserRecentlySentPasswordResetEmailWithoutChangingPasswordException>(() => controller.PasswordResetPost(new PasswordResetViewModel
            {
                EmailAddress = "user@test.com"
            }));
        }
        
        [Test]
        [Description("POST: Password reset email is not sent when there is no user with email address provided")]
        public void POST_Password_Reset_Email_Is_Not_Sent_When_There_Is_No_User_With_Email_Address_Provided()
        {
            // Arrange
            User user = new UserBuilder().WithEmailAddress("user@test.com").Build();

            var controllerBuilder = new ControllerBuilder<PasswordResetController>();
            var controller = controllerBuilder
                .WithDatabaseObjects(user)
                .WithMockUriHelper()
                .Build();
            
            // Act
            controller.PasswordResetPost(new PasswordResetViewModel
            {
                EmailAddress = "anotheruser@test.com"
            });

            // Assert
            Assert.That(controllerBuilder.EmailsSent, Is.Empty);
        }
        
        [Test]
        [Description("POST: Valid reset code in URL allows user to change their password")]
        public void POST_Valid_Reset_Code_In_URL_Allows_User_To_Change_Their_Password()
        {
            // Arrange
            User user = new UserBuilder().WithPasswordResetCode("code").Build();

            var controllerBuilder = new ControllerBuilder<PasswordResetController>();
            var controller = controllerBuilder
                .WithDatabaseObjects(user)
                .WithMockUriHelper()
                .Build();
            
            // Act
            controller.ChooseNewPasswordPost(new ChooseNewPasswordViewModel { ResetCode = "code", NewPassword = "NewPassword1", ConfirmNewPassword = "NewPassword1"});

            // Assert
            Assert.That(user.PasswordHash, Is.EqualTo(PasswordHelper.GetPBKDF2("NewPassword1", Convert.FromBase64String(user.Salt))));
            Assert.That(user.PasswordResetCode, Is.Null);

            Assert.That(controllerBuilder.EmailsSent.Count, Is.EqualTo(1));

            var email = controllerBuilder.EmailsSent.FirstOrDefault();
            Assert.That(email, Is.Not.Null);
            Assert.That(email.TemplateId, Is.EqualTo(EmailTemplates.SendResetPasswordCompletedEmail));

            var auditLogs = controllerBuilder.DataRepository.GetAll<AuditLog>();
            Assert.That(auditLogs.Count(), Is.EqualTo(1));

            var log = auditLogs.FirstOrDefault();
            Assert.That(log, Is.Not.Null);
            Assert.That(log.Action, Is.EqualTo(AuditedAction.UserChangePassword));
        }
        
        [Test]
        [Description("POST: Not providing reset code in URL gives PageNotFoundException")]
        public void POST_Not_Providing_Reset_Code_In_URL_Gives_PageNotFoundException()
        {
            // Arrange
            User user = new UserBuilder().WithPasswordResetCode("code").Build();

            var controllerBuilder = new ControllerBuilder<PasswordResetController>();
            var controller = controllerBuilder
                .WithDatabaseObjects(user)
                .WithMockUriHelper()
                .Build();

            // Act
            var requestViewModel = new ChooseNewPasswordViewModel { ResetCode = null /* reset code not provided */, NewPassword = "NewPassword1", ConfirmNewPassword = "NewPassword1"};
            Action action = () => controller.ChooseNewPasswordPost(requestViewModel);

            // Assert
            Assert.Throws<PageNotFoundException>(action);
        }
        
        [Test]
        [Description("POST: Using expired reset code gives PasswordResetCodeExpiredException")]
        public void POST_Using_Expired_Reset_Code_Gives_PasswordResetCodeExpiredException()
        {
            // Arrange
            User user = new UserBuilder().WithPasswordResetCode("code", VirtualDateTime.Now.AddDays(-10)).Build();

            var controllerBuilder = new ControllerBuilder<PasswordResetController>();
            var controller = controllerBuilder
                .WithDatabaseObjects(user)
                .WithMockUriHelper()
                .Build();

            // Assert
            Assert.Throws<PasswordResetCodeExpiredException>(() => controller.ChooseNewPasswordPost(new ChooseNewPasswordViewModel { ResetCode = "code", NewPassword = "NewPassword1", ConfirmNewPassword = "NewPassword1"}));
        }

    }
}
