namespace OS.Infrastructure.Configuration;

public sealed class NavigationEditionGate : INavigationEditionGate
{
    private readonly IDeploymentModeService _deployment;

    public NavigationEditionGate(IDeploymentModeService deployment)
    {
        _deployment = deployment ?? throw new ArgumentNullException(nameof(deployment));
    }

    public bool CanNavigate(string navigationTag)
    {
        var caps = _deployment.Capabilities;

        // Always-allowed navigation
        if (navigationTag is "Logout" or "Settings")
            return true;

        // Admin-only modules: must never appear in User / Demo builds
        if (navigationTag is "LegacyMigration")
            return caps.AllowsDataMigration && caps.IsAdminEdition;

        if (navigationTag is "InteroperabilityAdmin")
            return caps.AllowsInteroperabilityAdmin && caps.IsAdminEdition;

        if (navigationTag is "DeviceManagement")
            return caps.AllowsLicensingAdministration && caps.IsAdminEdition;

        if (navigationTag is "AuthorizedPersonnel")
            return caps.AllowsUserManagement && caps.IsAdminEdition;

        if (navigationTag is "Products")
            return caps.IsAdminEdition;

        // Reports & executive dashboard: admin-only in this edition model
        if (navigationTag is "Reports" or "ExecutiveDashboard")
            return caps.IsAdminEdition;

        // Clinical modules: available to any edition that allows clinical operations
        // (Admin, LanUser, StandaloneUser). Demo has AllowsClinicalOperations = true (read-only).
        if (navigationTag is "Dashboard"
                or "Patients"
                or "Appointments"
                or "MedicalRecords"
                or "LabOrders"
                or "ImagingOrders"
                or "Pharmacy"
                or "ClinicalEncounter"
                or "SpecialtyProfiles"
                or "ClinicalTemplates"
                or "SpecialtyMarketplace"
                or "SurgicalScheduling"
                or "ClinicalRiskDashboard"
                or "OutcomeTracking"
                or "PatientChart")
            return caps.AllowsClinicalOperations || caps.IsAdminEdition;

        // Deny-by-default: unknown tags are blocked unless explicitly whitelisted above.
        // This prevents future navigation leaks when new pages are added without updating this gate.
        return false;
    }
}
