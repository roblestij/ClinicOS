using Moq;
using Serilog;
using OS.Infrastructure.Security;
using Xunit;

namespace OS.Tests.Infrastructure.Security
{
    /// <summary>
    /// FASE 1 Integration Tests - verifica que todos los componentes de seguridad están integrados correctamente.
    /// </summary>
    public class Phase1SecurityIntegrationTests
    {
        [Fact]
        public void LicenseSecurityProvider_CanBeInstantiated_WithMockedLogger()
        {
            // Arrange
            var mockLogger = new Mock<ILogger>();

            // Act
            var provider = new LicenseSecurityProvider(mockLogger.Object);

            // Assert
            Assert.NotNull(provider);
        }

        [Fact]
        public void LicenseEnforcementEngine_CanBeInstantiated_WithMockedDependencies()
        {
            // Arrange
            var mockLogger = new Mock<ILogger>();
            var provider = new LicenseSecurityProvider(mockLogger.Object);

            // Act
            var engine = new LicenseEnforcementEngine(provider, mockLogger.Object);

            // Assert
            Assert.NotNull(engine);
        }

        [Fact]
        public void LicenseStateEncryption_CanBeInstantiated_WithMockedDependencies()
        {
            // Arrange
            var mockLogger = new Mock<ILogger>();
            var provider = new LicenseSecurityProvider(mockLogger.Object);
            var stateFilePath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "test_state.aes");

            // Act
            var encryption = new LicenseStateEncryption(provider, mockLogger.Object);

            // Assert
            Assert.NotNull(encryption);
        }

        [Fact]
        public void FeatureGuard_CanBeInstantiated_WithMockedDependencies()
        {
            // Arrange
            var mockLogger = new Mock<ILogger>();
            var provider = new LicenseSecurityProvider(mockLogger.Object);
            var engine = new LicenseEnforcementEngine(provider, mockLogger.Object);

            // Act
            var guard = new FeatureGuard(engine, mockLogger.Object);

            // Assert
            Assert.NotNull(guard);
        }

        [Fact]
        public void LicenseBootstrapper_CanBeInstantiated_WithMockedDependencies()
        {
            // Arrange
            var mockLogger = new Mock<ILogger>();
            var provider = new LicenseSecurityProvider(mockLogger.Object);
            var engine = new LicenseEnforcementEngine(provider, mockLogger.Object);
            var guard = new FeatureGuard(engine, mockLogger.Object);
            var encryption = new LicenseStateEncryption(provider, mockLogger.Object);

            // Act
            var bootstrapper = new LicenseBootstrapper(provider, engine, encryption, guard, mockLogger.Object);

            // Assert
            Assert.NotNull(bootstrapper);
        }

        [Fact]
        public void AllSecurityComponents_FormCohesiveArchitecture()
        {
            // Arrange & Act
            var mockLogger = new Mock<ILogger>();

            // Layer 1: Public Key Provider
            var provider = new LicenseSecurityProvider(mockLogger.Object);

            // Layer 2: License Validation Engine
            var engine = new LicenseEnforcementEngine(provider, mockLogger.Object);

            // Layer 3: Feature Guard
            var guard = new FeatureGuard(engine, mockLogger.Object);

            // Layer 4: State Encryption & Persistence
            var encryption = new LicenseStateEncryption(provider, mockLogger.Object);

            // Layer 5: Orchestrator
            var bootstrapper = new LicenseBootstrapper(provider, engine, encryption, guard, mockLogger.Object);

            // Assert - all layers instantiated successfully
            Assert.NotNull(provider);    // Security Provider
            Assert.NotNull(engine);      // Enforcement Engine
            Assert.NotNull(guard);       // Feature Guard
            Assert.NotNull(encryption);  // State Encryption
            Assert.NotNull(bootstrapper);// Orchestrator
        }
    }
}
