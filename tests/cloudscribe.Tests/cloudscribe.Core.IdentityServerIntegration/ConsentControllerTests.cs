using cloudscribe.Core.Identity;
using cloudscribe.Core.IdentityServerIntegration.Models;
using cloudscribe.Core.IdentityServerIntegration.Mvc;
using cloudscribe.Core.Models;
using IdentityServer4.Models;
using IdentityServer4.Services;
using IdentityServer4.Stores;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Moq;
using System.Threading.Tasks;
using Xunit;

namespace cloudscribe.Core.IdentityServerIntegration.Tests.Controllers
{
    public class ConsentControllerTests
    {
        private Mock<ILogger<ConsentController>> _mockLogger;
        private Mock<IIdentityServerInteractionService> _mockInteraction;
        private Mock<IClientStore> _mockClientStore;
        private Mock<IResourceStore> _mockResourceStore;
        private Mock<IIdentityServerIntegration> _mockIntegration;
        private SiteContext _siteContext;
        private Mock<IStringLocalizer<CloudscribeIds4Resources>> _mockLocalizer;
        private ConsentController _controller;

        public ConsentControllerTests()
        {
            _mockLogger = new Mock<ILogger<ConsentController>>();
            _mockInteraction = new Mock<IIdentityServerInteractionService>();
            _mockClientStore = new Mock<IClientStore>();
            _mockResourceStore = new Mock<IResourceStore>();
            _mockIntegration = new Mock<IIdentityServerIntegration>();
            _mockLocalizer = new Mock<IStringLocalizer<CloudscribeIds4Resources>>();

            _siteContext = new SiteContext(new SiteSettings { SiteFolderName = "" });

            _controller = new ConsentController(
                _mockLogger.Object,
                _mockInteraction.Object,
                _mockClientStore.Object,
                _mockResourceStore.Object,
                _mockIntegration.Object,
                _siteContext,
                _mockLocalizer.Object
            );
        }

        [Fact]
        public async Task Index_Post_Prevent_Open_Redirect()
        {
            // Arrange
            var returnUrl = "http://evil.com";
            var model = new ConsentInputModel
            {
                ReturnUrl = returnUrl,
                Button = "no"
            };

            // Setup EnsureFolderSegmentIfNeeded to return the url as is (simulating valid format or ignored check)
            _mockIntegration.Setup(x => x.EnsureFolderSegmentIfNeeded(It.IsAny<ISiteContext>(), returnUrl))
                .Returns(returnUrl);

            // Setup GetAuthorizationContextAsync to return null (simulating invalid/malicious returnUrl)
            _mockInteraction.Setup(x => x.GetAuthorizationContextAsync(returnUrl))
                .ReturnsAsync((AuthorizationRequest)null);

            // Act
            var result = await _controller.Index(model);

            // Assert
            // After the fix, it should not redirect to the returnUrl if request is null.
            // It should fall through to BuildViewModelAsync, fail to find request, log error, and return Error view.
            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Equal("Error", viewResult.ViewName);
        }
    }
}
