namespace OS.Infrastructure.Configuration;

internal static class BuildInfo
{
#if CLINICOS_BUILD_DEVELOPER
    public const string DeploymentMode = "SoftDev";
    public const string DeploymentEdition = "Developer";
#elif CLINICOS_BUILD_DEMO
    public const string DeploymentMode = "Demo";
    public const string DeploymentEdition = "Demo";
#elif CLINICOS_BUILD_LAN_ADMIN
    public const string DeploymentMode = "Lan";
    public const string DeploymentEdition = "LanAdmin";
#elif CLINICOS_BUILD_LAN_USER
    public const string DeploymentMode = "Lan";
    public const string DeploymentEdition = "LanUser";
#elif CLINICOS_BUILD_STANDALONE_ADMIN
    public const string DeploymentMode = "Standalone";
    public const string DeploymentEdition = "StandaloneAdmin";
#elif CLINICOS_BUILD_STANDALONE_USER
    public const string DeploymentMode = "Standalone";
    public const string DeploymentEdition = "StandaloneUser";
#elif CLINICOS_BUILD_LAN
    public const string DeploymentMode = "Lan";
    public const string DeploymentEdition = "LanAdmin";
#elif CLINICOS_BUILD_STANDALONE
    public const string DeploymentMode = "Standalone";
    public const string DeploymentEdition = "StandaloneAdmin";
#elif ADMIN_VERSION
    public const string DeploymentMode = "Standalone";
    public const string DeploymentEdition = "StandaloneAdmin";
#elif USER_VERSION
    public const string DeploymentMode = "Standalone";
    public const string DeploymentEdition = "StandaloneUser";
#elif DEMO_VERSION
    public const string DeploymentMode = "Demo";
    public const string DeploymentEdition = "Demo";
#else
    public const string DeploymentMode = "SoftDev";
    public const string DeploymentEdition = "Developer";
#endif
}
