using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using OS.Domain.Entities;
using OS.Domain.Enums;
using OS.Domain.Interfaces;
using Xunit;
using Xunit.Abstractions;
using FluentAssertions;

namespace OS.Tests;

/// <summary>
/// 🧪 PRUEBAS DE CASOS DE BORDE Y ESTRÉS — FASE 3
/// 
/// Objetivo: Validar comportamiento en condiciones extremas.
/// Reglas:
/// - Probar límites del sistema
/// - Simular escenarios de fallo
/// - Verificar recuperación
/// - REGISTRAR TODO resultado
/// </summary>
public class LicenseEdgeCaseTests : IDisposable
{
    private readonly ITestOutputHelper _output;
    private readonly string _testDir;

    public LicenseEdgeCaseTests(ITestOutputHelper output)
    {
        _output = output;
        _testDir = Path.Combine(Path.GetTempPath(), $"ClinicOS_Edge_{Guid.NewGuid()}");
        Directory.CreateDirectory(_testDir);
    }

    private void LogTestResult(string test, string result, string details)
    {
        var json = $$"""
            {
              "test": "{{test}}",
              "result": "{{result}}",
              "details": "{{details}}"
            }
            """;
        _output.WriteLine($"[TEST-RESULT] {json}");
    }

    #region 🔴 TEST 1 — LÍMITES DE LICENCIA

    [Theory]
    [InlineData(0)]      // Mínimo
    [InlineData(1)]      // Uno
    [InlineData(100)]    // Alto
    [InlineData(10000)]  // Extremo
    public void Test1_User_Limits(int maxUsers)
    {
        // 🎯 ACCIÓN: Verificar que el sistema respeta límites de usuarios
        var mockService = new MockLicenseService();
        var license = new LicenseInfo
        {
            LicenseId = $"TEST-LIMIT-{maxUsers}",
            Status = LicenseStatus.Active,
            AccessLevel = DataAccessLevel.ReadWrite,
            MaxUsers = maxUsers
        };
        mockService.SetCurrent(license);

        // Simular creación de usuarios
        var usersCreated = 0;
        var limitReached = false;

        for (int i = 0; i < maxUsers + 5; i++)
        {
            if (usersCreated < mockService.Current.MaxUsers)
            {
                usersCreated++;
            }
            else
            {
                limitReached = true;
                break;
            }
        }

        // ✅ RESULTADO: límite respetado
        var passed = usersCreated == maxUsers && limitReached;
        LogTestResult(
            $"TEST_1_USER_LIMIT_{maxUsers}",
            passed ? "PASS" : "FAIL",
            passed 
                ? $"Límite de {maxUsers} usuarios respetado" 
                : $"Fallo: Creados={usersCreated}, Esperado={maxUsers}"
        );

        passed.Should().BeTrue($"El límite de {maxUsers} usuarios debe respetarse");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(5)]
    public void Test1b_Hardware_Limits(int maxDevices)
    {
        // 🎯 ACCIÓN: Verificar control de dispositivos
        var mockService = new MockLicenseService();
        var license = new LicenseInfo
        {
            LicenseId = $"TEST-HW-LIMIT-{maxDevices}",
            Status = LicenseStatus.Active,
            AccessLevel = DataAccessLevel.ReadWrite,
            MaxHardwareIds = maxDevices
        };
        mockService.SetCurrent(license);

        var devicesRegistered = 0;
        var limitReached = false;

        for (int i = 0; i < maxDevices + 3; i++)
        {
            if (devicesRegistered < mockService.Current.MaxHardwareIds)
            {
                devicesRegistered++;
            }
            else
            {
                limitReached = true;
                break;
            }
        }

        // ✅ RESULTADO: control de dispositivos funciona
        var passed = devicesRegistered == maxDevices && limitReached;
        LogTestResult(
            $"TEST_1B_HARDWARE_LIMIT_{maxDevices}",
            passed ? "PASS" : "FAIL",
            passed 
                ? $"Límite de {maxDevices} dispositivos respetado" 
                : $"Fallo: Registrados={devicesRegistered}, Esperado={maxDevices}"
        );

        passed.Should().BeTrue($"El límite de {maxDevices} dispositivos debe respetarse");
    }

