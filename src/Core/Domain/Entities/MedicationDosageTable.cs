using OS.Domain.Common;

namespace OS.Domain.Entities;

/// <summary>
/// Tabla de dosificación de medicamentos por sexo, peso y talla.
/// Permite cálculo automático de dosis según parámetros del paciente.
/// </summary>
public class MedicationDosageTable : AggregateRoot
{
    /// <summary>
    /// Nombre del medicamento.
    /// </summary>
    public string MedicationName { get; set; } = string.Empty;

    /// <summary>
    /// Sexo aplicable (M, F, U=Universal).
    /// </summary>
    public string Sex { get; set; } = "U";

    /// <summary>
    /// Peso mínimo en kg.
    /// </summary>
    public decimal WeightMinKg { get; set; }

    /// <summary>
    /// Peso máximo en kg.
    /// </summary>
    public decimal WeightMaxKg { get; set; }

    /// <summary>
    /// Talla mínima en cm.
    /// </summary>
    public decimal? HeightMinCm { get; set; }

    /// <summary>
    /// Talla máxima en cm.
    /// </summary>
    public decimal? HeightMaxCm { get; set; }

    /// <summary>
    /// Dosis base (mg/kg o mg/día según tipo).
    /// </summary>
    public decimal BaseDose { get; set; }

    /// <summary>
    /// Unidad de dosis (mg, ml, etc.).
    /// </summary>
    public string DoseUnit { get; set; } = "mg";

    /// <summary>
    /// Tipo de cálculo (PER_KG, PER_DAY, FIXED).
    /// </summary>
    public string CalculationType { get; set; } = "PER_KG";

    /// <summary>
    /// Frecuencia de administración (cada X horas).
    /// </summary>
    public int FrequencyHours { get; set; } = 24;

    /// <summary>
    /// Dosis máxima diaria (opcional).
    /// </summary>
    public decimal? MaxDailyDose { get; set; }

    /// <summary>
    /// Notas de administración.
    /// </summary>
    public string? AdministrationNotes { get; set; }

    /// <summary>
    /// Indica si está activo.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Calcula la dosis para un paciente específico.
    /// </summary>
    public decimal CalculateDose(decimal weightKg, decimal? heightCm = null)
    {
        // Validar rango de peso
        if (weightKg < WeightMinKg || weightKg > WeightMaxKg)
            throw new ArgumentException($"El peso {weightKg} kg está fuera del rango permitido ({WeightMinKg}-{WeightMaxKg} kg).");

        // Validar rango de talla si está especificado
        if (HeightMinCm.HasValue && HeightMaxCm.HasValue && heightCm.HasValue)
        {
            if (heightCm.Value < HeightMinCm.Value || heightCm.Value > HeightMaxCm.Value)
                throw new ArgumentException($"La talla {heightCm} cm está fuera del rango permitido ({HeightMinCm}-{HeightMaxCm} cm).");
        }

        decimal calculatedDose;

        switch (CalculationType.ToUpperInvariant())
        {
            case "PER_KG":
                calculatedDose = BaseDose * weightKg;
                break;
            case "PER_DAY":
                calculatedDose = BaseDose;
                break;
            case "FIXED":
                calculatedDose = BaseDose;
                break;
            default:
                throw new ArgumentException($"Tipo de cálculo no soportado: {CalculationType}");
        }

        // Aplicar dosis máxima diaria si está especificada
        if (MaxDailyDose.HasValue && calculatedDose > MaxDailyDose.Value)
            calculatedDose = MaxDailyDose.Value;

        return calculatedDose;
    }

    /// <summary>
    /// Verifica si esta tabla aplica a un paciente específico.
    /// </summary>
    public bool AppliesToPatient(string sex, decimal weightKg, decimal? heightCm = null)
    {
        // Verificar sexo
        if (Sex != "U" && Sex != sex.ToUpperInvariant())
            return false;

        // Verificar peso
        if (weightKg < WeightMinKg || weightKg > WeightMaxKg)
            return false;

        // Verificar talla si está especificada
        if (HeightMinCm.HasValue && HeightMaxCm.HasValue && heightCm.HasValue)
        {
            if (heightCm.Value < HeightMinCm.Value || heightCm.Value > HeightMaxCm.Value)
                return false;
        }

        return true;
    }
}
