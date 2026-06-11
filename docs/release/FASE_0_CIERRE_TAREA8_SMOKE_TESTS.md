# FASE 0 - TAREA 8: Smoke Tests

## Objective

Ejecutar:
- Arranque
- Login
- Consulta
- Escritura
- Auditoría
- Backup

Entregable: Reporte de resultados.

---

## Smoke Test Suite

### Test 1: Arranque (Startup)

**Objective:** Verify application starts without errors.

**Steps:**
1. Launch ClinicOS executable
2. Observe splash screen
3. Monitor log file
4. Verify no crashes

**Expected Results:**
- [ ] Application executable starts
- [ ] Splash screen appears
- [ ] PostgreSQL process starts
- [ ] Database migrations complete
- [ ] License validation completes
- [ ] No unhandled exceptions
- [ ] Log file created at `%LocalAppData%\SoftwareOS\logs\app.log`
- [ ] Log shows "=== Database Initialization - COMPLETE ==="
- [ ] Log shows "=== PostgreSQL Startup Health Check - SUCCESS ==="
- [ ] Privacy notice window appears
- [ ] No crash dialogs

**Failure Criteria:**
- Application crashes on startup
- PostgreSQL fails to start
- Database migrations fail
- License validation fails (no license file)
- Unhandled exception thrown

**Actual Results:** _BLOCKED - Runtime not functional (PostgreSQL binaries missing)_

---

### Test 2: Login

**Objective:** Verify user can authenticate successfully.

**Steps:**
1. Complete privacy notice acceptance
2. Observe login screen
3. Enter valid username
4. Enter valid password
5. Click login button
6. Observe main shell

**Expected Results:**
- [ ] Login screen appears
- [ ] Username field accepts input
- [ ] Password field accepts input
- [ ] Login button clickable
- [ ] Authentication succeeds
- [ ] UserSession created
- [ ] Inactivity timer starts
- [ ] Main shell (MainWindow) opens
- [ ] Dashboard loads
- [ ] Navigation menu visible
- [ ] User permissions applied
- [ ] No authentication errors

**Failure Criteria:**
- Login screen doesn't appear
- Authentication fails with valid credentials
- Main shell doesn't open
- Session not created
- Permissions not applied

**Actual Results:** _BLOCKED - Runtime not functional (PostgreSQL binaries missing)_

---

### Test 3: Consulta (Read Operation)

**Objective:** Verify data can be read from database.

**Steps:**
1. Navigate to Patients module
2. Click "Load Patients" or view patient list
3. Observe data display
4. Navigate to other modules
5. Verify data loads

**Expected Results:**
- [ ] Patients module accessible
- [ ] Patient list loads
- [ ] Patient data displayed correctly
- [ ] No read errors
- [ ] DbContext query succeeds
- [ ] Data retrieved from PostgreSQL
- [ ] UI renders data without errors
- [ ] Other modules load data successfully
- [ ] No timeout errors
- [ ] No connection errors

**Failure Criteria:**
- Read operations fail
- Connection errors
- Timeout errors
- Data not displayed
- UI rendering errors

**Actual Results:** _BLOCKED - Runtime not functional (PostgreSQL binaries missing)_

---

### Test 4: Escritura (Write Operation)

**Objective:** Verify data can be written to database with valid license.

**Steps:**
1. Navigate to Patients module
2. Click "Add Patient" button
3. Fill in patient details
4. Click save
5. Verify patient saved
6. Navigate to patient list
7. Verify new patient appears

**Expected Results:**
- [ ] "Add Patient" button enabled (valid license)
- [ ] Patient form opens
- [ ] Form accepts input
- [ ] Save button clickable
- [ ] DbContext.SaveChangesAsync() succeeds
- [ ] Data written to PostgreSQL
- [ ] No InvalidOperationException (enforcement)
- [ ] Patient added to database
- [ ] Patient appears in list
- [ ] Audit log entry created
- [ ] No write blocking errors

**Failure Criteria:**
- Write operations blocked
- InvalidOperationException thrown
- Data not saved
- Audit log not created
- Enforcement blocks write

**Actual Results:** _BLOCKED - Runtime not functional (PostgreSQL binaries missing)_

---

### Test 5: Auditoría (Audit)

**Objective:** Verify audit logging works correctly.

**Steps:**
1. Perform write operation (create patient)
2. Navigate to Audit module
3. Load audit logs
4. Verify audit entry exists
5. Check audit entry details
6. Verify integrity

**Expected Results:**
- [ ] Audit module accessible
- [ ] Audit logs load
- [ ] Write operation logged
- [ ] Audit entry includes:
  - [ ] Timestamp
  - [ ] User
  - [ ] Action
  - [ ] Entity type
  - [ ] Entity ID
  - [ ] Changes