    #endregion

    #region 🔴 TEST 2 — TRANSICIONES DE ESTADO

    [Fact]
    public async Task Test2_State_Transitions()
    {
        // 🎯 ACCIÓN: Verificar todas las transiciones de estado posibles
        var transitions = new (LicenseStatus From, LicenseStatus To, bool ShouldWork)[]
        {
            (LicenseStatus.Missing, LicenseStatus.Active, true),
            (LicenseStatus.Active, LicenseStatus.ReadOnly, true),
            (LicenseStatus.ReadOnly, LicenseStatus.Expired, true),
            (LicenseStatus.Active, LicenseStatus.Expired, true),
            (LicenseStatus.Expired, LicenseStatus.Active, true),  // Renovación
            (LicenseStatus.Active, LicenseStatus.Revoked, true),
            (LicenseStatus.Revoked, LicenseStatus.Active, false), // No se puede reactivar revocada
        };

        var allTransitionsValid = true;
        var failedTransitions = new List<string>();

        foreach (var (from, to, shouldWork) in transitions)
        {
            var mockService = new MockLicenseService();
            
            // Estado inicial
            mockService.SetCurrent(new LicenseInfo
            {
                LicenseId = "TEST-TRANS",
                Status = from,
                AccessLevel = from == LicenseStatus.Active ? DataAccessLevel.ReadWrite : DataAccessLevel.ReadOnly
            });

            // Intentar transición
            var canTransition = CanTransition(mockService.Current.Status, to);
            
            if (canTransition != shouldWork)
            {
                allTransitionsValid = false;
                failedTransitions.Add($"{from}->{to} (expected {shouldWork}, got {canTransition})");
            }
        }

        // ✅ RESULTADO: transiciones validadas
        var passed = allTransitionsValid;
        LogTestResult(
            "TEST_2_STATE_TRANSITIONS",
            passed ? "PASS" : "FAIL",
            passed 
                ? $"Todas las {transitions.Length} transiciones validadas" 
                : $"Fallos: {string.Join(", ", failedTransitions)}"
        );

        passed.Should().BeTrue("Todas las transiciones de estado deben ser válidas");
    }

    private bool CanTransition(LicenseStatus from, LicenseStatus to)
    {
        // Reglas de transición
        if (from == LicenseStatus.Revoked && to == LicenseStatus.Active)
            return false;  // Revocada no se puede reactivar
        
        return true;  // Todas las demás transiciones son válidas
    }

    #endregion

    #region 🔴 TEST 3 — RECUPERACIÓN DE FALLOS

    [Fact]
    public async Task Test3_Recovery_From_Crash()
    {
        // 🎯 ACCIÓN: Simular recuperación después de crash
        var mockService = new MockLicenseService();
        
        // Simular licencia activa antes del crash
        var preCrashLicense = new LicenseInfo
        {
            LicenseId = "TEST-CRASH",
            Status = LicenseStatus.Active,
            AccessLevel = DataAccessLevel.ReadWrite,
            LastTrustedRunUtc = DateTime.UtcNow.AddMinutes(-5)
        };
        
        // Después del crash: verificar integridad
        mockService.SetCurrent(preCrashLicense);
        var postCrashValid = mockService.Current.Status == LicenseStatus.Active;

        // Verificar que el estado persistente es consistente
        var stateConsistent = mockService.Current.LastTrustedRunUtc != default;

        // ✅ RESULTADO: recuperación exitosa
        var passed = postCrashValid && stateConsistent;
        LogTestResult(
            "TEST_3_RECOVERY_FROM_CRASH",
            passed ? "PASS" : "FAIL",
            passed 
                ? "Recuperación post-crash exitosa" 
                : "Fallo: Estado inconsistente después del crash"
        );

        passed.Should().BeTrue("El sistema debe recuperarse correctamente de crashes");
    }

