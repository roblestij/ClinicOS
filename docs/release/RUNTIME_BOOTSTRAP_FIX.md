# Runtime Bootstrap Fix - Root Cause Analysis

## Problem Summary
Application fails at startup because `postgres.exe` is not found, causing PostgreSQL embedded initialization to abort before FASE 0 validation can complete.

## Root Cause Analysis

### Expected Paths (from code)

**Source locations defined in OS.Infrastructure.csproj:**
- `src\Infrastructure\Database\pg_bin\**\*` → copies to `Database\bin\%(RecursiveDir)%(Filename)%(Extension)`
- `..\..\tools\pgsql-portable\**\*` → copies to `Database\%(RecursiveDir)%(Filename)%(Extension)`

**Runtime paths expected by PostgresProcessManager:**
- Bin directory: `{AppContext.BaseDirectory}\Database\bin\`
- postgres.exe: `{AppContext.BaseDirectory}\Database\bin\postgres.exe`
- pg_isready.exe: `{AppContext.BaseDirectory}\Database\bin\pg_isready.exe`

**Runtime paths expected by PostgresStartupHealthCheck:**
- Same as above (uses AppDomain.CurrentDomain.BaseDirectory)

### Actual State (Investigation Results)

**Source directories:**
- `src\Infrastructure\Database\pg_bin\` → contains ONLY `binaries.sha256` (64 bytes)
- `tools\pgsql-portable\` → exists but EMPTY (lib/ and share/ directories are empty)

**Build output directories:**
- `src\Presentation\bin\Debug\net8.0-windows\Database\bin\` → EMPTY
- `src\Presentation\bin\Release\net8.0-windows\Database\bin\` → EMPTY
- All other build output Database/bin directories → EMPTY

### The Problem

The PostgreSQL portable binaries are **missing from the source tree**. The .csproj copy rules expect:
1. `Database\pg_bin\` to contain postgres.exe, pg_isready.exe, and all PostgreSQL binaries
2. OR `tools\pgsql-portable\` to contain the complete PostgreSQL portable distribution

Neither location contains the actual binaries. Only a hash file exists in `pg_bin\`.

### Build Configuration Analysis

**OS.Infrastructure.csproj (lines 28-43):**
```xml
<None Include="Database\pg_bin\**\*">
  <Link>Database\bin\%(RecursiveDir)%(Filename)%(Extension)</Link>
  <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
</None>
<None Include="..\..\tools\pgsql-portable\**\*">
  <Link>Database\%(RecursiveDir)%(Filename)%(Extension)</Link>
  <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
</None>
```

**OS.Presentation.csproj (lines 89-95):**
```xml
<Target Name="ValidatePostgresPortableForDistributablePublish" BeforeTargets="Publish" Condition="'$(Configuration)' != 'Debug' And '$(Configuration)' != 'Release'">
  <Error Condition="!Exists('..\Infrastructure\Database\pg_bin\postgres.exe')" Text="PostgreSQL portable is incomplete..." />
  <Error Condition="!Exists('..\Infrastructure\Database\pg_bin\pg_isready.exe')" Text="PostgreSQL portable is incomplete..." />
  ...
</Target>
```

The validation target only runs for non-Debug/Release configurations, so it doesn't catch the missing binaries during development builds.

## Changes Made (Minimal Bootstrap Fix)

### 1. Added Bootstrap Logging to PostgresProcessManager.cs
- Logs AppContext.BaseDirectory
- Logs all expected paths (bin, data, certificates)
- Logs whether postgres.exe and pg_isready.exe exist
- Improved error messages with full paths

### 2. Added Bootstrap Logging to PostgresStartupHealthCheck.cs
- Logs base directory and runtime paths
- Logs binary existence checks
- Logs startup process stages
- Improved error messages with expected paths

### 3. Added Bootstrap Logging to InfrastructureServiceExtensions.cs
- Logs database initialization start
- Logs AppContext.BaseDirectory
- Logs data directory initialization
- Logs PostgreSQL process manager startup
- Changed exception handling from Warning to Error + re-throw (to surface the issue)

## Required Action to Fix

### Option 1: Populate tools\pgsql-portable\ (Recommended)
Download PostgreSQL portable binaries for Windows and extract to `tools\pgsql-portable\`:
- Get PostgreSQL 15.x or 16.x for Windows (x64)
- Extract all binaries to `tools\pgsql-portable\bin\`
- Extract share/ and lib/ directories to `tools\pgsql-portable\`
- The .csproj copy rules will then copy them to the correct output location

### Option 2: Populate src\Infrastructure\Database\pg_bin\
Place PostgreSQL binaries directly in `src\Infrastructure\Database\pg_bin\`:
- postgres.exe
- pg_isready.exe
- pg_ctl.exe
- initdb.exe
- All required DLLs
- Create matching directory structure for lib/ and share/

### Option 3: Use Git LFS (If binaries were previously tracked)
If the binaries were in Git LFS but not pulled:
- Run `git lfs pull` to fetch LFS files
- Verify binaries appear in the expected locations

## Validation Steps After Fix

1. **Build the project:**
   ```bash
   dotnet build src/Presentation/OS.Presentation.csproj
   ```

2. **Verify binaries in output:**
   - Check `src\Presentation\bin\Debug\net8.0-windows\Database\bin\postgres.exe` exists
   - Check `src\Presentation\bin\Debug\net8.0-windows\Database\bin\pg_isready.exe` exists

3. **Run the application:**
   - Check logs for "=== PostgreSQL Bootstrap - Path Validation SUCCESS ==="
   - Check logs for "=== PostgreSQL Startup Health Check - SUCCESS ==="
   - Verify application opens splash screen

4. **Check log file:**
   - Logs are written to: `%LocalAppData%\SoftwareOS\logs\app.log`
   - Review bootstrap section for path resolution details

## Temporary Logging Location

Bootstrap logs are now written to:
- **File:** `%LocalAppData%\SoftwareOS\logs\app.log`
- **Debug output:** Visual Studio Output window (if running in debugger)

Look for log entries starting with:
- `=== PostgreSQL Bootstrap - Path Validation ===`
- `=== PostgreSQL Startup Health Check - BEGIN ===`
- `=== Database Initialization - BEGIN ===`

## Next Steps After Runtime is Functional

Once PostgreSQL binaries are in place and runtime boots successfully:
1. Validate FASE 0 items (licensing, enforcement, readonly, certificates, smoke tests)
2. Create stable runtime snapshot
3. Then proceed to FASE 1 operational stabilization

## Notes

- NO massive refactoring was done (per requirements)
- NO recovery system, observability, or migration changes
- Only minimal bootstrap logging and error message improvements
- The core issue is missing PostgreSQL binaries in the source tree