- [ ] Audit log integrity verified
- [ ] No audit errors
- [ ] Audit persists to database
- [ ] Audit chain valid (if applicable)

**Failure Criteria:**
- Audit logs not created
- Audit entries missing
- Integrity check fails
- Audit module inaccessible
- Audit persistence fails

**Actual Results:** _BLOCKED - Runtime not functional (PostgreSQL binaries missing)_

---

### Test 6: Backup

**Objective:** Verify backup functionality works.

**Steps:**
1. Navigate to Settings module
2. Locate backup section
3. Click "Create Backup"
4. Wait for backup completion
5. Verify backup file created
6. Verify backup file size > 0

**Expected Results:**
- [ ] Backup section accessible
- [ ] "Create Backup" button enabled
- [ ] Backup starts successfully
- [ ] Backup completes without errors
- [ ] Backup file created in backup directory
- [ ] Backup file size > 0
- [ ] Backup file is valid
- [ ] Backup can be restored (optional test)
- [ ] Backup log entry created
- [ ] No backup errors

**Failure Criteria:**
- Backup fails to start
- Backup fails to complete
- Backup file not created
- Backup file invalid
- Backup errors

**Actual Results:** _BLOCKED - Runtime not functional (PostgreSQL binaries missing)_

---

## Smoke Test Execution Plan

### Prerequisites

1. **PostgreSQL binaries populated**
   - postgres.exe in `Database\bin\`
   - pg_isready.exe in `Database\bin\`
   - All required DLLs present

2. **Valid license file**
   - ClinicOS.key in license directory
   - License signed with V2 certificate
   - License not expired
   - HWID matches current machine

3. **Database initialized**
   - PostgreSQL data directory created
   - Migrations applied
   - Admin user registered

4. **Configuration valid**
   - appsettings.json present
   - Connection strings configured
   - Certificate thumbprint configured

### Execution Order

1. **Test 1: Arranque** - Must pass before continuing
2. **Test 2: Login** - Must pass before continuing
3. **Test 3: Consulta** - Can run in parallel with Test 4
4. **Test 4: Escritura** - Can run in parallel with Test 3
5. **Test 5: Auditoría** - Depends on Test 4
6. **Test 6: Backup** - Independent

### Test Environment

**Configuration:**
- Build: Debug or Release
- Environment: Local development
- Database: PostgreSQL 16.1 embedded
- License: Valid V2-signed license

**Logging:**
- Log file: `%LocalAppData%\SoftwareOS\logs\app.log`
- Monitor log during tests
- Capture log output for each test

**Cleanup:**
- Delete test data after tests
- Reset database if needed
- Clear audit logs if needed

---

## Smoke Test Report Template

### Test Execution Summary

| Test | Status | Duration | Notes |
|------|--------|----------|-------|
| Arranque | ⬜ PASS / ❌ FAIL / ⏸️ BLOCKED | _ seconds | _ |
| Login | ⬜ PASS / ❌ FAIL / ⏸️ BLOCKED | _ seconds | _ |
| Consulta | ⬜ PASS / ❌ FAIL / ⏸️ BLOCKED | _ seconds | _ |
| Escritura | ⬜ PASS / ❌ FAIL / ⏸️ BLOCKED | _ seconds | _ |
| Auditoría | ⬜ PASS / ❌ FAIL / ⏸️ BLOCKED | _ seconds | _ |
| Backup | ⬜ PASS / ❌ FAIL / ⏸️ BLOCKED | _ seconds | _ |

### Overall Result

**Status:** ⬜ ALL PASS / ❌ SOME FAIL / ⏸️ BLOCKED

**Pass Rate:** _ / 6 (_%)

**Blocker:** PostgreSQL binaries missing from source tree

---

## Current Status

**TAREA 8 - Smoke Tests:** DOCUMENTED
- ✅ Smoke test suite defined
- ✅ 6 test cases documented
- ✅ Expected results defined
- ✅ Failure criteria defined
- ✅ Execution plan created
- ✅ Execution order defined
- ✅ Test environment specified
- ✅ Report template created
- ❌ **BLOCKED:** Cannot execute tests (runtime not functional)

**Prerequisites:**
1. Complete PostgreSQL binary population (see RUNTIME_BOOTSTRAP_FIX.md)
2. Obtain valid V2-signed license
3. Initialize database with migrations
4. Register admin user

**Next steps:**
1. Populate PostgreSQL binaries
2. Obtain valid license
3. Execute smoke tests 1-6
4. Document actual results
5. Generate smoke test report
6. Verify all tests pass

---

## Definition of Done for Smoke Tests

Smoke tests considered complete when:
- [ ] All 6 tests executed
- [ ] All tests pass
- [ ] Test report generated
- [ ] No critical errors found
- [ ] Runtime validated as stable
- [ ] Ready for FASE 0 closure