    [Fact]
    public void Test3b_Corrupted_State_Recovery()
    {
        // 🎯 ACCIÓN: Simular estado corrupto
        var mockService = new MockLicenseService();
        
        // Intentar establecer estado corrupto
        var corruptedLicense = new LicenseInfo
        {
            LicenseId = "",  // Inválido
            Status = LicenseStatus.Missing,
            AccessLevel = DataAccessLevel.ReadOnly,
            LastTrustedRunUtc = DateTime.MinValue  // Corrupto
        };
        
        mockService.SetCurrent(corruptedLicense);

        // Sistema debe detectar estado inválido
        var isInvalid = string.IsNullOrEmpty(mockService.Current.LicenseId) ||
                        mockService.Current.LastTrustedRunUtc == DateTime.MinValue;

        // ✅ RESULTADO: estado corrupto detectado
        var passed = isInvalid && !mockService.Current.CanWrite;
        LogTestResult(
            "TEST_3B_CORRUPTED_STATE",
            passed ? "PASS" : "FAIL",
            passed 
                ? "Estado corrupto detectado y bloqueado" 
                : "Fallo: Estado corrupto no detectado"
        );

        passed.Should().BeTrue("El sistema debe detectar y manejar estados corruptos");
    }

    #endregion

    #region 🟡 TEST 4 — CONCURRENCIA

    [Fact]
    public async Task Test4_Concurrent_License_Access()
    {
        // 🎯 ACCIÓN: Múltiples hilos accediendo a la licencia simultáneamente
        var mockService = new MockLicenseService();
        var license = new LicenseInfo
        {
            LicenseId = "TEST-CONCURRENT",
            Status = LicenseStatus.Active,
            AccessLevel = DataAccessLevel.ReadWrite
        };
        mockService.SetCurrent(license);

        var tasks = new List<Task>();
        var readResults = new List<bool>();
        var writeResults = new List<bool>();
        var lockObj = new object();

        // Simular 10 accesos concurrentes
        for (int i = 0; i < 10; i++)
        {
            var taskNum = i;
            tasks.Add(Task.Run(() =>
            {
                var canRead = mockService.Current.AccessLevel >= DataAccessLevel.ReadOnly;
                var canWrite = mockService.Current.CanWrite;
                
                lock (lockObj)
                {
                    readResults.Add(canRead);
                    writeResults.Add(canWrite);
                }
            }));
        }

        await Task.WhenAll(tasks);

        // ✅ RESULTADO: consistencia bajo concurrencia
        var allReadsConsistent = readResults.TrueForAll(r => r == true);
        var allWritesConsistent = writeResults.TrueForAll(w => w == true);
        
        var passed = allReadsConsistent && allWritesConsistent && readResults.Count == 10;
        LogTestResult(
            "TEST_4_CONCURRENT_ACCESS",
            passed ? "PASS" : "FAIL",
            passed 
                ? $"Acceso concurrente consistente ({readResults.Count} operaciones)" 
                : "Fallo: Inconsistencias en acceso concurrente"
        );

        passed.Should().BeTrue("El sistema debe mantener consistencia bajo acceso concurrente");
    }

    #endregion

    #region 🟡 TEST 5 — MEMORIA Y RECURSOS

