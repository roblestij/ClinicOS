using OS.Infrastructure.Security;

namespace OS.Presentation.UI.Navigation;

public static class NavigationTargetAccess
{
    public static bool IsAlwaysAllowed(string navigationTag) =>
        navigationTag is "Logout" or "Settings";

    public static bool TryGetRequiredAccess(
        string navigationTag,
        out ModuleCode module,
        out PermissionLevel level)
    {
        level = PermissionLevel.Read;

        switch (navigationTag)
        {
            case "Dashboard":
            case "Patients":
            case "MedicalRecords":
            case "PatientChart":
            case "ClinicalEncounter":
            case "ClinicalRiskDashboard":
            case "OutcomeTracking":
                module = ModuleCode.MedicalRecords;
                level = PermissionLevel.Read;
                return true;

            case "LabOrders":
                module = ModuleCode.MedicalRecords;
                level = PermissionLevel.Write;
                return true;

            case "ImagingOrders":
                module = ModuleCode.Imaging;
                level = PermissionLevel.Write;
                return true;

            case "Pharmacy":
                module = ModuleCode.Pharmacy;
                level = PermissionLevel.Read;
                return true;

            case "Appointments":
            case "SurgicalScheduling":
                module = ModuleCode.Appointments;
                level = PermissionLevel.Write;
                return true;

            case "Reports":
            case "ExecutiveDashboard":
                module = ModuleCode.Reports;
                level = PermissionLevel.Read;
                return true;

            case "Products":
                module = ModuleCode.Warehouse;
                level = PermissionLevel.Read;
                return true;

            case "SpecialtyProfiles":
            case "ClinicalTemplates":
            case "SpecialtyMarketplace":
                module = ModuleCode.Specialties;
                level = PermissionLevel.Read;
                return true;

            case "AuthorizedPersonnel":
                module = ModuleCode.UserManagement;
                level = PermissionLevel.Admin;
                return true;

            case "DeviceManagement":
                module = ModuleCode.Licensing;
                level = PermissionLevel.Admin;
                return true;

            case "LegacyMigration":
                module = ModuleCode.Migration;
                level = PermissionLevel.Admin;
                return true;

            case "InteroperabilityAdmin":
                module = ModuleCode.Interoperability;
                level = PermissionLevel.Admin;
                return true;

            case "AuditTrail":
                module = ModuleCode.Audit;
                level = PermissionLevel.Read;
                return true;

            case "ARCOManagement":
                module = ModuleCode.Audit;
                level = PermissionLevel.Read;
                return true;

            case "Reception":
                module = ModuleCode.Appointments;
                level = PermissionLevel.Write;
                return true;

            case "CashierBilling":
                module = ModuleCode.Finance;
                level = PermissionLevel.Write;
                return true;

            default:
                module = default;
                return false;
        }
    }
}