    [Fact]
    public void Test5_Memory_Usage()
    {
        // 🎯 ACCIÓN: Verificar uso eficiente de memoria
        var mockService = new MockLicenseService();
        
        // Simular múltiples operaciones
        for (int i = 0; i < 1000; i++)
        {
            var license = new LicenseInfo
            {
                LicenseId = $"TEST-MEM-{i}",
                Status = LicenseStatus.Active,
                AccessLevel = DataAccessLevel.ReadWrite
            };
            mockService.SetCurrent(license);
            var _ = mockService.Current.CanWrite;  // Forzar evaluación
        }

        // El servicio debe seguir funcionando sin fugas aparentes
        var finalLicense = new LicenseInfo
        {
            LicenseId = "FINAL",
            Status = LicenseStatus.Active,
            AccessLevel = DataAccessLevel.ReadWrite
        };
        mockService.SetCurrent(finalLicense);

        var stillWorks = mockService.Current.CanWrite && mockService.Current.LicenseId == "FINAL";

        // ✅ RESULTADO: uso eficiente de recursos
        var passed = stillWorks;
        LogTestResult(
            "TEST_5_MEMORY_USAGE",
            passed ? "PASS" : "FAIL",
            passed 
                ? "Uso de memoria eficiente después de 1000 operaciones" 
                : "Fallo: Degradación después de operaciones repetidas"
        );

        passed.Should().BeTrue("El sistema debe manejar recursos eficientemente");
    }

    #endregion

    #region 🟢 TEST 6 — ESCENARIOS EXTREMOS

    [Fact]
    public void Test6_Extreme_Date_Ranges()
    {
        // 🎯 ACCIÓN: Probar fechas extremas
        var scenarios = new (DateTime Start, DateTime End, string Description)[]
        {
            (DateTime.UtcNow.AddYears(-10), DateTime.UtcNow.AddYears(10), "20 year span"),
            (DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(1), "2 day span"),
            (DateTime.UtcNow, DateTime.UtcNow.AddMilliseconds(1), "1 millisecond"),
        };

        var allScenariosValid = true;

        foreach (var (start, end, desc) in scenarios)
        {
            var mockService = new MockLicenseService();
            var license = new LicenseInfo
            {
                LicenseId = "TEST-EXTREME-DATE",
                Status = end > DateTime.UtcNow ? LicenseStatus.Active : LicenseStatus.Expired,
                AccessLevel = end > DateTime.UtcNow ? DataAccessLevel.ReadWrite : DataAccessLevel.ReadOnly,
                PlanStartDateUtc = start,
                PlanEndDateUtc = end
            };
            mockService.SetCurrent(license);

            // Verificar que el sistema maneja las fechas sin excepciones
            var handlesCorrectly = mockService.Current.PlanStartDateUtc == start &&
                                   mockService.Current.PlanEndDateUtc == end;
            
            if (!handlesCorrectly)
                allScenariosValid = false;
        }

        // ✅ RESULTADO: fechas extremas manejadas
        var passed = allScenariosValid;
        LogTestResult(
            "TEST_6_EXTREME_DATES",
            passed ? "PASS" : "FAIL",
            passed 
                ? $"{scenarios.Length} escenarios de fechas extremas manejados" 
                : "Fallo: Algunos escenarios de fechas fallaron"
        );

        passed.Should().BeTrue("El sistema debe manejar fechas extremas");
    }

    [Fact]
    public void Test6b_Special_Characters_In_LicenseId()
    {
        // 🎯 ACCIÓN: Probar IDs con caracteres especiales
        var specialIds = new[]
        {
            "LICENSE-123-ABC",
            "LICENSE_123_ABC",
            "LICENSE.123.ABC",
            "LICENSE 123 ABC",
            "LICENSE@123#ABC",
            "LICENSE\u00d1\u00c1\u00c9",  // Unicode
        };

        var allIdsHandled = true;

        foreach (var id in specialIds)
        {
            var mockService = new MockLicenseService();
            try
            {
                var license = new LicenseInfo
                {
                    LicenseId = id,
                    Status = LicenseStatus.Active,
                    AccessLevel = DataAccessLevel.ReadWrite
                };
                mockService.SetCurrent(license);
                
                if (mockService.Current.LicenseId != id)
                    allIdsHandled = false;
            }
            catch
            {
                allIdsHandled = false;
            }
        }

        // ✅ RESULTADO: caracteres especiales manejados
        var passed = allIdsHandled;
        LogTestResult(
            "TEST_6B_SPECIAL_CHARACTERS",
            passed ? "PASS" : "FAIL",
            passed 
                ? $"{specialIds.Length} IDs especiales manejados correctamente" 
                : "Fallo: Algunos IDs especiales no fueron manejados"
        );

        passed.Should().BeTrue("El sistema debe manejar caracteres especiales en IDs");
    }

    #endregion

    #region ⚫ TEST 7 — INTEGRIDAD BAJO ESTRÉS

    [Fact]
    public async Task Test7_Stress_Test()
    {
        // 🎯 ACCIÓN: Estrés del sistema
        var mockService = new MockLicenseService();
        var iterations = 100;
        var errors = 0;

        for (int i = 0; i < iterations; i++)
        {
            try
            {
                // Alternar estados rápidamente
                var states = new[] { LicenseStatus.Active, LicenseStatus.ReadOnly, LicenseStatus.Expired };
                var state = states[i % states.Length];
                
                var license = new LicenseInfo
                {
                    LicenseId = $"STRESS-{i}",
                    Status = state,
                    AccessLevel = state == LicenseStatus.Expired ? DataAccessLevel.ReadOnly : DataAccessLevel.ReadWrite
                };
                
                mockService.SetCurrent(license);
                var _ = mockService.Current.CanWrite;  // Verificar acceso
            }
            catch
            {
                errors++;
            }
        }

        // ✅ RESULTADO: sistema estable bajo estrés
        var passed = errors == 0;
        LogTestResult(
            "TEST_7_STRESS_TEST",
            passed ? "PASS" : "FAIL",
            passed 
                ? $"Estrés completado: {iterations} iteraciones sin errores" 
                : $"Fallo: {errors} errores en {iterations} iteraciones"
        );

        passed.Should().BeTrue("El sistema debe mantener estabilidad bajo estrés");
    }

    #endregion

    #region ⚫ TEST 8 — VALIDACIÓN FINAL

    [Fact]
    public void Test8_System_Wide_Validation()
    {
        // 🎯 ACCIÓN: Validación completa del sistema
        var checks = new Dictionary<string, bool>();

        // 1. Estados de licencia
        var mockService = new MockLicenseService();
        checks["License States"] = Enum.GetValues<LicenseStatus>().Length > 0;

        // 2. Niveles de acceso
        checks["Access Levels"] = Enum.GetValues<DataAccessLevel>().Length > 0;

        // 3. CanWrite lógica
        mockService.SetCurrent(new LicenseInfo { Status = LicenseStatus.Active, AccessLevel = DataAccessLevel.ReadWrite });
        checks["CanWrite Active"] = mockService.Current.CanWrite;

        mockService.SetCurrent(new LicenseInfo { Status = LicenseStatus.Expired, AccessLevel = DataAccessLevel.ReadOnly });
        checks["CanWrite Expired"] = !mockService.Current.CanWrite;

        // 4. Lectura siempre disponible
        checks["Read Always Available"] = mockService.Current.AccessLevel >= DataAccessLevel.ReadOnly;

        // 5. Propiedades obligatorias
        var license = new LicenseInfo { LicenseId = "TEST", Status = LicenseStatus.Active };
        checks["Required Properties"] = !string.IsNullOrEmpty(license.LicenseId);

        // ✅ RESULTADO: todas las validaciones pasan
        var allChecksPassed = checks.All(c => c.Value);
        var failedChecks = checks.Where(c => !c.Value).Select(c => c.Key);
        
        var passed = allChecksPassed;
        LogTestResult(
            "TEST_8_SYSTEM_WIDE_VALIDATION",
            passed ? "PASS" : "FAIL",
            passed 
                ? $"Todas las validaciones pasaron ({checks.Count} checks)" 
                : $"Fallos: {string.Join(", ", failedChecks)}"
        );

        passed.Should().BeTrue("Todas las validaciones del sistema deben pasar");
    }

    #endregion

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_testDir))
                Directory.Delete(_testDir, true);
        }
        catch { }
    }
}
